using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class DefChangeTrackerTests
{
    [Fact]
    public void OnlyMissingEntriesUseTheFallback()
    {
        var tracker = new DefChangeTracker();
        const string property = "optional";
        tracker.AddDefaultValue("present", property, null);

        Assert.Null(tracker.GetDefaultValue<string>("missing", property));
        Assert.Equal("fallback", tracker.GetDefaultValue("missing", property, "fallback"));
        Assert.Equal(17, tracker.GetDefaultValue("missing", "absent", 17));
        Assert.Null(tracker.GetDefaultValue("present", property, "fallback"));
        Assert.Null(Assert.Single(tracker.GetAllWithKeylet<string>(property)));
        Assert.Empty(tracker.GetAllWithKeylet<object>("absent"));
    }

    [Fact]
    public void LastWriteWinsAcrossInstancesWithoutDuplicatingTheEntry()
    {
        var first = new DefChangeTracker();
        var second = new DefChangeTracker();
        first.AddDefaultValue("PRF_Test", "count", 1);
        first.AddDefaultValue("PRF_Other", "count", 2);
        second.AddDefaultValue("PRF_Test", "count", 3);

        Assert.Equal(3, first.GetDefaultValue("PRF_Test", "count", 0));
        Assert.Equal(new[] { 3, 2 }, second.GetAllWithKeylet<int>("count"));
        Assert.Throws<InvalidCastException>(() => first.GetDefaultValue<string>("PRF_Test", "count"));
        Assert.Throws<InvalidCastException>(() => second.GetAllWithKeylet<string>("count").ToArray());
    }

    [Fact]
    public void DefinitionAndPropertyBoundariesAreUnambiguous()
    {
        var tracker = new DefChangeTracker();
        tracker.AddDefaultValue("a_b", "c", 1);
        tracker.AddDefaultValue("a", "b_c", 2);

        Assert.Equal(1, tracker.GetDefaultValue("a_b", "c", 0));
        Assert.Equal(2, tracker.GetDefaultValue("a", "b_c", 0));
    }

    [Fact]
    public void EnumerationMatchesTheWholePropertyWithOrdinalCase()
    {
        var tracker = new DefChangeTracker();
        var group = tracker.GetAllWithKeylet<int>("work_speed");
        tracker.AddDefaultValue("PRF_X", "work_speed", 1);
        tracker.AddDefaultValue("PRF_x", "work_speed", 2);
        tracker.AddDefaultValue("PRF_X", "Work_speed", 3);
        tracker.AddDefaultValue("PRF_X", "speed", 4);

        Assert.Equal(new[] { 1, 2 }, group);
        Assert.Equal(4, Assert.Single(tracker.GetAllWithKeylet<int>("speed")));
        Assert.Equal(3, tracker.GetDefaultValue("PRF_X", "Work_speed", 0));
    }

    [Fact]
    public void LiteCanRestoreCallerSnapshotsAndRetainDefinitionIdentityOverTwoCycles()
    {
        const string name = "PRF_Test_Machine";
        var definition = new object();
        var tracker = new DefChangeTracker();
        var liveCosts = new List<int> { 5, 10 };

        foreach (int price in new[] { 20, 30 })
        {
            liveCosts[1] = price;
            tracker.AddDefaultValue(name, "alterdDef", definition);
            tracker.AddDefaultValue(name, "costList", new List<int>(liveCosts));
            liveCosts.Clear();

            var reopened = new DefChangeTracker();
            Assert.Same(definition, Assert.Single(reopened.GetAllWithKeylet<object>("alterdDef")));
            liveCosts = reopened.GetDefaultValue<List<int>>(name, "costList");
            Assert.Equal(new[] { 5, price }, liveCosts);
        }
    }
}
