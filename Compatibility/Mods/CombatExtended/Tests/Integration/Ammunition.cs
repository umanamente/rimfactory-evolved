using HarmonyLib;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class CombatExtendedFixture
{
    internal const string Loader = "RFE_TestAmmoLoader";

    static CombatExtendedFixture()
    {
        if (!ModsConfig.IsActive(Packages.Combat)) return;
        AddLoader();
        // Combat Extended measures the pictures of animals on the graphics card. A headless game has none.
        if (!GenCommandLine.CommandLineArgPassed("headless")) return;
        var measure = AccessTools.TypeByName("CombatExtended.BoundsInjector")?.GetMethod("Inject");
        if (measure != null)
            new Harmony("umanamente.rfe.combat.headless").Patch(measure, prefix: new HarmonyMethod(typeof(CombatExtendedFixture), nameof(Skip)));
    }

    // Combat Extended has the class of an automatic loader, but only other mods build one.
    private static void AddLoader()
    {
        var def = Gen.MemberwiseClone(ThingDef.Named("Column"));
        def.defName = Loader;
        def.shortHash = 64999;
        def.thingClass = AccessTools.TypeByName("CombatExtended.Building_AutoloaderCE");
        def.tickerType = TickerType.Normal;
        def.drawerType = DrawerType.MapMeshAndRealTime;
        def.statBases = [.. def.statBases, new StatModifier { stat = StatDef.Named("MagazineCapacity"), value = 200 }];
        var props = (CompProperties)Activator.CreateInstance(AccessTools.TypeByName("CombatExtended.CompProperties_AmmoUser"));
        AccessTools.Field(props.GetType(), "magazineSize").SetValue(props, 200);
        AccessTools.Field(props.GetType(), "reloadTime").SetValue(props, 1f);
        AccessTools.Field(props.GetType(), "ammoSet").SetValue(props,
            GenDefDatabase.GetDef(AccessTools.TypeByName("CombatExtended.AmmoSetDef"), "AmmoSet_556x45mmNATO"));
        def.comps = [props];
        DefDatabase<ThingDef>.Add(def);
    }

    private static bool Skip() => false;
}

public sealed partial class MachineTests
{
    private sealed partial class Factory
    {
        private const string Rifle = "Ammo_556x45mmNATO_FMJ", Piercing = "Ammo_556x45mmNATO_AP",
            Shell = "Shell_HighExplosive", Made = "Ammo_303British_FMJ", Shotgun = "Ammo_12Gauge_Buck";
        private readonly Dictionary<string, Building> guns = [];
        private Pawn soldier;
        private Pawn gunner;
        private Building_DynamicBillGiver learned;
        private bool droneReloads, gunnerReloads, loadedWhileManned;
        private int rifleRounds, piercingRounds;

        private static ThingComp Magazine(Building turret) =>
            (ThingComp)(turret.def.defName == CombatExtendedFixture.Loader ? AccessTools.Field(turret.GetType(), "CompAmmoUser").GetValue(turret) :
                AccessTools.Property(turret.GetType(), "CompAmmo").GetValue(turret));
        private static T Read<T>(ThingComp magazine, string name) => (T)AccessTools.Property(magazine.GetType(), name).GetValue(magazine);
        private static void Write(ThingComp magazine, string name, object value) =>
            AccessTools.Property(magazine.GetType(), name).SetValue(magazine, value);

