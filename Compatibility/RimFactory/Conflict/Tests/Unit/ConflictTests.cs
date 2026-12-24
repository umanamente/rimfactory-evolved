using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimFactoryEvolved.Conflict;
using Xunit;
using static RimFactoryEvolved.CoreProvider;

namespace ProjectRimFactory.Tests;

public class ConflictTests
{
    private const string Other = "test.other";
    private const string Drones = Revived + ".drones";

    private static Package Mod(string id, params Requirement[] dependencies) =>
        new(id, id.EndsWith("_steam", StringComparison.Ordinal) ? id[..^6] : id, id, dependencies, [], [], []);

    private static string[] Ids(Package[] mods) => mods.Select(m => m?.Id).ToArray();

    [Theory]
    [InlineData("-mod", true)]
    [InlineData("-MoD=one,two", true)]
    [InlineData("-modconfig=other", false)]
    [InlineData("-savedatafolder=here", false)]
    public void RecognizesCommandLineControl(string option, bool expected) =>
        Assert.Equal(expected, SwitchPlan.UsesCommandLine(["RimWorld", option, "value"]));

    [Fact]
    public void RequiresOneActiveCopyOfEachCoreAndAnIdenticalProfile()
    {
        Package[] pair = [Mod(Revived), Mod(Evolved)];
        var ids = Ids(pair);
        Assert.True(SwitchPlan.MatchesProfile(pair, ids, ids));
        Assert.False(SwitchPlan.MatchesProfile(pair, ids.Reverse(), ids));
        Assert.False(SwitchPlan.MatchesProfile(pair, ids, ids.Append(Other)));
        foreach (var extra in new[] { Mod(Lite), Mod(Revived + "_steam"), Mod(Evolved), Mod(""), null })
        {
            Package[] mods = [.. pair, extra];
            Assert.False(SwitchPlan.MatchesProfile(mods, Ids(mods), Ids(mods)));
        }
        Package[] similar = [Mod(Evolved), Mod(Drones)];
        Assert.False(SwitchPlan.MatchesProfile(similar, Ids(similar), Ids(similar)));
    }

    [Fact]
    public void ChecksEachRequirementAndDistinguishesOrderingFromDependency()
    {
        Package[] mods = [
            Mod(Revived), Mod(Drones, new Requirement(Revived)) with { After = [Revived] },
            Mod(Evolved), Mod(Other),
            Mod("optional") with { After = [Revived] },
            Mod("native", new Requirement(Revived, [Evolved])),
            Mod("primary", new Requirement(Evolved, [Revived])),
            Mod("alternative", new Requirement("missing", [Revived, Other])),
            Mod("secondary", new Requirement(Other, [Revived])),
            Mod("unverified", new Requirement("missing", [Revived])),
            Mod("partial", new Requirement(Revived, [Other]), new Requirement(Revived)),
            Mod("incompatible", new Requirement(Revived, [Evolved])) with { Incompatible = [Evolved] }
        ];
        var (order, unverified) = SwitchPlan.Blockers(mods);
        Assert.Equal(new[] { Drones }, order);
        Assert.Equal(new[] { Drones, "unverified", "partial", "incompatible" }, unverified);
    }

    [Fact]
    public void HonorsExplicitLoadOrderInBothDirections()
    {
        var earlier = Mod("early", new Requirement(Revived, [Evolved])) with { Before = [Revived] };
        var later = Mod("late", new Requirement(Revived, [Evolved])) with { After = [Evolved] };
        var core = Mod(Evolved) with { Before = ["other"] };
        var (order, unverified) = SwitchPlan.Blockers([Mod(Revived), earlier, core, later, Mod("other")]);
        Assert.Empty(order);
        Assert.Empty(unverified);
        Assert.Equal(new[] { "late", "other", "early" },
            SwitchPlan.Blockers([Mod(Revived), later, Mod("other"), core, earlier]).Order);
    }

