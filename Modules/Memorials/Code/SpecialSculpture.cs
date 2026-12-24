using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace ProjectRimFactory
{
    // Catalog entries are shared between games. Only the edition records below belong to a save.
    public class SpecialSculpture
    {
        public string id;
        public string collection;
        public string collectionIcon;
        internal string CollectionId => string.IsNullOrWhiteSpace(collection) ? Common.MemorialProgress.Original : collection;
        public GraphicData graphicData;
        public string titleKey;
        public string descKey;

        private static readonly FieldInfo GraphicField = AccessTools.Field(typeof(Thing), "graphicInt");
        private static readonly FieldInfo CrateGraphic = AccessTools.Field(typeof(MinifiedThing), "cachedGraphic");
        private Graphic installGraphic;

        internal void ApplyInstallGraphic(Blueprint_Install blueprint)
        {
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                if (!blueprint.Spawned) return;
                if (installGraphic == null)
                {
                    // Keep this design's silhouette and offsets, with the game's blueprint styling.
                    var style = blueprint.def.graphicData;
                    var outline = new GraphicData();
                    outline.CopyFrom(graphicData);
                    outline.graphicClass = typeof(Graphic_Single);
                    outline.shaderType = style.shaderType;
                    outline.color = style.color;
                    outline.colorTwo = style.colorTwo;
                    outline.renderQueue = style.renderQueue;
                    outline.shadowData = null;
                    installGraphic = outline.Graphic;
                }
                GraphicField.SetValue(blueprint, installGraphic);
                blueprint.DirtyMapMesh(blueprint.Map);
            });
        }

        internal void ApplyGraphic(Thing item)
        {
            // Save loading runs on a worker thread. Creating a tinted material requires the main thread.
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                if (item.Destroyed) return;
                GraphicField.SetValue(item, graphicData.GraphicColoredFor(item));
                Current.Game.GetComponent<PRFGameComponent>().Edition(id)?.Bind(item);
                if (item.ParentHolder is MinifiedThing crate)
                {
                    CrateGraphic.SetValue(crate, null);
                    if (crate.Spawned) crate.DirtyMapMesh(crate.Map);
                }
                if (item.Spawned) item.DirtyMapMesh(item.Map);
            });
        }

        internal static SpecialSculpture For(Thing item)
        {
            if (item?.def?.defName != "SculptureLarge") return null;
            return Current.Game?.GetComponent<PRFGameComponent>()?.FindSculpture(item.thingIDNumber);
        }

        public static List<SpecialSculpture> LoadAvailableSpecialSculptures(ModContentPack content)
        {
            try
            {
                var xml = DirectXmlLoader.XmlAssetsInModFolder(content, "Settings")
                    .First(x => x.name == "SpecialSculpture.xml");
                var designs = DirectXmlToObject.ObjectFromXml<List<SpecialSculpture>>(xml.xmlDoc.DocumentElement, false);
                return designs.Where(d => !string.IsNullOrWhiteSpace(d?.id)).DistinctBy(d => d.id).ToList();
            }
            catch (Exception e)
            {
                Log.Error("RimFactory could not load the memorial sculpture catalog: " + e);
                return [];
            }
        }
    }

    // Keep the design reserved even after the original object leaves the world.
    internal sealed class MemorialEdition : IExposable
    {
        internal string id;
        internal int thingId;
        private List<Thing> legacyItems;
        private System.WeakReference<Thing> live;
        private string stuffName;
        private Color color = Color.white, colorTwo = Color.white;

        internal ThingDef Stuff => stuffName == null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(stuffName);
        internal Thing Original => live != null && live.TryGetTarget(out var item) && !item.Destroyed ? item : null;

        // Older saves have only the thing ID. Recover the material when its graphic is restored.
        internal void Bind(Thing item)
        {
            if (item.thingIDNumber != thingId) return;
            live = new System.WeakReference<Thing>(item);
            if (stuffName != null) return;
            stuffName = item.Stuff?.defName;
            color = item.DrawColor;
            colorTwo = item.DrawColorTwo;
        }

        internal Graphic Preview(Graphic basis, bool atCreation)
        {
            if (!atCreation && Original?.Graphic is Common.Graphic_Memorial graphic) return graphic;
            return stuffName == null ? basis : basis.GetColoredVersion(basis.Shader, color, colorTwo);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref thingId, "rfeThingId");
            Scribe_Values.Look(ref stuffName, "rfeMaterial");
            Scribe_Values.Look(ref color, "rfeColor", Color.white);
            Scribe_Values.Look(ref colorTwo, "rfeColorTwo", Color.white);
            if (thingId != 0 || Scribe.mode == LoadSaveMode.Saving) return;

            // Original PRF stored a list of live objects under "item" for the Pegasus.
            Scribe_Collections.Look(ref legacyItems, "item", LookMode.Reference);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            var original = legacyItems?.FirstOrDefault(item => item != null);
            legacyItems = null;
            if (original == null) return;
            thingId = original.thingIDNumber;
            SpecialSculpture.For(original)?.ApplyGraphic(original);
        }
    }
}
