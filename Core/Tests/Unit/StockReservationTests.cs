using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using Verse;
using Verse.AI;
using Xunit;

// The offline suite links the production helper. Model only the two independent
// reservation lists here. Real pawn jobs and stack operations run in RimWorld.
namespace Verse.AI
{
    internal sealed class Job;
}

namespace Verse
{
    internal class Thing;
    internal sealed class Pawn : Thing;
    internal readonly record struct LocalTargetInfo(Thing Thing);
    internal sealed record Claim(LocalTargetInfo Target, Pawn Claimant, Job Job, int StackCount);

    internal sealed class Claims
    {
        public readonly List<Claim> ReservationsReadOnly = [];
        internal int Probes { get; private set; }

        public bool IsReserved(Thing item)
        {
            Probes++;
            return ReservationsReadOnly.Any(r => r.Target.Thing == item);
        }
    }

    internal sealed class Map
    {
        public readonly Claims reservationManager = new();
        public readonly Claims physicalInteractionReservationManager = new();
    }
}

namespace ProjectRimFactory.Tests
{
    public sealed class StockReservationTests
    {
        private readonly Map map = new();
        private readonly Pawn worker = new();
        private readonly Job job = new();
        private readonly Thing stock = new();

        [Theory]
        [InlineData(-1)]
        [InlineData(5)]
        public void OnlyTheExactJobCanMoveItsClaimThroughAPort(int count)
        {
            map.reservationManager.ReservationsReadOnly.Add(new(new(stock), worker, job, count));
            Assert.True(StockReservations.Busy(map, stock));
            Assert.False(StockReservations.CanDeliver(map, stock, null, null));
            Assert.False(StockReservations.CanDeliver(map, stock, worker, new Job()));
            Assert.False(StockReservations.CanDeliver(map, stock, new Pawn(), job));
            Assert.True(StockReservations.CanDeliver(map, stock, worker, job));
            map.reservationManager.ReservationsReadOnly.Add(new(new(stock), new Pawn(), new Job(), 1));
            Assert.False(StockReservations.CanDeliver(map, stock, worker, job));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AClaimBetweenSearchAndTransferInvalidatesTheSelection(bool physical)
        {
            var scan = new StockReservations.Scan(map);
            Assert.True(scan.Available(stock));
            var claims = physical ? map.physicalInteractionReservationManager : map.reservationManager;
            claims.ReservationsReadOnly.Add(new(new(stock), worker, job, -1));
            Assert.True(StockReservations.Busy(map, stock));
            Assert.False(StockReservations.CanDeliver(map, stock, null, null));
            if (physical) Assert.False(StockReservations.CanDeliver(map, stock, worker, job));
            var other = new Thing();
            Assert.Same(other, new[] { stock, other }.First(new StockReservations.Scan(map).Available));
            claims.ReservationsReadOnly.Clear();
            Assert.False(StockReservations.Busy(map, stock));
            Assert.True(new StockReservations.Scan(map).Available(stock));
        }

        [Fact]
        public void LargeSearchIndexesClaimsLocallyAndRechecksBothManagersBeforeCommit()
        {
            var stacks = Enumerable.Range(0, 1024).Select(_ => new Thing()).ToArray();
            foreach (var item in stacks.Take(256))
                map.reservationManager.ReservationsReadOnly.Add(new(new(item), worker, job, -1));
            map.reservationManager.ReservationsReadOnly.Add(new(new(null), worker, job, -1));
            map.physicalInteractionReservationManager.ReservationsReadOnly.Add(new(new(stacks[256]), worker, job, -1));
            var scan = new StockReservations.Scan(map);
            Assert.Equal(stacks.Skip(257), stacks.Where(t => scan.Available(t)));
            Assert.InRange(map.reservationManager.Probes, 0, 8);

            map.reservationManager.ReservationsReadOnly.Clear();
            map.reservationManager.ReservationsReadOnly.Add(new(new(stacks[257]), worker, job, -1));
            Assert.True(StockReservations.Busy(map, stacks[257]));
            Assert.True(new StockReservations.Scan(map).Available(stacks[0]));
            Assert.False(new StockReservations.Scan(map).Available(stacks[257]));
        }
    }
}
