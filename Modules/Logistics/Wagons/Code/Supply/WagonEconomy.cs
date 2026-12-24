using System;

namespace ProjectRimFactory.Wagons;

internal enum Module { Hold, Engine, Jacks, Tank, Tyres, Receiver, Controller, Steering, Clearing, Gateway, DroneBay, NetworkRefuel }

internal readonly record struct Price(int Steel, int Silver, int Parts, int Plasteel, int Advanced, int Gold)
{
    internal static Price Purchase(int number, bool network)
    {
        int n = Math.Clamp(number, 1, 10);
        int steel = n switch { 1 => 100, 2 => 1500, 3 => 10000, 4 => 25000, _ => 50000 * (n - 4) };
        int silver = n switch { 1 => 0, 2 => 2000, 3 => 15000, 4 => 40000, _ => 80000 * (n - 4) };
        int parts = n * (n + 1);
        return network ? new Price(n == 1 ? 180 : steel * 3 / 2, silver * 5 / 4, parts + 4, n * 40, 2, 0)
                       : new Price(steel, silver, parts, 0, 0, 0);
    }

    internal static Price Upgrade(Module type) => type switch
    {
        Module.Hold => new(10000, 20000, 24, 250, 3, 50),
        Module.Engine or Module.Steering => new(8000, 16000, 24, 200, 3, 50),
        Module.Jacks or Module.Tyres => new(6000, type == Module.Tyres ? 10000 : 12000, 16, 150, 2, 25),
        Module.Tank => new(5000, 12000, 16, 125, 2, 25),
        Module.Receiver => new(10000, 25000, 32, 250, 4, 75),
        Module.Controller => new(6000, 18000, 24, 200, 3, 50),
        Module.Clearing or Module.NetworkRefuel => new(8000, 18000, 24, 200, 3, 50),
        Module.Gateway => new(10000, 30000, 32, 250, 5, 75),
        Module.DroneBay => new(15000, 30000, 32, 350, 5, 75),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    internal static int Limit(Module type, bool network) => type switch
    {
        Module.Hold => network ? 2 : 3,
        Module.Receiver or Module.Controller => network ? 2 : 0,
        Module.Tyres => network ? 0 : 2,
        Module.Steering => network ? 4 : 3,
        Module.Clearing => 1,
        Module.Gateway or Module.NetworkRefuel => network ? 1 : 0,
        Module.DroneBay => 3,
        _ => 3
    };
}
