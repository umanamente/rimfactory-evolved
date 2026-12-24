using RimFactory.MachineTests;
using System.IO;
using System.Text.Json;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class KnownRegressionTests
{
    [Fact]
    public void MissingEvidenceCannotPass()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName,"result.json"),
                """{"DllSha256":"id","Profiles":[{"Name":"core","Trials":[]}]}""");
            Assert.Equal(2,KnownRegressions.Review(folder.FullName,folder.FullName));
            using var result = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder.FullName,"regressions.json")));
            var cases = result.RootElement.GetProperty("Cases");
            Assert.Equal(2,cases.GetArrayLength());
            Assert.All(cases.EnumerateArray(),c => Assert.Equal("NO_EVIDENCE",c.GetProperty("Status").GetString()));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void MigrationRequiresTheLaterPickupOrTheSameMissingReference()
    {
        const string first = "gold=0 carried=, output=7\n";
        const string moved = "gold=0 carried=,Gold6307 output=0\n";
        const string last = "DSU 768/768 power=True jade=8 gold=7 carried=, output=0";
        Assert.True(KnownRegressions.LateGold(first + moved + last));
        Assert.False(KnownRegressions.LateGold(moved + first + last));
        const string save = "Object with load ID Thing_Steel5372 is referenced (xml node name: dominant) but is not deep-saved.";
        const string load = "Could not resolve reference to object with loadID Thing_Steel5372 of type Verse.Thing";
        Assert.True(KnownRegressions.Dominant(save,load));
        Assert.False(KnownRegressions.Dominant(save,load.Replace("5372","53720")));
    }

    [Fact]
    public void S01ReturnRequiresTheSameStackCarrierAndDeadline()
    {
        const string timeout = "System.TimeoutException: +1623 after 1050 ticks: retry delivery. Uranium6060=9@(50, 0, 51) full=767 slots=768 index=768 pending=0";
        const string trace = "+573 Steel5283=75@(41, 0, 51)\n+588 Steel5283=75@Human6061:reserved\n+708 port=PRF_IOPort_II5265 actor=Human6061 incoming=True Steel5283 x75";
        Assert.True(KnownRegressions.Logistics(10001,timeout,trace));
        Assert.False(KnownRegressions.Logistics(10001,timeout,trace.Replace("actor=Human6061","actor=Human987")));
        Assert.False(KnownRegressions.Logistics(10001,timeout,trace.Replace("Steel5283 x75","Steel9000 x75")));
        Assert.False(KnownRegressions.Logistics(10001,timeout.Replace("1050","80"),trace));
        Assert.False(KnownRegressions.Logistics(10001,timeout,""));
    }

    [Fact]
    public void S02TransientIndexNeedsThePhysicalDepositOnTheFailingTick()
    {
        const string error = "System.InvalidOperationException: +723 DSU physical stacks=1, index=0, pending=1";
        const string trace = "+723 port=PRF_IOPort_II7006 actor=Human7082 incoming=True Steel7085 x14\n+723 Steel7085=14@DSU slots=1 index=0 pending=1";
        Assert.True(KnownRegressions.Logistics(10003,error,trace));
        Assert.False(KnownRegressions.Logistics(10003,error.Replace("723","724"),trace));
        Assert.False(KnownRegressions.Logistics(10003,error,trace.Replace("14@DSU","14@Human7082")));
        Assert.False(KnownRegressions.Logistics(10003,"",trace));
    }

    [Theory]
    [InlineData("WarDroneStation fuel components=2 (1/20, 0/10), expected 1",true)]
    [InlineData("WarDroneStation fuel components=2 (1/20, 1/10), expected 1",true)]
    [InlineData("ConstructionDroneStation fuel components=2 (1/20, 0/10), expected 1",false)]
    [InlineData("WarDroneStation fuel components=1 (1/20), expected 1",false)]
    public void DoubleFuelIsSpecificToTheStation(string error,bool matches) =>
        Assert.Equal(matches,KnownRegressions.Addon("DRONES-FUEL",error,""));

    [Fact]
    public void MaterialFailuresAreIndependent()
    {
        const string fossil = "ERROR Config error in PRF_Fossil: is smeltable but does not give anything for smelting.";
        const string missing = "ERROR Could not load Texture2D at 'Misc/Concrete' in any active mod or in base resources.";
        const string material = "ERROR MatFrom with null sourceTex.";
        Assert.True(KnownRegressions.Addon("MAT-FOSSIL","",fossil));
        Assert.False(KnownRegressions.Addon("MAT-CONCRETE","",fossil));
        Assert.False(KnownRegressions.Addon("MAT-CONCRETE","",material));
        Assert.True(KnownRegressions.Addon("MAT-CONCRETE","",missing + "\n" + material));
        Assert.False(KnownRegressions.Addon("MAT-CONCRETE","",missing.Replace("Concrete","Wood") + "\n" + material));
    }
}
