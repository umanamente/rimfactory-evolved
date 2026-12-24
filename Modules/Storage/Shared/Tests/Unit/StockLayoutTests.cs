using System;
using System.Linq;
using ProjectRimFactory.Storage.UI;
using Xunit;

namespace ProjectRimFactory.Tests;

public class StockLayoutTests
{
    [Theory]
    [InlineData(460, 1600, 460, 4, 6)]
    [InlineData(275, 1280, 460, 4, 6)]
    [InlineData(784, 1600, 784, 7, 11)]
    [InlineData(1800, 1024, 1016, 9, 14)]
    public void ResizePreservesRoomForTheScrollbarAndFitsTheScreen(int wanted, int screen, int expected, int normal, int compact)
    {
        int width = StockLayout.Width(wanted, screen);
        Assert.Equal(expected, width);
        Assert.Equal(normal, StockLayout.ColumnsFor(width - 20, false));
        Assert.Equal(compact, StockLayout.ColumnsFor(width - 20, true));
    }

    [Theory]
    [InlineData(258, 4, 92, 363, 5)]
    [InlineData(258, 7, 96, 475, 5)]
    [InlineData(0, 6, 90, 355, 5)]
    [InlineData(1, 6, 90, 355, 5)]
    [InlineData(256, 6, 90, 355, 5)]
    [InlineData(9992, 9, 72, 427, 4)]
    [InlineData(6000, 1, 45, 481, 0)]
    public void EveryItemCanBeReachedWithoutAnEmptyTrailingPage(int count, int columns, int pitch, int viewport, int gap)
    {
        var grid = new StockLayout(count, columns, pitch, viewport, gap);
        int after = 0;
        for (float y = 0; ; y = grid.Clamp(y + grid.Page))
        {
            Assert.InRange(grid.First(y), 0, after);
            after = grid.After(y);
            Assert.InRange(after, grid.First(y), count);
            if (y >= grid.End) break;
        }
        Assert.Equal(count, after);
        Assert.Equal(grid.End, grid.Clamp(float.MaxValue));
        if (count > 0) Assert.True(grid.First(grid.End) < count);
        for (int i = 0; i < count; i++)
        {
            float y = grid.Reveal(i, i % 2 == 0 ? 0 : grid.End);
            Assert.InRange(i, grid.First(y), grid.After(y) - 1);
        }
    }

    [Fact]
    public void PartialRowsAndGapsUseTheSameBoundsAsDrawing()
    {
        var grid = new StockLayout(31, 6, 90, 265, 5);
        Assert.Equal(535, grid.Height);
        Assert.Equal(0, grid.First(84.9f));
        Assert.Equal(6, grid.First(85f));
        Assert.Equal(18, grid.After(5));
        Assert.Equal(24, grid.After(5.5f));
        Assert.Equal(31, grid.After(270));
        var filtered = new StockLayout(2, 6, 90, 265, 5);
        Assert.Equal(0, filtered.Clamp(grid.End));
        Assert.Equal(2, filtered.After(grid.End));
    }

    [Theory]
    [InlineData("Fish MeatRaw FoodRaw Foods Root", "Food")]
    [InlineData("Apparel ModdedGrenades Weapons", "Gear")]
    [InlineData("Manufactured Textiles Leathers", "Materials")]
    [InlineData("BodyPartsAnimalArtificial BodyParts Items", "Medical")]
    [InlineData("Manufactured Medicine", "Medical")]
    [InlineData("BuildingsAutomation Buildings", "Products")]
    [InlineData("RoadEquipment Root", "Other")]
    public void EachTypeHasOneStableSectionRegardlessOfCategoryOrder(string path, string expected)
    {
        var matches = path.Split(' ').Select(StockSections.Branch).ToList();
        Assert.Equal(expected, matches.MinBy(StockSections.Priority).ToString());
        matches.Reverse();
        Assert.Equal(expected, matches.MinBy(StockSections.Priority).ToString());
        Assert.Equal(7, Enum.GetValues<StockSection>().Length);
    }
}
