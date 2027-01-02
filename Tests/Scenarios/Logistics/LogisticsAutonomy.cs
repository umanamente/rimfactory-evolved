using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Warehouse
    {
        private static bool AutoCarry(Pawn p, Thing item) => p.CurJob is { playerForced: false, workGiverDef: not null } job &&
            job.def == JobDefOf.HaulToCell && job.haulMode == HaulMode.ToCellStorage && p.carryTracker.CarriedThing == item;

        private void Reroute()
        {
            var port = Connect(Cell(0, 0));
            PowerUp("Jade", "Uranium", "Silver");
            Colonist(-8, -8, free: true);
            Colonist(8, 8, free: true);
            var jade = Supply("Jade", 8, Cell(-9, -8));
            var uranium = Supply("Uranium", 9, Cell(9, 8));
            var loads = new[] { jade, uranium };
            if (Pockets)
            {
                InventoryHauls(port, loads);
                return;
            }
            Until(() => loads.All(t => people.Any(p => AutoCarry(p, t) && Via(p, t, port))),
                2000, "two simultaneous autonomous port routes");
            var hauls = loads.Select(t =>
            {
                var p = people.Single(worker => AutoCarry(worker, t));
                return (Pawn: p, Cargo: t, Id: p.CurJob.loadID, Target: p.CurJob.targetB.Cell);
            }).ToArray();
            bool Claimed() => hauls.All(h => h.Pawn.CurJob?.loadID == h.Id &&
                Map.reservationManager.ReservedBy(h.Target, h.Pawn, h.Pawn.CurJob) &&
                Map.reservationManager.ReservedBy(h.Cargo, h.Pawn, h.Pawn.CurJob));
            Mark("two-jobs", Claimed() && hauls[0].Target != hauls[1].Target &&
                hauls.All(h => store.HoldsPos(h.Target)), "Two independent AI jobs hold distinct DSU cells and their own cargo");
            port.BoundStorageUnit = null;
            Note("Disconnect while both automatic hauls are in transit");
            Until(() => hauls.All(h => h.Pawn.pather.Destination.Cell == h.Target && AutoCarry(h.Pawn, h.Cargo)),
                400, "both autonomous routes changed");
            Mark("rerouted", Claimed(), "Both original jobs retained their cargo and cell claims on the direct route");
            Until(() => loads.All(t => store.StoredItems.Contains(t)) && people.All(p => !Hauling(p)), 1200,
                "two direct DSU arrivals");
            Mark("arrived", transfers.Count == 0 && Stored("Jade") == 8 && Stored("Uranium") == 9 &&
                hauls.All(h => !Map.reservationManager.IsReserved(h.Target) && !Map.reservationManager.IsReserved(h.Cargo)),
                "Direct deliveries of 8 jade and 9 uranium, all four claims released");
            port.BoundStorageUnit = store;
            var silver = Supply("Silver", 5, Cell(-7, 3));
            Until(() => people.Any(p => AutoCarry(p, silver) && Via(p, silver, port)), 2000, "AI reuses restored port");
            Until(() => store.StoredItems.Contains(silver) && people.All(p => !Hauling(p)), 600, "delivery after reconnect");
            Mark("restored", transfers.Count(t => t.Incoming && t.Def == "Silver") == 1 && Stored("Silver") == 5,
                "Restored port accepted 5 silver from a new automatic job exactly once");
        }

        // Pick Up And Haul unloads at the storage itself, so its loads have no route through a port to change.
        private void InventoryHauls(Port port, Thing[] loads)
        {
            bool Empty() => people.All(p => Carried(p).Count == 0);
            var taken = new HashSet<Thing>();
            Until(() =>
            {
                taken.UnionWith(loads.Where(t => people.Any(p => Took(p, t))));
                return taken.Count == loads.Length;
            }, 2000, "two autonomous inventory loads");
            Mark("two-jobs", loads.All(t => people.Any(p => Carried(p).Contains(t))), "AI carries both loads in inventories");
            port.BoundStorageUnit = null;
            Note("Disconnect while both loads are in inventories");
            Until(() => Stored("Jade") == 8 && Stored("Uranium") == 9, 3000, "two inventory loads unloaded");
            Mark("rerouted", transfers.Count == 0, "Both loads reached the DSU without the port");
            Until(Empty, 600, "empty inventories");
            Mark("arrived", loads.All(t => !Map.reservationManager.IsReserved(t)), "8 jade and 9 uranium stored, claims released");
            port.BoundStorageUnit = store;
            var silver = Supply("Silver", 5, Cell(-7, 3));
            Until(() => people.Any(p => Took(p, silver)), 2000, "AI takes silver after reconnect");
            Until(() => Stored("Silver") == 5 && Empty(), 2000, "silver stored");
            Mark("restored", Stored("Jade") == 8 && Stored("Uranium") == 9, "5 silver stored after reconnect, earlier loads intact");
        }

        private static readonly bool Pockets = AccessTools.TypeByName("PickUpAndHaul.WorkGiver_HaulToInventory") != null;

        private static List<Thing> Carried(Pawn p) => [.. p.carryTracker.innerContainer, .. p.inventory.innerContainer];

        // Pick Up And Haul carries the load in the inventory under its own job.
        private static bool Took(Pawn p, Thing item) => AutoCarry(p, item) ||
            p.CurJob is { playerForced: false, def.defName: "HaulToInventory" } && p.inventory.innerContainer.Contains(item);

        private void Protection()
        {
            Connect(Cell(0, 0));
            var arm = Pull(-1, "Steel");
            var hold = AccessTools.Property(typeof(Arm), "KeepAtOutput");
            hold.SetValue(arm, true);
            PowerUp("Steel", "WoodLog");
            var steel = Supply("Steel", 23);
            var output = Cell(-2, 0);
            Until(() => AtCell(output, "Steel") == 23, 500, "steel arm delivery");
            wall = Cell(-7, 2);
            var blueprint = GenConstruct.PlaceBlueprintForBuild(ThingDef.Named("Wall"), wall, Map,
                Rot4.North, Faction.OfPlayer, ThingDefOf.Steel);
            var cost = blueprint.TotalMaterialCost().Single();
            probe.Check(cost.thingDef == ThingDefOf.Steel && cost.count == 5, "Steel wall blueprint requires 5 steel");
            var worker = Colonist(-4, 2, free: true);
            Until(() => worker.CurJob is { playerForced: false, workGiverDef: not null } job &&
                job.def == JobDefOf.HaulToContainer && worker.carryTracker.CarriedThing is { stackCount: 5 } load &&
                load.def == ThingDefOf.Steel, 2000, "AI chose construction delivery from protected output");
            Until(() => FrameSteel() == 5, 600, "wall frame delivery");
            Mark("frame", steel.Spawned && steel.stackCount == 18 && steel.Position == output,
                "AI delivered 5 of 23 steel to a frame, leaving 18 on protected output");
            bool Intact() => steel.Spawned && steel.Position == output && steel.stackCount == 18 &&
                !Map.reservationManager.IsReserved(steel) && worker.CurJob?.targetA.Thing != steel;
            for (int i = 0; i < 700; i++)
            {
                Step();
                if (!Intact()) throw new InvalidDataException($"+{Age}: protected steel targeted or moved");
            }
            Mark("held", !steel.IsForbidden(worker) && store.GetStoreSettings().AllowedToAccept(steel),
                "Free hauler, accepting DSU, no automatic removal of 18 steel in 700 ticks");
            var wood = Supply("WoodLog", 3, Cell(-3, 1));
            Until(() => Took(worker, wood), 2000, "AI chose adjacent wood");
            Until(() => Stored("WoodLog") == 3, 2000, "wood delivered");
            Mark("other", Intact(), "AI delivered 3 wood from adjacent cell with protected steel intact");
            hold.SetValue(arm, false);
            Until(() => Took(worker, steel), 2000, "same worker picks up unprotected steel");
            Until(() => Stored("Steel") == 18 || transfers.Any(t => t.Actor == worker && t.Incoming && t.Def == "Steel"),
                2000, "return of 18");
            hold.SetValue(arm, true);
            Until(() => AtCell(output, "Steel") == 18, 500, "reissue after return");
            Mark("released", Intact() && Stored("WoodLog") == 3, "Protection off: AI returned 18 steel, arm reissued it once");
            // Prevent a reissue of the control stack onto the stack we want to observe.
            AccessTools.Property(typeof(Arm), "ExtractionEnabled").SetValue(arm, false);
            var nearby = Supply("Steel", 3, Cell(-3, 0));
            Until(() => Took(worker, nearby), 2000, "AI picks up adjacent steel");
            Until(() => Stored("Steel") == 3, 2000, "three steel delivered");
            Mark("nearby", Intact() && FrameSteel() == 5, "Same material: 3 steel in DSU, 5 in frame, 18 still protected");
        }

        private void Cooking()
        {
            cooker = Building<Building_SimpleAssembler>("PRF_SelfCookerI", Cell(0, 0), Rot4.North);
            var output = cooker.OutputCell();
            foreach (var cell in cooker.IngredientStackCells.Where(c =>
                c != output && !cooker.OccupiedRect().Contains(c) && c.GetEdifice(Map) == null).Take(2).ToArray())
                Connect(cell);
            PowerUp("RawRice");
            var recipe = DefDatabase<RecipeDef>.GetNamed("CookMealSimple");
            var rice = ThingDef.Named("RawRice");
            var meal = ThingDef.Named("MealSimple");
            balance.Change(meal.defName, 0);
            bill = new Bill_Production(recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 };
            cooker.BillStack.AddBill(bill);
            probe.Check(ports.Count == 2 && recipe.ingredients.Single().CountRequiredOfFor(rice, recipe, bill) == 10 &&
                recipe.products.Single().thingDef == meal && recipe.products.Single().count == 1,
                "Two ports on one DSU, Core recipe requires 10 rice for 1 meal");
            var sink = Cell(-8, 6);
            var stockpile = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
            Map.zoneManager.RegisterZone(stockpile);
            stockpile.AddCell(sink);
            stockpile.GetStoreSettings().filter.SetDisallowAll();
            stockpile.GetStoreSettings().filter.SetAllow(meal, true);
            stockpile.GetStoreSettings().Priority = StoragePriority.Critical;
            Colonist(-5, -6, free: true);
            Colonist(5, 6, free: true);
            void Deliver(int amount, IntVec3 from)
            {
                var item = Supply("RawRice", amount, from);
                int start = Age;
                Until(() => people.Any(p => Took(p, item)), 2000, "autonomous rice pickup");
                var carrier = people.Single(p => Took(p, item));
                Until(() => Pockets ? Carried(carrier).All(t => t.def != rice) :
                        transfers.Any(t => t.Actor == carrier && t.Incoming && t.Def == "RawRice" && t.Tick > start),
                    2000 - (Age - start), "rice delivery");
                Note($"Delivered {amount} rice by {carrier.ThingID}");
            }
            Deliver(6, Cell(-6, -6));
            Observe(600);
            Mark("shortage", Order == null && bill.repeatCount == 1 && Stored("RawRice") == 6 &&
                !transfers.Any(t => t.Actor == cooker), "600 ticks with 6 rice visible through two ports, no start");
            Deliver(7, Cell(6, 6));
            Until(() => Order != null, 600, "meal order started");
            var ingredients = ReadMember<List<Thing>>(Order, "Selected");
            int taken = transfers.Where(t => t.Actor == cooker && t.Def == "RawRice").Sum(t => t.Amount);
            Mark("selected", ingredients.All(t => t.def == rice) && ingredients.Sum(t => t.stackCount) == 10 &&
                Stored("RawRice") == 3 && taken == 10, "Cooker took exactly 10 rice through the ports, 3 remained");
            float speed = ReadMember<float>(cooker, "EffectiveSpeed");
            float work = ReadMember<float>(Order, "WorkLeft");
            probe.Check(speed > 0 && work > 0, $"Recipe work {work}, speed {speed} per tick");
            Until(() => converted, (int)Math.Ceiling(work / speed) + 300, "recipe completed");
            Until(() => people.Any(p => Carried(p).Any(t => t.def == meal && Took(p, t))), 2000, $"AI picked up meal from {output}");
            Until(() => AtCell(sink, "MealSimple") == 1, 2000, "meal delivered");
            Mark("delivered", bill.repeatCount == 0 && Order == null && cooker.GetThingQueue().Count == 0,
                "One completed order and one meal delivered by autonomous hauling");
            Observe(600);
            Mark("stable", bill.repeatCount == 0 && Order == null && Stored("RawRice") == 3 &&
                AtCell(sink, "MealSimple") == 1, "After 600 more ticks: 3 rice, 1 meal, no repeat");
        }
    }
}
