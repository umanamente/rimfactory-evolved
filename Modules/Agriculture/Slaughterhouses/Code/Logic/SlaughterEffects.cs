using System;
using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace ProjectRimFactory.AnimalStation;

[Flags]
internal enum SlaughterEffect
{
    None = 0, Blast = 1, Gas = 2, Drops = 4, Splits = 8, NoBody = 16,
    ChanceBlast = 32, Unknown = 64
}

// Predict the window animation and warnings independently of the actual kill.
// Never call a death worker or roll a mod's drop chance to preview its result.
internal static class SlaughterEffects
{
    private const string Vef = "VEF.AnimalBehaviours.";
    private static readonly Dictionary<Type, bool> DeathHooks = new();

    private static bool HasCustomDeathHook(Type type)
    {
        if (type.Assembly == typeof(Pawn).Assembly) return false;
        if (DeathHooks.TryGetValue(type, out bool custom)) return custom;
        foreach (var method in type.GetMethods())
            if (method.Name is "Notify_PawnKilled" or "Notify_PawnDied" &&
                method.DeclaringType.Assembly != typeof(Pawn).Assembly)
                return DeathHooks[type] = true;
        return DeathHooks[type] = false;
    }

    private static SlaughterEffect Worker(DeathActionWorker worker)
    {
        var type = worker?.GetType();
        if (type == null || type == typeof(DeathActionWorker_Simple)) return SlaughterEffect.None;
        if (type == typeof(DeathActionWorker_BigExplosion) || type == typeof(DeathActionWorker_SmallExplosion))
            return SlaughterEffect.Blast;
        if (type == typeof(DeathActionWorker_ToxCloud)) return SlaughterEffect.Gas;
        return ModWorker(type.FullName, worker.props);
    }

    // Optional integrations must not require a mod assembly to be installed.
    internal static SlaughterEffect ModWorker(string name, object props)
    {
        switch (name)
        {
            case Vef + "DeathActionWorker_ConfigurableExplosion":
                return SlaughterEffect.Blast;
            case Vef + "DeathActionWorker_SpawnItemsAndFilth":
                if (props?.GetType().GetField("doExplosion")?.GetValue(props) is not bool explode ||
                    props.GetType().GetField("dropChance")?.GetValue(props) is not float chance)
                    return SlaughterEffect.Unknown;
                if (chance <= 0) return SlaughterEffect.None;
                if (!explode) return SlaughterEffect.Drops;
                return SlaughterEffect.Drops | (chance >= 1 ? SlaughterEffect.Blast : SlaughterEffect.ChanceBlast);
            case Vef + "DeathActionWorker_DropOnDeath":
                return SlaughterEffect.Drops;
            case Vef + "DeathActionWorker_DivideAndCreateFilth":
                return SlaughterEffect.Splits | SlaughterEffect.NoBody;
            case Vef + "DeathActionWorker_VanishInsect":
                return SlaughterEffect.NoBody;
            default:
                return SlaughterEffect.Unknown;
        }
    }

    internal static SlaughterEffect Predict(Pawn pawn)
    {
        var effects = Worker(pawn.RaceProps.DeathActionWorker);
        foreach (var condition in pawn.health.hediffSet.hediffs)
        {
            if (HasCustomDeathHook(condition.GetType())) effects |= SlaughterEffect.Unknown;
            if (condition is not HediffWithComps { comps: { } comps }) continue;
            foreach (var comp in comps)
            {
                if (comp is HediffComp_ExplodeOnDeath death)
                {
                    effects |= SlaughterEffect.Blast;
                    if (death.Props.destroyBody) effects |= SlaughterEffect.NoBody;
                }
                else if (comp.GetType().FullName == Vef + "HediffComp_Exploder")
                    effects |= SlaughterEffect.Blast;
                else if (HasCustomDeathHook(comp.GetType()))
                    effects |= SlaughterEffect.Unknown;
            }
        }
        return effects;
    }
}

// Keep mixed effects (loot, splitting, corpse removal) in their original workers.
// Only route explosions caused by this animal or its corpse during Pawn.Kill.
[HarmonyPatch(typeof(GenExplosion), nameof(GenExplosion.DoExplosion))]
internal sealed class SlaughterChamber
{
    [ThreadStatic] private static SlaughterChamber active;
    private readonly Pawn animal;
    private readonly Map map;
    private readonly IntVec3 center;
    private readonly Building_Slaughterhouse station;
    private readonly bool armored;
    private bool exploded;

    private SlaughterChamber(Building_Slaughterhouse station, Pawn animal)
    {
        this.station = station;
        this.animal = animal;
        map = station.Map;
        center = station.Position;
        armored = station is Building_ArmoredSlaughterhouse;
    }

    internal static bool Kill(Building_Slaughterhouse station, Pawn animal)
    {
        var previous = active;
        var chamber = new SlaughterChamber(station, animal);
        active = chamber;
        try { animal.Kill(new DamageInfo(DamageDefOf.ExecutionCut, 0)); }
        finally { active = previous; }
        return chamber.exploded;
    }

    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    private static bool Route(ref IntVec3 center, Map map, DamageDef damType, Thing instigator)
    {
        var chamber = active;
        if (chamber == null || map != chamber.map) return true;
        if (instigator != chamber.animal &&
            (instigator is not Corpse body || body.InnerPawn != chamber.animal)) return true;
        if (chamber.armored) return false;
        // Biotech distributes gas through the explosion API. The solid 3x3
        // footprint blocks gas, so vent it through the output instead.
        if (ModsConfig.BiotechActive && damType == DamageDefOf.ToxGas)
            center = chamber.Vent();
        else
        {
            center = chamber.center;
            chamber.exploded = true;
        }
        return true;
    }

    private IntVec3 Vent()
    {
        var port = station.OutputCell();
        if (map.gasGrid.GasCanMoveTo(port)) return port;
        foreach (var cell in GenAdj.CellsAdjacent8Way(station))
            if (map.gasGrid.GasCanMoveTo(cell)) return cell;
        return center;
    }
}