        // Turrets in front of dispensers, one more for a drone, an ammunition bench and a soldier with a loadout.
        private void Ammunition()
        {
            Gun("same", "Turret_MiniTurret", -26, -26, Rifle);
            Gun("changed", "Turret_MiniTurret", -20, -26, Piercing);
            Gun("mortar", "Turret_Mortar", -14, -26, Shell);
            Gun("single", "Turret_MiniTurret", -8, -26, Rifle);
            Gun("manned", "Turret_Mortar", -26, -18, Shell);
            Gun("loader", CombatExtendedFixture.Loader, -14, -18, Rifle);
            Gun("behind", "Turret_MiniTurret", -14, -17, null);
            Gun("drone", "Turret_MiniTurret", 24, -24, null);

            Research("Gunsmithing");
            var bench = Building<Building_WorkTable>("AmmoBench", 0, -26);
            var cell = bench.InteractionCell - Map.Center;
            var sal = Building<Building>("PRF_AutoCrafter", cell.x, cell.z);
            if (!probe.loaded)
            {
                // Combat Extended destroys dropped rounds of a caliber that no gun in the game uses, so take a common one.
                // Ammunition is made in an unfinished batch, so the order has a type of its own.
                var order = (Bill_Production)DefDatabase<RecipeDef>.GetNamed("MakeAmmo_303British_FMJ").MakeNewBill();
                order.repeatMode = BillRepeatModeDefOf.RepeatCount;
                order.repeatCount = 1;
                bench.BillStack.AddBill(order);
            }
            bills.Add(bench.BillStack.Bills.OfType<Bill_Production>().Single());
            // An assembler learns another recipe of the bench.
            var database = Building<Building>("PRF_RecipeDatabase", 0, -23);
            var assembler = Building<Building_DynamicBillGiver>("PRF_TypeTwoAssembler_I", 0, -20);
            if (!probe.loaded)
            {
                ((List<RecipeDef>)AccessTools.Property(database.GetType(), "QueuedRecipes").GetValue(database))
                    .Add(DefDatabase<RecipeDef>.GetNamed("MakeAmmo_45ACP_FMJ"));
                Item("Steel", 75, assembler.IngredientStackCells.First(p => p != assembler.OutputCell() && p.Standable(Map) && p.GetEdifice(Map) == null));
            }
            learned = assembler;
            expected[Made] = 500;

            var station = Building<Building_DroneStation>("PRF_MiniHelper", 24, -27);
            var storage = Building<Building_MassStorageUnitPowered>("PRF_DigitalStorageUnit_I", 14, -26);
            soldier = Map.mapPawns.FreeColonistsSpawned.OrderBy(p => p.thingIDNumber).First();
            if (!probe.loaded)
            {
                Item("Steel", 28, sal.Position + IntVec3.West);
                foreach (var work in station.GetWorkSettings.Keys.ToArray())
                    station.GetWorkSettings[work] = work == WorkTypeDefOf.Hauling;
                station.CompRefuelable.Refuel(station.CompRefuelable.Props.fuelCapacity);
                Item(Rifle, 300, P(25, -26));
                storage.PostMapInit();
                storage.HandleNewItem(Stack(ThingDef.Named(Shotgun), 200));
                // Nobody hauls the stacks beside the machines away.
                foreach (var group in Map.haulDestinationManager.AllGroupsListForReading)
                    foreach (var item in new[] { Rifle, Piercing, Shell, "Steel" })
                        group.Settings.filter.SetAllow(ThingDef.Named(item), false);
                Loadout();
                return;
            }

            // The gunner stays at the mortar and holds a claim on it. The shells are forbidden, so only the dispenser can load them.
            foreach (var shell in Map.listerThings.ThingsOfDef(ThingDef.Named(Shell)).Where(t => t.Position.InHorDistOf(guns["manned"].Position, 2.9f)))
                shell.SetForbidden(true, false);
            gunner = Map.mapPawns.FreeColonistsSpawned.OrderBy(p => p.thingIDNumber).Last(p => !p.WorkTagIsDisabled(WorkTags.Violent));
            gunner.Position = guns["manned"].InteractionCell;
            gunner.Notify_Teleported();
            gunner.jobs.StartJob(JobMaker.MakeJob(JobDefOf.ManTurret, guns["manned"]), JobCondition.InterruptForced);
            // The first turret already holds a part of its rounds. The second one must unload them first.
            foreach (var name in new[] { "same", "changed" }) Write(Magazine(guns[name]), "CurMagCount", 30);
            Write(Magazine(guns["changed"]), "SelectedAmmo", ThingDef.Named(Piercing));
            // A magazine that takes its rounds one by one. The other turrets share their gun, so this one gets its own properties.
            var single = Magazine(guns["single"]);
            var props = AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(single.props, null);
            AccessTools.Field(props.GetType(), "reloadOneAtATime").SetValue(props, true);
            single.props = (CompProperties)props;

            rifleRounds = Rounds(Rifle);
            piercingRounds = Rounds(Piercing);

            soldier.Position = P(8, -26);
            soldier.Notify_Teleported();
            var job = (Job)AccessTools.Method("CombatExtended.JobGiver_UpdateLoadout:GetUpdateLoadoutJob").Invoke(null, [soldier]);
            Check(job?.targetA.Thing?.def.defName == Shotgun, $"The soldier looks for ammunition in the storage: {job}");
            if (job != null) soldier.jobs.StartJob(job, JobCondition.InterruptForced);
        }

