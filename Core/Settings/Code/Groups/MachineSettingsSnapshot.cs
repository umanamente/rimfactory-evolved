using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common.Output;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Industry;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Storage.UI.Ports;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal enum SettingsSection { Bills, Production, Filters, Routing, Links, Specialized, Display }

internal sealed record SettingsPart(SettingsSection Section, Func<Building, bool> Supports, Func<Building, bool> Apply);

internal sealed class MachineSettingsSnapshot
{
    internal readonly string Label;
    internal readonly ThingDef Type;
    internal readonly Map Map;
    internal readonly List<SettingsPart> Parts = [];
    internal List<Bill> Bills;
    internal IEnumerable<SettingsSection> Sections => Parts.Select(p => p.Section)
        .Concat(Bills != null ? [SettingsSection.Bills] : Array.Empty<SettingsSection>()).Distinct().OrderBy(s => s);

    internal static bool Supports(Building machine) =>
        // A storage frame already has the same native filter clipboard as its blueprint.
        machine is not Frame { DrawStorageTab: true } &&
        !(machine is Frame && machine.TryGetComp<CompConstructionSettings>() != null) &&
        (machine.GetType().Assembly == typeof(MachineSettingsSnapshot).Assembly ||
            machine.def.modContentPack?.PackageId == "umanamente.rimfactoryevolved") &&
        (machine is Building_WorkTable or IProductionSettingsUser or IProductLimitation or IStoreSettingsParent or
            Building_DroneStation or Building_BeltSplitter or IPickupSettings or ISlaughterhouse or
            Building_RecipeHolder or Building_AtomicReconstructor or Building_PaperclipDuplicator ||
         machine.GetComp<CompPowerWorkSetting>() != null || machine.GetComp<CompOutputAdjustable>() != null ||
         machine.GetComp<CompStorageDisplay>() != null || machine.GetComp<CompSignalCallout>() != null);

    internal MachineSettingsSnapshot(Building source)
    {
        var bench = BenchOf(source);
        Label = source.LabelCap.ToString();
        if (source is Building_AutoMachineTool && bench != null) Label += " — " + bench.LabelCap;
        Type = source.def;
        Map = source.Map;
        if (bench != null) Bills = bench.BillStack.Bills.Select(BillConfiguration.Snapshot).ToList();
        CaptureProduction(source);
        CaptureFilters(source);
        CaptureRouting(source);
        CaptureSpecialized(source);
        CaptureDisplay(source);
    }

    private void Add<T>(SettingsSection section, Action<T> apply) where T : class =>
        Parts.Add(new(section, building => building is T, building => { apply((T)(object)building); return true; }));

    private void AddComp<T>(SettingsSection section, Action<T> apply) where T : ThingComp =>
        Parts.Add(new(section, building => building.GetComp<T>() != null,
            building => { apply(building.GetComp<T>()); return true; }));

    private void CaptureProduction(Building source)
    {
        if (source is IProductionSettingsUser production)
        {
            bool filters = production.ObeysStorageFilters;
            bool entire = source is PRF_Building { KeepAtOutput: true } machine
                ? machine.ConfiguredStockpileOutput : production.OutputToEntireStockpile;
            Add<IProductionSettingsUser>(SettingsSection.Production, target =>
            {
                if ((target.SettingsOptions & PRFBSetting.optionObeysStorageFilters) != 0) target.ObeysStorageFilters = filters;
                if ((target.SettingsOptions & PRFBSetting.optionOutputToEntireStockpie) != 0) target.OutputToEntireStockpile = entire;
            });
        }
        if (source is IPRF_Building prf)
        {
            bool forbid = prf.ForbidOnPlacingDefault;
            bool hold = source is PRF_Building { KeepAtOutput: true };
            Add<IPRF_Building>(SettingsSection.Routing, target =>
            {
                target.ForbidOnPlacingDefault = forbid;
                if (target is PRF_Building device) device.KeepAtOutput = hold;
            });
        }
        if (source is Building_ProgrammableAssembler assembler)
        {
            bool allow = assembler.SettingsAllowForbidden;
            Add<Building_ProgrammableAssembler>(SettingsSection.Production, target => target.SettingsAllowForbidden = allow);
        }
        if (source is IProductLimitation { ProductLimitationDisable: false } limit)
        {
            bool enabled = limit.ProductLimitation, stacks = limit.CountStacks;
            int count = limit.ProductLimitCount;
            var destination = limit.TargetSlotGroup;
            Add<IProductLimitation>(SettingsSection.Production, target =>
            {
                if (target.ProductLimitationDisable) return;
                target.ProductLimitCount = count;
                target.ProductLimitation = enabled;
                target.CountStacks = stacks;
            });
            Parts.Add(new(SettingsSection.Links, b => b is IProductLimitation { ProductLimitationDisable: false }, b =>
            {
                if (destination != null && (b.Map != Map || !b.Map.haulDestinationManager.AllGroups.Contains(destination))) return false;
                ((IProductLimitation)b).TargetSlotGroup = destination;
                return true;
            }));
        }
        if (source.GetComp<CompPowerWorkSetting>() is { } power)
        {
            float speed = power.SupplyPowerForSpeed, range = power.SupplyPowerForRange;
            var shape = power.RangeShape.GetType();
            int relative = (power.RangeTypeRot.AsInt - source.Rotation.AsInt + 4) & 3;
            bool speedSetting = power.SpeedSetting, rangeSetting = power.RangeSetting;
            AddComp<CompPowerWorkSetting>(SettingsSection.Production, target =>
            {
                if (speedSetting && target.SpeedSetting) target.SupplyPowerForSpeed = Mathf.Clamp(speed, 0, target.MaxPowerForSpeed);
                if (rangeSetting && target.RangeSetting)
                {
                    if (target.Props.allowManualRangeTypeChange && target.rangeTypes.Any(t => t.GetType() == shape))
                        target.rangeCells = (IRangeCells)Activator.CreateInstance(shape);
                    target.RangeTypeRot = new Rot4((target.parent.Rotation.AsInt + relative) & 3);
                    target.SupplyPowerForRange = Mathf.Clamp(range, 0, target.MaxPowerForRange);
                }
            });
        }
    }

