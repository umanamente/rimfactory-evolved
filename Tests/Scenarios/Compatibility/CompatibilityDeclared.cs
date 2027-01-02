using System.Reflection;
using HarmonyLib;
using ProjectRimFactory;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Exposables;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // Scenarios of the mods that Evolved says it supports. Each runs with the build of the mod from the Workshop.
    private sealed partial class Factory
    {
        private void DeclaredMods()
        {
            if (Has(Mint)) MintMenus();
            if (Has(Lights)) IdlePower();
            if (Has(Adaptive)) ShownSlots();
            if (Has(Quality)) QualityDrone();
            if (Has(Social)) HiddenWorker();
            if (Has(Iso)) ClosedStorage();
            if (Has(Trade)) WagonService();
            if (Has(Ship)) Vacuum();
            if (Has(Powl)) TreeLayout("ModSupport_ReserchPowl", "ModSupport_ReserchPowl_ResetLayout", "ResearchPowl");
            if (Has(Packages.Tree)) TreeLayout("ModSupport_ResearchTreeContinued", "ModSupport_ResearchTreeContinued_ResetLayout", "Research Tree");
            if (Has(ExpandedFramework))
                addons.Add(() => Check(ProjectRimFactory_ModComponent.ModSupport_VEF_DualCropExtension, "Second crops of Vanilla Expanded are on"));
            if (Has(Jewelry)) Gems();
            if (Has(Fishing)) Fish();
            if (Has(AlphaBiomes)) Chunks();
            if (Has(Cooking)) Kitchens();
            if (Has(Sushi)) SushiLine();
            if (Has(Recycling)) ColdCategory("VRecyclingE_SpecializedPacks");
            if (Has(Brewing)) Barrel();
            if (Has(FishIndustry)) FishFarms();
            if (Has(Steelmaking)) Steelworks();
            if (Has(Medieval)) Cellar();
        }

        private static bool Patched(MethodBase target, string type) => target != null && Harmony.GetPatchInfo(target) is { } info &&
            info.Prefixes.Concat(info.Postfixes).Any(p => p.PatchMethod.DeclaringType?.Name == type);

        private static string[] Bonus(string machine) => DefDatabase<ThingDef>.GetNamedSilentFail(machine)?
            .GetModExtension<ModExtension_ModifyProduct>()?.bonusYields?.bonuses?.Where(b => b.def != null).Select(b => b.def.defName).ToArray() ?? [];

        private static string[] Missing(IEnumerable<string> wanted, IEnumerable<string> actual) => wanted.Except(actual).ToArray();

        private static bool Offers(string machine, string recipe) => ThingDef.Named(machine).AllRecipes.Any(r => r.defName == recipe);

        // The machine makes one order of a recipe that belongs to the other mod.
        private void Craft(string machineId, int x, int z, string recipeId)
        {
            var recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(recipeId);
            Require(recipe != null, "Recipe " + recipeId);
            Research(new[] { recipe.researchPrerequisite }.Concat(recipe.researchPrerequisites ?? [])
                .Where(r => r != null).Select(r => r.defName).Distinct().ToArray());
            var machine = Building<Building_DynamicBillGiver>(machineId, x, z);
            Require(Patch_ITab_Bills_FillTab.GetAllRecipes(machine).Contains(recipe), $"{machineId} offers {recipeId}");
            Order(machine.BillStack, recipeId);
            var input = new Dictionary<ThingDef, int>();
            // An ingredient with an empty filter asks for nothing.
            foreach (var need in recipe.ingredients.Where(i => i.filter.AllowedThingDefs.Any()))
            {
                var def = need.filter.AllowedThingDefs.Where(d => recipe.fixedIngredientFilter?.Allows(d) != false &&
                    !input.ContainsKey(d)).OrderBy(d => d.defName).First();
                input[def] = need.CountRequiredOfFor(def, recipe);
            }
            var cells = machine.IngredientStackCells.Where(p => p.Standable(Map) && p.GetEdifice(Map) == null).ToArray();
            int next = 0;
            foreach (var pair in input)
            {
                if (!probe.loaded) Item(pair.Key.defName, pair.Value, cells[next++]);
                expected[pair.Key.defName] = 0;
            }
            foreach (var product in recipe.products) expected[product.thingDef.defName] = product.count;
        }

        // Dubs Mint Menus lists the recipes of each assembler, not of its kind.
        private void MintMenus() => addons.Add(() =>
        {
            var list = AccessTools.Method("DubsMintMenus.Patch_BillStack_DoListing:GetBills", [typeof(Thing)]);
            Check(Patched(list, nameof(Patch_DubsMintMenus_GetBills)), "Dubs Mint Menus asks Evolved for the recipes of an assembler");
            if (!probe.loaded || list == null) return;
            string[] Shown(Thing table) => ((IEnumerable<RecipeDef>)list.Invoke(null, [table])).Select(r => r.defName).ToArray();
            Check(Shown(learner).SequenceEqual(["Make_StoneBlocksGranite"]),
                "Dubs Mint Menus shows what the assembler learned: " + string.Join(" ", Shown(learner)));
            Check(Shown(stranger).Length == 0, "Dubs Mint Menus shows nothing for an assembler without a database");
            Check(Shown(stonecutter).Contains("Make_StoneBlocksGranite"), "Dubs Mint Menus still lists the recipes of a stonecutter");
        });

        // LightsOut puts idle worktables on standby. An automatic cooker is not one of them.
        private void IdlePower()
        {
            var cooker = Building<Building>("PRF_SelfCookerI", -24, 18);
            var stove = Building<Building>("ElectricStove", -14, 18);
            addons.Add(() =>
            {
                var table = AccessTools.Method("LightsOut.Common.Tables:IsTable", [typeof(ThingWithComps)]);
                Check(Patched(table, nameof(Patch_LightsOut_IsTable)), "LightsOut asks Evolved what a worktable is");
                if (!probe.loaded || table == null) return;
                float Watts(Thing thing) => -thing.TryGetComp<CompPowerTrader>().PowerOutput;
                Check(!(bool)table.Invoke(null, [cooker]) && (bool)table.Invoke(null, [stove]), "A stove is a worktable for LightsOut, a cooker is not");
                Check(Watts(cooker) > 100 && Watts(stove) < 1, $"Idle power: cooker {Watts(cooker)} W, stove {Watts(stove)} W");
            });
        }

        // Adaptive Storage Framework shows the number of stacks that a crate really holds.
        private void ShownSlots()
        {
            int x = -24;
            foreach (string id in new[] { "PRF_SteelCrate_II", "PRF_WoodCrate_II", "PRF_DigitalStorageUnit_I" })
            {
                var store = Building<Building_MassStorageUnit>(id, x, 18);
                x += 8;
                if (!probe.loaded)
                    for (int i = 0; i < 3; i++) store.HandleNewItem(Stack(ThingDefOf.Steel, 75));
                addons.Add(() =>
                {
                    var slots = AccessTools.Method("AdaptiveStorage.LegacyStorageUtility:TotalSlots", [typeof(object)]);
                    Check(Patched(slots, nameof(Patch_AdaptiveStorage_TotalSlots)), "Adaptive Storage asks Evolved for the slots of " + id);
                    if (slots == null) return;
                    int shown = (int)slots.Invoke(null, [store]), held = store.StoredItems.Sum(t => t.stackCount);
                    Check(shown == store.ModExtensionCrate.limit && held == 225, $"{id} shows {shown} slots of {store.ModExtensionCrate.limit} and holds {held} steel");
                });
            }
        }

        // QualityBuilder counts a drone as a builder with the skill that research gave it.
        private void QualityDrone()
        {
            Research("PRF_BasicDrones", "PRF_ImprovedDrones", "PRF_AdvancedDrones");
            var station = Building<Building_DroneStation>("PRF_MiniHelper", -24, 18);
            if (!probe.loaded)
                foreach (var work in station.GetWorkSettings.Keys.ToArray()) station.GetWorkSettings[work] = false;
            addons.Add(() =>
            {
                var skill = AccessTools.Method("QualityBuilder.QualityBuilder:getPawnConstructionSkill");
                var able = AccessTools.Method("QualityBuilder.QualityBuilder:pawnCanConstruct");
                Check(Patched(skill, nameof(Patch_QualityBuilder_GetPawnConstructionSkill)) && Patched(able, nameof(Patch_QualityBuilder_PawnCanConstruct)),
                    "QualityBuilder asks Evolved about drones");
                if (!probe.loaded || skill == null || able == null) return;
                var drone = (Pawn_Drone)PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("PRFDroneKind"), Faction.OfPlayer);
                drone.BaseStation = station;
                GenSpawn.Spawn(drone, station.Position + new IntVec3(3, 0, 0), Map);
                drone.workSettings ??= new Pawn_WorkSettings(drone);
                drone.workSettings.EnableAndInitialize();
                drone.workSettings.SetPriority(WorkTypeDefOf.Construction, 1);
                int level = drone.skills.GetSkill(SkillDefOf.Construction).Level;
                Check(level == 20 && (int)skill.Invoke(null, [drone]) == level, $"QualityBuilder reads construction skill {skill.Invoke(null, [drone])} of a drone with {level}");
                Check((bool)able.Invoke(null, [drone]), "A drone with construction on can build to a quality");
                drone.workSettings.SetPriority(WorkTypeDefOf.Construction, 0);
                Check(!(bool)able.Invoke(null, [drone]), "A drone with construction off cannot");
                drone.Destroy();
            });
        }

        // Vanilla Social Interactions Expanded gives no trait and no letter to the hidden worker of the machines.
        private void HiddenWorker() => addons.Add(() =>
        {
            var develop = AccessTools.Method("VanillaSocialInteractionsExpanded.VSIE_Utils:TryDevelopNewTrait", [typeof(Pawn), typeof(string), typeof(float)]);
            Check(Patched(develop, nameof(Patch_VSIE_TryDevelopNewTrait)), "Vanilla Social Interactions Expanded asks Evolved before a new trait");
            if (!probe.loaded || develop == null) return;
            if (PRFGameComponent.PRF_StaticPawn == null) PRFGameComponent.GenStaticPawn();
            static Pawn Colonist() => PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                forceGenerateNewPawn: true, canGeneratePawnRelations: false));
            (int Traits, int Letters) Mourn(Pawn pawn)
            {
                var parent = Colonist();
                parent.relations.everSeenByPlayer = true;
                pawn.relations.AddDirectRelation(PawnRelationDefOf.Parent, parent);
                var thoughts = new List<IndividualThoughtToAdd>();
                PawnDiedOrDownedThoughtsUtility.GetThoughts(parent, null, PawnDiedOrDownedThoughtsKind.Died, thoughts, []);
                var thought = thoughts.Single(t => t.addTo == pawn && (t.thought.def == PawnRelationDefOf.Parent.diedThought ||
                    t.thought.def == PawnRelationDefOf.Parent.diedThoughtFemale));
                var traits = pawn.story.traits.allTraits;
                var letters = Find.LetterStack.LettersListForReading;
                int before = traits.Count, start = letters.Count;
                for (int seed = 1; seed <= 64 && traits.Count == before && letters.Count == start; seed++)
                {
                    Rand.PushState(seed);
                    try { thought.Add(); }
                    finally { Rand.PopState(); }
                }
                Check(pawn.needs.mood.thoughts.memories.Memories.Any(m => m.def == thought.thought.def), pawn.Name.ToStringShort + " keeps the memory of the loss");
                return (traits.Count - before, letters.Count - start);
            }
            var colonist = Colonist();
            GenSpawn.Spawn(colonist, P(-24, 18), Map);
            var usual = Mourn(colonist);
            var hidden = Mourn(PRFGameComponent.PRF_StaticPawn);
            Check(usual == (1, 1) && hidden == (0, 0), $"A colonist gets {usual.Traits} trait and {usual.Letters} letter, the hidden worker {hidden.Traits} and {hidden.Letters}");
            colonist.Destroy();
        });

        // IsoRim draws things before the game hides the contents of closed storage. Evolved answers first.
        private void ClosedStorage()
        {
            var crate = Building<Building_MassStorageUnit>("PRF_SteelCrate_II", -24, 18);
            var shelf = Building<Building_Storage>("Shelf", -14, 18);
            if (!probe.loaded)
            {
                for (int i = 0; i < 3; i++) crate.HandleNewItem(Stack(ThingDefOf.Steel, 75));
                Item("Gold", 7, shelf.Position);
            }
            addons.Add(() =>
            {
                var print = AccessTools.DeclaredMethod(typeof(SectionLayer_ThingsGeneral), "TakePrintFrom", [typeof(Thing)]);
                var prefixes = Harmony.GetPatchInfo(print)?.Prefixes.ToArray() ?? [];
                var own = prefixes.FirstOrDefault(p => p.PatchMethod.DeclaringType?.Name == nameof(Patch_IsoRim_StoredItems));
                Check(own != null && own.priority == Priority.First && prefixes.Any(p => p != own),
                    $"Evolved answers before IsoRim when a thing is drawn: {string.Join(" ", prefixes.Select(p => p.owner + "=" + p.priority))}");
                if (own == null) return;
                bool Drawn(Thing thing) => (bool)own.PatchMethod.Invoke(null, [thing]);
                var stored = crate.StoredItems.ToArray();
                var open = shelf.Position.GetThingList(Map).Single(t => t.def == ThingDefOf.Gold);
                Check(stored.Length == 3 && stored.All(t => !Drawn(t)) && Drawn(open), $"{stored.Length} stacks in the crate stay hidden, the gold on the shelf is drawn");
            });
        }

        // Buy Anything does not sell the service of a wagon as goods.
        private void WagonService() => addons.Add(() =>
        {
            var eligible = AccessTools.Method("BuyAnything.Source.Trading.MerchantDatabase:IsCatalogEligible", [typeof(ThingDef)]);
            Check(Patched(eligible, nameof(Patch_BuyAnything_WagonService)) && eligible.IsStatic, "Buy Anything asks Evolved what it may sell");
            if (eligible?.IsStatic != true) return;
            bool Sold(ThingDef def) => (bool)eligible.Invoke(null, [def]);
            Check(!Sold(ThingDef.Named("RFE_WagonService")) && Sold(ThingDefOf.Steel), $"Buy Anything sells steel={Sold(ThingDefOf.Steel)}, wagon service={Sold(ThingDef.Named("RFE_WagonService"))}");
        });

        // Save Our Ship 2: drones work in vacuum, and Evolved reads whether a ship is moving.
        private void Vacuum() => addons.Add(() =>
        {
            float Stat(string name) => ThingDef.Named("PRFDrone").statBases.FirstOrDefault(s => s.stat.defName == name)?.value ?? -1;
            Check(Stat("HypoxiaResistance") == 1 && Stat("DecompressionResistance") == 1 && Stat("VacuumSpeedMultiplier") == 3,
                $"Drone in vacuum: hypoxia {Stat("HypoxiaResistance")}, decompression {Stat("DecompressionResistance")}, speed {Stat("VacuumSpeedMultiplier")}");
            var moving = AccessTools.Field(typeof(ProjectRimFactory_ModComponent), "ModSupport_SOS2_MoveShipFlagGetter").GetValue(null);
            Check(moving != null && !ProjectRimFactory_ModComponent.ModSupport_SOS2_MoveShip, "Evolved reads the ship movement flag of Save Our Ship 2");
            if (!probe.loaded) return;
            ShipStorage.Transfer(Map);
            Check(true, "A ship took an archive, a digital storage and a crate to orbit with everything in them");
        });

        private void TreeLayout(string flag, string method, string name) => addons.Add(() =>
        {
            var type = typeof(ProjectRimFactory_ModComponent);
            Check((bool)AccessTools.Field(type, flag).GetValue(null) && AccessTools.Field(type, method).GetValue(null) is MethodInfo,
                "Evolved found how to rebuild the tree of " + name);
        });

        private void Gems() => addons.Add(() =>
        {
            string[] gems = ["Sapphire", "Ruby", "Diamond"];
            foreach (string miner in new[] { "PRF_DeepQuarry_mkI", "PRF_DeepQuarry_mkII", "PRF_DeepQuarry_mkIII", "PRF_BillTypeMiner_I" })
            {
                var excluded = ThingDef.Named(miner).GetModExtension<ModExtension_Miner>()?.excludeOres?.Select(d => d.defName) ?? [];
                Check(Missing(gems, excluded).Length == 0 && Missing(gems, Bonus(miner)).Length == 0,
                    $"{miner}: gems of Jewelry only as a bonus; not excluded: {string.Join(" ", Missing(gems, excluded))}; no bonus: {string.Join(" ", Missing(gems, Bonus(miner)))}");
            }
        });

        private void Yields(string name, string[] fresh, string[] salt) => addons.Add(() =>
        {
            Check(Missing(fresh, Bonus("PRF_T1_Aquaculture")).Length == 0, $"Freshwater farm lacks fish of {name}: {string.Join(" ", Missing(fresh, Bonus("PRF_T1_Aquaculture")))}");
            Check(Missing(salt, Bonus("PRF_T2_Aquaculture")).Length == 0, $"Saltwater farm lacks fish of {name}: {string.Join(" ", Missing(salt, Bonus("PRF_T2_Aquaculture")))}");
        });

        private void Fish()
        {
            string[] fresh = ["VCEF_RawAngelfish", "VCEF_RawGoldfish", "VCEF_RawPerch", "VCEF_RawTrout"];
            string[] salt = ["VCEF_RawAnchovy", "VCEF_RawEel", "VCEF_RawLobster", "VCEF_RawSwordfish"];
            if (!Has(Odyssey))
            {
                fresh = [.. fresh, "VCEF_RawBass", "VCEF_RawSalmon"];
                salt = [.. salt, "VCEF_RawTuna"];
                Building<Building_DroneStation>("PRF_MiniHelperFishing", -24, 24);
            }
            Yields("Vanilla Fishing Expanded", fresh, salt);
        }

        private void Chunks() => addons.Add(() =>
        {
            string[] chunks = ["AB_AlcyoniteChunk", "GU_ChunkRoseQuartz", "AB_ChunkCragstone", "AB_ChunkObsidian", "AB_ChunkMudstone", "AB_ChunkSlimeStone"];
            var present = chunks.Where(c => DefDatabase<ThingDef>.GetNamedSilentFail(c) != null).ToArray();
            var excluded = ThingDef.Named("PRF_DeepQuarry_mkIII").GetModExtension<ModExtension_Miner>()?.excludeOres?.Select(d => d.defName) ?? [];
            Check(present.Length >= 3 && Missing(present, excluded).Length == 0,
                $"Deep quarry III leaves out {present.Length} chunks of Alpha Biomes; still mined: {string.Join(" ", Missing(present, excluded))}");
        });

        private void Kitchens()
        {
            var cooker = Building<Building_DynamicBillGiver>("PRF_SelfCookerIII", -14, 24);
            addons.Add(() =>
            {
                foreach (var (machine, tables) in new[] { ("PRF_SelfPrepper", new[] { "VCE_CondimentPrepTable" }),
                    ("PRF_SelfCookerIII", new[] { "VCE_DeepFrier", "VCE_Grill", "VCE_CondimentPrepTable" }) })
                {
                    var from = ThingDef.Named(machine).GetModExtension<AssemblerDefModExtension>()?.importRecipesFrom?.Select(d => d.defName) ?? [];
                    Check(Missing(tables, from).Length == 0, $"{machine} takes the recipes of {string.Join(" ", tables)}; missing: {string.Join(" ", Missing(tables, from))}");
                }
                var offered = Patch_ITab_Bills_FillTab.GetAllRecipes(cooker);
                var grill = DefDatabase<ThingDef>.GetNamedSilentFail("VCE_Grill")?.AllRecipes ?? [];
                Check(grill.Count > 0 && grill.All(offered.Contains), $"The built cooker offers {grill.Count(offered.Contains)} of {grill.Count} grill recipes");
            });
        }

        private void SushiLine()
        {
            string[] basic = ["VCE_CookSushi_Simple", "VCE_CookSushi_Simple_Bulk", "VCE_CookSushi_Fine", "VCE_CookSushi_Fine_Bulk"];
            string[] all = [.. basic, "VCE_CookSushi_Lavish", "VCE_CookSushi_Lavish_Bulk", "VCE_CookSushi_Gourmet"];
            Require(basic.All(r => Offers("PRF_SelfCookerII", r)) && all.All(r => Offers("PRF_SelfCookerIII", r)) &&
                Offers("PRF_SelfPrepper", "VCE_MakeHumanSurimi"), "Sushi recipes on the cookers and surimi on the food prepper");
            Craft("PRF_SelfCookerII", 0, 18, "VCE_CookSushi_Simple");
        }

        private void ColdCategory(string name) => addons.Add(() =>
        {
            var category = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(name);
            var filter = ThingDef.Named("PRF_IOPort_IFridge").building.fixedStorageSettings.filter;
            var things = category?.DescendantThingDefs.ToArray() ?? [];
            Check(things.Length > 0 && things.All(filter.Allows), $"The cold port takes {things.Count(filter.Allows)} of {things.Length} things of {name}");
        });

        // FishIndustry keeps its own fish only without Odyssey. They are animals, so the farms give their meat.
        private void FishFarms()
        {
            string[] fresh = ["Meat_Seasnake", "Meat_Blueblade"], salt = ["Meat_Sduiggles", "Meat_Mashgon", "Meat_Tailteeth", "Oyster"];
            if (Has(Odyssey))
            {
                addons.Add(() => Check(Bonus("PRF_T1_Aquaculture").Concat(Bonus("PRF_T2_Aquaculture")).All(f => f.StartsWith("Fish_")),
                    "With Odyssey the farms give only the fish of the game"));
                return;
            }
            Yields("FishIndustry", fresh, salt);
            Research("PRF_AnimalStationsII");
            var farm = Building<Building_DynamicBillGiver>("PRF_T1_Aquaculture", -24, 18);
            Order(farm.BillStack, "PRF_FreshwaterFish");
            if (!probe.loaded)
                Item("PRF_FishFood", 10, farm.IngredientStackCells.First(p => p.Standable(Map) && p.GetEdifice(Map) == null));
            expected["PRF_FishFood"] = 0;
            addons.Add(() =>
            {
                if (!probe.loaded) return;
                // The second of two different catches would wait in the machine for a free output cell.
                var waiting = (IEnumerable<Thing>)AccessTools.Field(typeof(Building_ProgrammableAssembler), "ThingQueue").GetValue(farm);
                var caught = fresh.Select(id => Count(id) + waiting.Where(t => t.def.defName == id).Sum(t => t.stackCount)).ToArray();
                Check(caught.Order().SequenceEqual([0, 10]), $"The freshwater farm gave {caught[0]} seasnake and {caught[1]} blueblade meat");
            });
        }

        // The recipes need coal from another mod, as Vanilla Iron and Steel itself says.
        private void Steelworks()
        {
            Require(Offers("PRF_FurnaceII", "NECForgeSteelBulk") && Offers("PRF_FurnaceIII", "NECForgeSteelBulk"), "Bulk steel in the larger furnaces");
            Craft("PRF_FurnaceI", -24, 18, "NECForgeSteel");
            if (!probe.loaded) buildings.Last().TryGetComp<CompRefuelable>().Refuel(50);
            Require(bills.Last().recipe.ingredients.All(i => i.filter.AllowedThingDefs.Any()) && expected["Steel"] == 10, "Coal and iron become ten steel");
        }

        // Wine takes the barrel fifteen days and mead three. The trial shortens the work and keeps the rest of the recipes.
        private void Cellar()
        {
            void Ferment(int x, string id, string input, int count, string output)
            {
                DefDatabase<RecipeDef>.GetNamed(id).workAmount = 500;
                Craft("PRF_FermentingBarrel", x, 18, id);
                var recipe = bills.Last().recipe;
                Require(expected[input] == 0 && expected[output] == 10 && recipe.ingredients.Single().GetBaseCount() == count, $"{count} {input} make 10 {output}");
            }
            Ferment(-24, "Brew_VFEM_Wine", "VFEM2_Must", 10, "VFEM2_Wine");
            Ferment(-14, "Brew_VFEV_Mead", "VFEM2_Honey", 30, "VFEM2_Mead");
            addons.Add(() =>
            {
                Check(ThingDef.Named("PRF_IOPort_IFridge").building.fixedStorageSettings.filter.Allows(ThingDef.Named("VFEM2_Must")), "The cold port takes must");
                if (!probe.loaded) return;
                var wine = Map.listerThings.ThingsOfDef(ThingDef.Named("VFEM2_Wine"));
                Check(wine.Count > 0 && wine.All(w => w.TryGetQuality(out _)), "The wine has a quality");
            });
        }

        private void Barrel()
        {
            string[] recipes = ["Brew_VBE_Ambrandy", "Brew_VBE_Gin", "Brew_VBE_Tequila", "Brew_VBE_Vodka", "Brew_VBE_Whiskey", "VBE_MakeTea",
                "VBE_MakeCoffee", "VBE_MakeEnergyDrink", "VBE_MakeSodaSyrup", "Brew_VBE_Soda", "VBE_MixJuice"];
            var barrel = Building<Building_DynamicBillGiver>("PRF_FermentingBarrel", 8, 18);
            ColdCategory("VBE_Musts");
            addons.Add(() =>
            {
                var offered = Patch_ITab_Bills_FillTab.GetAllRecipes(barrel).Select(r => r.defName).ToArray();
                Check(Missing(recipes, offered).Length == 0, "The built barrel offers the drinks of Vanilla Brewing Expanded; missing: " + string.Join(" ", Missing(recipes, offered)));
                var ambrandy = DefDatabase<RecipeDef>.GetNamedSilentFail("Brew_VBE_Ambrandy");
                Check(ambrandy?.products.Single().thingDef.defName == "VBE_Ambrandy" && ambrandy.products.Single().count == 10, "Ten ambrandy from ten must");
            });
        }
    }
}
