using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things;

// The transfer is already complete. Only the visual event lives for one scan interval.
internal struct MagneticPickup
{
    private const int Duration = 34;
    private Thing received;
    private Vector3 source;
    private Vector4 beltCargo;
    private int start;
    private bool cover;
    private MagneticField field;

    internal void Begin(Building_SmartHopper hopper, Vector3 origin, Thing stack, bool empty,
        Vector4 belt)
    {
        source = origin - hopper.DrawPos;
        if (source.x == 0 && source.z == 0) return;
        start = Find.TickManager.TicksGame;
        received = stack;
        beltCargo = belt;
        cover = empty;
        field.Clear();
    }

    internal void Expire(Building_SmartHopper hopper)
    {
        if (received == null) return;
        if ((uint)(Find.TickManager.TicksGame - start) >= Duration ||
            !received.Spawned || received.Position != hopper.Position || received.Map != hopper.Map ||
            !hopper.GetComp<CompPowerTrader>().PowerOn)
        {
            received = null;
            field.Clear();
        }
    }

    internal MagnetView View(Building_SmartHopper hopper, Thing resting, bool powered)
    {
        Expire(hopper);
        return new()
        {
            Item = received, Source = hopper.DrawPos + source, Resting = received != null && cover ? null : resting, Powered = powered,
            Progress = received == null ? 1 : Mathf.Clamp01((Find.TickManager.TicksGame - start) / (float)Duration)
        };
    }

    internal void Draw(Building_SmartHopper hopper, Vector3 center)
    {
        if (received == null) return;
        Expire(hopper);
        if (received == null) return;
        if (!field.Prepared)
            cover &= field.Prepare(received, hopper.Rotation, source, TransitDisplay.Start(start, 0, 1f / Duration), beltCargo);
        if (cover)
        {
            // Hide the just-placed map sprite, keeping existing stacks visible on merges.
            center.y = AltitudeLayer.ItemImportant.AltitudeFor(1);
            hopper.Graphic.Draw(center, hopper.Rotation, hopper);
        }
        field.Draw(center);
    }
}
