using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

[StaticConstructorOnStartup]
internal static class WagonArt
{
    internal sealed record Part(Mesh Mesh, int Kind, Vector3 Pivot, float Radius);
    private static readonly Part[][] Pieces = Load();
    internal static IReadOnlyList<Part> Model(int model) => Pieces[model];
    private static readonly Material Shell = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Wagon").Shader);
    private static readonly Material DockedDrone = MaterialPool.MatFrom("Common/DroneModule", ShaderDatabase.Cutout);
    private static readonly Vector3 Up = Vector3.up;
    private static Part[][] Load()
    {
        using var source = typeof(WagonArt).Assembly.GetManifestResourceStream("RFE.Wagons.mesh");
        using var reader = new BinaryReader(source!);
        var sets = new Part[reader.ReadInt32() + 1][];
        for (int k = 1; k < sets.Length; k++)
        {
            var set = sets[k] = new Part[reader.ReadInt32()];
            for (int i = 0; i < set.Length; i++)
            {
                int kind = reader.ReadInt32();
                float x = reader.ReadSingle(), y = reader.ReadSingle(), r = reader.ReadSingle(), dish = reader.ReadSingle();
                int count = reader.ReadInt32();
                Vector3[] vertices = new Vector3[count]; Color32[] colors = new Color32[count];
                for (int j = 0; j < count; j++)
                {
                    vertices[j] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    colors[j] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                }
                var mesh = new Mesh { name = "RFE wagon " + k + "." + i };
                mesh.SetVertices(vertices.ToList()); mesh.SetColors(colors.ToList());
                mesh.SetUVs(0, Enumerable.Repeat(new Vector2(AltitudeLayer.Building.AltitudeFor(), 0), count).ToArray());
                mesh.SetTriangles(Enumerable.Range(0, count).ToList(), 0);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
                set[i] = new(mesh, kind, new Vector3(x, r, -y - dish), r);
            }
        }
        return sets;
    }

