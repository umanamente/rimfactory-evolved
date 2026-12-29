using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

[StaticConstructorOnStartup]
internal static class SkinManager
{
    // A choice for one machine that keeps the original look although another pack is the default.
    internal const string Original = "original";
    internal const string Default = "*";
    internal static readonly List<SkinPack> Packs = SkinPack.FindAll();
    private static readonly Dictionary<string, SkinPack> Shown = new();

    static SkinManager()
    {
        // The atlases are complete by then. They must keep the original pictures.
        if (Packs.Count > 0) LongEventHandler.ExecuteWhenFinished(Refresh);
    }

    private static Dictionary<string, string> Choices => ProjectRimFactory_ModSettings.MachineLooks;

    internal static string Choice(string key) => Choices.TryGetValue(key, out var id) ? id : null;

    internal static int OwnChoices => Choices.Count(c => c.Key != Default);

    internal static void ForgetOwnChoices()
    {
        Choices.RemoveAll(c => c.Key != Default);
        LongEventHandler.QueueLongEvent(Refresh, "LoadingLongEvent", false, null);
    }

    internal static void Choose(string key, string id)
    {
        if (Choice(key) == id) return;
        if (id == null) Choices.Remove(key);
        else Choices[key] = id;
        // A pack for every machine takes several seconds. Tell the player that the game is busy.
        if (key == Default) LongEventHandler.QueueLongEvent(Refresh, "LoadingLongEvent", false, null);
        else Refresh();
    }

    internal static void Save() =>
        LoadedModManager.GetMod<ProjectRimFactory_ModComponent>().GetSettings<ProjectRimFactory_ModSettings>().Write();

    // Pack of the machine, then the common pack, then the original.
    internal static SkinPack PackFor(MachineLookDef machine)
    {
        string own = Choice(machine.defName);
        if (own == Original) return null;
        return Active(own, machine) ?? CommonPackFor(machine);
    }

    internal static SkinPack CommonPackFor(MachineLookDef machine) => Active(Choice(Default), machine);

    private static SkinPack Active(string id, MachineLookDef machine) =>
        id == null ? null : Packs.FirstOrDefault(p => p.Id == id && p.Has(machine));

    internal static void Refresh()
    {
        bool pictures = false, shaders = false;
        foreach (var machine in SkinCatalog.Machines)
        {
            var pack = PackFor(machine);
            if (Shown.TryGetValue(machine.defName, out var old) ? old == pack : pack == null) continue;
            Shown[machine.defName] = pack;
            Faulty.Remove(machine.defName);
            pictures |= ApplyTextures(machine, pack);
            shaders |= ApplyShaders(machine, pack);
            pictures |= SkinLayers.Apply(machine, pack);
        }
        if (shaders) SkinShaders.Reload();
        if (!pictures || Current.ProgramState != ProgramState.Playing) return;
        // Printed buildings hold either their own material or the one of the atlas.
        foreach (var map in Find.Maps)
            map.mapDrawer.WholeMapChanged((ulong)MapMeshFlagDefOf.Things | (ulong)MapMeshFlagDefOf.Buildings);
    }

    private static readonly Dictionary<(SkinPack, MachineLookDef), int> Stamps = new();

    // Shows the pictures that the author of a local pack has saved since the last call. True if there are any.
    internal static bool Watch()
    {
        bool changed = false;
        foreach (var pack in Packs.Where(p => p.Local))
            foreach (var machine in SkinCatalog.Machines)
            {
                int stamp = pack.Stamp(machine);
                bool known = Stamps.TryGetValue((pack, machine), out int old);
                Stamps[(pack, machine)] = stamp;
                if (!known || old == stamp) continue;
                changed = true;
                // A pack that no longer has the machine is still found here, and the refresh restores the original.
                if (Shown.TryGetValue(machine.defName, out var shown) && shown == pack && PackFor(machine) == pack)
                    Shown.Remove(machine.defName);
            }
        if (changed) Refresh();
        return changed;
    }

    private static bool ApplyTextures(MachineLookDef machine, SkinPack pack)
    {
        foreach (var set in LookSides.Sets(machine.textures))
        {
            var textures = set.Select(path => (Path: path, Texture: ContentFinder<Texture2D>.Get(path))).ToArray();
            try
            {
                if (Usable(machine, pack, set))
                {
                    foreach (var (path, texture) in textures) SkinTextures.Replace(texture, pack.Texture(machine, path));
                    continue;
                }
            }
            // A damaged file, or one that the drawing program is still writing.
            catch (Exception e) { Report(pack, machine, $"{set[0]} is not used, {e.Message}"); }
            foreach (var (_, texture) in textures) SkinTextures.Restore(texture);
        }
        return machine.textures.Count > 0;
    }

    private static bool Usable(MachineLookDef machine, SkinPack pack, string[] set)
    {
        if (pack == null) return false;
        var missing = set.Where(t => pack.Texture(machine, t) == null).ToArray();
        if (missing.Length == set.Length) return false;
        if (missing.Length == 0) return set.All(t => Fits(machine, pack, t));
        Report(pack, machine, $"{set.Except(missing).First()} is not used, there is no picture for {string.Join(", ", missing)}");
        return false;
    }

    private static bool Fits(MachineLookDef machine, SkinPack pack, string path)
    {
        string problem = SkinTextures.Problem(ContentFinder<Texture2D>.Get(path), pack.Texture(machine, path));
        if (problem != null) Report(pack, machine, $"{path} is not used, {problem}");
        return problem == null;
    }

    private static bool ApplyShaders(MachineLookDef machine, SkinPack pack)
    {
        bool changed = false;
        foreach (string name in machine.shaders)
        {
            var def = DefDatabase<ShaderDef>.GetNamed(name);
            string file = pack?.Shader(machine, name);
            if (file != null && SkinShaders.Problem(def, file) is { } problem)
            {
                Report(pack, machine, $"{name} is not used, {problem}");
                file = null;
            }
            changed |= file != null ? SkinShaders.Replace(def, file) : SkinShaders.Restore(def);
        }
        return changed;
    }

    // Looks with a file that was not used. The window marks them.
    internal static readonly HashSet<string> Faulty = new();

    internal static void Report(SkinPack pack, MachineLookDef machine, string text)
    {
        Faulty.Add(machine.defName);
        Log.Warning($"[RimFactory] Pack \"{pack.Name}\", {machine.defName}: {text}");
    }
}
