using System.Windows;
using SpaceMap.App.Controls;
using SpaceMap.App.ViewModels;
using SpaceMap.Core.Application.Navigation;
using SpaceMap.Core.Domain;

namespace SpaceMap.Desktop.Tests.Navigation;

public sealed class TreemapLayoutTests
{
    [Theory]
    [InlineData(320, 600)]
    [InlineData(900, 300)]
    public void AreasFollowRealBytesWithoutOverlapping(int width, int height)
    {
        long[] sizes = [80, 10, 6, 3, 1];
        var canvas = new Size(width, height);
        var tiles = TreemapControl.Layout(sizes, canvas);
        for (var i = 0; i < tiles.Length; i++)
        {
            var tile = tiles[i];
            Assert.Equal(width * height * sizes[i] / 100d, tile.Width * tile.Height, 6);
            Assert.True(tile.X >= 0 && tile.Y >= 0 && tile.Right <= width + 1e-8 && tile.Bottom <= height + 1e-8);
            foreach (var previous in tiles.Take(i))
            {
                var overlap = Rect.Intersect(previous, tile);
                Assert.True(overlap.IsEmpty || overlap.Width * overlap.Height < 1e-8);
            }
        }
    }

    [Fact]
    public void HandlesZeroAndLargeSizes()
    {
        var area = new Size(160, 80);
        Assert.Empty(TreemapControl.Layout([], area));
        Assert.Equal(0, TreemapControl.Layout([0], area)[0].Width);
        var tiles = TreemapControl.Layout([long.MaxValue, long.MaxValue], area);
        Assert.All(tiles, tile => Assert.Equal(80, tile.Width));
    }

    [Fact]
    public void MapIncludesFilesAndFoldersWithoutChangingTableOrder()
    {
        var summary = new ResultsSummaryViewModel();
        ListChildItem[] rows = [
            new("file", NodeKind.File, 12, 42, false),
            new("empty", NodeKind.File, 0, 1, false),
            new("folder", NodeKind.Directory, 19, 20, true)
        ];
        summary.Show(rows);
        Assert.Equal(new[] { "folder", "file" }, summary.TopItems.Select(x => x.Name));
        Assert.Equal("file", rows[0].Name);
    }
}
