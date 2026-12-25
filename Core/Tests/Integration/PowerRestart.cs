using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private static int powerQuestions;
    private static void CountPowerQuestion() => powerQuestions++;

    // Harmony replaces the body with the unpatched method of the game.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void GamePowerTick(PowerNet net) => throw new NotImplementedException(net.ToString());

    /// <summary>
    /// Consumers without power wait for the game to restart them. The mod shortens that search, so both versions run
    /// from the same state with the same random numbers and must switch the same machines on and off in the same ticks.
    /// </summary>
    private void PowerRestart()
    {
        const int ticks = 300, change = 47;
        var harmony = new Harmony("umanamente.rfe.tests.power");
        harmony.CreateReversePatcher(AccessTools.Method(typeof(PowerNet), nameof(PowerNet.PowerNetTick)),
            new HarmonyMethod(typeof(MachineTests), nameof(GamePowerTick))).Patch(HarmonyReversePatchType.Original);
        harmony.Patch(AccessTools.Method(typeof(FlickUtility), nameof(FlickUtility.WantsToBeOn)),
            prefix: new HarmonyMethod(typeof(MachineTests), nameof(CountPowerQuestion)));
        var clock = AccessTools.FieldRefAccess<TickManager, int>("ticksGameInt");
        int now = Find.TickManager.TicksGame;
        try
        {
            // Machines, broken down, switched off, generator in watts, charge at the start and after the change.
            foreach (var (count, broken, off, watts, charge, later) in new[]
                     {
                         (3, 0, 0, 100000f, 0f, 0f), (6, 0, 0, 100000f, 0f, 0f), (7, 0, 0, 100000f, 0f, 0f), (8, 0, 0, 100000f, 0f, 0f),
                         (40, 0, 0, 100000f, 0f, 0f), (40, 0, 0, 0f, 0f, 0f), (40, 0, 0, 1000f, 0f, 0f), (40, 0, 0, 0f, 400f, 400f),
                         (40, 0, 0, 0f, 0f, 400f), (40, 0, 0, 0f, 400f, 0f), (40, 0, 0, 0f, 3f, 400f), (12, 5, 0, 100000f, 0f, 0f),
                         (12, 6, 0, 100000f, 0f, 0f), (12, 0, 5, 100000f, 0f, 0f), (12, 0, 6, 100000f, 0f, 0f), (40, 9, 9, 1000f, 0f, 300f),
                         (40, 40, 0, 1000f, 0f, 0f), (40, 0, 40, 1000f, 0f, 0f)
                     })
            {
                string name = $"{count} machines, {broken} broken down, {off} switched off, {watts:F0} W, charge {charge:F0} then {later:F0}";
                PrepareMap(unlimitedPower: false);
                var heaters = Enumerable.Range(0, count).Select(i => (ThingWithComps)Place("Heater", At(i % 20 - 10, i / 20))).ToArray();
                var source = Place("Heater", At(-11, 0)).TryGetComp<CompPowerTrader>();
                var battery = Place("Battery", At(-12, 0)).TryGetComp<CompPowerBattery>();
                foreach (var heater in heaters.Take(broken)) heater.GetComp<CompBreakdownable>().DoBreakdown();
                foreach (var heater in heaters.Skip(broken).Take(off)) heater.GetComp<CompFlickable>().SwitchIsOn = false;
                map.powerNetManager.UpdatePowerNetsAndConnections_First();
                var net = battery.PowerNet;
                var traders = heaters.Select(h => h.GetComp<CompPowerTrader>()).ToArray();
                Check(traders.All(t => t.PowerNet == net) && net.powerComps.Count == count + 1, $"One net: {name}");

                (string[] Trace, int Questions, int Started) Run(Action<PowerNet> tick)
                {
                    foreach (var trader in traders) trader.PowerOn = false;
                    source.PowerOn = true;
                    source.PowerOutput = watts;
                    battery.SetStoredEnergyPct(charge / battery.Props.storedEnergyMax);
                    var trace = new string[ticks];
                    int started = 0;
                    powerQuestions = 0;
                    for (int i = 0; i < ticks; i++)
                    {
                        clock(Find.TickManager) = 60000 + i;
                        if (i == change) battery.SetStoredEnergyPct(later / battery.Props.storedEnergyMax);
                        int before = traders.Count(t => t.PowerOn);
                        Rand.PushState(i);
                        try { tick(net); }
                        finally { Rand.PopState(); }
                        started += Math.Max(0, traders.Count(t => t.PowerOn) - before);
                        trace[i] = string.Concat(traders.Append(source).Select(t => t.PowerOn ? '1' : '0')) + " " + battery.StoredEnergy.ToString("R");
                    }
                    return (trace, powerQuestions, started);
                }

                var game = Run(GamePowerTick);
                var mod = Run(n => n.PowerNetTick());
                int differs = Enumerable.Range(0, ticks).FirstOrDefault(i => game.Trace[i] != mod.Trace[i], -1);
                Check(differs < 0, $"Same machines run in all {ticks} ticks, {game.Started} started: {name}" +
                    (differs < 0 ? "" : $". Tick {differs}: {game.Trace[differs]} and {mod.Trace[differs]}"));
                bool energy = watts > 0 || charge >= 5 || later >= 5;
                Check(game.Started > 0 == (energy && broken + off < count), $"Machines start only when they can: {name}");
                // With energy for nobody the whole crowd stays in the queue, which is the costly state.
                if (watts == 0 && charge == 0 && later == 0)
                    Check(mod.Questions * 4 < game.Questions, $"The waiting machines are not searched in every tick: {mod.Questions} questions instead of {game.Questions}");
            }
        }
        finally
        {
            clock(Find.TickManager) = now;
            harmony.UnpatchAll(harmony.Id);
        }
    }
}
