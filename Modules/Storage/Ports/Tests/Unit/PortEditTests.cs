using ProjectRimFactory.Storage;
using ProjectRimFactory.Storage.UI.Ports;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class PortEditTests
{
    private static readonly PortOptions First = new(StorageIOMode.Output, true, 25, true, 75, false);
    private static readonly PortOptions Second = new(StorageIOMode.Output, true, 10, true, 50, true);

    [Fact]
    public void RelinkingDoesNotFlattenIndividualSettings()
    {
        var edit = new PortEdit();
        Assert.Equal(First, edit.Resolve(First, true, true));
        Assert.Equal(Second, edit.Resolve(Second, true, true));
    }

    [Fact]
    public void OnlyEditedValuesAreSharedBetweenOutputs()
    {
        var edit = new PortEdit { Max = 37, UseMax = true };
        Assert.Equal(First with { Max = 37 }, edit.Resolve(First, true, true));
        Assert.Equal(Second with { Max = 37 }, edit.Resolve(Second, false, true));
        var input = First with { Direction = StorageIOMode.Input };
        Assert.Equal(input, edit.Resolve(input, true, true));
    }

    [Fact]
    public void TurningOnMinimumKeepsTheOtherBoundPerPort()
    {
        var edit = new PortEdit { UseMin = true, Min = 30 };
        Assert.Equal(First with { Min = 30 }, edit.Resolve(First with { UseMin = false }, true, true));
        Assert.Equal(Second with { Min = 30 }, edit.Resolve(Second, true, true));
    }

    [Fact]
    public void CheckEachMinimumBeforeCommittingAGroup()
    {
        var edit = new PortEdit { Max = 15, UseMax = true };
        Assert.False(edit.Resolve(First, true, true).Valid);
        Assert.True(edit.Resolve(Second, true, true).Valid);
        edit.UseMin = false;
        Assert.True(edit.Resolve(First, true, true).Valid);
    }

    [Fact]
    public void FixedOutputAndRequestPortsDoNotAcquireInputMode()
    {
        var edit = new PortEdit { Direction = StorageIOMode.Input, Forbid = true };
        Assert.Equal(First with { Direction = StorageIOMode.Input }, edit.Resolve(First, true, true));
        Assert.Equal(First with { Forbid = true }, edit.Resolve(First, false, true));
        Assert.Equal(First, edit.Resolve(First, false, false));
    }

    [Fact]
    public void DisableThenReenableRestoresPerPortValues()
    {
        var edit = new PortEdit { UseMax = false };
        var a = edit.Resolve(First, true, true);
        var b = edit.Resolve(Second, true, true);
        edit.UseMax = true;
        Assert.Equal(First, edit.Resolve(a, true, true));
        Assert.Equal(Second, edit.Resolve(b, true, true));
    }

    [Fact]
    public void ReassigningAnInputDuringConstructionPreservesItsOutputLimits()
    {
        var input = new PortEdit { Direction = StorageIOMode.Input }.Resolve(Second, true, true);
        var relinked = new PortEdit().Resolve(input, true, true);
        var output = new PortEdit { Direction = StorageIOMode.Output }.Resolve(relinked, true, true);
        Assert.Equal(StorageIOMode.Input, relinked.Direction);
        Assert.Equal(Second, output);
    }

    [Fact]
    public void MixedConstructionStagesKeepFixedPortsInOutputMode()
    {
        var input = new PortEdit { Direction = StorageIOMode.Input };
        var standard = input.Resolve(First, true, true);
        var pusher = input.Resolve(Second, false, true);
        var advanced = input.Resolve(First, false, false);
        var limits = new PortEdit { UseMax = true, Max = 30 };
        Assert.Equal(standard, limits.Resolve(standard, true, true));
        Assert.Equal(Second with { Max = 30 }, limits.Resolve(pusher, false, true));
        Assert.Equal(First, limits.Resolve(advanced, false, false));
    }
}