        // Every round on the map: on the floor, in storage, carried by somebody or loaded in a turret.
        private int Rounds(string ammo)
        {
            var items = new List<Thing>();
            ThingOwnerUtility.GetAllThingsRecursively(Map, ThingRequest.ForDef(ThingDef.Named(ammo)), items);
            return items.Distinct().Sum(t => t.stackCount) + guns.Values.Select(Magazine)
                .Where(m => Read<Def>(m, "CurrentAmmo")?.defName == ammo).Sum(m => Read<int>(m, "CurMagCount"));
        }

        private void Gun(string name, string turret, int x, int z, string ammo)
        {
            if (ammo != null) Building<Building>("PRF_FuelingMachine", x, z - 1);
            guns[name] = Building<Building>(turret, x, z);
            if (ammo == null || probe.loaded) return;
            if (ammo == Shell) Item(Shell, 10, P(x - 1, z - 1));
            else
            {
                Item(Rifle, 500, P(x - 1, z - 1));
                Item(Piercing, 500, P(x + 1, z - 1));
            }
        }

        private void Loadout()
        {
            var type = AccessTools.TypeByName("CombatExtended.Loadout");
            var loadout = Activator.CreateInstance(type, "test");
            AccessTools.Method(type, "AddSlot").Invoke(loadout,
                [Activator.CreateInstance(AccessTools.TypeByName("CombatExtended.LoadoutSlot"), ThingDef.Named(Shotgun), 40)]);
            AccessTools.Method("CombatExtended.LoadoutManager:AddLoadout").Invoke(null, [loadout]);
            AccessTools.Method("CombatExtended.Utility_Loadouts:SetLoadout").Invoke(null, [soldier, loadout]);
        }

        private void ObserveReload()
        {
            gunnerReloads |= gunner.CurJobDef?.defName == "ReloadTurret";
            loadedWhileManned |= guns["manned"].GetComp<CompMannable>().MannedNow && Read<int>(Magazine(guns["manned"]), "CurMagCount") == 1;
            droneReloads |= Map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().Any(d => d.CurJobDef?.defName == "ReloadTurret");
            var recipe = DefDatabase<RecipeDef>.GetNamed("MakeAmmo_45ACP_FMJ");
            if (learned.BillStack.Count > 0 || !Patch_ITab_Bills_FillTab.GetAllRecipes(learned).Contains(recipe)) return;
            var order = (Bill_Production)recipe.MakeNewBill();
            order.repeatMode = BillRepeatModeDefOf.RepeatCount;
            order.repeatCount = 1;
            learned.BillStack.AddBill(order);
        }

