using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RimFactory.MachineTests;
using Xunit;
using static RimFactory.MachineTests.Packages;

namespace ProjectRimFactory.Tests;

public sealed class CompatibilityTests
{
    private static readonly XElement Rules = XElement.Parse("""
        <v1.7>
          <li IfModNotActive="spdskatr.projectrimfactory,zymex.prf.lite">/</li>
          <li IfModActive="One,TWO" IfModNotActive="blocked">Any</li>
          <li IfModActiveAll="One,TWO">Both</li>
          <li IfModActive="spdskatr.projectrimfactory,zymex.prf.lite">Conflict</li>
        </v1.7>
        """);

    [Theory]
    [InlineData("none", ".")]
    [InlineData("one", ".,Any")]
    [InlineData("two,one", ".,Any,Both")]
    [InlineData("two,one,blocked", ".,Both")]
    [InlineData(Revived, "Conflict")]
    [InlineData(Lite, "Conflict")]
    [InlineData(Revived + "," + Lite, "Conflict")]
    [InlineData(Revived + ".drones", ".")]
    public void IndependentFolderOracle(string ids, string expected)
    {
        Assert.Equal(expected.Split(','), Matrix.Folders(Rules, ids.Split(',')));
    }

    [Fact]
    public void AFixtureNeverSatisfiesARealLiteCase()
    {
        Assert.Equal(Matrix.Names.Count(), Matrix.Names.Distinct().Count());
        Assert.DoesNotContain("work", Matrix.Names);
        foreach (var row in Matrix.Rows.Where(r => r.Extra.Contains(Lite)))
            Assert.Equal(!row.Simulation, row.Required.Contains(Lite));
        Assert.Equal(new[] { Revived, Evolved }, Matrix.Rows.Single(r => r.Name == "revived-first").Order()[2..]);
        Assert.Equal(new[] { Evolved, Revived }, Matrix.Rows.Single(r => r.Name == "revived-last").Order()[2..]);
    }

    [Fact]
    public void ASuppliedModGetsItsOwnProfileAfterTheModsItRequires()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string Mod(string id, params string[] needs)
            {
                var about = Directory.CreateDirectory(Path.Combine(root, id, "About")).FullName;
                new XElement("ModMetaData", new XElement("packageId", id), new XElement("modDependencies",
                    needs.Select(n => new XElement("li", new XElement("packageId", n))))).Save(Path.Combine(about, "About.xml"));
                return Path.Combine(root, id);
            }
            var rows = Matrix.Supplied([Mod("Author.Bridge", "author.base", Revived, "absent.mod"), Mod("Author.Base"),
                Mod(Revived), Mod(Packages.Drones), Mod(Evolved)]);
            Assert.Equal(["mod-author.bridge", "mod-author.base", "mod-" + Packages.Drones], rows.Select(r => r.Name));
            Assert.All(rows, r => Assert.Equal("map", r.Action));
            Assert.Equal([Evolved, "author.base", "author.bridge"], rows[0].Order()[2..]);
            Assert.Equal([Evolved, "author.base"], rows[1].Order()[2..]);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void WrongProviderOrAdditionalEvolvedContentCannotPassAConflict()
    {
        var e = new PackageState(Evolved, "", ["Conflict"], [new("RimFactoryEvolved.Conflict.dll", "")], true, 0, []);
        var r = new PackageState(Revived, "", ["."], [new("ProjectRimFactory.dll", "")], true, 99, []);
        var state = new RuntimeState("", 1, "", "", [e, r], [], Revived);
        void Verify(RuntimeState observed) => Matrix.VerifyRuntime(observed, [Evolved, Revived], Rules);
        Verify(state);
        Assert.Throws<InvalidDataException>(() => Verify(state with { Mods = [r, e] }));
        Assert.Throws<InvalidDataException>(() => Verify(state with { PortOwner = Evolved }));
        Assert.Throws<InvalidDataException>(() => Verify(state with { Mods = [e with { Things = 1 }, r] }));
        Assert.Throws<InvalidDataException>(() => Verify(state with { Mods = [e with { Folders = [".", "Conflict"] }, r] }));
        Assert.Throws<InvalidDataException>(() => Verify(state with { Mods = [e with { Modules = r.Modules }, r] }));
    }

    [Fact]
    public void SwitchPreservesBytesOfBackupAndRemainingModOrder()
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string config = Path.Combine(folder, "current"), original = Path.Combine(folder, "original"),
                backup = Path.Combine(folder, "backup");
            void Write(string path, params string[] mods) => new XElement("ModsConfigData",
                new XElement("activeMods", mods.Select(id => new XElement("li", id))),
                new XElement("knownExpansions", new XElement("li", Biotech))).Save(path);
            Write(original, Core, Revived, Evolved, Packages.Drones);
            File.Copy(original, backup);
            File.Copy(original, config);
            Matrix.VerifySwitch(original, config, [], false, false);
            Matrix.VerifySwitch(original, config, [backup], false, true);
            Write(config, Core, Evolved, Packages.Drones);
            void Verify() => Matrix.VerifySwitch(original, config, [backup], true, false);
            Verify();
            Assert.Throws<InvalidDataException>(() => Matrix.VerifySwitch(original, config, [], true, false));
            Write(config, Core, Packages.Drones, Evolved);
            Assert.Throws<InvalidDataException>(Verify);
            Write(config, Core, Evolved, Packages.Drones);
            File.AppendAllText(backup, " ");
            Assert.Throws<InvalidDataException>(Verify);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void ColdStartChecksIdentityOrdersResearchAndCountsBeforeAdvancing()
    {
        var state = new FactoryState(31, ["A"], ["Research"], ["Job=1"], ["Steel=5"]);
        Matrix.VerifySave(state, state with { Counts = ["Steel=5"] });
        foreach (var altered in new[] { state with { Tick = 32 }, state with { Ids = ["B"] },
            state with { Research = [] }, state with { Bills = ["Job=0"] }, state with { Counts = ["Steel=6"] } })
            Assert.Throws<InvalidDataException>(() => Matrix.VerifySave(state, altered));
    }
}
