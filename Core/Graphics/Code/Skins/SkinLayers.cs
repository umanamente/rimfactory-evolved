using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProjectRimFactory.Skins.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// Draws the layers of a Machine.xml over a machine. One shader serves all layers, and it computes everything
// that runs with the job: bars, masks, moving areas and the digits of a text.
internal sealed class SkinLayers
{
    private const float Height = .068f, Step = .0004f;
    private const int Queue = 3151;
    private static readonly string[] Sides = ["north", "east", "south", "east"];
    private static readonly Dictionary<ThingDef, SkinLayers> Active = new();
    private static readonly Dictionary<string, PackFont> Fonts = new();
    // The map mesh may use a replaced texture until it is printed again.
    private static readonly Queue<(int Frame, Texture2D Texture)> Retired = new();
    private static readonly MaterialPropertyBlock Values = new();
    private static readonly int Job = Shader.PropertyToID("_Job");
    private static readonly Vector2[] Corners = new Vector2[4];

    private readonly ThingDef machine;
    private readonly MachineLookDef look;
    private readonly MachineLayout layout;
    private readonly Dictionary<(int Layer, int Place, int Side, Texture Product, bool Direct), Material> materials = new();
    private readonly Dictionary<string, Texture2D> pictures = new();
    private readonly Dictionary<Layer, (TextTemplate Text, Texture2D Strip)> texts = new();

    private SkinLayers(ThingDef machine, MachineLookDef look, SkinPack pack, MachineLayout layout)
    {
        this.machine = machine;
        this.look = look;
        this.layout = layout;
        for (int i = layout.Layers.Count - 1; i >= 0; i--)
        {
            string problem = Load(i, look, pack);
            if (problem == null) continue;
            layout.Problems.Add(problem);
            layout.Layers.RemoveAt(i);
        }
    }

    // Null for a machine without layers, which is the usual case.
    internal static SkinLayers Of(ThingDef machine) =>
        Active.Count == 0 ? null : Active.TryGetValue(machine, out var layers) ? layers : null;

    internal bool Hides(string part) => layout.Hidden.Contains(part);

    // The places of the arms in cells from the middle of the machine: right, upper and lower.
    internal (float Right, float Upper, float Lower)? Sockets => layout.Sockets is not { } s ? null
        : ((s.Right / 100 - .5f) * machine.graphicData.drawSize.x, (.5f - s.Upper / 100) * machine.graphicData.drawSize.y,
            (.5f - s.Lower / 100) * machine.graphicData.drawSize.y);

    // True if the machine on the map must be drawn again.
    internal static bool Apply(MachineLookDef look, SkinPack pack)
    {
        while (Retired.Count > 0 && Retired.Peek().Frame < Time.frameCount - 10) UnityEngine.Object.Destroy(Retired.Dequeue().Texture);
        bool changed = false;
        string file = pack?.Layout(look);
        foreach (var machine in look.Present)
        {
            // The parts that several machines share are a look of their own, which must not take the layers away.
            if (Active.TryGetValue(machine, out var old) && old.look == look)
            {
                Active.Remove(machine);
                changed = true;
                foreach (var texture in old.pictures.Values.Concat(old.texts.Values.Select(t => t.Strip))) Retired.Enqueue((Time.frameCount, texture));
            }
            if (file == null) continue;
            try
            {
                var layout = new MachineLayout(File.ReadAllText(file), look.parts, look.values);
                Active[machine] = new SkinLayers(machine, look, pack, layout);
                changed = true;
                foreach (string problem in layout.Problems.Distinct()) SkinManager.Report(pack, look, $"{MachineLayout.FileName}, {problem}");
            }
            catch (Exception e) { SkinManager.Report(pack, look, $"{MachineLayout.FileName} is not used, {e.Message}"); }
        }
        return changed;
    }

