using System;
using System.Globalization;
using ProjectRimFactory.Common;
using ProjectRimFactory.Skins;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Archo.Things
{
    public sealed class FieldCaseBatteryPaletteDef : Def
    {
        public float redBelow;
        public float yellowBelow;
        public float nearFullAbove;
        public Color red;
        public Color yellow;
        public Color green;
        public Color nearFull;

        internal Vector4 Thresholds
        {
            get
            {
                float low = Mathf.Clamp01(redBelow);
                float medium = Mathf.Clamp(yellowBelow, low, 1f);
                return new Vector4(low, medium, Mathf.Clamp(nearFullAbove, medium, 1f), 0f);
            }
        }
    }

    public enum FieldCaseBatterySize
    {
        Battery4k,
        Battery16k,
        Battery64k,
        Battery256k
    }

    public sealed class CompProperties_FieldCaseBattery : CompProperties
    {
        private const string TextureFolder = "Industry/Battery/FieldCase/";
        private static readonly FieldCaseBatteryLayout Square = new("Battery4k_Meter", new Vector2(256f, 256f),
            new Rect(24f, 25f, 208f, 118f), Rect.MinMaxRect(41f, 178f, 215f, 235f));
        private static readonly FieldCaseBatteryLayout Wide = new("Battery16k_Meter_north", new Vector2(512f, 256f),
            new Rect(24f, 25f, 464f, 118f), Rect.MinMaxRect(126f, 178f, 386f, 235f));
        private static readonly FieldCaseBatteryLayout Upright = new("Battery16k_Meter_east", new Vector2(256f, 512f),
            new Rect(24f, 25f, 208f, 374f), Rect.MinMaxRect(41f, 434f, 215f, 491f), fillsUpward: true);
        private static readonly FieldCaseBatteryLayout LargeSquare = new("Battery64k_Meter", new Vector2(512f, 512f),
            new Rect(24f, 25f, 464f, 238f), Rect.MinMaxRect(40f, 282f, 472f, 432f));
        private static readonly FieldCaseBatteryLayout LargeWide = new("Battery256k_Meter_north", new Vector2(1024f, 512f),
            new Rect(24f, 25f, 976f, 238f), Rect.MinMaxRect(40f, 282f, 984f, 432f));
        private static readonly FieldCaseBatteryLayout LargeUpright = new("Battery256k_Meter_east", new Vector2(512f, 1024f),
            new Rect(24f, 25f, 464f, 750f), Rect.MinMaxRect(40f, 794f, 472f, 944f), fillsUpward: true);

        public FieldCaseBatterySize batterySize;
        public FieldCaseBatteryPaletteDef palette;
        public CameraZoomRange hideReadoutAtZoom = CameraZoomRange.Middle;
        public bool useMonospacedReadout = true;
        public string readoutFont;

        private Material meterMaterial;
        private Material uprightMeterMaterial;
        private Material glowMaterial;
        private Material uprightGlowMaterial;
        private FieldCaseBatteryPaletteDef resolvedPalette;
        private Graphic brokenGraphic;
        private GUIStyle gameReadoutStyle;
        private GUIStyle monospacedReadoutStyle;

        internal GUIStyle ReadoutStyle => useMonospacedReadout
            ? monospacedReadoutStyle ??= CreateMonospacedReadoutStyle()
            : GameReadoutStyle;

        internal FieldCaseBatteryPaletteDef Palette => resolvedPalette ??=
            palette ?? DefDatabase<FieldCaseBatteryPaletteDef>.GetNamed("PRF_FieldCaseDefaultPalette");

        public CompProperties_FieldCaseBattery() => compClass = typeof(CompFieldCaseBattery);

        internal FieldCaseBatteryLayout LayoutFor(Rot4 rotation) => batterySize switch
        {
            FieldCaseBatterySize.Battery16k => rotation.IsHorizontal ? Upright : Wide,
            FieldCaseBatterySize.Battery64k => LargeSquare,
            FieldCaseBatterySize.Battery256k => rotation.IsHorizontal ? LargeUpright : LargeWide,
            _ => Square
        };

        internal Material MeterMaterialFor(FieldCaseBatteryLayout layout) => layout.FillsUpward
            ? uprightMeterMaterial ??= CreateMeterMaterial(layout)
            : meterMaterial ??= CreateMeterMaterial(layout);

        internal Material GlowMaterialFor(FieldCaseBatteryLayout layout) => layout.FillsUpward
            ? uprightGlowMaterial ??= CreateGlowMaterial(layout)
            : glowMaterial ??= CreateGlowMaterial(layout);

        internal Graphic BrokenGraphicFor(GraphicData graphicData) => brokenGraphic ??= GraphicDatabase.Get(
            graphicData.graphicClass, graphicData.texPath + "_Broken", ShaderDatabase.Cutout,
            graphicData.drawSize, Color.white, Color.white, graphicData, null);

        private GUIStyle GameReadoutStyle => gameReadoutStyle ??= CreateReadoutStyle(Resources.Load<Font>("Fonts/Arial_small"));

        private GUIStyle CreateMonospacedReadoutStyle()
        {
            string[] candidates = [readoutFont, "Consolas Bold", "Menlo Bold", "DejaVu Sans Mono Bold", "Liberation Mono Bold"];
            string[] installed = Font.GetOSInstalledFontNames();
            foreach (string candidate in candidates)
            {
                if (string.IsNullOrWhiteSpace(candidate)
                    || !Array.Exists(installed, name => string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase)))
                    continue;

                Font font = Font.CreateDynamicFontFromOSFont(candidate, 16);
                if (font.GameFontIndex > 2)
                    return CreateReadoutStyle(font);
                font.Dispose();
            }
            return GameReadoutStyle;
        }

        private static GUIStyle CreateReadoutStyle(Font font)
        {
            var style = new GUIStyle
            {
                font = font,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = Color.white;
            return style;
        }

        private Material CreateMeterMaterial(FieldCaseBatteryLayout layout)
        {
            Shader shader = DefDatabase<ShaderTypeDef>.GetNamed("PRF_FieldCaseMeter").Shader;
            var material = new Material(shader)
            {
                mainTexture = ContentFinder<Texture2D>.Get(TextureFolder + layout.MaskName)
            };
            material.SetFloat("_FillUpward", layout.FillsUpward ? 1f : 0f);
            ApplyPalette(material);
            return material;
        }

        private Material CreateGlowMaterial(FieldCaseBatteryLayout layout)
        {
            Shader shader = DefDatabase<ShaderTypeDef>.GetNamed("PRF_FieldCaseGlow").Shader;
            var material = new Material(shader);
            material.SetVector("_GlowGeometry", layout.GlowGeometry);
            material.SetVector("_DisplayRect", layout.DisplayRect);
            material.SetColor("_NearFullBand", Palette.nearFull);
            return material;
        }

        private void ApplyPalette(Material material)
        {
            FieldCaseBatteryPaletteDef colors = Palette;
            material.SetVector("_Thresholds", colors.Thresholds);
            material.SetColor("_EmptyBand", colors.red);
            material.SetColor("_LowBand", colors.yellow);
            material.SetColor("_NormalBand", colors.green);
            material.SetColor("_NearFullBand", colors.nearFull);
        }
    }

    internal sealed class FieldCaseBatteryLayout
    {
        private const float PixelsPerCell = 256f;
        private const float OverlayHeight = 0.012f;
        private const float GlowSpread = 0.30f;

        internal readonly string MaskName;
        internal readonly Vector3 MeterOffset;
        internal readonly Vector3 MeterScale;
        internal readonly Vector3 GlowScale;
        internal readonly Vector4 GlowGeometry;
        internal readonly Vector4 DisplayRect;
        internal readonly Vector3 ReadoutTopLeft;
        internal readonly Vector3 ReadoutBottomRight;
        internal readonly bool FillsUpward;

        internal FieldCaseBatteryLayout(string maskName, Vector2 artSize, Rect meter, Rect readout, bool fillsUpward = false)
        {
            MaskName = maskName;
            MeterOffset = MapOffset(meter.center);
            MeterScale = new Vector3(meter.width / PixelsPerCell, 1f, meter.height / PixelsPerCell);
            Vector2 housingSize = artSize / PixelsPerCell;
            Vector2 displayCenter = (readout.center - artSize * 0.5f) / PixelsPerCell;
            Vector2 displayHalfSize = readout.size / (2f * PixelsPerCell);
            GlowScale = new Vector3(housingSize.x + 2f * GlowSpread, 1f, housingSize.y + 2f * GlowSpread);
            GlowGeometry = new Vector4(housingSize.x, housingSize.y, GlowSpread, 0f);
            DisplayRect = new Vector4(displayCenter.x, displayCenter.y, displayHalfSize.x, displayHalfSize.y);
            ReadoutTopLeft = MapOffset(readout.min);
            ReadoutBottomRight = MapOffset(readout.max);
            FillsUpward = fillsUpward;

            Vector3 MapOffset(Vector2 point) => new((point.x - artSize.x * 0.5f) / PixelsPerCell, OverlayHeight,
                (artSize.y * 0.5f - point.y) / PixelsPerCell);
        }
    }

    public sealed class CompFieldCaseBattery : ThingComp, IThingGlower
    {
        private const int MinReadoutFontSize = 6;
        private const float MapLightIntensity = 0.28f;
        private static readonly int ChargeProperty = Shader.PropertyToID("_Charge");
        private static readonly int PulseSeedProperty = Shader.PropertyToID("_PulseSeed");
        private static readonly int GlowTimeProperty = Shader.PropertyToID("_PRF_BatteryGlowTime");
        private static int lastGlowFrame = -1;

        private CompPowerBattery battery;
        private CompBreakdownable breakdown;
        private CompGlower glower;
        private MaterialPropertyBlock drawProperties;
        private bool lastBroken;
        private GUIContent readout;
        private MapDisplayText lettering;
        private int previousEnergy = -1;
        private int previousWidth = -1;
        private int previousHeight = -1;
        private int readoutFontSize;
        private GUIStyle previousStyle;
        private CultureInfo previousCulture;

        private CompProperties_FieldCaseBattery Props => (CompProperties_FieldCaseBattery)props;
        private float Charge => Mathf.Clamp01((battery ??= parent.GetComp<CompPowerBattery>()).StoredEnergyPct);
        private bool Broken => (breakdown ??= parent.GetComp<CompBreakdownable>())?.BrokenDown == true;
        private bool HasBodyGlow => Charge >= 1f && !Broken;
        internal Graphic BrokenGraphic => Broken ? Props.BrokenGraphicFor(parent.def.graphicData) : null;

        bool IThingGlower.ShouldBeLitNow() => HasBodyGlow;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            battery = parent.GetComp<CompPowerBattery>();
            breakdown = parent.GetComp<CompBreakdownable>();
            glower = parent.GetComp<CompGlower>();
            lastBroken = Broken;
            RefreshMapLight();
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var skin = SkinLayers.Of(parent.def);
            skin?.Draw(drawLoc, parent.Rotation, Broken ? "broken" : Charge > 0f ? "working" : "idle", Charge);
            if (Broken) return;
            FieldCaseBatteryLayout layout = Props.LayoutFor(parent.Rotation);
            if (parent.Spawned && skin?.Hides("readout") != true && Find.CameraDriver.CurrentZoom < Props.hideReadoutAtZoom)
                DrawReadout(drawLoc, layout);
            float charge = Charge;
            if (!(charge > 0f))
                return;

            bool full = charge >= 1f;
            if (full && lastGlowFrame != Time.frameCount)
            {
                lastGlowFrame = Time.frameCount;
                Shader.SetGlobalFloat(GlowTimeProperty, Time.realtimeSinceStartup);
            }

            if (drawProperties == null)
            {
                drawProperties = new MaterialPropertyBlock();
                drawProperties.SetFloat(PulseSeedProperty, parent.thingIDNumber & 0xFFFFFF);
            }
            drawProperties.SetFloat(ChargeProperty, charge);
            if (skin?.Hides("meter") != true)
            {
                Matrix4x4 meter = Matrix4x4.TRS(drawLoc + layout.MeterOffset, Quaternion.identity, layout.MeterScale);
                Graphics.DrawMesh(MeshPool.plane10, meter, Props.MeterMaterialFor(layout), 0, null, 0, drawProperties);
            }
            if (full && skin?.Hides("glow") != true)
            {
                Matrix4x4 glow = Matrix4x4.TRS(drawLoc + Vector3.up * layout.MeterOffset.y, Quaternion.identity, layout.GlowScale);
                Graphics.DrawMesh(MeshPool.plane10, glow, Props.GlowMaterialFor(layout), 0, null, 0, drawProperties);
            }
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            lettering?.Release();
            base.PostDeSpawn(map, mode);
        }

        private void DrawReadout(Vector3 origin, FieldCaseBatteryLayout layout)
        {
            float pixels = Find.CameraDriver.CellSizePixels;
            Vector3 span = layout.ReadoutBottomRight - layout.ReadoutTopLeft;
            var area = new Vector2(span.x, -span.z);

            GUIStyle style = Props.ReadoutStyle;
            int energy = Mathf.Max(0, Mathf.RoundToInt(battery.StoredEnergy));
            int width = Mathf.FloorToInt(area.x * pixels);
            int height = Mathf.FloorToInt(area.y * pixels);
            CultureInfo culture = CultureInfo.CurrentCulture;
            if (energy != previousEnergy || width != previousWidth || height != previousHeight
                || style != previousStyle || culture != previousCulture)
            {
                readout ??= new GUIContent();
                FitReadout(energy, width, height, culture, style);
                previousEnergy = energy;
                previousWidth = width;
                previousHeight = height;
                previousStyle = style;
                previousCulture = culture;
            }
            if (readoutFontSize == 0)
                return;

            lettering ??= new MapDisplayText();
            var center = origin + (layout.ReadoutTopLeft + layout.ReadoutBottomRight) * .5f;
            lettering.Draw(center, area, readout.text, style.font, readoutFontSize / pixels);
        }

        private void FitReadout(int energy, int width, int height, CultureInfo culture, GUIStyle style)
        {
            if (TryFit(energy.ToString(culture), width, height, style))
                return;

            if (energy >= 1000 && (TryFit((energy / 1000d).ToString("0.#", culture) + "K", width, height, style)
                || TryFit((energy / 1000d).ToString("0", culture) + "K", width, height, style)))
                return;

            readout.text = string.Empty;
            readoutFontSize = 0;
        }

        private bool TryFit(string value, int width, int height, GUIStyle style)
        {
            readout.text = value;
            for (int size = height; size >= MinReadoutFontSize; size--)
            {
                style.fontSize = size;
                Vector2 bounds = style.CalcSize(readout);
                if (bounds.x <= width && bounds.y <= height)
                {
                    readoutFontSize = size;
                    return true;
                }
            }
            return false;
        }

        public override void CompTick()
        {
            if (!parent.Spawned)
                return;

            bool broken = Broken;
            if (lastBroken != broken)
            {
                lastBroken = broken;
                parent.Map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Buildings | MapMeshFlagDefOf.Things);
                RefreshMapLight();
            }
            else if (parent.IsHashIntervalTick(15))
                RefreshMapLight();

            if (!broken || parent.Map != Find.CurrentMap)
                return;

            bool showSmoke = parent.IsHashIntervalTick(90);
            bool showSparks = parent.IsHashIntervalTick(54);
            if (!showSmoke && !showSparks)
                return;

            Vector3 fault = parent.DrawPos + new Vector3(-0.28f, 0f, -0.02f);
            Map map = parent.Map;
            if (!fault.ShouldSpawnMotesAt(map, drawOffscreen: false))
                return;

            // Cosmetic particles should not consume the simulation's random sequence.
            Rand.PushState(Gen.HashCombineInt(parent.thingIDNumber, Find.TickManager.TicksGame));
            try
            {
                if (showSmoke)
                    FleckMaker.ThrowSmoke(fault, map, 0.30f);
                if (showSparks)
                {
                    FleckCreationData spark = FleckMaker.GetDataStatic(fault, map, FleckDefOf.MicroSparks, 0.68f);
                    spark.rotationRate = Rand.Range(-12f, 12f);
                    spark.velocityAngle = Rand.Range(300f, 350f);
                    spark.velocitySpeed = 0.85f;
                    map.flecks.CreateFleck(spark);
                }
            }
            finally
            {
                Rand.PopState();
            }
        }

        private void RefreshMapLight()
        {
            if (glower == null || (ModsConfig.OdysseyActive && parent.BeingTransportedOnGravship))
                return;

            if (HasBodyGlow)
            {
                ColorInt color = new ColorInt(Props.Palette.nearFull) * MapLightIntensity;
                color.a = 0;
                if (glower.GlowColor != color)
                    glower.GlowColor = color;
            }
            glower.UpdateLit(parent.Map);
        }
    }
}
