using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.Industry;

/// <summary>
/// Lets the fueling dispenser load turrets, mortars and automatic loaders of Combat Extended.
/// That mod has a handler of its own, but only enables it next to Project RimFactory Revived.
/// </summary>
[StaticConstructorOnStartup]
internal static class CombatExtendedReload
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Type Magazine = GenTypes.GetTypeInAnyAssembly("CombatExtended.CompAmmoUser");
    private static readonly Type Turret = GenTypes.GetTypeInAnyAssembly("CombatExtended.Building_TurretGunCE");
    private static readonly Type Loader = GenTypes.GetTypeInAnyAssembly("CombatExtended.Building_AutoloaderCE");
    private static readonly Type Round = GenTypes.GetTypeInAnyAssembly("CombatExtended.AmmoThing");

    private static PropertyInfo usesAmmo, size, count, current, selected, cookingOff, turretMagazine;
    private static FieldInfo perItem, turretBusy, loaderBusy, loaderMagazine;
    private static MethodInfo unload, drop;

    static CombatExtendedReload()
    {
        if (!ModsConfig.IsActive("CETeam.CombatExtended")) return;
        try
        {
            usesAmmo = Property(Magazine, "UseAmmo");
            size = Property(Magazine, "MagSize");
            count = Property(Magazine, "CurMagCount");
            current = Property(Magazine, "CurrentAmmo");
            selected = Property(Magazine, "SelectedAmmo");
            perItem = Field(selected.PropertyType, "ammoCount");
            unload = Method(Magazine, "TryUnload", typeof(bool));
            cookingOff = Property(Round, "IsCookingOff");
            turretMagazine = Property(Turret, "CompAmmo");
            turretBusy = Field(Turret, "isReloading");
            loaderMagazine = Field(Loader, "CompAmmoUser");
            loaderBusy = Field(Loader, "isReloading");
            drop = Method(Loader, "DropAmmo", typeof(bool));
        }
        catch (MissingMemberException e)
        {
            Log.Warning($"RimFactory Evolved - the fueling dispenser cannot load turrets of Combat Extended: {e.Message}");
            return;
        }

        foreach (var type in new[] { Turret, Loader })
            Building_FuelingMachine.RegisterRefuelable(type, Find,
                (order, item) => ((Order)order).Take(item), (order, item) => ((Order)order).Load(item));
        Log.Message("RimFactory Evolved - Combat Extended compatibility applied");
    }

    private static PropertyInfo Property(Type type, string name) =>
        type?.GetProperty(name, Members) ?? throw new MissingMemberException(name);
    private static FieldInfo Field(Type type, string name) =>
        type?.GetField(name, Members) ?? throw new MissingMemberException(name);
    private static MethodInfo Method(Type type, string name, params Type[] parameters) =>
        (type == null ? null : AccessTools.DeclaredMethod(type, name, parameters)) ?? throw new MissingMemberException(name);

    private static object Find(Building building)
    {
        bool isTurret = Turret.IsInstanceOfType(building);
        // A colonist or a loader is changing the magazine right now.
        if ((bool)(isTurret ? turretBusy : loaderBusy).GetValue(building)) return null;
        var magazine = isTurret ? turretMagazine.GetValue(building) : loaderMagazine.GetValue(building);
        if (magazine == null) return null;

        int room = (int)size.GetValue(magazine), held = (int)count.GetValue(magazine);
        if (room <= 0) return null;
        // The player can switch ammunition off. Reloading then costs nothing.
        if (!(bool)usesAmmo.GetValue(magazine))
        {
            if (held < room) count.SetValue(magazine, room);
            return null;
        }

        var wanted = (ThingDef)selected.GetValue(magazine);
        if (wanted == null) return null;
        bool change = held > 0 && current.GetValue(magazine) != wanted;
        int rounds = Math.Max(1, (int)perItem.GetValue(wanted)), missing = change ? room : room - held;
        // One item can hold several rounds. Wait until a whole one fits, unless the magazine is empty.
        int items = missing / rounds;
        if (items == 0 && missing > 0 && (held == 0 || change)) items = 1;
        return items <= 0 ? null : new Order(building, magazine, wanted, items, rounds, room, change);
    }

    private sealed class Order(Building building, object magazine, ThingDef wanted, int items, int rounds, int room, bool change)
    {
        internal int Take(Thing item) =>
            item.def != wanted || item.IsBurning() || Round.IsInstanceOfType(item) && (bool)cookingOff.GetValue(item)
                ? 0 : Math.Min(items, item.stackCount);

        // CompAmmoUser.LoadAmmo is made for a colonist. It leaves a part of the stack in the hands of the caller
        // if the magazine takes its rounds one by one.
        internal void Load(Thing item)
        {
            if (change)
            {
                if (Turret.IsInstanceOfType(building)) unload.Invoke(magazine, [false]);
                else drop.Invoke(building, [false]);
            }
            current.SetValue(magazine, wanted);
            count.SetValue(magazine, Math.Min(room, (int)count.GetValue(magazine) + item.stackCount * rounds));
            item.Destroy();
            building.Notify_ColorChanged();
            wanted.soundInteract?.PlayOneShot(building);
        }
    }
}
