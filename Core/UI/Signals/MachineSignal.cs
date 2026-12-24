namespace ProjectRimFactory.Common;

internal enum MachineIssue
{
    None, Ingredients, Fuel, Supply, Seeds, Modules, Bench, Skill, Link, Output, Full
}

internal enum SignalMode { Default, Off, Steady, Pulse }

internal enum SignalGroup
{
    None, Assemblers, Parts, Kitchens, Grinder, FoodProcessing, Stone, Recycling, Art,
    Furnaces, Fish, SalAssemblers, SalKitchen, SalOther, Manual, Quarry, Plasma, Animal,
    Nano, DroneCultivators, Drones, Pullers, Conveyors, Growzone, HopperSlide, Ports, Fueler
}

internal readonly record struct SignalRule(MachineIssue Issue, SignalMode Mode);

internal static class SignalPolicy
{
    private static readonly SignalRule[] Production =
        [new(MachineIssue.Ingredients, SignalMode.Steady), new(MachineIssue.Output, SignalMode.Steady), new(MachineIssue.Full, SignalMode.Pulse)];
    private static readonly SignalRule[] Opportunistic =
        [new(MachineIssue.Ingredients, SignalMode.Off), new(MachineIssue.Output, SignalMode.Steady), new(MachineIssue.Full, SignalMode.Pulse)];
    private static readonly SignalRule[] Furnace = [..Opportunistic, new(MachineIssue.Fuel, SignalMode.Steady)];
    private static readonly SignalRule[] Sal =
        [new(MachineIssue.Ingredients, SignalMode.Steady), new(MachineIssue.Output, SignalMode.Steady),
         new(MachineIssue.Bench, SignalMode.Pulse), new(MachineIssue.Skill, SignalMode.Pulse)];
    private static readonly SignalRule[] SalOther =
        [new(MachineIssue.Ingredients, SignalMode.Off), ..Sal[1..]];
    private static readonly SignalRule[] Delivery = [new(MachineIssue.Output, SignalMode.Steady)];
    private static readonly SignalRule[] Transport = [new(MachineIssue.Output, SignalMode.Off)];
    private static readonly SignalRule[] Quarry = [..Delivery, new(MachineIssue.Fuel, SignalMode.Steady)];
    private static readonly SignalRule[] Plasma = [..Delivery, new(MachineIssue.Full, SignalMode.Pulse)];
    private static readonly SignalRule[] Nano = [..Delivery, new(MachineIssue.Seeds, SignalMode.Steady)];
    private static readonly SignalRule[] Manual = [new(MachineIssue.Ingredients, SignalMode.Off)];
    private static readonly SignalRule[] Drones = [new(MachineIssue.Modules, SignalMode.Pulse)];
    private static readonly SignalRule[] Ports = [..Transport, new(MachineIssue.Link, SignalMode.Pulse)];
    private static readonly SignalRule[] Fueler = [new(MachineIssue.Supply, SignalMode.Steady)];

    internal static SignalGroup For(string defName) => defName switch
    {
        "PRF_TypeOneAssembler_I" or "PRF_TypeTwoAssembler_I" or "PRF_TypeTwoAssembler_II" or "PRF_TypeTwoAssembler_III" => SignalGroup.Assemblers,
        "PRF_PartAssembler" => SignalGroup.Parts,
        "PRF_SelfCookerI" or "PRF_SelfCookerII" or "PRF_SelfCookerIII" => SignalGroup.Kitchens,
        "PRF_MeatGrinder" => SignalGroup.Grinder,
        "PRF_SelfPrepper" or "PRF_FermentingBarrel" => SignalGroup.FoodProcessing,
        "PRF_StoneWorks" => SignalGroup.Stone,
        "PRF_Recycler" or "PRF_MetalRefinery" => SignalGroup.Recycling,
        "PRF_MrTsArtMachine" => SignalGroup.Art,
        "PRF_FurnaceI" or "PRF_FurnaceII" or "PRF_FurnaceIII" => SignalGroup.Furnaces,
        "PRF_T1_Aquaculture" or "PRF_T2_Aquaculture" => SignalGroup.Fish,
        "PRF_AutoCrafterSimple" or "PRF_AutoCrafter" or "PRF_OverclockedAutoAssembler" or "PRF_OverclockedAutoAssemblerII" or "PRF_GodlyCrafter" => SignalGroup.SalAssemblers,
        "PRF_SALAutoCooker" => SignalGroup.SalKitchen,
        "PRF_TheArtMachine" or "PRF_TheArtMaster" or "PRF_SALAutoMinerI" => SignalGroup.SalOther,
        "TableRoboticMachining" or "PRF_MineShaft" => SignalGroup.Manual,
        "PRF_DeepQuarry_mkI" or "PRF_DeepQuarry_mkII" or "PRF_DeepQuarry_mkIII" => SignalGroup.Quarry,
        "PRF_BillTypeMiner_I" => SignalGroup.Plasma,
        "PRF_Shearer" or "PRF_Milker" or "PRF_GenericAnimalHarvester" or "PRF_GenericAnimalHarvester_II" or "PRF_Slaughterhouse" or "PRF_Slaughterhouse_II" => SignalGroup.Animal,
        "PRF_OldTypeCultivator_I" or "PRF_OldTypeCultivator_Sun" or "PRF_OldTypeCultivator_Xl" => SignalGroup.Nano,
        "PRF_DroneCultivator_I" or "PRF_DroneCultivator_II" or "PRF_DroneCultivator_II_sun" or "PRF_DroneCultivator_III" => SignalGroup.DroneCultivators,
        "PRF_MiniHelper" or "PRF_MiniDroneColumn" or "PRF_MiniHelperAtomic" or "PRF_MiniHelperFishing" => SignalGroup.Drones,
        "PRF_SimplePuller_I" or "PRF_SimplePuller_II" or "PRF_SimplePuller_II_Side" or "PRF_SimplePuller_II_Wall" => SignalGroup.Pullers,
        "PRF_Conveyor_Simple_I" or "PRF_Conveyor_Simple_II" or "PRF_Conveyor_Simple_III" or "PRF_Conveyor_Wall_I" or "PRF_Conveyor_UG_I" or
        "PRF_Conveyor_Connector_To_UG" or "PRF_Conveyor_Connector_To_Floor" or "PRF_Conveyor_Splitter_I" or "PRF_Conveyor_Splitter_UG" or "PRF_Conveyor_Splitter_Wall" => SignalGroup.Conveyors,
        "PRF_GrowzonePuller_I" => SignalGroup.Growzone,
        "PRF_SmartHopper" or "PRF_ItemSlide" => SignalGroup.HopperSlide,
        "PRF_IOPort_I" or "PRF_IOPort_II" or "PRF_IOPort_IFridge" or "PRF_IOPPusher_I" => SignalGroup.Ports,
        "PRF_FuelingMachine" => SignalGroup.Fueler,
        _ => SignalGroup.None
    };