    // Returns the reason if a file of the layer cannot be used.
    private string Load(int index, MachineLookDef look, SkinPack pack)
    {
        var layer = layout.Layers[index];
        try
        {
            if (layer.Kind == LayerKind.Text)
            {
                var text = new TextTemplate(layer["text"], Font(layer["font"], pack));
                if (text.Missing != "") layout.Problems.Add($"the font {layer["font"]} has no {text.Missing}");
                texts[layer] = (text, SkinTextures.FromAlpha(text.Pixels, text.Width, text.Height));
                return null;
            }
            foreach (string name in new[] { layer["source"], layer["mask"] })
            {
                if (name == "" || name[0] == '{' || pictures.ContainsKey(name)) continue;
                if (pack.Picture(look, name) is not { } file) return $"there is no picture {name}";
                var picture = SkinTextures.Preview(file);
                picture.wrapMode = TextureWrapMode.Clamp;
                pictures[name] = picture;
            }
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    private static PackFont Font(string name, SkinPack pack)
    {
        string file = pack.Font(name) ?? Path.Combine(
            LoadedModManager.GetMod<Common.ProjectRimFactory_ModComponent>().Content.RootDir, "Fonts", name + PackFont.Extension);
        string key = File.Exists(file) ? file + File.GetLastWriteTimeUtc(file).Ticks : throw new FileNotFoundException($"there is no font {name}");
        if (Fonts.TryGetValue(key, out var font)) return font;
        using var stream = File.OpenRead(file);
        return Fonts[key] = new PackFont(stream);
    }

    // For a machine in the map mesh. It is printed once for a job, and the shader follows the clock of the game.
    internal void Print(SectionLayer section, Thing thing, string state, float work = 1, float speed = 0, float origin = 0,
        bool paused = false, Texture product = null)
    {
        // The corners hold the work and the speed. Without a job the clock stands at zero.
        if (speed <= 0) (work, speed, origin, paused) = (1, 1, 0, true);
        Corners[0] = new(-work, -speed);
        Corners[1] = new(-work, speed);
        Corners[2] = new(work, speed);
        Corners[3] = new(work, -speed);
        var size = Frame(thing.Rotation);
        foreach (var (i, place, common) in LayersFor(thing.Rotation, state, false))
        {
            if ((common ?? OfProduct(i, place, thing.Rotation, product, false)) is not { } material) continue;
            var center = thing.TrueCenter();
            center.y += Height + place * Step;
            Printer_Plane.PrintPlane(section, center, size, material, uvs: Corners, topVerticesAltitudeBias: 0,
                uvzPayload: paused ? -1 - origin : origin);
        }
    }

    // For a machine that is drawn each frame. The seconds are those of the whole job.
    internal void Draw(Vector3 origin, Rot4 rotation, string state, float share = 0, float seconds = 0, Texture product = null)
    {
        var size = Frame(rotation);
        Values.SetVector(Job, new Vector4(share, seconds, 0, 0));
        foreach (var (i, place, common) in LayersFor(rotation, state, true))
            if ((common ?? OfProduct(i, place, rotation, product, true)) is { } material)
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(origin + new Vector3(0, Height + place * Step, 0), Quaternion.identity,
                    new Vector3(size.x, 1, size.y)), material, 0, null, 0, Values);
    }

    private Vector2 Frame(Rot4 rotation)
    {
        var size = machine.graphicData.drawSize;
        return rotation.IsHorizontal ? new Vector2(size.y, size.x) : size;
    }

    // The layers that a machine shows in a state on a side. This runs for each drawn machine, so it only looks up the answer.
    // The material of a layer with the picture of an item depends on that item.
    private readonly record struct Shown(int Index, int Place, Material Material);

    private readonly Dictionary<(string State, int Side, bool Direct), Shown[]> shown = new();

    private Shown[] LayersFor(Rot4 rotation, string state, bool direct)
    {
        int side = rotation.AsInt;
        if (!shown.TryGetValue((state, side, direct), out var list))
            shown[(state, side, direct)] = list = Enumerable.Range(0, layout.Layers.Count)
                .Where(i => layout.Layers[i].Has("when", state) && layout.Layers[i].Has("side", Sides[side]))
                .Select((i, place) => new Shown(i, place, layout.Layers[i].Kind == LayerKind.Picture && layout.Layers[i]["source"].StartsWith('{')
                    ? null : Create(i, place, side, null, direct))).ToArray();
        return list;
    }

    private Material OfProduct(int index, int place, Rot4 rotation, Texture product, bool direct)
    {
        if (product == null) return null;
        var key = (index, place, rotation.AsInt, product, direct);
        return materials.TryGetValue(key, out var material) ? material
            : materials[key] = Create(index, place, rotation.AsInt, product, direct);
    }

    private Material Create(int index, int place, int side, Texture product, bool direct)
    {
        var layer = layout.Layers[index];
        if (product != null && layer["fit"] == "trim") product = SkinTextures.Trimmed(product);
        bool isText = texts.TryGetValue(layer, out var text);
        Texture source = isText ? text.Strip : product ?? (layer["source"] == "" ? Texture2D.whiteTexture : pictures[layer["source"]]);
        var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_PackLayer").Shader)
        {
            mainTexture = source, renderQueue = Queue + place
        };
        foreach (var (name, value) in LayerUniforms.For(layer, isText ? text.Text : null, Frame(new Rot4(side)).x, Frame(new Rot4(side)).y,
            side == 3, direct, source.width / (float)source.height, machine.GetCompProperties<CompProperties_Battery>()?.storedEnergyMax ?? 0))
            material.SetVector(name, new Vector4(value.X, value.Y, value.Z, value.W));
        material.SetTexture("_MaskTex", !isText && layer["mask"] != "" ? pictures[layer["mask"]] : Texture2D.blackTexture);
        return material;
    }
}
