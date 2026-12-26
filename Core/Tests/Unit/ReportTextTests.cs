using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ModReports;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class ReportTextTests
{
    private const string Error = """
        System.NullReferenceException: Object reference not set to an instance of an object
          at ProjectRimFactory.Common.PlaceThingUtility.Place (Verse.Thing t) [0x00012] in <4f1c>:0
          at ProjectRimFactory.AutoMachineTool.Building_BeltConveyor.Tick () [0x00100] in <4f1c>:0
        """;

    private static string Fingerprint(string error) => ReportText.Fingerprint(error, ["ProjectRimFactory", "RimFactoryEvolved"]);
    private static string IssueAddress(string what, string facts, string error) =>
        ReportText.IssueAddress("https://github.com/owner/mod/issues/new", "rimfactory-report.zip", what, facts, error);

    [Theory]
    [InlineData(@"C:\Users\Jane Doe\AppData\LocalLow\x.log", @"C:\Users\<user>\AppData\LocalLow\x.log")]
    [InlineData("C:/Users/Jane Doe/AppData", "C:/Users/<user>/AppData")]
    [InlineData("/home/jane/.config/unity3d", "/home/<user>/.config/unity3d")]
    [InlineData("/Users/jane/Library/Logs", "/Users/<user>/Library/Logs")]
    [InlineData("Machine Name: DESKTOP-42", "Machine Name: <computer>")]
    [InlineData("signed in as JANE DOE.", "signed in as <user>.")]
    [InlineData("DESKTOP-421 and Jane Doerr", "DESKTOP-421 and Jane Doerr")]
    public void NamesOfThePlayerAreRemoved(string text, string expected) =>
        Assert.Equal(expected, ReportText.Clean(text, "Jane Doe", "DESKTOP-42"));

    // The reports may become a mod of their own. Only ReportSetup.cs connects them to this mod.
    [Fact]
    public void ReportsDoNotDependOnThisMod() => Assert.All(Directory.GetFiles(Path.Combine(Here(), "../../Reports/Code"), "*.cs"),
        file => Assert.DoesNotContain("RimFactory", File.ReadAllText(file)));

    private static string Here([CallerFilePath] string file = null) => Path.GetDirectoryName(file);

    [Fact]
    public void ShortNamesAreRemovedOnlyFromPaths() =>
        Assert.Equal(@"C:\Users\<user>\a.txt has 3 max stacks", ReportText.Clean(@"C:\Users\max\a.txt has 3 max stacks", "max", "PC"));

    [Fact]
    public void EqualErrorsShareAFingerprint()
    {
        string other = Error.Replace("0x00012", "0x00099").Replace("4f1c", "77aa") + "\n  at Another.Mod.Postfix ()";
        Assert.Matches("^[0-9a-f]{16}$", Fingerprint(Error));
        Assert.Equal(Fingerprint(Error), Fingerprint(other));
        Assert.NotEqual(Fingerprint(Error), Fingerprint(Error.Replace("NullReference", "InvalidCast")));
        Assert.NotEqual(Fingerprint(Error), Fingerprint(Error.Replace("PlaceThingUtility", "PlaceOther")));
        Assert.Equal("", Fingerprint(""));
        Assert.Equal("", Fingerprint("nothing useful"));
    }

    [Fact]
    public void IssueAddressIsAlwaysShortEnoughAndComplete()
    {
        string address = IssueAddress(new string('测', 4000), "facts", Error);
        Assert.True(address.Length <= ReportText.MaxAddress);
        string text = Uri.UnescapeDataString(address);
        Assert.DoesNotContain('\uFFFD', text);
        Assert.EndsWith("rimfactory-report.zip here.\n", text);
        Assert.Contains("### First error", Uri.UnescapeDataString(IssueAddress("Belt & arm #2", "facts", Error)));
    }

    [Fact]
    public void ShortenKeepsBothEnds()
    {
        Assert.Equal("abcdef", ReportText.Shorten("abcdef", 3, 3));
        string text = ReportText.Shorten("start" + new string('x', 100) + "end", 5, 3);
        Assert.StartsWith("start\n", text);
        Assert.EndsWith("\nend", text);
        Assert.Contains("100 characters", text);
    }

    // The report server wrote this file. Replies: "/reply Fixed. 谢谢!" and "/reply 1 Which arm?".
    private const string Statuses = """
        {"schema":1,"issues":[{"issue":8,"state":"received"},{"issue":7,"state":"fixed","version":"1.3.0"}],"reports":{"6355109dcae7bcb652f59c6c146f4415":{"issue":7,"replies":"kOxrQKF1HQ8pMW3g4pQ+O1B3vVpi+TFnaMqUgH/MWMSy7txfmThuzaRaYGPkySPWVoUROS7BHoSUIEgeQDZYEEO52e2AzbTa0hbRYCamm7TC344aeWAyt5/WIQFcAA4="},"9a3ebff6baf667c5cd1bde779d4c8c9d":{"issue":8}}}
        """;

    [Fact]
    public void ThePlayerFindsStateAndRepliesOfTheOwnReport()
    {
        using var file = JsonDocument.Parse(Statuses);
        ReportStatus Find(int number) => ReportStatus.Find(file.RootElement, "00000000-0000-4000-8000-00000000000" + number);
        Assert.Equal(("fixed", "1.3.0"), (Find(1).State, Find(1).Version));
        Assert.Equal([new(501, "Fixed. 谢谢!"), new(502, "Which arm?")], Find(1).Messages);
        Assert.Equal(("received", null), (Find(2).State, Find(2).Version));
        Assert.Empty(Find(2).Messages);
        Assert.Null(Find(3));
        Assert.Matches("^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$", ReportStatus.NewKey());
    }

    [Theory]
    [InlineData("https://reports.example.dev/", "https://reports.example.dev")]
    [InlineData("http://127.0.0.1:8787", "http://127.0.0.1:8787")]
    [InlineData("http://reports.example.dev", null)]
    [InlineData("file:///c:/x", null)]
    [InlineData("", null)]
    public void OnlySecureServersAreUsed(string address, string expected) => Assert.Equal(expected, ReportText.ServerAddress(address));
}