    private static StorageSettings Store(Building b) => b is Building_StorageUnitIOBase port
        ? port.SettingsForCopy : (b as IStoreSettingsParent)?.GetStoreSettings();

    private void CaptureFilters(Building source)
    {
        if (Store(source) is { } store)
        {
            var saved = new StorageSettings();
            saved.CopyFrom(store);
            Parts.Add(new(SettingsSection.Filters, b => Store(b) != null, b => { Store(b).CopyFrom(saved); return true; }));
        }
        if (source is IPickupSettings pickup)
        {
            var values = (pickup.AllowGroundPickup, pickup.AllowStockpilePickup, pickup.AllowStoragePickup,
                pickup.AllowForbiddenPickup, pickup.AllowBeltPickup);
            Add<IPickupSettings>(SettingsSection.Filters, target =>
                (target.AllowGroundPickup, target.AllowStockpilePickup, target.AllowStoragePickup,
                target.AllowForbiddenPickup, target.AllowBeltPickup) = values);
        }
        if (source is Building_MassStorageUnitPowered { PortPanelAccess: { } access })
            Add<Building_MassStorageUnitPowered>(SettingsSection.Filters, target => target.PortPanelAccess = access);
        if (source is Building_ColdStoragePowered { PortPanelAccess: { } coldAccess })
            Add<Building_ColdStoragePowered>(SettingsSection.Filters, target => target.PortPanelAccess = coldAccess);
    }

