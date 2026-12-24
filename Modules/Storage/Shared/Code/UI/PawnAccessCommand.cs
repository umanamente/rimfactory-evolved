using System;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage.UI;

[StaticConstructorOnStartup]
internal sealed class PawnAccessCommand : Command_Toggle
{
    private static readonly Texture2D Allowed = ContentFinder<Texture2D>.Get("PRFUi/dsu");
    private static readonly Texture2D Blocked = ContentFinder<Texture2D>.Get("PRFUi/dsuBlocked");

    public PawnAccessCommand(Func<bool> hasAccess, Action toggle)
    {
        defaultLabel = "PRFPawnAccessLabel".Translate();
        defaultDesc = "PRFPawnAccessDesc".Translate();
        isActive = hasAccess;
        toggleAction = toggle;
        icon = hasAccess() ? Allowed : Blocked;
        iconDrawScale = .84f;
        iconOffset = new Vector2(0f, -.07f);
    }

    // Keep one native toggle even when the selected stores have different icons.
    public override bool GroupsWith(Gizmo other) => groupable && other is PawnAccessCommand { groupable: true };
}
