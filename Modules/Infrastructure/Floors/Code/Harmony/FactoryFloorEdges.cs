using HarmonyLib;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Hard terrain supplies a separate quad per cell. Encode its neighbors once,
// when the game rebuilds a dirty section, using the four unused color channels.
[HarmonyPatch(typeof(MapDrawLayer), "FinalizeMesh")]
internal static class FactoryFloorEdges
{
    private const byte Continuous = 0, Paint = 1, Joint = 2, Earth = 3, Sand = 4;

    private static void Prefix(MapDrawLayer __instance, Map ___map)
    {
        if (__instance is not SectionLayer_Terrain) return;
        var terrain = ___map.terrainGrid;
        foreach (var mesh in __instance.subMeshes)
        {
            int count = mesh.verts.Count;
            if (count == 0 || count % 4 != 0 || mesh.colors.Count != count || mesh.material == null ||
                mesh.material.shader != FloorShader.Value) continue;

            for (int i = 0; i < count; i += 4)
            {
                Vector3 corner = mesh.verts[i];
                var cell = new IntVec3((int)corner.x, 0, (int)corner.z);
                var floor = terrain.TerrainAt(cell);
                var west = cell + IntVec3.West;
                var east = cell + IntVec3.East;
                var sides = new Color32(
                    Contact(floor, west, ___map),
                    Contact(floor, east, ___map),
                    Contact(floor, cell + IntVec3.South, ___map),
                    Contact(floor, cell + IntVec3.North, ___map));
                // An inside corner can touch soil only diagonally. Reserve the
                // higher bits for SW, SE, NW and NE so the rim continues around it.
                sides.r |= Corner(west + IntVec3.South, ___map);
                sides.g |= Corner(east + IntVec3.South, ___map);
                sides.b |= Corner(west + IntVec3.North, ___map);
                sides.a |= Corner(east + IntVec3.North, ___map);
                for (int j = i; j < i + 4; j++) mesh.colors[j] = sides;
            }
        }
    }

    private static byte Contact(TerrainDef floor, IntVec3 neighbor, Map map)
    {
        if (!neighbor.InBounds(map)) return Continuous;
        var other = map.terrainGrid.TerrainAt(neighbor);
        if (floor == other) return Continuous;
        if (other.customShader == floor.customShader)
        {
            if (floor.designatorDropdown != other.designatorDropdown) return Joint;
            return floor.color == other.color ? Continuous : Paint;
        }
        return Ground(other);
    }

    private static byte Corner(IntVec3 neighbor, Map map)
    {
        if (!neighbor.InBounds(map)) return 0;
        return Ground(map.terrainGrid.TerrainAt(neighbor)) switch
        {
            Earth => 8,
            Sand => 16,
            _ => 0
        };
    }

    private static byte Ground(TerrainDef terrain)
    {
        if (!terrain.natural || terrain.IsWater || terrain.IsIce || terrain.IsRock) return Joint;
        return terrain.categoryType == TerrainDef.TerrainCategoryType.Sand ? Sand : Earth;
    }

    private static class FloorShader
    {
        internal static readonly Shader Value = DefDatabase<ShaderTypeDef>.GetNamed("RFE_FactoryFloor").Shader;
    }
}
