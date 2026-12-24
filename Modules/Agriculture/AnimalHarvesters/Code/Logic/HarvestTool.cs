using UnityEngine;
using Verse;
using Point = System.Numerics.Vector2;

namespace ProjectRimFactory.AnimalStation;

// Visual state only. Keep the last contact as the tool retracts if its target leaves.
internal abstract class HarvestTool
{
    protected readonly uint Seed;
    private readonly Vector3 socket;
    private Pawn target;
    private IntVec3 lastCell;
    private Point offset;
    private int lostAt;

    protected HarvestTool(Thing station, Pawn pawn, int tick, Vector3 socket, uint routeOffset = 0)
    {
        // Separate the two paths when the same animal supplies wool and milk.
        Seed = ShearMotion.Seed(station.thingIDNumber, pawn.thingIDNumber, tick) ^ routeOffset;
        this.socket = socket;
        target = pawn;
        lastCell = pawn.Position;
        var delta = lastCell.ToVector3Shifted() - station.DrawPos - socket;
        offset = new Point(delta.x, delta.z);
    }

    protected virtual Point Contact(Rot4 facing) => Point.Zero;
    protected abstract void Render(Vector3 origin, Point delta, int age, int detached);

    internal void Draw(Vector3 center, Building_CompHarvester station, int age, bool zoneChanged)
    {
        Vector3 origin = center + socket;
        if (target != null)
        {
            if (target.Spawned && !target.Dead && target.Map == station.Map &&
                ((!zoneChanged && target.Position == lastCell) || station.InHarvestRange(target.Position)))
            {
                lastCell = target.Position;
                var delta = target.DrawPos - origin;
                offset = new Point(delta.x, delta.z) + Contact(target.Rotation);
            }
            else
            {
                target = null;
                lostAt = age;
            }
        }
        int at = target == null ? lostAt : age;
        int detached = target == null ? age - lostAt : -1;
        if (!ShearMotion.Visible(at, detached, Seed)) return;
        origin.y = AltitudeLayer.MoteOverheadLow.AltitudeFor();
        Render(origin, offset, at, detached);
    }
}
