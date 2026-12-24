using System;
using System.Numerics;

namespace ProjectRimFactory.AnimalStation
{
    // Reference geometry for offline tests. The mod evaluates RFE_Harvest.glsl
    // on the device. Keep this independent model out of the shipping assembly.
    internal static partial class ShearMotion
    {
        internal enum Route { Wave, Sweep, Scoop, Direct }
        internal readonly record struct Pose(Vector2 Guide1, Vector2 Guide2, Vector2 Wrist,
            Vector2 Aim, float Phase, float Extension);

        internal static Route Path(uint seed) => (Route)(seed & 3u);

        private static float Smooth(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3 - 2 * t);
        }

        internal static Pose Evaluate(Vector2 target, int age, uint seed)
        {
            float t = age - ((seed >> 2) & 7);
            float cut = (t - 88f) / 72f;
            float extension = Smooth(t / 88f) * (1 - Smooth((t - 160f) / 62f));
            return Reach(target, seed, extension, cut, .23f, MathF.Sin(Smooth(cut) * MathF.Tau));
        }

        // The cup holds its seal while four slugs of liquid travel into the socket.
        internal static Pose Suction(Vector2 target, int age, uint seed)
        {
            float t = age - ((seed >> 2) & 7);
            float extension = Smooth(t / 58f) * (1 - Smooth((t - 178f) / 44f));
            return Reach(target, seed, extension, (t - 58f) / 120f, .175f, 0f);
        }

        private static Pose Reach(Vector2 target, uint seed, float extension, float phase, float tipLength, float sweep)
        {
            float distance = target.Length();
            Vector2 along = distance > .001f ? target / distance : Vector2.UnitX;
            Vector2 side = new(-along.Y, along.X);
            float width = MathF.Min(distance, 4.8f) * (.85f + .3f * ((seed >> 5) & 255) / 255f);
            Vector2 contact = target + side * (sweep * MathF.Min(.13f, distance * .25f));
            float reach = MathF.Min(tipLength, distance * .36f);
            Vector2 end = contact - along * reach;
            float u = extension;
            Vector2 b, c, tip;
            switch (Path(seed))
            {
                case Route.Wave:
                    // Grow along a fixed S curve, keeping the prefix up to u.
                    Vector2 p = end * .36f + side * (.28f * width);
                    Vector2 q = end * .65f - side * (.39f * width);
                    b = u * p;
                    c = u * (2 * (1 - u) * b + u * q);
                    tip = 3 * u * (1 - u) * Vector2.Lerp(p, q, u) + u * u * u * end;
                    break;
                case Route.Sweep:
                case Route.Scoop:
                    // The high sweep leads with the wrist. The low scoop turns up later.
                    bool high = Path(seed) == Route.Sweep;
                    float bend = (high ? .34f : -.32f) * width;
                    float arch = 4 * u * (1 - u);
                    float skew = high ? 1.3f - .6f * u : .55f + .9f * u;
                    tip = end * u + side * (bend * arch * skew);
                    b = end * (u * (.28f + .16f * u)) + side * (bend * u * .46f);
                    c = tip - end * (u * .32f) + side * (bend * u * (1.72f * u - .8f));
                    break;
                default:
                    tip = end * u;
                    b = tip / 3f;
                    c = 2f * b;
                    break;
            }
            Vector2 tangent = tip - c;
            Vector2 aim = tangent.LengthSquared() > .000001f ? Vector2.Normalize(tangent) : along;
            // Bring the tool into contact without putting a corner between
            // the last ring and the cuff. Keep some of the approach angle.
            float settle = Smooth((u - .72f) / .28f);
            aim = Vector2.Normalize(Vector2.Lerp(aim, along, .46f * settle));
            tip += (along - aim) * (reach * settle);
            c = tip - aim * tangent.Length();
            return new Pose(b, c, tip, aim, phase, extension);
        }
    }
}
