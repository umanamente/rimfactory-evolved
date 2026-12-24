using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry;

/// <summary>Marks chunks from a drill with the player's own "Haul things" order.</summary>
[StaticConstructorOnStartup]
internal sealed class CompChunkHauling : ThingComp
{
    private static readonly Texture2D Icon = ContentFinder<Texture2D>.Get("UI/Designators/Haul");

    internal bool Enabled;

    // Called with whatever ended up on the map: the product, or a stack that absorbed it.
    internal void Delivered(Thing item)
    {
        // A belt or storage building may have taken the item during placement.
        if (!Enabled || item is not { Spawned: true } || !item.def.designateHaulable ||
            item.IsForbidden(Faction.OfPlayer) || item.IsInValidStorage()) return;
        var designations = item.Map.designationManager;
        if (designations.DesignationOn(item, DesignationDefOf.Haul) == null)
            designations.AddDesignation(new Designation(item, DesignationDefOf.Haul));
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref Enabled, "rfeHaulChunks");
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "RFE_DrillHaulChunks".Translate(),
            defaultDesc = "RFE_DrillHaulChunksDesc".Translate(),
            icon = Icon,
            isActive = () => Enabled,
            toggleAction = () => Enabled = !Enabled
        };
    }
}
