using System.Collections.Generic;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage.Editables;
using ProjectRimFactory.Storage.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

public sealed class CompProperties_StorageDisplay : CompProperties
{
    public StorageDisplayKind kind;

    public CompProperties_StorageDisplay() => compClass = typeof(CompStorageDisplay);
}

public sealed class CompStorageDisplay : ThingComp
{
    internal StorageAppearance Appearance { get; private set; }
    private int capacity;

    public override void Initialize(CompProperties properties)
    {
        base.Initialize(properties);
        Appearance = new StorageAppearance(((CompProperties_StorageDisplay)properties).kind);
        capacity = parent.def.GetModExtension<DefModExtension_Crate>().limit;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        if (Scribe.mode is not (LoadSaveMode.Saving or LoadSaveMode.LoadingVars)) return;
        var a = Appearance;
        var defaults = new StorageAppearance(a.Kind);
        for (int i = 0; i < a.Colors.Length; i++)
            Scribe_Values.Look(ref a.Colors[i], "rfeDisplayColor" + i, defaults.Colors[i]);
        if (a.Kind == StorageDisplayKind.Refrigerated)
        {
            Scribe_Values.Look(ref a.Frost, "rfeDisplayFrost", true);
            Scribe_Values.Look(ref a.Icicles, "rfeDisplayIcicles", true);
            Scribe_Values.Look(ref a.Light, "rfeDisplayLight", true);
            Scribe_Values.Look(ref a.Density, "rfeDisplayDensity", defaults.Density);
            Scribe_Values.Look(ref a.Length, "rfeDisplayLength", defaults.Length);
            Scribe_Values.Look(ref a.Brightness, "rfeDisplayBrightness", defaults.Brightness);
        }
        if (Scribe.mode == LoadSaveMode.LoadingVars) a.Validate(defaults);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Faction != Faction.OfPlayer) yield break;
        if (!ProjectRimFactory_ModSettings.AdvancedStorageColors)
        {
            yield return new Command_StorageColor(Appearance);
            yield break;
        }
        yield return new Command_Action
        {
            defaultLabel = "RFE_DisplayTitle".Translate(),
            defaultDesc = "RFE_DisplayDescription".Translate(),
            icon = StorageDisplay.Icon,
            action = () => Find.WindowStack.Add(new Dialog_StorageAppearance(this))
        };
    }

    public override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        if (!parent.Spawned) return;
        if (parent is Building_MassStorageUnitPowered regular)
            StorageDisplay.Draw(Appearance, drawLoc, regular.StoredItemsCount, capacity, regular.Powered);
        else if (parent is Building_ColdStoragePowered archive)
            StorageDisplay.Draw(Appearance, drawLoc, archive.StoredItemsCount, capacity, archive.Powered);
    }
}

[StaticConstructorOnStartup]
internal static class StorageDisplay
{
    internal static readonly Texture2D Icon = ContentFinder<Texture2D>.Get("Storage/Appearance");
    private static readonly Material Overlay = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_StorageDisplay").Shader)
    {
        mainTexture = ContentFinder<Texture2D>.Get("Storage/StorageDisplay")
    };
    private static readonly MaterialPropertyBlock Values = new();
    private static readonly int State = Shader.PropertyToID("_State");
    private static readonly int Effects = Shader.PropertyToID("_Effects");
    private static readonly int[] Slots = new int[8];

    static StorageDisplay()
    {
        for (int i = 0; i < Slots.Length; i++) Slots[i] = Shader.PropertyToID("_Slot" + i);
    }

    internal static Color Unpack(int rgb) =>
        new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    // One dynamic surface per visible building. No inventory scans or per-color materials.
    internal static void Draw(StorageAppearance a, Vector3 location, int used, int capacity, bool powered)
    {
        location.y += .036f;
        Values.SetVector(State, new Vector4((int)a.Kind, used, capacity, powered ? 1 : 0));
        Values.SetVector(Effects, new Vector4(a.Frost ? a.Density * .01f : 0,
            a.Icicles ? a.Length * .01f : 0, a.Light && powered ? a.Brightness * .01f : 0, 0));
        for (int i = 0; i < a.Colors.Length; i++)
            Values.SetVector(Slots[i], Unpack(a.Colors[i]));
        var matrix = Matrix4x4.TRS(location, Quaternion.identity, new Vector3(3, 1, 3));
        Graphics.DrawMesh(MeshPool.plane10, matrix, Overlay, 0, null, 0, Values);
    }
}
