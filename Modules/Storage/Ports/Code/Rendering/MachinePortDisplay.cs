using System;
using System.Runtime.CompilerServices;
using ProjectRimFactory.AutoMachineTool;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// A bounded set of independent shader events. No Thing references or map cargo.
internal sealed class MachinePortDisplay
{
    private const int Duration = 30;
    private readonly Drop[] drops = new Drop[6];
    private int next;

    private struct Drop
    {
        internal int Start;
        internal Material Material;
        internal MaterialPropertyBlock Properties;
    }

    private static readonly ConditionalWeakTable<Texture, Material> Materials = new();
    private static readonly int Start = Shader.PropertyToID("_DropStart");
    private static readonly int Size = Shader.PropertyToID("_DropSize");
    private static readonly int Tint = Shader.PropertyToID("_DropTint");

    internal void Emit(Thing part, Vector3 direction, bool incoming)
    {
        var sprite = PortSprite.Capture(part);
        var mat = sprite.Material;
        bool useSprite = mat != null && (mat.shader == ShaderDatabase.Cutout || mat.shader == ShaderDatabase.Transparent)
            && mat.mainTextureOffset == Vector2.zero && mat.mainTextureScale == Vector2.one;
        var texture = useSprite ? mat.mainTexture : part.def.uiIcon;
        if (texture == null || texture == BaseContent.BadTex) return;
        var material = Materials.GetValue(texture, static tex =>
            new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_MachinePickup").Shader) { mainTexture = tex });
        ref var drop = ref drops[next];
        drop.Material = null;
        drop.Start = Find.TickManager.TicksGame;
        var props = drop.Properties ??= new MaterialPropertyBlock();
        var axis = new Vector2(direction.x, direction.z).normalized;
        props.SetVector(Start, new Vector4(drop.Start % TransitMotion.Period, drop.Start / TransitMotion.Period,
            axis.x, axis.y));
        var size = useSprite ? sprite.Size : Vector2.one;
        size *= .66f / Mathf.Max(size.x, size.y);
        props.SetVector(Size, new Vector4(useSprite && sprite.Flip ? -size.x : size.x, size.y,
            useSprite ? sprite.Turns : 0, (incoming ? -1f : 1f) / Duration));
        props.SetColor(Tint, useSprite ? mat.color : part.def.uiIconColor);
        drop.Material = material;
        next = (next + 1) % drops.Length;
    }

    internal void Draw(Vector3 center)
    {
        int now = Find.TickManager.TicksGame;
        center.y = AltitudeLayer.MoteOverheadLow.AltitudeFor();
        foreach (ref readonly var drop in drops.AsSpan())
        {
            if (drop.Material == null || now - drop.Start is < 0 or >= Duration) continue;
            TransitDisplay.PublishClock();
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
                drop.Material, 0, null, 0, drop.Properties);
        }
    }
}
