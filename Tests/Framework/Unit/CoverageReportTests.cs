using Xunit;

namespace RimFactory.MachineTests;

public sealed class CoverageReportTests
{
    private const string Root = "C:/mod";
    private static string Json(string module, string file, string lines, string branches = "") =>
        """{"MODULE":{"FILE":{"Some.Type":{"Method()":{"Lines":{LINES},"Branches":[BRANCHES]}}}}}"""
            .Replace("MODULE", module).Replace("FILE", $"{Root}/{file}").Replace("LINES", lines).Replace("BRANCHES", branches);
    private static string Branch(int line, int path, int hits) =>
        $$"""{"Line":{{line}},"Offset":1,"EndOffset":2,"Path":{{path}},"Ordinal":{{path}},"Hits":{{hits}} }""";

    [Fact]
    public void LinkedSourcesCountOnceAndOnlyModCodeIsMeasured()
    {
        const string port = "Modules/Storage/Ports/Code/Logic/Port.cs";
        var report = new CoverageReport();
        report.Add(Json("ProjectRimFactory.dll", port, "\"1\":0,\"2\":0,\"3\":4", Branch(1, 0, 0) + "," + Branch(1, 1, 0)), Root);
        report.Add(Json("ProjectRimFactory.Tests.dll", port, "\"1\":2,\"9\":1", Branch(1, 0, 5) + "," + Branch(9, 0, 1)), Root);
        report.Add(Json("ProjectRimFactory.Tests.dll", "Modules/Storage/Tests/PortTests.cs", "\"1\":1"), Root);

        Assert.Equal(new CoverageReport.Row("Total", 3, 2, 2, 1), report.Total);
        Assert.Equal(new CoverageReport.Row("Storage", 3, 2, 2, 1), Assert.Single(report.Rows(CoverageReport.Module)));
        Assert.Equal("Modules/Storage/Ports", Assert.Single(report.Rows(CoverageReport.Area)).Name);
    }

    [Theory]
    [InlineData("Core/Framework/Utilities/Numbers.cs", "Core")]
    [InlineData("Modules/Drones/Code/Flight/DroneFlight.cs", "Drones")]
    [InlineData("Compatibility/Mods/RTFuse/Code/BreakerMotion.cs", "Compatibility")]
    public void SourcesBelongToTheirModule(string file, string module) => Assert.Equal(module, CoverageReport.Module(file));

    [Fact]
    public void CoverageSurvivesTheOrderOfTheReports()
    {
        var report = new CoverageReport();
        report.Add(Json("ProjectRimFactory.dll", "Core/A.cs", "\"1\":1"), Root);
        report.Add(Json("ProjectRimFactory.dll", "Core/A.cs", "\"1\":0"), Root);
        Assert.Equal(1, report.Total.CoveredLines);
    }
}