    private void CaptureRouting(Building source)
    {
        if (source.GetComp<CompOutputAdjustable>() is { OutputCells.Count: > 0 } output)
        {
            var edge = OutputSite.EdgeOf(output, output.CurrentCell, OutputSite.Turns(output));
            Parts.Add(new(SettingsSection.Routing, b => b.GetComp<CompOutputAdjustable>() is { OutputCells.Count: > 0 }, b =>
            {
                var target = b.GetComp<CompOutputAdjustable>();
                int index = -1;
                double best = double.MaxValue;
                for (int i = 0; i < target.OutputCells.Count; i++)
                {
                    var candidate = OutputSite.EdgeOf(target, target.OutputCells[i], OutputSite.Turns(target));
                    if (candidate.X != edge.X || candidate.Y != edge.Y || !target.OutputCells[i].InBounds(b.Map)) continue;
                    double distance = Math.Abs(candidate.Offset - edge.Offset);
                    if (distance < best) { best = distance; index = i; }
                }
                if (index < 0) return false;
                target.SetOutput(index);
                return true;
            }));
        }
        if (source.GetComp<CompChunkHauling>() is { } hauling)
        {
            bool mark = hauling.Enabled;
            AddComp<CompChunkHauling>(SettingsSection.Routing, target => target.Enabled = mark);
        }
        if (source is Building_StorageUnitIOBase port)
        {
            var options = port.Options;
            var store = port.Destination;
            Add<Building_StorageUnitIOBase>(SettingsSection.Routing, p =>
            {
                p.ConfigurePort(p.BoundStorageUnit, options);
                p.RefreshPort();
            });
            Parts.Add(new(SettingsSection.Links, b => b is Building_StorageUnitIOBase, b =>
            {
                var p = (Building_StorageUnitIOBase)b;
                if (store != null && (!PortConstruction.Available(store, b.Map) || !PortEndpoint.For(p).Accepts(store)))
                    return false;
                p.ConfigureDestination(store, p.Options);
                p.RefreshPort();
                return true;
            }));
        }
        if (source is Building_ItemPuller arm)
        {
            var rule = arm.Rule;
            bool forbid = arm.ExtractForbidden;
            int offset = (arm.DeliverySide.AsInt - arm.IntakeSide.AsInt + 4) & 3;
            Add<Building_ItemPuller>(SettingsSection.Routing, target =>
            {
                target.Rule = rule;
                target.ExtractForbidden = forbid;
                if (target.IsArm) target.SetRoute(target.IntakeSide, new Rot4((target.IntakeSide.AsInt + offset) & 3));
            });
        }
        if (source is Building_BeltSplitter splitter)
        {
            var rules = splitter.OutputLinks.Select(pair => ((pair.Key.AsInt - source.Rotation.AsInt + 4) & 3,
                pair.Value.Active, pair.Value.Priority, FilterSnapshot(pair.Value.Filter))).ToList();
            Add<Building_BeltSplitter>(SettingsSection.Routing, target =>
            {
                foreach (var existing in target.OutputLinks.Values) existing.Active = false;
                foreach (var (side, active, priority, filter) in rules)
                {
                    var direction = new Rot4((target.Rotation.AsInt + side) & 3);
                    var output = target.EnsureOutputLink(direction);
                    output.Priority = priority;
                    output.Filter.CopyAllowancesFrom(filter);
                    output.Active = active;
                }
            });
        }
        else if (source is Building_BeltConveyor belt)
        {
            bool endOfLine = belt.IsEndOfLine;
            BeltBatch? batch = belt.SupportsBatch ? belt.Batch : null;
            Add<Building_BeltConveyor>(SettingsSection.Routing, target =>
            {
                target.IsEndOfLine = endOfLine;
                if (batch is { } rule && target.SupportsBatch) target.Batch = rule;
            });
        }
    }

    private static ThingFilter FilterSnapshot(ThingFilter filter)
    {
        var snapshot = new ThingFilter();
        snapshot.CopyAllowancesFrom(filter);
        return snapshot;
    }

    private void CaptureSpecialized(Building source)
    {
        if (source is Building_DroneStation drone)
        {
            var work = new Dictionary<WorkTypeDef, bool>(drone.GetWorkSettings);
            var area = drone.DroneAllowedArea;
            Add<Building_DroneStation>(SettingsSection.Specialized, target =>
            {
                foreach (var type in target.GetWorkSettings.Keys.ToList())
                    if (work.TryGetValue(type, out bool allowed)) target.GetWorkSettings[type] = allowed;
            });
            Parts.Add(new(SettingsSection.Links, b => b is Building_DroneStation, b =>
            {
                if (area != null && (b.Map != Map || !b.Map.areaManager.AllAreas.Contains(area))) return false;
                ((Building_DroneStation)b).DroneAllowedArea = area;
                return true;
            }));
        }
        if (source is ISlaughterhouse animals)
        {
            var saved = animals.Settings.ToDictionary(pair => pair.Key, pair => pair.Value.Snapshot());
            bool colony = animals.UseColonyRules;
            Add<ISlaughterhouse>(SettingsSection.Specialized, target =>
            {
                target.UseColonyRules = colony;
                target.Settings.Clear();
                foreach (var pair in saved) target.Settings[pair.Key] = pair.Value.Snapshot();
            });
        }
        if (source is Building_RecipeHolder holder)
        {
            var queued = holder.QueuedRecipes?.ToList() ?? [];
            Add<Building_RecipeHolder>(SettingsSection.Specialized, target =>
            {
                var available = target.LearnableRecipes.ToHashSet();
                target.QueuedRecipes = queued.Where(available.Contains).ToList();
            });
        }
        if (source is Building_AtomicReconstructor reconstructor)
        {
            int speed = reconstructor.speedFactor;
            var product = reconstructor.ThingToGenerate;
            Add<Building_AtomicReconstructor>(SettingsSection.Production, target => target.speedFactor = speed);
            Parts.Add(new(SettingsSection.Specialized, b => b is Building_AtomicReconstructor, b =>
            {
                var target = (Building_AtomicReconstructor)b;
                if (target.ThingToGenerate == product) return true;
                if (target.HasActiveProduction) return false;
                target.ThingToGenerate = product;
                return true;
            }));
        }
        if (source is Building_PaperclipDuplicator duplicator)
        {
            var storage = duplicator.BoundStorageUnit;
            Parts.Add(new(SettingsSection.Links, b => b is Building_PaperclipDuplicator, b =>
            {
                if (storage != null && storage.Map != b.Map) return false;
                ((Building_PaperclipDuplicator)b).BoundStorageUnit = storage;
                return true;
            }));
        }
    }

