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

    internal static void Choose(string key, string id)
    {
        if (id == null) Choices.Remove(key);
        else Choices[key] = id;
        Refresh();
    }

    internal static void Save() =>
        LoadedModManager.GetMod<ProjectRimFactory_ModComponent>().GetSettings<ProjectRimFactory_ModSettings>().Write();

    // Pack of the machine, then the common pack, then the original.
    internal static SkinPack PackFor(SkinMachine machine)
    {
        string own = Choice(machine.Key);
        if (own == Original) return null;
        return Usable(own) ?? Usable(Choice(Default));

        SkinPack Usable(string id) => id == null ? null : Packs.FirstOrDefault(p => p.Id == id && p.Has(machine));
    }

    internal static void Refresh()
    {
        bool pictures = false, shaders = false;
        foreach (var machine in SkinCatalog.Machines)
        {
            var pack = PackFor(machine);
            if (Shown.TryGetValue(machine.Key, out var old) ? old == pack : pack == null) continue;
            Shown[machine.Key] = pack;
            pictures |= ApplyTextures(machine, pack);
            shaders |= ApplyShaders(machine, pack);
        }
        if (shaders) SkinShaders.Reload();
        if (!pictures || Current.ProgramState != ProgramState.Playing) return;
        // Printed buildings hold either their own material or the one of the atlas.
        foreach (var map in Find.Maps)
            map.mapDrawer.WholeMapChanged((ulong)MapMeshFlagDefOf.Things | (ulong)MapMeshFlagDefOf.Buildings);
    }

    private static bool ApplyTextures(SkinMachine machine, SkinPack pack)
    {
        // Without a usable body the other pictures would not match the machine.
        if (pack != null && !BodyFits(machine, pack)) pack = null;
        foreach (string path in machine.Textures)
        {
            var texture = ContentFinder<Texture2D>.Get(path);
            bool side = Array.IndexOf(machine.Body, path) >= 0;
            if (pack?.Texture(machine, path) != null && (side || Fits(machine, pack, path))) SkinTextures.Replace(texture, pack.Texture(machine, path));
            else SkinTextures.Restore(texture);
        }
        return true;
    }

    // A pack may leave the body as it is and change only screens or moving parts.
    private static bool BodyFits(SkinMachine machine, SkinPack pack)
    {
        var missing = machine.Body.Where(t => pack.Texture(machine, t) == null).ToArray();
        if (missing.Length == machine.Body.Length) return true;
        if (missing.Length == 0) return machine.Body.All(t => Fits(machine, pack, t));
        Report(pack, machine, $"not used, the body has no picture for {string.Join(", ", missing)}");
        return false;
    }

    private static bool Fits(SkinMachine machine, SkinPack pack, string path)
    {
        string problem = SkinTextures.Problem(ContentFinder<Texture2D>.Get(path), pack.Texture(machine, path));
        if (problem != null) Report(pack, machine, $"{path} is not used, {problem}");
        return problem == null;
    }

    private static bool ApplyShaders(SkinMachine machine, SkinPack pack)
    {
        bool changed = false;
        foreach (string name in machine.Shaders)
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

    private static void Report(SkinPack pack, SkinMachine machine, string text) =>
        Log.Warning($"[RimFactory] Pack \"{pack.Name}\", {machine.Label}: {text}");
}