    private sealed class Fixture : IDisposable
    {
        private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("rfe-tests-");
        internal const string Version = "1.7.5028 rev893";
        internal readonly Package[] Mods;
        internal readonly ModProfile Profile;
        internal readonly byte[] Original;
        internal string FileName => Path.Combine(folder.FullName, "ModsConfig.xml");

        internal Fixture(bool reverse = false)
        {
            Mods = [Mod("brrainz.harmony"), Mod("ludeon.rimworld"), Mod("ludeon.rimworld.biotech"),
                Mod(Evolved), Mod(Other + "_steam"), Mod(Revived + "_steam"), Mod(Drones)];
            if (reverse)
                (Mods[3], Mods[5]) = (Mods[5], Mods[3]);
            Write(Ids(Mods));
            Original = File.ReadAllBytes(FileName);
            Profile = new ModProfile(FileName);
        }

        internal void Write(IEnumerable<string> mods, string dlc = "ludeon.rimworld.biotech") =>
            new XDocument(new XElement("ModsConfigData", new XElement("version", Version),
                new XElement("activeMods", mods.Select(id => new XElement("li", id))),
                new XElement("knownExpansions", new XElement("li", dlc)))).Save(FileName);

        internal bool Save(Action<List<string>> writer) => Profile.TrySave(Mods, Ids(Mods), writer, Version);

        public void Dispose() => folder.Delete(true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BacksUpExactlyOnceAndPreservesAllOtherIdsAndTheirOrder(bool reverse)
    {
        using var file = new Fixture(reverse);
        int writes = 0;
        void Save(List<string> ids)
        {
            writes++;
            Assert.Equal(file.Original, File.ReadAllBytes(file.Profile.BackupPath));
            Assert.Equal(Ids(file.Mods).Where(id => id != Revived + "_steam"), ids);
            file.Write(ids);
        }
        Assert.True(file.Save(Save));
        Assert.False(file.Save(Save));
        Assert.Equal(1, writes);
    }

    [Fact]
    public void RefusesToOverwriteAnExternalEditEvenIfTheIdsStillMatch()
    {
        using var file = new Fixture();
        File.AppendAllText(file.FileName, "<!-- changed -->");
        Assert.False(file.Save(_ => Assert.Fail("Unexpected write")));
        Assert.Null(file.Profile.BackupPath);
        Assert.EndsWith("<!-- changed -->", File.ReadAllText(file.FileName));
    }

    [Fact]
    public void AFailedOrSilentWriterCannotAuthorizeRestart()
    {
        using var silent = new Fixture();
        Assert.False(silent.Save(_ => { }));
        Assert.True(silent.Profile.Unchanged());

        using var denied = new Fixture();
        Assert.Throws<UnauthorizedAccessException>(() => denied.Save(_ => throw new UnauthorizedAccessException()));
        Assert.True(denied.Profile.Unchanged());
    }

    [Fact]
    public void RestoresATruncatedNativeWriteButDoesNotReplaceUnrelatedData()
    {
        using var file = new Fixture();
        Assert.Throws<XmlException>(() => file.Save(ids =>
        {
            file.Write(ids);
            using var stream = File.OpenWrite(file.FileName);
            stream.SetLength(stream.Length - 16);
        }));
        Assert.True(file.Profile.Unchanged());

        using var external = new Fixture();
        Assert.Throws<XmlException>(() => external.Save(_ => File.WriteAllText(external.FileName, "other")));
        Assert.Equal("other", File.ReadAllText(external.FileName));
        Assert.Equal(external.Original, File.ReadAllBytes(external.Profile.BackupPath));
    }

    [Fact]
    public void ChecksAllIdsAndKnownExpansionsAfterWriting()
    {
        using var changed = new Fixture();
        Assert.False(changed.Save(ids => changed.Write(ids, "another.dlc")));
        using var reordered = new Fixture();
        Assert.False(reordered.Save(ids => reordered.Write(ids.AsEnumerable().Reverse())));
    }
}