        private void Loaded()
        {
            int Near(string name, string ammo) => GenRadial.RadialDistinctThingsAround(guns[name].Position, Map, 2.9f, true)
                .Where(t => t.def.defName == ammo).Sum(t => t.stackCount);
            void Full(string name, string ammo)
            {
                var magazine = Magazine(guns[name]);
                int count = Read<int>(magazine, "CurMagCount"), size = Read<int>(magazine, "MagSize");
                Check(count == size && Read<Def>(magazine, "CurrentAmmo").defName == ammo,
                    $"Turret '{name}' holds {count}/{size} {Read<Def>(magazine, "CurrentAmmo")}, expected {ammo}");
            }

            Check(Rounds(Rifle) == rifleRounds, $"No round is lost: {Rounds(Rifle)}/{rifleRounds} {Rifle}");
            Check(Rounds(Piercing) == piercingRounds, $"No round is lost: {Rounds(Piercing)}/{piercingRounds} {Piercing}");
            Full("same", Rifle);
            Check(Near("same", Rifle) == 430 && Near("same", Piercing) == 500,
                $"The dispenser took 70 rounds: {Near("same", Rifle)}/430 and {Near("same", Piercing)}/500 left");
            Full("changed", Piercing);
            Check(Near("changed", Rifle) == 530 && Near("changed", Piercing) == 400,
                $"The old rounds are unloaded: {Near("changed", Rifle)}/530 and {Near("changed", Piercing)}/400 left");
            Full("mortar", Shell);
            Check(Near("mortar", Shell) == 9, $"The mortar took one shell: {Near("mortar", Shell)}/9 left");
            Full("manned", Shell);
            Check(Near("manned", Shell) == 9 && loadedWhileManned && !gunnerReloads,
                $"The dispenser loads a mortar while a colonist mans it: {Near("manned", Shell)}/9 left, manned {loadedWhileManned}, by the colonist {gunnerReloads}");
            Full("loader", Rifle);
            Full("behind", Rifle);
            Check(Near("loader", Rifle) == 200, $"The loader and the turret behind it took 300 rounds: {Near("loader", Rifle)}/200 left");
            Full("single", Rifle);
            Check(Near("single", Rifle) == 400, $"Rounds loaded one by one are not lost: {Near("single", Rifle)}/400 left");
            Full("drone", Rifle);
            Check(droneReloads, "A hauling drone reloads a turret");

            int carried = soldier.inventory.innerContainer.Where(t => t.def.defName == Shotgun).Sum(t => t.stackCount);
            Check(carried == 40 && Count(Shotgun) == 160, $"The soldier carries {carried}/40 rounds, {Count(Shotgun)}/160 stay in the storage");

            Check(Count("Ammo_45ACP_FMJ") == 500 && learned.BillStack.Bills.OfType<Bill_Production>().Single().repeatCount == 0,
                $"The assembler made a batch that it learned at the bench: {Count("Ammo_45ACP_FMJ")}/500");

            // Ammunition can be switched off in the settings. A reload then needs no item.
            var settings = AccessTools.Field(AccessTools.TypeByName("CombatExtended.Controller"), "settings").GetValue(null);
            var ammoSystem = AccessTools.Field(settings.GetType(), "enableAmmoSystem");
            ammoSystem.SetValue(settings, false);
            var magazine = Magazine(guns["same"]);
            Write(magazine, "CurMagCount", 0);
            Advance(251);
            // Combat Extended removes all ammunition from the game in this mode.
            Check(Read<int>(magazine, "CurMagCount") == 100, "Without the ammunition system a reload is free");
            ammoSystem.SetValue(settings, true);

            var recycle = DefDatabase<RecipeDef>.GetNamed("PRF_Recycle_Weapon");
            Check(!recycle.fixedIngredientFilter.Allows(ThingDef.Named(Rifle)) && recycle.fixedIngredientFilter.Allows(ThingDef.Named("Gun_Revolver")),
                "The recycler takes weapons and leaves ammunition alone");

            var race = ThingDef.Named("PRFDrone");
            Check(race.tools.All(t => t.GetType().Name == "ToolCE"), "The drone has tools of Combat Extended");
            Check(race.modExtensions?.Any(e => e.GetType().Name == "RacePropertiesExtensionCE") == true, "The drone has a body shape");
        }
    }
}
