using System.Diagnostics;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

public sealed partial class CompatibilityProbe
{
    private static readonly string[] Cargo = ["Steel", "Gold", "Silver", "WoodLog"];
    private static void View(bool on) => AccessTools.TypeByName("IsoRim.View3D")?.GetField("Active").SetValue(null, on);

    private SectionLayer Things(IntVec3 cell) => map.mapDrawer.SectionAt(cell).GetLayer(typeof(SectionLayer_ThingsGeneral));

    private int Vertices(IntVec3 cell)
    {
        var layer = Things(cell);
        layer.Regenerate();
        return layer.subMeshes.Where(m => m.finalized && !m.disabled).Sum(m => m.mesh.vertexCount);
    }

    private Building_Storage Store(string name, int x, int z)
    {
        var store = (Building_Storage)Place(name, x, z);
        store.PostMapInit();
        foreach (var cargo in Cargo) store.GetStoreSettings().filter.SetAllow(ThingDef.Named(cargo), true);
        return store;
    }

    private void Fill(Building_Storage store, int stacks)
    {
        var receive = store.GetType().GetMethod("HandleNewItem");
        int Count() => store.OccupiedRect().Cells.Sum(c => c.GetThingList(map).Count(t => t.def.category == ThingCategory.Item));
        for (int count = Count(); count < stacks; count++)
        {
            var item = ThingMaker.MakeThing(ThingDef.Named(Cargo[count % Cargo.Length]));
            item.stackCount = item.def.stackLimit;
            GenSpawn.Spawn(item, receive == null ? store.Position : store.Position + new IntVec3(0, 0, -6), map);
            receive?.Invoke(store, [item]);
        }
        Check(Count() == stacks, $"{store.def.defName} holds {Count()} of {stacks} stacks");
    }

    private void IsoRimStorage()
    {
        bool addon = AccessTools.TypeByName("IsoRim.View3D") != null;
        var print = AccessTools.DeclaredMethod(typeof(SectionLayer_ThingsGeneral), "TakePrintFrom");
        Patch Ours() => Harmony.GetPatchInfo(print)?.Prefixes.FirstOrDefault(p => p.PatchMethod.DeclaringType?.Name == "Patch_IsoRim_StoredItems");
        Report($"IsoRim={addon} prefixes={string.Join(",", Harmony.GetPatchInfo(print)?.Prefixes.Select(p => p.owner) ?? [])}");
        bool correct = Expect(addon == (Ours() != null), "compatibility patch is installed only with IsoRim");

        var shelf = Store("Shelf", 0, 20);
        foreach (var (name, x, stacks) in new[] { ("PRF_DigitalStorageUnit_I", 0, 700), ("PRF_SteelCrate_II", 20, 48), ("PRF_WoodCrate_II", -20, 12) })
        {
            var store = Store(name, x, 0);
            Fill(store, 4);
            Both(store.Position); // the first rebuild also loads the art
            var few = Both(store.Position);
            Fill(store, stacks);
            var full = Both(store.Position);
            correct &= Expect(few == full, $"{name} shows no contents: {few} vertices with 4 stacks, {full} with {stacks} (3D, 2D)");
        }
        Both(shelf.Position);
        var empty = Both(shelf.Position);
        Fill(shelf, 3);
        var stocked = Both(shelf.Position);
        correct &= Expect(stocked.Solid > empty.Solid && stocked.Flat > empty.Flat, $"an ordinary shelf still shows its contents: {empty} vertices, then {stocked}");

        var unit = map.Center;
        Report($"regenerate with 700 stacks: {Time(unit):F2} ms");
        if (Ours() is { } patch)
        {
            var harmony = new Harmony("local.compatprobe");
            harmony.Unpatch(print, patch.PatchMethod);
            Report($"control without the patch: {Both(unit)} vertices, {Time(unit):F2} ms");
            harmony.Patch(print, prefix: new HarmonyMethod(patch.PatchMethod) { priority = Priority.First });
        }
        Check(correct, "closed storage hides its contents and open storage shows them");
    }

    private (int Solid, int Flat) Both(IntVec3 cell)
    {
        View(true);
        int solid = Vertices(cell);
        View(false);
        int flat = Vertices(cell);
        View(true);
        return (solid, flat);
    }

    private double Time(IntVec3 cell)
    {
        var layer = Things(cell);
        layer.Regenerate();
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 20; i++) layer.Regenerate();
        return watch.Elapsed.TotalMilliseconds / 20;
    }

    private static bool Expect(bool valid, string description)
    {
        Report($"{valid}: {description}");
        return valid;
    }
}
