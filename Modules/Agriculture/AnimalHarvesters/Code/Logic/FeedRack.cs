using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation;

[StaticConstructorOnStartup]
internal static class FeedRack
{
    private static readonly Material Hay = MaterialPool.MatFrom("Farm/Feed", ShaderDatabase.Cutout);
    private static readonly Mesh[] Levels = new Mesh[FarmCycle.Bundles + 1];

    internal static bool IsFeed(ThingDef def) =>
        def.category == ThingCategory.Item && def.IsNutritionGivingIngestible && !def.IsCorpse;

    internal static float Fullness(Building_CompHarvester station)
    {
        // Reuse the sample across frames only while the simulation advances.
        // Paused edits may never trigger a tick or an inventory notification.
        var clock = Find.TickManager;
        int tick = clock.Paused ? -1 : clock.TicksGame;
        if (tick >= 0 && station.FeedSampleTick == tick) return station.FeedSample;
        station.FeedSample = Measure(station);
        station.FeedSampleTick = tick;
        return station.FeedSample;
    }

    private static float Measure(Building_CompHarvester station)
    {
        // Count actual food even when the storage filter or power has just changed.
        // A partial stack can be eaten in place without a storage notification.
        var area = station.OccupiedRect();
        float total = 0;
        foreach (var cell in area)
        {
            float filled = 0;
            foreach (var thing in cell.GetThingList(station.Map))
            {
                var def = thing.def;
                if (IsFeed(def))
                    filled += FarmCycle.StackFraction(thing.stackCount, def.stackLimit);
            }
            total += Math.Min(1f, filled);
        }
        return total / area.Area;
    }

    internal static void Draw(Vector3 center, Building_CompHarvester station)
    {
        int count = FarmCycle.BundleCount(Fullness(station));
        if (count == 0) return;
        var mesh = Levels[count] ??= Build(count);
        center.y += .009f;
        Graphics.DrawMesh(mesh, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one), Hay, 0);
    }

    // Read complete tufts from the 4 by 3 sheet in Modules/Agriculture/AnimalHarvesters/Graphics/Art/Scripts/Shearing.cjs.
    // Each level reuses the same positions and draws all its tufts in one call.
    private static Mesh Build(int count)
    {
        const float bottom = 93f / 139f, top = 133f / 139f;
        var vertices = new Vector3[count * 4];
        var uv = new Vector2[count * 4];
        var triangles = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            int v = i * 4, t = i * 6;
            float left = (-99 + 18 * i - 24) / 139f;
            float right = left + 48f / 139f;
            float depth = i * .0001f;
            vertices[v] = new(left, depth, bottom);
            vertices[v + 1] = new(left, depth, top);
            vertices[v + 2] = new(right, depth, top);
            vertices[v + 3] = new(right, depth, bottom);
            int column = i % 4, row = i / 4;
            float u = column / 4f, y = 1 - row / 3f;
            uv[v] = new(u, y - 1f / 3);
            uv[v + 1] = new(u, y);
            uv[v + 2] = new(u + .25f, y);
            uv[v + 3] = new(u + .25f, y - 1f / 3);
            triangles[t] = triangles[t + 3] = v;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }
        return new Mesh
        {
            name = "Feed rack",
            vertices = vertices, uv = uv, triangles = triangles,
            bounds = new Bounds(Vector3.zero, new Vector3(2, 1, 2))
        };
    }
}

[HarmonyPatch(typeof(Thing), nameof(Thing.DrawGUIOverlay))]
internal static class FeedRackOverlay
{
    // The rack already displays the food held in these storage cells.
    private static bool Prefix(Thing __instance) => Shows(__instance);

    internal static bool Shows(Thing item) =>
        item.def.stackLimit <= 1 || !FeedRack.IsFeed(item.def) ||
        item.GetSlotGroup()?.parent is not Building_CompHarvester;
}

[HarmonyPatch(typeof(Thing), nameof(Thing.Print))]
internal static class FeedRackStacks
{
    // The station is drawn below items like any machine, so the stacks would lie on its roof.
    private static bool Prefix(Thing __instance) => FeedRackOverlay.Shows(__instance);
}
