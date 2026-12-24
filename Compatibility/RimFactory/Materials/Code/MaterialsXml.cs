using System;
using System.Xml;

namespace ProjectRimFactory.Common;

internal static class MaterialsXml
{
    internal const string PackageId = "prf.materials";
    private const string LegacyBills = "ProjectRimFactory.SAL3.UI.ITab_SAL3Bills";
    private const string Assembler = "ProjectRimFactory.SAL3.Things.Assemblers.Building_SimpleAssembler";

    internal static bool IsMaterials(string packageId) =>
        string.Equals(packageId, PackageId, StringComparison.OrdinalIgnoreCase);

    internal static void Adapt(XmlElement root)
    {
        if (root?.Name is not ("Defs" or "Patch"))
            return;

        // The optional gas refinery is defined inside a conditional patch.
        foreach (XmlElement def in root.GetElementsByTagName("ThingDef"))
        {
            if (root.Name == "Defs")
            {
                var sound = def["stuffProps"]?["soundImpactStuff"];
                if (sound?.InnerText is "BulletImpact_Metal" or "BulletImpact_Wood" or "BulletImpact_Ground")
                    ReplaceField(sound, "soundImpactBullet", sound.InnerText);

                if (def["defName"]?.InnerText == "PRF_GlassWall" &&
                    def["placingDraggableDimensions"] is { InnerText: "1" } placement)
                    ReplaceField(placement, "drawStyleCategory", "Walls");

                // ResourceBase provides no smelting returns. Fossils use separate biofuel refinery recipes.
                if (def["defName"]?.InnerText == "PRF_Fossil" && def.GetAttribute("ParentName") == "ResourceBase" &&
                    def["smeltable"] is { InnerText: "true" } smeltable &&
                    def["smeltProducts"] == null && def["costList"] == null &&
                    def["stuffProps"] == null && def["stuffCategories"] == null && def["destroyOnDrop"] == null)
                    smeltable.InnerText = "false";
            }

            if (def["thingClass"]?.InnerText == Assembler &&
                def["defName"]?.InnerText is "PRF_MaterialsRefinery" or "PRF_T2_Stonecutter" or "PRF_MaterialsRefinery_Gas")
                UpdateBillsTab(def["inspectorTabs"]);
        }

        if (root.Name == "Defs")
        {
            // Let the concrete variants inherit the current swatch from the factory floor base.
            foreach (XmlElement floor in root.SelectNodes("TerrainDef[@ParentName='PRF_ConcreteFloorBase']"))
                if (floor["texturePath"] is { InnerText: "Misc/Concrete" } legacy)
                    floor.RemoveChild(legacy);

            return;
        }

        foreach (XmlElement operation in root.SelectNodes("Operation[@Class='PatchOperationReplace' and value/costList/PRF_Glass]"))
        {
            var path = operation["xpath"];
            if (path?.InnerText.Trim() == "/Defs/ThingDef[@defName='StandingLamp']/costList")
                path.InnerText = "/Defs/ThingDef[defName='StandingLamp']/costList";
        }
    }

    private static void ReplaceField(XmlElement old, string name, string value)
    {
        var parent = old.ParentNode;
        if (parent[name] != null)
        {
            parent.RemoveChild(old);
            return;
        }

        var replacement = old.OwnerDocument.CreateElement(name);
        foreach (XmlAttribute attribute in old.Attributes)
            replacement.SetAttributeNode((XmlAttribute)attribute.CloneNode(true));
        replacement.InnerText = value;
        parent.ReplaceChild(replacement, old);
    }

    private static void UpdateBillsTab(XmlElement tabs)
    {
        var old = tabs?.SelectSingleNode($"li[text()='{LegacyBills}']");
        if (old == null)
            return;

        if (tabs.SelectSingleNode("li[text()='ITab_Bills' or text()='RimWorld.ITab_Bills']") == null)
            old.InnerText = "ITab_Bills";
        else
            tabs.RemoveChild(old);
    }
}
