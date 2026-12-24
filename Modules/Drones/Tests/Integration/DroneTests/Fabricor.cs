using System.Reflection;
using RimWorld;
using Verse;

public sealed partial class DroneTests
{
    private static void Fabricor(Map map)
    {
        var mech = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Mech_Fabricor"), Faction.OfPlayer);
        GenSpawn.Spawn(mech, map.Center, map);

        var brewery = Place("Brewery", map, map.Center + IntVec3.East * 4);
        ((IBillGiver)brewery).BillStack.AddBill(new Bill_Production(DefDatabase<RecipeDef>.GetNamed("Make_Wort")));
        var hops = ThingMaker.MakeThing(ThingDef.Named("RawHops"));
        hops.stackCount = 75;
        GenSpawn.Spawn(hops, brewery.InteractionCell + IntVec3.West, map);

        var butcher = Place("TableButcher", map, map.Center + IntVec3.West * 5);
        ((IBillGiver)butcher).BillStack.AddBill(new Bill_Production(DefDatabase<RecipeDef>.GetNamed("ButcherCorpseFlesh")));

        var method = typeof(JobGiver_Work).GetMethod("PawnCanUseWorkGiver", BindingFlags.Instance | BindingFlags.NonPublic);
        var giver = new JobGiver_Work();
        var definitions = DefDatabase<WorkGiverDef>.AllDefsListForReading
            .Where(def => def.workType != null && mech.RaceProps.mechEnabledWorkTypes.Contains(def.workType))
            .OrderBy(def => def.defName);
        int restricted = 0;
        int forbiddenAccepted = 0;
        int allowed = 0;
        foreach (var def in definitions)
        {
            bool selected = (bool)method.Invoke(giver, [mech, def.Worker]);
            Report($"fabricor {def.defName} flag={def.canBeDoneByMechs} eligible={selected}");
            if (!def.canBeDoneByMechs)
            {
                restricted++;
                if (selected) forbiddenAccepted++;
            }
            else if (selected)
            {
                allowed++;
            }
        }

        var workJob = giver.TryIssueJobPackage(mech, default).Job;
        Report($"fabricor normal work job={workJob?.def.defName} target={workJob?.targetA.Thing?.def.defName}");
        Report($"fabricor summary denied={restricted} acceptedForbidden={forbiddenAccepted} acceptedAllowed={allowed} faction={mech.Faction} colonyMech={mech.IsColonyMech}");
        Check(mech.IsColonyMech && restricted > 0 && allowed > 0 && forbiddenAccepted == 0 &&
            workJob?.targetA.Thing != brewery, "Fabricor respects the vanilla work-giver restriction");
    }
}
