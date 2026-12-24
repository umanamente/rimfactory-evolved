using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

// Use a disposable 1024x640 profile at 1x with -quicktest -rfe-port-picker
// instead of -headless -quicktest -rfe-machine-tests. Read port-picker.txt.
public sealed class PortPickerTests : GameComponent
{
    private int frame;

    public PortPickerTests(Game game) { }

    public override void StartedNewGame()
    {
        if (GenCommandLine.CommandLineArgPassed("rfe-port-picker") &&
            GenCommandLine.CommandLineArgPassed("quicktest") &&
            GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) && path == GenFilePaths.SaveDataFolderPath)
            frame = 1;
    }

    public override void GameComponentUpdate()
    {
        if (frame == 0 || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap is not { } map) return;
        string result;
        try
        {
            Find.TickManager.Pause();
            switch (frame++)
            {
                case 10:
                    if (Math.Abs(UI.screenWidth - 1024) > 1 || Math.Abs(UI.screenHeight - 640) > 1)
                        throw new InvalidOperationException($"Expected compact UI, got {UI.screenWidth}x{UI.screenHeight}");
                    for (int i = 0; i < 3; i++)
                        Place("PRF_DigitalStorageUnit_I", -10 + 5 * i);
                    Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 13);
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(Place("PRF_IOPort_I", 3), false, false);
                    return;
                case 16:
                    Find.Selector.SingleSelectedThing.GetGizmos().Single(g => g.GetType().Name == "PortCommand")
                        .ProcessInput(new Event { type = EventType.MouseDown });
                    return;
                case 22:
                    Hits()["stores"].action();
                    return;
                case 28:
                    var pane = Find.WindowStack.Windows.OfType<MainTabWindow_Inspect>().Single().windowRect;
                    var hits = Hits();
                    var back = hits["back"].area;
                    var unlink = hits["unlink"].area;
                    bool clear = hits.ContainsKey("search") && pane.width > 0 && pane.height > 0 &&
                        !pane.Overlaps(back) && !pane.Overlaps(unlink);
                    result = $"{(clear ? "PASS" : "FAIL")} inspect={pane} back={back} unlink={unlink}";
                    break;
                default:
                    return;
            }

            Thing Place(string def, int x)
            {
                var thing = ThingMaker.MakeThing(ThingDef.Named(def));
                thing.SetFactionDirect(Faction.OfPlayer);
                GenSpawn.Spawn(thing, map.Center + new IntVec3(x, 0, 0), map, Rot4.North);
                thing.PostMapInit();
                return thing;
            }
        }
        catch (Exception ex)
        {
            result = "FAIL " + ex;
        }
        frame = 0;
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "port-picker.txt"), result);
        Application.Quit();
    }

    private static Dictionary<string, (Rect area, Action action)> Hits()
    {
        var window = Find.WindowStack.Windows.Single(w => w.GetType().Name == "PortWindow");
        return (Dictionary<string, (Rect, Action)>)window.GetType()
            .GetField("hits", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
    }
}
