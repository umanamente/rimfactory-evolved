using System;
using System.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class StorageStackMergerTests
{
    private sealed class Stack(int count, int def = 1, int variant = 0)
    {
        public int Count = count;
        public readonly int Def = def;
        public readonly int Variant = variant;
        public bool Reserved;
    }

    private static bool Available(Stack stack) => !stack.Reserved && stack.Count is > 0 and < 50;

    private static void Absorb(Stack target, Stack source)
    {
        Assert.NotSame(target, source);
        Assert.Equal(target.Def, source.Def);
        Assert.True(Available(target) && Available(source));
        if (target.Variant != source.Variant) return;
        int moved = Math.Min(50 - target.Count, source.Count);
        source.Count -= moved;
        target.Count += moved;
    }

    [Theory]
    [InlineData(47, 47, 50, 44)]
    [InlineData(47, 48, 50, 45)]
    [InlineData(44, 6, 50, 0)]
    [InlineData(10, 31, 41, 0)]
    public void CanMergeWithoutAnEmptySlot(int first, int second, int expectedFirst, int expectedSecond)
    {
        var merger = new StorageStackMerger<Stack, int>();
        var a = new Stack(first);
        var b = new Stack(second);
        merger.Add(a.Def, a);
        merger.Add(b.Def, b);
        merger.Merge(Available, Absorb);
        Assert.Equal(expectedFirst, a.Count);
        Assert.Equal(expectedSecond, b.Count);
    }

    [Fact]
    public void SeparatesIncompatibleStacksAndRechecksReservationsOnTheNextPass()
    {
        var merger = new StorageStackMerger<Stack, int>();
        Stack[] items = [new(20), new(30, variant: 1), new(7, def: 2), new(15) { Reserved = true },
            new(35, variant: 1), new(17)];
        foreach (var stack in items) merger.Add(stack.Def, stack);
        merger.Merge(Available, Absorb);
        Assert.Equal(new[] { 37, 50, 7, 15, 15, 0 }, items.Select(s => s.Count));
        items[3].Reserved = false;
        foreach (var stack in items.Where(Available)) merger.Add(stack.Def, stack);
        merger.Merge(Available, Absorb);
        Assert.Equal(new[] { 50, 50, 7, 2, 15, 0 }, items.Select(s => s.Count));
    }

    [Fact]
    public void DrainsALargeSnapshotWhileEmptyStacksDisappearFromStorage()
    {
        var merger = new StorageStackMerger<Stack, int>();
        var live = Enumerable.Range(0, 768).Select(_ => new Stack(1)).ToHashSet();
        foreach (var stack in live) merger.Add(stack.Def, stack);
        int attempts = 0;
        merger.Merge(Available, (target, source) =>
        {
            attempts++;
            Absorb(target, source);
            if (source.Count == 0) live.Remove(source);
        });
        Assert.Equal(752, attempts);
        Assert.Equal(16, live.Count);
        Assert.Equal(768, live.Sum(stack => stack.Count));
        Assert.Equal(18, Assert.Single(live, Available).Count);
    }

    [Fact]
    public void DoesNotReplayAnInterruptedPass()
    {
        var merger = new StorageStackMerger<Stack, int>();
        merger.Add(1, new Stack(1));
        merger.Add(1, new Stack(2));
        Assert.Throws<InvalidOperationException>(() =>
            merger.Merge(Available, (_, _) => throw new InvalidOperationException()));
        merger.Add(1, new Stack(3));
        merger.Merge(Available, (_, _) => Assert.Fail("A previous stack was retained."));
    }
}