    internal static SignalRule[] Rules(SignalGroup group) => group switch
    {
        SignalGroup.Assemblers or SignalGroup.Parts or SignalGroup.Kitchens or SignalGroup.Fish => Production,
        SignalGroup.Grinder or SignalGroup.FoodProcessing or SignalGroup.Stone or SignalGroup.Recycling or SignalGroup.Art => Opportunistic,
        SignalGroup.Furnaces => Furnace,
        SignalGroup.SalAssemblers or SignalGroup.SalKitchen => Sal,
        SignalGroup.SalOther => SalOther,
        SignalGroup.Manual => Manual,
        SignalGroup.Quarry => Quarry,
        SignalGroup.Plasma => Plasma,
        SignalGroup.Animal => Delivery,
        SignalGroup.Nano => Nano,
        SignalGroup.Drones => Drones,
        SignalGroup.Pullers or SignalGroup.Growzone or SignalGroup.HopperSlide => Transport,
        SignalGroup.Conveyors or SignalGroup.Ports => Ports,
        SignalGroup.Fueler => Fueler,
        _ => []
    };

    internal static SignalMode DefaultMode(SignalGroup group, MachineIssue issue)
    {
        foreach (var rule in Rules(group))
            if (rule.Issue == issue) return rule.Mode;
        return SignalMode.Off;
    }

    // Two bits per issue, with zero inheriting the current defaults.
    internal static SignalMode Override(int choices, MachineIssue issue) => issue == MachineIssue.None ? SignalMode.Default :
        (SignalMode)((choices >> (2 * ((int)issue - 1))) & 3);

    internal static int WithOverride(int choices, MachineIssue issue, SignalMode mode)
    {
        if (issue == MachineIssue.None) return choices;
        int shift = 2 * ((int)issue - 1);
        return (choices & ~(3 << shift)) | ((int)mode << shift);
    }

    internal static SignalMode Resolve(SignalGroup group, MachineIssue issue, int global, int individual)
    {
        var selected = Override(individual, issue);
        if (selected == SignalMode.Default) selected = Override(global, issue);
        return selected == SignalMode.Default ? DefaultMode(group, issue) : selected;
    }
}

// Input and output can fail independently while the buffer still has space.
internal readonly record struct MachineSignal(MachineIssue Input, MachineIssue Output)
{
    internal static MachineSignal Production(bool enabled, bool fueled, bool working,
        bool missing, int queued, int capacity, bool refused)
    {
        var output = queued >= capacity ? MachineIssue.Full :
            queued > 0 && (refused || !enabled || !fueled) ? MachineIssue.Output : MachineIssue.None;
        var input = !enabled ? MachineIssue.None :
            !fueled ? MachineIssue.Fuel :
            !working && missing && queued < capacity ? MachineIssue.Ingredients : MachineIssue.None;
        return new(input, output);
    }

    // A belt briefly waits for its neighbour during normal transfers.
    internal static bool Jammed(int elapsedTicks, bool endOfLine) => !endOfLine && elapsedTicks >= 90;
}
