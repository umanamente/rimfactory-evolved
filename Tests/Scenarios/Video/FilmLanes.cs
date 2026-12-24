using System.Reflection;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private Building_BeltConveyor[,] lanes;
    private FieldInfo clockField;
    private PropertyInfo clockCycle;
    private readonly int[] refill = new int[3], outCount = new int[3];
    private readonly Dictionary<int,(int Lane,string Def,int Count)> stock = new();
    private readonly int[] interval = [230,117,82];
    private float ReadCycle() => clockField == null ? 0 : (float)clockCycle.GetValue(clockField.GetValue(null));

    private void PrepareLanes()
    {
        lanes = new Building_BeltConveyor[3,35];
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 35; j++)
                lanes[i,j] = Machine<Building_BeltConveyor>(Plan.Defs[i],j-17,2-i*2,true);
            for (int j = 2; j < 34; j += 7) Feed(i,j);
            refill[i] = FilmTick;
        }
        var type = AccessTools.TypeByName("ProjectRimFactory.AutoMachineTool.TransitDisplay");
        clockField = AccessTools.Field(type,"beltClock");
        clockCycle = AccessTools.Property(clockField.FieldType,"Cycle");
    }

    private void Feed(int i,int j)
    {
        var item = ThingMaker.MakeThing((stock.Count + i + outCount.Sum()) % 2 == 0 ? ThingDefOf.Steel : ThingDefOf.WoodLog);
        item.stackCount = 2;
        if (!lanes[i,j].AcceptsThing(item)) throw new InvalidDataException($"Belt {i}/{j} refused input");
        stock.Add(item.thingIDNumber,(i,item.def.defName,2));
        journal.WriteLine($"{FilmTick} in {i}/{j} {item.ThingID} x2");
    }

    private void LaneTick()
    {
        for (int i = 0; i < 3; i++)
        {
            var output = At(18,2-i*2).GetFirstItem(map);
            if (output != null)
            {
                if (!stock.Remove(output.thingIDNumber,out var expected) || expected != (i,output.def.defName,output.stackCount))
                    throw new InvalidDataException($"Unexpected belt output {output} on {i}");
                outCount[i]++;
                journal.WriteLine($"{FilmTick} out {i} {output.ThingID} x{output.stackCount}");
                output.Destroy();
            }
            if (FilmTick - refill[i] >= interval[i] && lanes[i,0].Carrying() == null)
            {
                Feed(i,0);
                refill[i] = FilmTick;
            }
        }
    }

    private string Cargo()
    {
        if (lanes == null) return "";
        var seen = new HashSet<int>();
        var state = new List<string>();
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 35; j++)
                if (lanes[i,j].Carrying() is { } item)
                {
                    if (!seen.Add(item.thingIDNumber) || !stock.TryGetValue(item.thingIDNumber,out var value) ||
                        value != (i,item.def.defName,item.stackCount))
                        throw new InvalidDataException($"Unexpected or duplicate belt cargo {item}");
                    state.Add($"{i}/{j}={item.thingIDNumber}");
                }
        if (!seen.SetEquals(stock.Keys)) throw new InvalidDataException($"Belt cargo missing: {string.Join(",",stock.Keys.Except(seen))}");
        return string.Join(" ",state);
    }

    private void FinishLanes()
    {
        Check(outCount.All(n => n > 0) && lanes.Cast<Building_BeltConveyor>().All(b => b.GetComp<CompPowerTrader>().PowerOn && !b.IsStuck),
            $"Delivered stacks {string.Join("/",outCount)}, remaining {stock.Count}. No jam or lost cargo.");
        Cargo();
    }
}
