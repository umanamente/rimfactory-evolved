using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>Places finished equipment for filmed scenes. Coordinates are cells from the map center.</summary>
    private abstract class SceneBuilder(MachineTests probe)
    {
        protected Map Map { get => probe.map; set => probe.map = value; }
        /// <summary>Moves the origin of all coordinates, so that one layout can stand anywhere on the map.</summary>
        protected IntVec3 shift;
        protected IntVec3 Origin => Map.Center + shift;
        protected IntVec3 Cell(int x,int z) => Origin + new IntVec3(x,0,z);
        protected readonly List<Building> consumers = [];
        protected Store store;

        protected CellRect Rect(int x1,int z1,int x2,int z2) => CellRect.FromLimits(Cell(x1,z1),Cell(x2,z2));

        protected void Floor(string name,int x1,int z1,int x2,int z2)
        {
            var terrain = DefDatabase<TerrainDef>.GetNamed(name);
            foreach (var cell in Rect(x1,z1,x2,z2)) Map.terrainGrid.SetTerrain(cell,terrain);
        }

        protected T Put<T>(string name,int x,int z,Rot4? facing = null,ThingDef stuff = null) where T : Building
        {
            var def = ThingDef.Named(name);
            var building = (T)ThingMaker.MakeThing(def,def.MadeFromStuff ? stuff ?? ThingDefOf.Steel : null);
            building.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(building,Cell(x,z),Map,facing ?? Rot4.North);
            building.PostMapInit();
            if (building.GetComp<CompPowerTrader>() is { } power && power.Props.PowerConsumption > 0) consumers.Add(building);
            building.GetComp<CompRefuelable>()?.Refuel(500f);
            return building;
        }

        protected Thing Item(string name,int count,int x,int z)
        {
            var def = ThingDef.Named(name);
            var item = ThingMaker.MakeThing(def,def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            item.stackCount = Math.Min(count,def.stackLimit);
            GenSpawn.Spawn(item,Cell(x,z),Map);
            item.SetForbidden(false,false);
            return item;
        }

        protected void Stock(string name,int count)
        {
            while (count > 0)
            {
                var item = ThingMaker.MakeThing(ThingDef.Named(name));
                item.stackCount = Math.Min(count,item.def.stackLimit);
                count -= item.stackCount;
                store.HandleNewItem(item);
            }
        }

        protected Zone_Stockpile Stockpile(StoragePriority priority,int x1,int z1,int x2,int z2,params string[] allowed)
        {
            var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,Map.zoneManager);
            Map.zoneManager.RegisterZone(zone);
            foreach (var cell in Rect(x1,z1,x2,z2)) zone.AddCell(cell);
            zone.settings.filter.SetDisallowAll();
            foreach (string name in allowed) zone.settings.filter.SetAllow(ThingDef.Named(name),true);
            zone.settings.Priority = priority;
            return zone;
        }

        protected void Belt(string tier,int x,int z,Rot4 heading,int count)
        {
            for (int i = 0; i < count; i++)
                Put<Building_BeltConveyor>(tier,x + heading.FacingCell.x * i,z + heading.FacingCell.z * i,heading);
        }

        protected Arm Pull(int x,int z,Rot4 heading,params string[] allowed)
        {
            var arm = Put<Arm>("PRF_SimplePuller_I",x,z,heading);
            arm.settings.filter.SetDisallowAll();
            foreach (string name in allowed) arm.settings.filter.SetAllow(ThingDef.Named(name),true);
            arm.TakeSingleItems = false;
            AccessTools.Property(typeof(Arm),"ExtractionEnabled").SetValue(arm,true);
            return arm;
        }

        protected Port Connect(IntVec3 cell)
        {
            var port = Put<Port>("PRF_IOPort_II",cell.x - Origin.x,cell.z - Origin.z);
            port.BoundStorageUnit = store;
            return port;
        }

        protected static void Bill(IBillGiver table,string recipe) =>
            table.BillStack.AddBill(Repeat(DefDatabase<RecipeDef>.GetNamed(recipe).MakeNewBill()));

        private static Bill Repeat(Bill bill)
        {
            ((Bill_Production)bill).repeatMode = BillRepeatModeDefOf.Forever;
            return bill;
        }

        protected static void Route(Building_BeltSplitter table,Rot4 side,DirectionPriority priority,params string[] allowed)
        {
            table.AddOutgoingLink(side);
            var link = table.OutputLinks[side];
            link.Active = true;
            link.Priority = priority;
            var filter = new ThingFilter();
            foreach (string name in allowed) filter.SetAllow(ThingDef.Named(name),true);
            link.CopyAllowancesFrom(filter);
        }

        protected void Output(ThingWithComps machine,int x,int z)
        {
            var output = machine.GetComp<CompOutputAdjustable>();
            for (int i = 0; i < 40 && output.CurrentCell != Cell(x,z); i++)
                AccessTools.Property(typeof(CompOutputAdjustable),"Index").SetValue(output,i);
            if (output.CurrentCell != Cell(x,z)) throw new InvalidOperationException($"{machine} cannot use output {x},{z}");
        }

        protected void Room(int x1,int z1,int x2,int z2,params (int x,int z)[] doors)
        {
            foreach (var cell in Rect(x1,z1,x2,z2).EdgeCells)
            {
                int x = cell.x - Origin.x, z = cell.z - Origin.z;
                if (cell.GetEdifice(Map) == null) Put<Building>(doors.Contains((x,z)) ? "Door" : "Wall",x,z);
            }
        }
    }
}