    private void CaptureDisplay(Building source)
    {
        if (source.GetComp<CompStorageDisplay>() is { } display)
        {
            var appearance = display.Appearance.Snapshot();
            Parts.Add(new(SettingsSection.Display, b => b.GetComp<CompStorageDisplay>()?.Appearance.Kind == appearance.Kind,
                b => b.GetComp<CompStorageDisplay>().Appearance.CopyFrom(appearance)));
        }
        if (source.GetComp<CompSignalCallout>() is { } signal)
        {
            bool muted = signal.Muted, extra = signal.ExtraCallout;
            var overrides = SignalPolicy.Rules(signal.Group).ToDictionary(r => r.Issue, r => signal.Override(r.Issue));
            AddComp<CompSignalCallout>(SettingsSection.Display, target =>
            {
                target.Muted = muted;
                target.ExtraCallout = extra;
                foreach (var rule in SignalPolicy.Rules(target.Group))
                    if (overrides.TryGetValue(rule.Issue, out var mode)) target.SetMode(rule.Issue, mode);
            });
        }
    }

    internal void Restrict(HashSet<SettingsSection> sections)
    {
        Parts.RemoveAll(p => !sections.Contains(p.Section));
        if (!sections.Contains(SettingsSection.Bills)) Bills = null;
    }

    internal static Building_WorkTable BenchOf(Building source) => source switch
    {
        Building_AutoMachineTool tool => tool.SettingsBench,
        Building_WorkTable table => table,
        _ => null
    };

    private static bool BusySal(Building target, Building_WorkTable bench)
    {
        var tool = target as Building_AutoMachineTool;
        if (tool == null && bench.InteractionCell.InBounds(bench.Map))
            tool = bench.InteractionCell.GetFirstThing<Building_AutoMachineTool>(bench.Map);
        return tool != null && tool.IsTarget(bench) && tool.SettingsBenchBusy;
    }

    internal bool CanApply(Building target, HashSet<SettingsSection> sections) =>
        (sections.Contains(SettingsSection.Bills) && Bills != null && BenchOf(target) != null) ||
        Parts.Any(p => sections.Contains(p.Section) && p.Supports(target));

    internal int Apply(Building target, HashSet<SettingsSection> sections, bool append, HashSet<MachineGroup> touched,
        HashSet<Building_WorkTable> touchedBenches = null)
    {
        int skipped = 0;
        foreach (var part in Parts.Where(p => sections.Contains(p.Section)))
            if (!part.Supports(target) || !part.Apply(target)) skipped++;
        if (sections.Contains(SettingsSection.Bills) && Bills != null)
        {
            var bench = BenchOf(target);
            if (bench == null || !bench.Spawned || bench.Faction != Faction.OfPlayer || !append && BusySal(target, bench)) return skipped + 1;
            if (touchedBenches != null && !touchedBenches.Add(bench)) return skipped;
            var assembler = bench as Building_ProgrammableAssembler;
            var manager = assembler == null ? null : MachineGroups.For(assembler);
            var group = manager?.Of(assembler);
            if (group != null && !touched.Add(group)) return skipped;
            var valid = Bills.Where(b => BillConfiguration.RecipeAvailable(bench, b) || group != null &&
                (Type == bench.def || group.Members.Any(member => BillConfiguration.RecipeAvailable(member.Machine, b)))).ToList();
            int available = append ? BillStack.MaxCount - bench.BillStack.Count : BillStack.MaxCount;
            skipped += Bills.Count - Math.Min(valid.Count, available);
            if (Bills.Count > 0 && valid.Count == 0) return skipped;
            if (!append && bench.BillStack.Count == valid.Count && bench.BillStack.Bills.Zip(valid).All(pair =>
                    BillConfiguration.Same(pair.First, pair.Second, true))) return skipped;
            var replacement = valid.Take(Math.Max(0, available)).Select(bill => BillConfiguration.ForMachine(bill, bench, Map)).ToList();
            assembler?.PreserveWorkBill();
            if (!append)
            {
                if (assembler == null)
                    foreach (var bill in bench.BillStack.Bills.ToList()) bench.BillStack.Delete(bill);
                else
                {
                    foreach (var bill in bench.BillStack.Bills) bill.deleted = true;
                    bench.BillStack.Bills.Clear();
                }
            }
            foreach (var bill in replacement)
                if (assembler == null) bench.BillStack.AddBill(bill);
                else bench.BillStack.Bills.Add(bill);
            if (assembler != null) manager?.SyncFrom(assembler);
        }
        return skipped;
    }
}
