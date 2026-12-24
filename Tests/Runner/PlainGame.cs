using System.Diagnostics;
using Microsoft.Diagnostics.Runtime;

namespace RimFactory.MachineTests;

// No test mod, no code injected into the game and no dump. Read just the running child's
// game clock and provider identity. Headless autosave waits for a GUI repaint.
internal sealed class PlainGame(RunRequest request, Migration plan, int start)
{
    public int Tick { get; private set; }
    public bool Observe(Process child)
    {
        if (DateTime.Now - child.StartTime < TimeSpan.FromSeconds(12)) return false;
        using var target = DataTarget.AttachToProcess(child.Id, suspend: false);
        if (target.ClrVersions.Length != 1) return false;
        using var runtime = target.ClrVersions[0].CreateRuntime();
        var modules = runtime.EnumerateModules().Where(m => m.Name != null).ToArray();
        // The provisional Game constructed during loading has no map and a zero clock.
        // Static field reads on this runtime can return null, so inspect the live instances.
        var loaded = new List<int>();
        var packs = new List<(int Order, string Id)>();
        foreach (var obj in runtime.Heap.EnumerateObjects())
        {
            switch (obj.Type?.Name)
            {
                case "Verse.Game" when obj.TryReadObjectField("maps", out var maps) &&
                    maps.TryReadField<int>("_size", out int count) && count == 1 &&
                    obj.TryReadObjectField("tickManager", out var clock) &&
                    clock.TryReadField<int>("ticksGameInt", out int tick) && tick >= start + 120:
                    loaded.Add(tick);
                    break;
                case "Verse.ModContentPack" when obj.TryReadField<int>("loadOrder", out int order):
                    packs.Add((order, obj.ReadStringField("packageIdInt")));
                    break;
            }
        }
        if (loaded.Count != 1) return false;
        var active = packs.OrderBy(p => p.Order).Select(p => p.Id).ToArray();
        if (!active.SequenceEqual(plan.Mods, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Unexpected mods in probe-free game: " + string.Join(",", active));
        var provider = modules.Single(m => Path.GetFileName(m.Name) == "ProjectRimFactory.dll").Name;
        if (!StringComparer.OrdinalIgnoreCase.Equals(provider, request.AssemblyPath) ||
            RunRequest.Hash(provider) != request.DllSha256 || modules.Any(m => Path.GetFileName(m.Name) == "MigrationTests.dll"))
            throw new InvalidDataException("Wrong assembly in probe-free game.");
        foreach (var pair in plan.Runtime)
        {
            string file = Path.GetFileName(pair.Key);
            string path = file == "RimWorld.exe" ? child.StartInfo.FileName : modules.Single(m => Path.GetFileName(m.Name) == file).Name;
            if (RunRequest.Hash(path) != pair.Value) throw new InvalidDataException("Wrong loaded file " + file);
        }
        Tick = loaded.Single();
        RunRequest.Write(Path.Combine(request.Profile, "clock.json"), new { child.Id, Start = start, Tick, Provider = provider,
            request.DllSha256, Mods = active, plan.Runtime });
        return true;
    }
}
