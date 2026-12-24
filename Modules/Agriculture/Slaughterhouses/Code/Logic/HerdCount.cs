using RimWorld;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

/// <summary>The animals of one kind, as the Slaughter tab shows them.</summary>
internal sealed class HerdCount(ThingDef kind)
{
    internal readonly ThingDef Kind = kind;
    internal int MaleYoung, FemaleYoung, MaleAdult, FemaleAdult, NoneYoung, NoneAdult;
    internal int Total, Bonded, Pregnant, Trained;
    internal AnimalStation.SlaughterEffect Effects;

    /// <summary>Every animal counts towards the limits of the machine, protected or not.</summary>
    internal void Add(Pawn animal)
    {
        if (IsBonded(animal)) Bonded++;
        if (IsPregnant(animal)) Pregnant++;
        if (IsTrained(animal)) Trained++;
        AddToGroup(animal.gender, animal.IsAdult());
    }

    /// <summary>
    /// The same numbers as in the auto-slaughter window of the game. It leaves protected animals
    /// out of the herd, and an animal is an adult as soon as it can reproduce.
    /// </summary>
    internal void Add(Pawn animal, AutoSlaughterConfig rules)
    {
        if (!AutoSlaughterManager.CanEverAutoSlaughter(animal)) return;
        if (IsBonded(animal))
        {
            Bonded++;
            // The game does not look for a pregnancy after this.
            if (!rules.allowSlaughterBonded) return;
        }
        if (IsPregnant(animal))
        {
            Pregnant++;
            if (!rules.allowSlaughterPregnant) return;
        }
        AddToGroup(animal.gender, animal.ageTracker.CurLifeStage.reproductive);
    }

    private void AddToGroup(Gender gender, bool adult)
    {
        Total++;
        switch (gender)
        {
            case Gender.Male when adult: MaleAdult++; break;
            case Gender.Male: MaleYoung++; break;
            case Gender.Female when adult: FemaleAdult++; break;
            case Gender.Female: FemaleYoung++; break;
            default:
                if (adult) NoneAdult++;
                else NoneYoung++;
                break;
        }
    }

    internal static bool IsBonded(Pawn animal) =>
        animal.relations?.GetFirstDirectRelationPawn(PawnRelationDefOf.Bond) != null;

    internal static bool IsPregnant(Pawn animal) =>
        animal.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Pregnant, true) != null;

    internal static bool IsTrained(Pawn animal) =>
        animal.training?.HasLearned(TrainableDefOf.Obedience) == true;
}
