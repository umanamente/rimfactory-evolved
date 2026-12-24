using System.Collections;
using System.Reflection;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void SlaughterRules()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var mod = typeof(Building_Slaughterhouse).Assembly;
        var station = (Building_Slaughterhouse)Place("PRF_Slaughterhouse", At(0, 10));
        var other = (Building_Slaughterhouse)Place("PRF_Slaughterhouse_II", At(16, 10));
        // The test map has no power net that would turn the machine on again after the switch.
        void Switch(bool on)
        {
            station.GetComp<CompFlickable>().SwitchIsOn = on;
            station.GetComp<CompPowerTrader>().PowerOn = on;
        }
        var cells = ((IEnumerable<IntVec3>)typeof(Building_Slaughterhouse).GetMethod("GetTargetCells", any).Invoke(station, null)).ToList();
        var sheep = ThingDef.Named("Sheep");
        var rules = map.autoSlaughterManager.configs.Single(c => c.animal == sheep);
        var settings = station.Settings[sheep] = new SlaughterSettings { def = sheep };

        Pawn Animal(Gender sex, float age)
        {
            var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Sheep"), Faction.OfPlayer,
                fixedBiologicalAge: age, fixedChronologicalAge: age, fixedGender: sex));
            foreach (var hediff in pawn.health.hediffSet.hediffs.ToArray()) pawn.health.RemoveHediff(hediff);
            GenSpawn.Spawn(pawn, cells[herd.Count % cells.Count], map);
            herd.Add(pawn);
            return pawn;
        }

        // Ask the machine for its next animal and take the order back.
        Pawn Pick()
        {
            object[] args = [null, 0f];
            typeof(Building_Slaughterhouse).GetMethod("TryStartWorking", any).Invoke(station, args);
            if (args[0] is not Pawn target) return null;
            mod.GetType("ProjectRimFactory.AnimalStation.SlaughterVisuals", true).GetMethod("Release", any).Invoke(null, [target, station]);
            target.jobs.EndCurrentJob(JobCondition.InterruptForced);
            return target;
        }

        herd.Clear();
        Switch(false);
        var oldest = Animal(Gender.Female, 6);
        var second = Animal(Gender.Female, 5);
        var third = Animal(Gender.Female, 4);
        var ram = Animal(Gender.Male, 4);

        Check(!station.UseColonyRules && Pick() == null, "A new slaughterhouse has its own rules and takes nothing");
        settings.doSlaughter = true;
        settings.keepFemaleAdultCount = 2;
        settings.keepMaleAdultCount = 1;
        Check(Pick() == oldest, "Own rules take the surplus female");

        station.UseColonyRules = true;
        Check(Pick() == null, "Colony rules without limits ignore the machine's own rules");
        rules.maxFemales = 1;
        map.autoSlaughterManager.Notify_ConfigChanged();
        Check(Pick() == oldest, "Colony rules take the surplus female");
        station.Settings.Clear();
        Check(Pick() == oldest, "Colony rules need no settings in the machine");

        // The game does not refresh its list for these two changes.
        oldest.health.AddHediff(HediffDefOf.Pregnant).Severity = .5f;
        Check(Pick() == second, "An animal that became pregnant is left alone");
        var colonist = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        GenSpawn.Spawn(colonist, At(0, -10), map);
        second.relations.AddDirectRelation(PawnRelationDefOf.Bond, colonist);
        Check(Pick() == null, "Protected animals do not count towards the colony limit");
        second.relations.RemoveDirectRelation(PawnRelationDefOf.Bond, colonist);

        colonist.Reserve(second, JobMaker.MakeJob(JobDefOf.Slaughter, second));
        Check(Pick() == null, "An animal that a colonist is about to slaughter is left alone");
        map.reservationManager.ReleaseAllClaimedBy(colonist);
        map.designationManager.AddDesignation(new Designation(second, DesignationDefOf.ReleaseAnimalToWild));
        Check(Pick() != second, "An animal that is to be released is left alone");
        map.designationManager.RemoveAllDesignationsOn(second);

        oldest.relations.AddDirectRelation(PawnRelationDefOf.Bond, colonist);
        CompareCounts(false);
        oldest.relations.RemoveDirectRelation(PawnRelationDefOf.Bond, colonist);
        rules.allowSlaughterPregnant = true;
        CompareCounts(true);
        rules.allowSlaughterPregnant = false;

        var snapshotType = mod.GetType("ProjectRimFactory.Common.MachineSettings.MachineSettingsSnapshot", true);
        var snapshot = snapshotType.GetConstructors(any).Single().Invoke([station]);
        foreach (var part in (IEnumerable)snapshotType.GetField("Parts", any).GetValue(snapshot))
        {
            var supports = (Func<Building, bool>)part.GetType().GetProperty("Supports", any).GetValue(part);
            var apply = (Func<Building, bool>)part.GetType().GetProperty("Apply", any).GetValue(part);
            if (supports(other)) apply(other);
        }
        Check(other.UseColonyRules, "Copied settings include the choice of rules");
        Check(Scribe.saver.DebugOutputFor(station).Contains("<rfeColonyRules>True</rfeColonyRules>"), "The choice is saved");

        colonist.Destroy();

        // Run the machine itself. The pregnant female and the ram stay.
        Switch(true);
        for (int i = 0; i < 60; i++)
        {
            foreach (var animal in herd)
                if (animal.Spawned && !cells.Contains(animal.Position))
                {
                    animal.Position = cells[herd.IndexOf(animal) % cells.Count];
                    animal.Notify_Teleported();
                }
            foreach (var body in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).ToArray()) body.Destroy();
            Advance(30);
        }
        Check(second.Dead && !third.Dead && !oldest.Dead && !ram.Dead, "The machine leaves exactly the colony limit");

        rules.maxFemales = AutoSlaughterConfig.NoLimit;
        map.autoSlaughterManager.Notify_ConfigChanged();
        foreach (var animal in herd) if (!animal.Destroyed) animal.Destroy();
        herd.Clear();
        station.Destroy();
        other.Destroy();

        // The tab shows the same numbers as the window of the game.
        void CompareCounts(bool pregnant)
        {
            object[] game = [map, rules, sheep, 0, 0, 0, 0, 0, 0, 0];
            typeof(Dialog_AutoSlaughter).GetMethod("CountPlayerAnimals", any).Invoke(new Dialog_AutoSlaughter(map), game);
            var type = mod.GetType("ProjectRimFactory.AutoMachineTool.HerdCount", true);
            var count = Activator.CreateInstance(type, any, null, [sheep], null);
            var add = type.GetMethod("Add", any, [typeof(Pawn), typeof(AutoSlaughterConfig)]);
            foreach (var animal in herd) add.Invoke(count, [animal, rules]);
            var shown = new[] { "MaleAdult", "MaleYoung", "FemaleAdult", "FemaleYoung", "Total", "Pregnant", "Bonded" }
                .Select(name => (int)type.GetField(name, any).GetValue(count)).ToList();
            Check(game.Skip(3).Cast<int>().SequenceEqual(shown), $"Same herd as in the game, pregnant allowed: {pregnant}: {string.Join(" ", shown)}");
        }
    }

    private readonly List<Pawn> herd = [];
}
