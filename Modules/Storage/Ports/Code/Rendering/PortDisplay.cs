using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// Transient visuals only. Moving a stack never waits for a drawing or animation tick.
[StaticConstructorOnStartup]
internal sealed class PortDisplay
{
    private static readonly Material Pusher = CreatePusher();
    private static readonly Mesh Piston = PartMesh.Layers("Pusher port", 3, 3);
    private static readonly int Drive = Shader.PropertyToID("_Drive");
    private static readonly MaterialPropertyBlock PistonState = new();

    private static Material CreatePusher()
    {
        var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Pusher").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Storage/PortPiston")
        };
        material.SetTexture("_Rod", ContentFinder<Texture2D>.Get("Storage/PortRod"));
        material.SetTexture("_Tray", ContentFinder<Texture2D>.Get("Storage/PortRectTray"));
        material.SetTexture("_Arrow", ContentFinder<Texture2D>.Get("Storage/PortArrow"));
        return material;
    }

    private static readonly Material Band = Surface("PortBand");
    private static readonly Material SplitBand = Surface("PortBandSplit");
    private static readonly MaterialPropertyBlock BandProperties = new();
    private static readonly int Tint = Shader.PropertyToID("_Color");

    private static Material Surface(string name) => MaterialPool.MatFrom("Storage/" + name, ShaderDatabase.Cutout);

    internal static PortDisplay For(ThingDef def) => def.defName switch
    {
        "PRF_IOPort_I" => new() { cargo = new() },
        "PRF_IOPort_II" => new() { advanced = true, cargo = new() },
        "PRF_IOPort_IFridge" => new() { refrigerated = true, cargo = new(PortCooling.Chest) },
        "PRF_IOPPusher_I" => new() { pusher = true },
        _ => null
    };

    private const int Duration = 24;
    private bool refrigerated, pusher, advanced;
    private PortCargoDisplay cargo;
    private int start = -PortMotion.Duration;
    // A transfer can be an intake even when the item has no standalone sprite.
    private PortSprite? incoming;
    // Only for a renderer that draws the stack itself. The stack may be gone.
    private Thing taken;

    internal void Release() => cargo?.Release();

    internal PortTransfer Prepare(StorageIOMode mode, bool powered, Thing item, out PortSprite sprite)
    {
        var transfer = new PortTransfer(Find.TickManager.TicksGame - start, mode == StorageIOMode.Input,
            powered, item != null, incoming.HasValue);
        sprite = cargo != null && transfer.Moving ? incoming ?? PortSprite.Capture(item) : default;
        return transfer;
    }

    internal void Receive(PortSprite sprite, Thing item)
    {
        taken = MachineView.Renderer == null ? null : item;
        incoming = sprite;
        start = Find.TickManager.TicksGame;
    }

    internal void Deliver()
    {
        incoming = null;
        taken = null;
        start = Find.TickManager.TicksGame;
    }

    internal void Draw(Vector3 center, Rot4 rotation, PortTransfer transfer, Thing item,
        PortSprite sprite, Building storage)
    {
        if (!refrigerated) DrawBand(center, storage);
        if (pusher)
        {
            DrawPiston(center, rotation, StrokeTime(transfer), transfer.Powered, transfer.Occupied);
            return;
        }

        cargo.Draw(center, transfer, item, sprite);
    }

    private static float StrokeTime(PortTransfer transfer) =>
        transfer.Powered && transfer.Age is >= 0 and < Duration ? transfer.Age / (float)Duration : 1f;

    // Matches RFE_Pusher.vert.glsl.
    private static float Stroke(float time) => .86f * (Mathf.SmoothStep(0, 1, time / .38f) - Mathf.SmoothStep(0, 1, (time - .48f) / .52f));

    internal PortView View(PortTransfer transfer, Thing item, Building storage)
    {
        int frame = transfer.Moving ? PortMotion.Frame(transfer.Age, transfer.Intake) : PortMotion.Duration;
        return new()
        {
            Display = this, Transfer = transfer, Frame = frame,
            Item = transfer.Moving && transfer.Intake ? taken : item,
            Band = refrigerated ? null : BandColor(storage), Stroke = pusher ? Stroke(StrokeTime(transfer)) : 0
        };
    }

    internal void DrawLights(Vector3 opening, Vector3 rim, PortTransfer transfer) =>
        cargo?.DrawLights(opening, rim, transfer);

    // Read live cosmetic data so palette changes, pastes and re-linking work on pause.
    private static Color BandColor(Building storage) =>
        StorageDisplay.Unpack(storage?.GetComp<CompStorageDisplay>()?.Appearance?.PortColor ?? 0x565E60);

    private void DrawBand(Vector3 center, Building storage)
    {
        BandProperties.SetColor(Tint, BandColor(storage));
        center.y += Altitudes.AltInc;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
            advanced ? SplitBand : Band, 0, null, 0, BandProperties);
    }

    private static void DrawPiston(Vector3 center, Rot4 rotation, float time, bool powered, bool occupied)
    {
        center.z += .06f;
        // Raise the moving parts over loose items, but keep the tray attached
        // to the building. An occupied tray hides the direction arrow.
        float lift = !occupied && time is > 0 and < 1
            ? AltitudeLayer.ItemImportant.AltitudeFor(1) - center.y : 0;
        PistonState.SetVector(Drive, new Vector4(time, occupied ? 2 : powered ? 1 : 0, lift, Altitudes.AltInc));
        var rotationToMap = Quaternion.AngleAxis(rotation.AsAngle - 90f, Vector3.up);
        Graphics.DrawMesh(Piston, Matrix4x4.TRS(center, rotationToMap, Vector3.one), Pusher, 0, null, 0, PistonState);
    }
}
