using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// The game finds alerts by itself. One alert covers every storage unit that waits or unloads.
public sealed class Alert_StorageClearing : Alert
{
    private readonly List<Thing> storages = [];
    private int stacks, next;
    private bool waiting;

    public Alert_StorageClearing() => defaultPriority = AlertPriority.Medium;

    public override AlertReport GetReport()
    {
        storages.Clear();
        stacks = 0;
        waiting = false;
        var maps = Find.Maps;
        for (int i = 0; i < maps.Count; i++)
        {
            var clearings = StorageClearings.On(maps[i])?.Storages;
            for (int j = 0; j < (clearings?.Count ?? 0); j++)
            {
                if (!clearings[j].Holds) continue;
                storages.Add(clearings[j].Building);
                stacks += clearings[j].Left;
                waiting |= clearings[j].Mode == ClearingMode.Wait;
            }
        }
        return AlertReport.CulpritsAre(storages);
    }

    public override string GetLabel() =>
        (waiting ? "RFE_Clearing_Alert" : "RFE_Clearing_AlertUnload").Translate(ClearingText.Number(stacks));

    public override TaggedString GetExplanation()
    {
        var text = new StringBuilder("RFE_Clearing_AlertDesc".Translate()).AppendLine();
        foreach (var storage in storages)
            text.AppendLine().Append("  - ").Append(((IClearableStorage)storage).RenamableLabel).Append(": ")
                .Append(ClearingText.Number(((IClearableStorage)storage).Clearing.Left));
        return text.ToString();
    }

    protected override void OnClick()
    {
        GetReport();
        if (storages.Count == 0) return;
        next += Event.current.button == 1 ? -1 : 1;
        var storage = storages[GenMath.PositiveMod(next - 1, storages.Count)];
        CameraJumper.TryJump(storage);
        ClearingCard.Show(((IClearableStorage)storage).Clearing, pin: true);
    }
}
