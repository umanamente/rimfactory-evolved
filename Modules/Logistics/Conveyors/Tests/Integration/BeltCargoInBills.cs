using System.Reflection;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void BeltCargoInBills()
    {
        const string belt = "PRF_Conveyor_Simple_I";
        int benches = 0;
        PrepareMap();
        // Components read the resource counter. Tuques have quality and are counted one by one.
        var parts = Order("Make_ComponentIndustrial");
        int others = Total(parts);

        var assembler = (Building_ProgrammableAssembler)Place("PRF_TypeOneAssembler_I", At(-10, 10));
        assembler.GetComp<CompPowerTrader>().PowerOn = false;
        assembler.GetThingQueue().Add(Make(ThingDefOf.ComponentIndustrial, 3));
        Check(Shown(parts) - others == 3, "A new product in the queue counts at once");
        Check(Total(parts) - others == 3, "The queue counts once after the counter update");
        assembler.GetThingQueue().Clear();
        assembler.Destroy();

        var line = Enumerable.Range(0, 8).Select(i => Lay(belt, At(-10 + i, 0))).ToArray();
        Check(line[0].AcceptsThing(Make(ThingDefOf.ComponentIndustrial, 10)), "The belt takes a stack");
        Check(Total(parts) - others == 10, "Belt cargo counts");
        parts.targetCount = others + 10;
        Check(!parts.ShouldDoNow(), "The bill stops at the target");

        var setting = typeof(ProjectRimFactory_ModSettings).GetField("CountBeltCargo", BindingFlags.Static | BindingFlags.NonPublic);
        setting.SetValue(null, false);
        try { Check(Total(parts) == others && parts.ShouldDoNow(), "The setting turns belts off"); }
        finally { setting.SetValue(null, true); }
        Total(parts);

        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        zone.AddCell(At(-2, 0));
        var stored = Order("Make_ComponentIndustrial");
        stored.SetIncludeGroup(zone.GetSlotGroup());
        Check(Total(stored) == 0, "A bill for one storage area ignores belts");

        // The counter updates several times while the stack travels and lands in the zone.
        int low = int.MaxValue, high = 0;
        for (int i = 0; i < 816; i++)
        {
            Advance(1);
            int now = Shown(parts) - others;
            low = Math.Min(low, now);
            high = Math.Max(high, now);
        }
        Check(low == 10 && high == 10, $"Never lost or counted twice on the way to storage: {low} to {high}");
        Check(zone.GetSlotGroup().HeldThings.Sum(t => t.def == ThingDefOf.ComponentIndustrial ? t.stackCount : 0) == 10 &&
            Total(stored) == 10, "The stack is in the zone");
        Check(line.All(b => b.Carrying() == null) && Total(parts) - others == 10, "Stored stock counts once");

        var blocks = Order("Make_StoneBlocksGranite");
        int stone = Total(blocks);
        Load(line[0], Make(ThingDef.Named("BlocksGranite"), 20));
        Check(Total(blocks) - stone == 20, "Stone blocks have their own counter and include belts");
        var tunnel = Lay("PRF_Conveyor_UG_I", At(-10, 4));
        Load(tunnel, Make(ThingDef.Named("BlocksGranite"), 5));
        Check(Total(blocks) - stone == 25, "Underground belts count");
        tunnel.GetDirectlyHeldThings().ClearAndDestroyContents();
        tunnel.Destroy();
        Check(Total(blocks) - stone == 20, "A removed belt no longer counts");

        var hats = Order("Make_Apparel_Tuque");
        hats.includeTainted = false;
        int hatsBefore = Shown(hats);
        var hat = (Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Tuque"), ThingDefOf.Cloth);
        hat.GetComp<CompQuality>().SetQuality(QualityCategory.Poor, ArtGenerationContext.Colony);
        Load(line[2], hat);
        Check(Shown(hats) - hatsBefore == 1, "Apparel on a belt counts");
        hats.qualityRange = new QualityRange(QualityCategory.Good, QualityCategory.Legendary);
        int good = Shown(hats);
        hat.GetComp<CompQuality>().SetQuality(QualityCategory.Good, ArtGenerationContext.Colony);
        Check(Shown(hats) - good == 1, "Only the quality of the bill counts");
        hat.WornByCorpse = true;
        Check(Shown(hats) == good, "Tainted apparel follows the bill");

        zone.Delete(false);
        foreach (var section in line)
        {
            section.GetDirectlyHeldThings().ClearAndDestroyContents();
            section.Destroy();
        }

        int Shown(Bill_Production bill) => bill.recipe.WorkerCounter.CountProducts(bill);

        int Total(Bill_Production bill)
        {
            map.resourceCounter.UpdateResourceCounts();
            return Shown(bill);
        }

        Bill_Production Order(string name)
        {
            var bench = (Building_WorkTable)Place("TableMachining", At(10, 10 - 5 * benches++));
            var bill = new Bill_Production(DefDatabase<RecipeDef>.GetNamed(name))
                { repeatMode = BillRepeatModeDefOf.TargetCount, targetCount = 1 };
            bench.BillStack.AddBill(bill);
            return bill;
        }

        void Load(Building_BeltConveyor target, Thing item) => target.GetDirectlyHeldThings().TryAdd(item);

        Thing Make(ThingDef def, int count)
        {
            var item = ThingMaker.MakeThing(def);
            item.stackCount = count;
            return item;
        }

        Building_BeltConveyor Lay(string name, IntVec3 cell)
        {
            Place("PowerConduit", cell);
            var made = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named(name));
            made.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(made, cell, map, Rot4.East);
            made.GetComp<CompPowerTrader>().PowerOn = true;
            return made;
        }
    }
}
