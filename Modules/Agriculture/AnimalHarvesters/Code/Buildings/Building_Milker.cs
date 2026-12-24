using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation
{
    // ReSharper disable once UnusedType.Global
    public class Building_Milker : Building_CompHarvester
    {
        protected override Vector2 UpperSocket => new(.60f, .095f);

        protected override bool CompValidator(CompHasGatherableBodyResource comp) => comp is CompMilkable;
    }
}
