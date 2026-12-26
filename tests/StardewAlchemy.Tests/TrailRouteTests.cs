using StardewAlchemy.Core.Story;
using Xunit;

namespace StardewAlchemy.Tests;

public class TrailRouteTests
{
    private static Func<int, int, int> Map(params string[] rows) => (x, y) => rows[y][x] switch { '#' => 0, 't' => 10, _ => 1 };

    [Fact]
    public void Every_tile_has_a_print_that_faces_the_way_it_goes()
    {
        var prints = TrailRoute.Find(6, 4, Map("......", "......", "......", "......"), (0, 0), (5, 3));
        Assert.Equal((0, 0), (prints[0].X, prints[0].Y));
        Assert.Equal(1, Math.Abs(prints[^1].X - 5) + Math.Abs(prints[^1].Y - 3));
        for (int i = 1; i < prints.Count; i++)
        {
            var (dx, dy) = (prints[i].X - prints[i - 1].X, prints[i].Y - prints[i - 1].Y);
            Assert.Equal(1, Math.Abs(dx) + Math.Abs(dy));
            Assert.Equal((dx, dy) switch { (0, 1) => 0, (1, 0) => 1, (0, -1) => 2, _ => 3 }, prints[i].Facing);
        }
        Assert.True(prints.Zip(prints.Skip(1)).Skip(1).Count(p => p.First.Facing != p.Second.Facing) <= 1, "one turn at most on open ground");
    }

    [Fact]
    public void Goes_around_walls_and_trees()
    {
        var cost = Map("..#..", ".t#..", "..#..", ".....");
        var prints = TrailRoute.Find(5, 4, cost, (0, 0), (4, 0));
        Assert.Contains(prints, p => (p.X, p.Y) == (2, 3));
        Assert.All(prints, p => Assert.Equal(1, cost(p.X, p.Y)));
    }

    [Fact]
    public void Starts_at_the_nearest_open_tile_and_ends_beside_a_blocked_mark()
    {
        var prints = TrailRoute.Find(5, 2, Map("#...#", "#...#"), (0, 0), (4, 0));
        Assert.Equal((1, 0), (prints[0].X, prints[0].Y));
        Assert.Equal((3, 0), (prints[^1].X, prints[^1].Y));
    }

    [Fact]
    public void No_way_gives_no_prints() => Assert.Empty(TrailRoute.Find(5, 1, Map("..#.."), (0, 0), (4, 0)));
}
