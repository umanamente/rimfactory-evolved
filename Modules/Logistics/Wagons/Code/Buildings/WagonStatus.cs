using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

internal enum WagonMood { Calm, Good, Warning }

public sealed partial class Wagon
{
    // The number in the usual name, such as "Courier 2". A name from the player replaces it.
    internal int Number;
    internal string Title => !label.NullOrEmpty() ? label : ("RFE_WagonName" + Model).Translate(Number);
    public override string LabelNoCount => Number > 0 ? Title : base.LabelNoCount;
    public string RenamableLabel { get => Title; set => label = value; }
    public string BaseLabel => def.LabelCap;
    public string InspectLabel => LabelCap;
    // The game would turn a named storage building into a group of storages.
    bool IStorageGroupMember.ShowRenameButton => false;

    internal WagonTransit Trip => ParentHolder as WagonTransit;
    internal Thing OnMap => Spawned ? this : Trip;
    internal bool TakesPower => PowerSource != null || (Trip?.Charging ?? ByWire);

    /// <summary>What the wagon does now, in two or three words.</summary>
    internal (string Text, WagonMood Mood) State
    {
        get
        {
            (string key, WagonMood mood) = Trip is { } trip
                ? trip.StoppedInTransit ? ("StateStopped", WagonMood.Warning)
                : trip.Cutting ? ("StateCutting", WagonMood.Calm)
                : trip.WaitingFor > 0 ? (TakesPower ? "StateChargingTrip" : "StateNoEnergy", TakesPower ? WagonMood.Good : WagonMood.Warning)
                : TakesPower ? ("StateDrivingCharging", WagonMood.Good) : ("StateDriving", WagonMood.Good)
                : Servicing ? ("StateFitting", WagonMood.Calm)
                : Status == "RFE_WagonServiceSpace" ? ("StateNoSpace", WagonMood.Warning)
                : WaitsForEnergy && TakesPower ? ("StateChargingTrip", WagonMood.Good)
                : Status == "RFE_WagonTooFar" ? ("StateTooFar", WagonMood.Warning)
                : !HasEnergy || Status == "RFE_WagonFuel" ? ("StateNoEnergy", WagonMood.Warning)
                : Status == "RFE_WagonNoRoad" ? ("StateNoRoute", WagonMood.Warning)
                : Destination.IsValid ? ("StateLeaving", WagonMood.Good)
                : SavesEnergy ? (TakesPower ? "StateChargingFirst" : "StateLowBattery", TakesPower ? WagonMood.Good : WagonMood.Warning)
                : TakesPower ? ("StateCharging", WagonMood.Good) : ("StateParked", WagonMood.Calm);
            return (("RFE_Wagon" + key).Translate(), mood);
        }
    }
    /// <summary>The longer explanation, if there is one.</summary>
    internal string StateDetails => Trip is { } trip ? trip.GetInspectString() : Explanation;
    internal string Explanation =>
        WaitsForEnergy ? Network && TakesPower && TripCharge <= 1
            ? WaitingText(TripCost)
            : (Network ? "RFE_WagonWaitEnergy" : "RFE_WagonWaitFuel").Translate()
        : !Status.NullOrEmpty() ? (Network && Status == "RFE_WagonFuel" ? "RFE_WagonEnergy" : Status).Translate()
        : SavesEnergy ? "RFE_WagonSaves".Translate(WagonPower.RoadShare.ToStringPercent("F0")) : null;

    /// <summary>At what charge a wagon that needs this energy goes on.</summary>
    internal string WaitingText(float energy) => TakesPower
        ? "RFE_WagonWaitCharge".Translate((Mathf.Ceil((energy - Tank.Fuel) / BatteryCapacity * 100) / 100).ToStringPercent("F0"), (Mathf.Floor(Charge / BatteryCapacity * 100) / 100).ToStringPercent("F0"))
        : "RFE_WagonWaitEnergy".Translate();

    internal void SetAutomatic(bool value)
    {
        Drive = value;
        // A wagon on the road ends its trip first.
        if (Spawned) Fleet.Order(this, IntVec3.Invalid);
    }

    internal void SetClearing(bool value)
    {
        ClearRoad = value;
        if (Spawned) Fleet.RouteSettingsChanged(this);
        else Trip?.ClearingChanged();
    }

    internal void Enqueue(Module module)
    {
        Queue.Add(module);
        if (!Spawned) return;
        Fleet.Order(this, IntVec3.Invalid);
        Changed();
    }
}
