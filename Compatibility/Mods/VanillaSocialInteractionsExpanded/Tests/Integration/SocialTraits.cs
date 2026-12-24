using ProjectRimFactory;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

/// <summary>Quick-test scenario for Vanilla Social Interactions Expanded with trait acquisition enabled.</summary>
public sealed class SocialTraits : GameComponent
{
    private bool pending;

    public SocialTraits(Game game) { }

    public override void StartedNewGame() =>
        pending = GenCommandLine.CommandLineArgPassed("rfe-social-traits") &&
                  GenCommandLine.CommandLineArgPassed("quicktest") &&
                  GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) &&
                  !string.IsNullOrWhiteSpace(path);

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        Find.TickManager.Pause();
        try
        {
            Run(Find.CurrentMap, Report);
            Report("PASS");
        }
        catch (Exception e)
        {
            Report("FAIL " + e);
        }
        UnityEngine.Application.Quit();
    }

    private static void Report(string message) =>
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), message + Environment.NewLine);

    private static void Run(Map map, Action<string> report)
    {
        if (!ModsConfig.IsActive("VanillaExpanded.VanillaSocialInteractionsExpanded"))
            throw new InvalidOperationException("Enable Vanilla Social Interactions Expanded for this scenario.");

        PRFGameComponent.GenStaticPawn();
        var worker = PRFGameComponent.PRF_StaticPawn;
        var colonist = NewColonist();
        GenSpawn.Spawn(colonist, CellFinder.RandomClosewalkCellNear(map.Center, map, 8), map);
        if (worker.Spawned || worker.Name.ToStringShort != "PRF_Static")
            throw new InvalidOperationException("Expected the hidden machine worker.");

        var control = Observe(colonist, report);
        var actual = Observe(worker, report);
        if (control != (1, 1))
            throw new InvalidOperationException("The colonist must receive a new trait and a letter from VSIE.");
        if (actual != (0, 0))
            throw new InvalidOperationException("VSIE awarded a trait or sent a letter for PRF_Static.");
    }

    private static Pawn NewColonist() => PawnGenerator.GeneratePawn(new PawnGenerationRequest(
        PawnKindDefOf.Colonist, Faction.OfPlayer, forceGenerateNewPawn: true, canGeneratePawnRelations: false));

    private static (int traits, int letters) Observe(Pawn pawn, Action<string> report)
    {
        var parent = NewColonist();
        parent.relations.everSeenByPlayer = true;
        pawn.relations.AddDirectRelation(PawnRelationDefOf.Parent, parent);
        var thoughts = new List<IndividualThoughtToAdd>();
        PawnDiedOrDownedThoughtsUtility.GetThoughts(parent, null, PawnDiedOrDownedThoughtsKind.Died, thoughts, []);
        var relation = PawnRelationDefOf.Parent;
        var thought = thoughts.Single(t => t.addTo == pawn &&
            (t.thought.def == relation.diedThought || t.thought.def == relation.diedThoughtFemale));
        var traits = pawn.story.traits.allTraits;
        var letters = Find.LetterStack.LettersListForReading;
        int before = traits.Count, start = letters.Count;
        // Replay the same family event with bounded seeds through the game's patched Add method.
        int attempts = 0;
        while (attempts < 64 && traits.Count == before && letters.Count == start)
        {
            Rand.PushState(++attempts);
            try
            {
                thought.Add();
            }
            finally
            {
                Rand.PopState();
            }
        }

        if (!pawn.needs.mood.thoughts.memories.Memories.Any(memory => memory.def == thought.thought.def))
            throw new InvalidOperationException("The family memory was suppressed.");

        report($"{pawn.Name.ToStringShort} spawned={pawn.Spawned} thought={thought.thought.def.defName} " +
            $"attempts={attempts} traits={before}->{traits.Count} letters={letters.Count - start}");
        foreach (var letter in letters.Skip(start))
            report(letter.Label.ToString());
        return (traits.Count - before, letters.Count - start);
    }
}
