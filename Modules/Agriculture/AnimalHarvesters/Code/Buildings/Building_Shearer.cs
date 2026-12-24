using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation
{
    // ReSharper disable once UnusedType.Global
    public class Building_Shearer : Building_CompHarvester
    {
        protected override Vector2 UpperSocket => new(.62f, .095f);

        protected override bool CompValidator(CompHasGatherableBodyResource comp) => comp is CompShearable;
    }
}
