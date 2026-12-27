using System;
using UnityEngine;
using Verse;
using Object = UnityEngine.Object;

namespace ProjectRimFactory.Wagons;

/// <summary>
/// Draws the model of a wagon into a texture for the wagon window. The wagon stands on a plate that turns.
/// The mesh is the one on the map, but the map shader flattens it, so the window has its own.
/// </summary>
[StaticConstructorOnStartup]
internal sealed class WagonTurntable : IDisposable
{
    private const float Pitch = 41.25f, Distance = 20, Idle = 18, Sharpness = 2;
    private static readonly Quaternion View = Quaternion.Euler(Pitch, 0, 0);
    // Half the width and half the length of a model, and the radius of its plate, in cells.
    private static readonly Vector3[] Sizes = [default, new(.96f, .95f, 1.55f), new(.45f, .92f, 1.22f), new(.46f, 1.4f, 1.62f)];
    private static readonly Color Battery = new(.36f, .82f, .96f), Fuel = new(.94f, .54f, .3f);
    private static readonly RenderTexture[] portraits = new RenderTexture[4];
    private static Material body, stage;
    private static Mesh screen;
    private static Camera camera;
    private static WagonLens lens;

    private RenderTexture picture;
    private float angle = 143, speed = Idle;
    private float? grip;

    private sealed class WagonLens : MonoBehaviour
    {
        internal Action Scene;
        // The camera collects what is drawn in this call.
        public void OnPostRender() => Scene?.Invoke();
    }

    private static void Prepare()
    {
        if (camera != null) return;
        body = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_WagonPreview").Shader);
        stage = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_WagonStage").Shader);
        screen = new Mesh { name = "RFE wagon stage" };
        screen.SetVertices(new Vector3[] { new(-.5f, -.5f, 0), new(-.5f, .5f, 0), new(.5f, .5f, 0), new(.5f, -.5f, 0) });
        screen.SetUVs(0, new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) });
        screen.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        var holder = new GameObject("RFE wagon camera", typeof(Camera));
        holder.SetActive(false);
        lens = holder.AddComponent<WagonLens>();
        Object.DontDestroyOnLoad(holder);
        camera = holder.GetComponent<Camera>();
        camera.transform.rotation = View;
        camera.orthographic = true;
        camera.cullingMask = 0;
        camera.clearFlags = CameraClearFlags.Color;
        camera.backgroundColor = new Color(0, 0, 0, 0);
        camera.nearClipPlane = 1;
        camera.farClipPlane = 2 * Distance;
    }

    private static void Render(RenderTexture target, float height, float shift, Action scene)
    {
        camera.transform.position = View * new Vector3(0, shift, -Distance);
        camera.orthographicSize = height / 2;
        camera.targetTexture = target;
        lens.Scene = scene;
        try { camera.Render(); }
        finally { lens.Scene = null; camera.targetTexture = null; }
    }

    private static void DrawBody(int model, float angle)
    {
        body.SetPass(0);
        var facing = Matrix4x4.TRS(Vector3.zero, Quaternion.AngleAxis(angle, Vector3.up), Vector3.one);
        foreach (var part in WagonArt.Model(model))
        {
            // The antenna looks around, as it does on the map.
            var place = part.Kind != 3 ? facing : facing * Matrix4x4.TRS(part.Pivot,
                Quaternion.AngleAxis(Mathf.Sin(Time.realtimeSinceStartup * .5f) * 50, Vector3.up), Vector3.one) * Matrix4x4.Translate(-part.Pivot);
            Graphics.DrawMeshNow(part.Mesh, place);
        }
    }

    private static bool Fit(ref RenderTexture texture, Vector2 size)
    {
        int width = Mathf.Max(8, Mathf.RoundToInt(size.x * Prefs.UIScale * Sharpness));
        int height = Mathf.Max(8, Mathf.RoundToInt(size.y * Prefs.UIScale * Sharpness));
        if (texture != null && texture.width == width && texture.height == height && texture.IsCreated()) return false;
        Drop(ref texture);
        texture = new RenderTexture(width, height, 24) { filterMode = FilterMode.Bilinear };
        texture.Create();
        return true;
    }

    private static void Drop(ref RenderTexture texture)
    {
        if (texture == null) return;
        texture.Release();
        Object.Destroy(texture);
        texture = null;
    }

    internal static readonly Vector2 PortraitSize = new(84, 70);
    /// <summary>A still picture of a model for lists. It is drawn once.</summary>
    internal static Texture Portrait(int model)
    {
        Prepare();
        if (!Fit(ref portraits[model], PortraitSize)) return portraits[model];
        float scale = Mathf.Min(PortraitSize.x / (model == 1 ? 2.8f : model == 3 ? 2.7f : 1.9f), PortraitSize.y / (model == 1 ? 2.4f : model == 3 ? 2.3f : 1.75f));
        Render(portraits[model], PortraitSize.y / scale, .24f, () => DrawBody(model, 135));
        return portraits[model];
    }

    internal bool Held => grip != null;
    internal void Grab(float x) => grip = x;

    /// <summary>Turns the plate. A drag throws it, and it slows down to its usual speed.</summary>
    internal void Turn(float seconds, float? pointer)
    {
        if (pointer == null) grip = null;
        seconds = Mathf.Clamp(seconds, .001f, .05f);
        if (grip is { } from)
        {
            float step = (from - pointer.Value) * .63f;
            angle += step;
            speed = Mathf.Clamp(step / seconds, -340, 340);
            grip = pointer;
            return;
        }
        angle = Mathf.Repeat(angle + speed * seconds, 360);
        speed += ((speed < 0 ? -Idle : Idle) - speed) * Mathf.Min(1, seconds * 1.6f);
    }

    /// <param name="size">The size of the picture on the screen.</param>
    /// <param name="plate">The centre of the plate from the top left corner, and the width of the free space around it.</param>
    internal Texture Draw(Wagon wagon, Vector2 size, Vector3 plate, bool charging)
    {
        Prepare();
        Fit(ref picture, size);
        int model = wagon.Model;
        var form = Sizes[model];
        float cell = Mathf.Min(plate.z / (2.44f * form.z), size.y / (2.1f * form.z));
        float width = size.x / cell, height = size.y / cell;
        var shift = new Vector2((size.x / 2 - plate.x) / cell, (plate.y - size.y / 2) / cell);
        float share = wagon.Network ? wagon.Charge / wagon.BatteryCapacity : wagon.Tank.FuelPercentOfMax;
        stage.SetVector("_Frame", new Vector4(width, height, shift.y, 1 / cell));
        stage.SetVector("_Plate", new Vector4(form.z, angle * Mathf.Deg2Rad, share, charging ? 1 : 0));
        stage.SetVector("_Body", new Vector4(form.x, form.y, Time.realtimeSinceStartup % 1000, 0));
        stage.SetVector("_Light", wagon.Network ? Battery : Fuel);
        Render(picture, height, shift.y, () =>
        {
            stage.SetPass(0);
            Graphics.DrawMeshNow(screen, Matrix4x4.TRS(View * new Vector3(0, shift.y, Distance - 2), View, new Vector3(width, height, 1)));
            DrawBody(model, angle);
        });
        return picture;
    }

    public void Dispose() => Drop(ref picture);
}