    private static void DrawCargo(int k, Vector3 centre, Quaternion facing, Wagon w, IReadOnlyList<Thing> cargo)
    {
        // The rear of a folding chassis carries the receiver. The remaining
        // bays can show two or four real stacks after bed upgrades.
        if (k == 6) return;
        int bays = k == 1 ? 4 : k == 3 ? 2 : 1;
        int stride = k >= 4 && w.Model == 3 ? 2 : bays;
        int first = k == 5 ? 1 : 0;
        for (int i = 0; i < bays; i++)
        {
            int index = i + first;
            if (index >= cargo.Count) break;
            int count = 1 + (cargo.Count - index - 1) / stride;
            for (int j = 0; j < count; j++)
            {
                var item = cargo[index + stride * j];
                var graphic = item.Graphic;
                var mat = graphic?.MatAt(item.Rotation, item) ?? graphic?.MatSingleFor(item);
                if (mat == null || mat == BaseContent.BadMat) continue;
                float size = (k >= 4 ? .49f : .64f) * (count == 1 ? 1 : count == 2 ? .64f : .5f);
                float x = k == 1 ? ((i & 1) - .5f) * .68f : 0;
                float z = k switch { 1 => .12f + (i / 2 - .5f) * .68f, 2 => -.19f, 3 => -.58f + i * .78f, 4 => .04f, _ => 0 };
                if (count > 1)
                {
                    x += size * ((j & 1) - .5f) * .8f;
                    z += size * (count == 2 ? (j - .5f) * .33f : (j / 2 - .5f) * .78f);
                }
                var pos = centre + facing * new Vector3(x, .09f + j * .006f, z) + new Vector3(0, 0, .19f);
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1, size)), mat, 0);
            }
        }
    }

    private static void Render(Mesh mesh, Matrix4x4 transform)
    {
        Graphics.DrawMesh(mesh, transform, Shell, 0);
    }
    private static Matrix4x4 Local(Vector3 p) => Matrix4x4.TRS(p, Quaternion.identity, Vector3.one);
    private static Quaternion Heading(double angle) => Quaternion.AngleAxis(-90 - (float)angle * Mathf.Rad2Deg, Up);
    private static Vector3 Location(Point2 p, float altitude) => new((float)p.X + .5f, altitude, (float)p.Z + .5f);
    private static void Body(Wagon w, int k, Vector3 centre, double angle, double steer, double travel, double yaw,
        float supports, IReadOnlyList<Thing> cargo)
    {
        var facing = Heading(angle);
        if (Flat(w)) Picture(w, k, centre, facing);
        else Model(w, k, centre, facing, steer, travel, yaw, supports);
        // The bed is above the ground, and the camera sees it further back.
        DrawCargo(k, centre, facing, w, cargo);
        DrawDrones(w, k, centre, facing);
    }

    // A pack can hide the model. The picture of the wagon turns on the road instead.
    private static bool Flat(Wagon w) => Skins.SkinLayers.Of(w.def)?.Hides("model") == true;

    private static readonly Dictionary<(int Part, int Parts), Mesh> Slices = new();
    private static readonly Dictionary<ThingDef, Material> Pictures = new();

    // The picture shows the wagon from above with its front at the top. A second one holds the heights, from which
    // the shader makes the sides. A folding wagon is cut into its sections.
    private static void Picture(Wagon w, int k, Vector3 centre, Quaternion facing)
    {
        int parts = k > 3 ? w.Profile.Length : 1, part = k == 6 ? parts - 1 : k == 5 ? 1 : 0;
        if (!Slices.TryGetValue((part, parts), out var mesh))
        {
            // The shader finds the place in the picture itself, so the corners only say which section this is.
            mesh = Slices[(part, parts)] = new Mesh { name = $"RFE wagon picture {part + 1} of {parts}" };
            mesh.SetVertices(new Vector3[] { new(-.5f, 0, -.5f), new(-.5f, 0, .5f), new(.5f, 0, .5f), new(.5f, 0, -.5f) });
            mesh.SetUVs(0, Enumerable.Repeat(new Vector2(part, parts), 4).ToArray());
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        }
        if (!Pictures.TryGetValue(w.def, out var material))
        {
            string path = w.def.graphicData.texPath;
            Pictures[w.def] = material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_WagonPicture").Shader)
            {
                mainTexture = ContentFinder<Texture2D>.Get(path)
            };
            material.SetTexture("_HeightTex", ContentFinder<Texture2D>.Get(path + "Height"));
        }
        var size = w.def.graphicData.drawSize;
        // The section further south covers the one behind it.
        Graphics.DrawMesh(mesh, Matrix4x4.TRS(centre + Vector3.down * (centre.z * .0001f), facing * Quaternion.AngleAxis(180, Up),
            new Vector3(size.x, 1, size.y / parts)), material, 0);
    }

    private static void Model(Wagon w, int k, Vector3 centre, Quaternion facing, double steer, double travel, double yaw, float supports)
    {
        var model = Matrix4x4.TRS(centre, facing, Vector3.one);
        var shadow = Matrix4x4.TRS(centre + new Vector3(.035f, -.023f, -.045f), facing,
            new Vector3(k > 3 ? .85f : k == 1 ? 1.99f : 1, 1, k > 3 ? .82f : k == 3 ? 2.88f : 2));
        Render(Pieces[13][0].Mesh, shadow);
        foreach (var part in Pieces[k])
        {
            var transform = model;
            if (part.Kind == 1)
            {
                var pivot = part.Pivot;
                float turn = (float)(pivot.z < -.01 ? steer : pivot.z > .01 && w.Level(Module.Steering) >= 2 ? -steer : 0);
                float tuck = Math.Max(0, (part.Radius + .01f) * Math.Abs(Mathf.Sin(turn)) + (k == 1 ? .109f : .071f) * Math.Abs(Mathf.Cos(turn)) - (k == 1 ? .115f : .079f));
                float roll = (float)((travel + pivot.x * yaw) / part.Radius);
                var q = Quaternion.AngleAxis(-turn * Mathf.Rad2Deg, Up) * Quaternion.AngleAxis(-roll * Mathf.Rad2Deg, Vector3.right);
                transform = model * Matrix4x4.TRS(pivot - Vector3.right * (Math.Sign(pivot.x) * tuck), q, Vector3.one) * Local(-pivot);
            }
            if (part.Kind == 3 && supports > 0)
                transform = model * Local(part.Pivot) * Matrix4x4.TRS(Vector3.zero, Quaternion.AngleAxis(supports * 90f, Up), Vector3.one) * Local(-part.Pivot);
            Render(part.Mesh, transform);
        }
        if (supports <= 0) return;
        float extend = Math.Min(1, supports * 2), lower = Math.Max(0, supports * 2 - 1);
        for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2)
        {
            float x = i * ((k == 1 ? .96f : k > 3 ? .39f : .45f) - .1f + .27f * extend);
            float z = j * (k == 1 ? .29f : k == 2 ? .23f : k == 3 ? .5f : .13f);
            Render(Pieces[9][0].Mesh, model * Matrix4x4.TRS(new Vector3(x - i * .29f, .01f, z), Quaternion.AngleAxis(-90 * i, Up), new Vector3(1, 1, .68f)));
            Render(Pieces[10][0].Mesh, model * Local(new Vector3(x, 0, z)));
            Render(Pieces[11][0].Mesh, model * Matrix4x4.TRS(new Vector3(x, .135f - .11f * lower, z), Quaternion.identity, new Vector3(1, .114f + .12f * lower, 1)));
            Render(Pieces[12][0].Mesh, model * Local(new Vector3(x, .117f * (1 - lower), z)));
        }
    }

    private static void DrawDrones(Wagon w, int k, Vector3 centre, Quaternion facing)
    {
        if (w.DroneCapacity > 0 && (k <= 3 || k == 4))
        {
            float z = k == 3 ? 1.20f : k == 4 ? .29f : .73f;
            var pad = SolidColorMaterials.SimpleSolidColorMaterial(new Color(.13f, .16f, .18f));
            for (int i = 0; i < w.DroneCapacity; i++)
            {
                float x = (i - (w.DroneCapacity - 1) * .5f) * .26f;
                var pos = centre + facing * new Vector3(x, .17f, z);
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, facing, new Vector3(.24f, 1, .29f)), pad, 0);
                if (i < w.DronesDocked)
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos + new Vector3(0, .012f, 0), facing,
                        new Vector3(.22f, 1, .22f)), DockedDrone, 0);
            }
        }
    }

    private static void Link(Wagon w, Vector3 a, Vector3 b)
    {
        float length = (b - a).magnitude;
        if (length < .01f) return;
        var q = Heading(Math.Atan2(b.z - a.z, b.x - a.x));
        if (Flat(w))
        {
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS((a + b) * .5f + Vector3.down * .01f, q, new Vector3(.3f, 1, length)),
                SolidColorMaterials.SimpleSolidColorMaterial(new Color(.13f, .13f, .13f)), 0);
            return;
        }
        Render(Pieces[8][0].Mesh, Matrix4x4.TRS(a, q, new Vector3(1, 1, length)));
        Render(Pieces[9][0].Mesh, Matrix4x4.TRS(a, q, new Vector3(1, 1, Math.Min(1.09f, length * 1.87f))));
    }
    private static void Draw(Wagon w, Pose p, Motion motion, double u, float supports, IReadOnlyList<Thing> cargo)
    {
        var car = w.Profile;
        float alt = AltitudeLayer.Building.AltitudeFor();
        if (!car.Flex)
        {
            var a = motion?.Sample(u) ?? new Body(p.Centre(car) - p.Head, p.D * Math.PI * .5, 0, 0);
            Body(w, car.Model, Location(a.Centre + p.Head, alt), a.Angle, a.Steering, a.Roll, a.Angle - p.D * Math.PI * .5, supports, cargo);
            return;
        }
        Vector3 last = default;
        for (int i = 0; i < car.Length; i++)
        {
            var a = motion?.Sample(u, i) ?? new Body(p.Part(i) - p.Head, p.D * Math.PI * .5, 0, 0);
            var c = Location(p.Head + a.Centre, alt);
            if (i > 0)
            {
                Vector3 joint = (last + c) * .5f;
                if (motion is { Folding: true } && Math.Abs(last.x - c.x) > .001f && Math.Abs(last.z - c.z) > .001f)
                {
                    Vector3 prev = Location(p.Head + motion.Sample(0, i - 1).Centre, alt);
                    Vector3 corner = motion.Backing ? Location(p.Head + motion.Sample(0, i).Centre, alt) : prev;
                    float span = Math.Abs(last.x - c.x) + Math.Abs(last.z - c.z);
                    var v = (last - corner).magnitude > span * .5f ? last : c;
                    joint = Vector3.MoveTowards(v, corner, span * .5f);
                }
                Link(w, c, joint); Link(w, last, joint);
                if (!Flat(w)) Render(Pieces[7][0].Mesh, Local(joint));
            }
            Body(w, i == 0 ? 4 : i == car.Length - 1 ? 6 : 5, c, a.Angle, 0, a.Roll, a.Angle - (i == car.Length - 1 ? p.B : p.D) * Math.PI * .5,
                i == 0 || i == car.Length - 1 ? supports : 0, cargo);
            last = c;
        }
    }
    internal static void Parked(Wagon w, Vector3 loc)
    {
        if (!w.Spawned) return;
        w.Glow.Draw(w, w.Map, w.Position, w.DrawPos, w.WireNearby);
        float pads = Mathf.Clamp01((Find.TickManager.TicksGame - w.LastPark) / (w.Setup * 2f / 3f));
        Draw(w, WagonRoad.Location(w), null, 0, pads, w.DisplayCargo(w.Cargo));
    }
    internal static void Moving(WagonTransit mover)
    {
        if (!mover.Spawned || mover.Vehicle == null) return;
        mover.Vehicle.Glow.Draw(mover.Vehicle, mover.Map, mover.Position, mover.DrawPos, mover.Charging ? mover.Wire : IntVec3.Invalid);
        if (!mover.Continuous)
        {
            Draw(mover.Vehicle, mover.Here, mover.Step, mover.Progress, mover.Pads, mover.Vehicle.DisplayCargo(mover.Items));
            return;
        }
        var w = mover.Vehicle;
        var car = w.Profile;
        float alt = AltitudeLayer.Building.AltitudeFor();
        var cargo = w.DisplayCargo(mover.Items);
        if (mover.Cutting)
        {
            var cutter = mover.CuttingCell.ToVector3ShiftedWithAltitude(AltitudeLayer.Building.AltitudeFor() + .11f);
            float angle = Find.TickManager.TicksGame * 24f;
            var steel = SolidColorMaterials.SimpleSolidColorMaterial(new Color(.75f, .78f, .80f));
            var grip = SolidColorMaterials.SimpleSolidColorMaterial(new Color(.18f, .22f, .25f));
            var hub = Vector3.Lerp(mover.DrawPos, cutter, .65f);
            var arm = cutter - hub;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS((hub + cutter) * .5f,
                Quaternion.AngleAxis(Mathf.Atan2(arm.x, arm.z) * Mathf.Rad2Deg, Up),
                new Vector3(.14f, 1, arm.MagnitudeHorizontal())), grip, 0);
            for (int i = 0; i < 3; i++)
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(cutter,
                    Quaternion.AngleAxis(angle + 60 * i, Up), new Vector3(.62f, 1, .12f)), steel, 0);
        }
        if (!car.Flex)
        {
            var b = mover.DriveBody(0, out double yaw);
            Body(w, car.Model, Location(b.Centre, alt), b.Angle, b.Steering, b.Roll, yaw, mover.Pads, cargo);
            return;
        }
        Vector3 last = default;
        for (int i = 0; i < car.Length; i++)
        {
            var b = mover.DriveBody(i, out double yaw);
            var c = Location(b.Centre, alt);
            if (i > 0)
            {
                Vector3 joint = (last + c) * .5f;
                if (mover.Trip[mover.RenderLeg].Step.Folding && Math.Abs(last.x - c.x) > .001f && Math.Abs(last.z - c.z) > .001f)
                {
                    var move = mover.Trip[mover.RenderLeg];
                    Vector3 prev = Location(move.From.Head + move.Step.Sample(0, i - 1).Centre, alt);
                    var corner = move.Step.Reverse ? Location(move.From.Head + move.Step.Sample(0, i).Centre, alt) : prev;
                    float span = Math.Abs(last.x - c.x) + Math.Abs(last.z - c.z);
                    var v = (last - corner).magnitude > span * .5f ? last : c;
                    joint = Vector3.MoveTowards(v, corner, span * .5f);
                }
                Link(w, c, joint); Link(w, last, joint);
                if (!Flat(w)) Render(Pieces[7][0].Mesh, Local(joint));
            }
            Body(w, i == 0 ? 4 : i == car.Length - 1 ? 6 : 5, c, b.Angle, b.Steering, b.Roll, yaw, i == 0 || i == car.Length - 1 ? mover.Pads : 0, cargo);
            last = c;
        }
    }
}
