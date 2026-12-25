using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RimFactory.MachineTests;

internal static class Verdict
{
    public const int Timing = 5, Gravship = 6, ClearingTiming = 10;

    public static readonly Dictionary<int, (string Name, int Checks, int Ticks)> Cases = new()
    {
        [938] = ("S.A.L. stonecutting", 10, 6500),
        [953] = ("Recipe import in both build orders", 20, 13200),
        [935] = ("Auger fuel consumption", 8, 83250),
        [215] = ("Drill chunks marked for hauling", 12, 120),
        [183] = ("Belts drawn through walls and under obstacles", 10, 1500),
        [729] = ("Belt cargo in bills with a target count", 16, 816),
        [464] = ("Slaughterhouse with colony rules", 14, 1800),
        [740] = ("Batches of transfer arms and belts", 24, 9600),
        [890] = ("Deep drill taken away from a S.A.L. miner", 54, 81000),
        [895] = ("Refrigerated storage without a fridge mod", 28, 123000),
        // Not a reported issue. Number 1 covers the rules for turntables and wall belts.
        [1] = ("Speed of turntables and wall belts, places behind a turntable", 18, 10431),
        [13] = ("Markers of output cells above belts", 12, 0),
        // The archival storage unit. Not a reported issue either.
        [2] = ("Archive: delivery, capacity, trade and bills", 40, 1260),
        [3] = ("Ports and a storage unit on different maps", 97, 1980),
        [4] = ("Archive: contents live as in any container", 51, 17390),
        [7] = ("Archive in the colony stock", 38, 0),
        [8] = ("Construction wagons supplied by the archive", 20, 16820),
        [9] = ("Storage units: taking one apart with contents", 85, 23861),
        [11] = ("Drones whose job came from a removed mod", 18, 6000),
        [12] = ("Harvest, chunks, wool and milk onto a belt", 11, 24740),
        [14] = ("Drones over traps", 20, 8000),
        [19] = ("Battery of construction wagons", 24, 13320),
        [15] = ("Construction wagons charging on the way", 13, 14561),
        [16] = ("Construction wagons charging from linked storage", 17, 4620),
        [17] = ("Construction wagons choosing routes along conduits", 14, 20000),
        [18] = ("Wagon drones cutting trees on building sites", 13, 16500),
        [20] = ("Restart of machines after a power failure", 55, 0),
        // Only on request: it measures and has nothing to compare with.
        [Timing] = ("Archive: timing with 10,000 stacks", 1, 35720),
        // Only on request: it needs the Odyssey expansion.
        [Gravship] = ("Storage units and ports on a gravship", 30, 640),
        [ClearingTiming] = ("Storage units: timing of a removal with 10,000 stacks", 9, 8350)
    };

    public static GameResult Read(string profile, RunRequest request, int pid)
    {
        var result = JsonSerializer.Deserialize<GameResult>(File.ReadAllText(Path.Combine(profile, "game-result.json")));
        request.Verify(result.Build);
        if (result.Build.Pid != pid || result.Cases.Count == 0 ||
            !result.Cases.Select(c => c.Issue).SequenceEqual(request.Issues))
            throw new InvalidDataException("Wrong process or incomplete case list.");
        foreach (var test in result.Cases)
        {
            if (Logistics.Scenario(test.Issue) is { } scenario)
            {
                if (test.Error == null)
                {
                    scenario.Verify(test, profile);
                    Recovery.VerifySave(test, profile);
                }
                continue;
            }
            var expected = Cases[test.Issue];
            if (test.Error == null && (test.Checks.Count != expected.Checks || test.Ticks != expected.Ticks))
                throw new InvalidDataException($"Incomplete #{test.Issue}: {test.Checks.Count} checks, {test.Ticks} ticks.");
        }
        var expectedEnd = result.Cases.All(c => c.Passed) ? "PASS" : "FAIL";
        if (File.ReadLines(Path.Combine(profile, "results.txt")).LastOrDefault() != expectedEnd)
            throw new InvalidDataException("Missing or inconsistent end marker.");
        return result;
    }

    public static bool IsGameError(string line) =>
        Regex.IsMatch(line, @"^(?:\d\d:\d\d:\d\d\s+)?(?:ERR(?:OR)?|FATAL|Unhandled exception)\b|\b[\w.]*Exception:" +
            @"|\bWARN\s+.*(?:not deep-saved|Could not resolve reference|with null pawn after loading|Random state stack is not empty)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
