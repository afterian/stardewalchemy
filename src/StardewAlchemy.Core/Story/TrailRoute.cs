namespace StardewAlchemy.Core.Story;

/// <summary>
/// The walkable way between two tiles, one step per tile, for laying a paw print on each (scene 5.2; user, 2026-12-26:
/// "make them every meter not every 20m"). Steps go up, down, left or right, since the prints have those four facings.
/// </summary>
public static class TrailRoute
{
    /// <summary>A print's tile and its frame in paw-prints.png: 0 down, 1 right, 2 up, 3 left.</summary>
    public readonly record struct Print(int X, int Y, int Facing);

    private static readonly (int X, int Y)[] Steps = { (0, 1), (1, 0), (0, -1), (-1, 0) };

    /// <summary>What a turn costs on top of the tile, so the trail runs straight where it can.</summary>
    private const int TurnCost = 2;

    /// <summary>
    /// The cheapest route from the open tile nearest <paramref name="from"/> to within one tile of <paramref name="to"/>, or
    /// an empty list if there's none. <paramref name="cost"/> gives a tile's cost (1 for open ground, more to avoid it, 0 or less if blocked).
    /// </summary>
    public static IReadOnlyList<Print> Find(int width, int height, Func<int, int, int> cost, (int X, int Y) from, (int X, int Y) to)
    {
        if (NearestOpen(width, height, cost, from) is not { } start)
            return Array.Empty<Print>();
        int Key(int x, int y, int facing) => (y * width + x) * 4 + facing;
        var best = new Dictionary<int, int>();
        var cameFrom = new Dictionary<int, int>();
        var open = new PriorityQueue<int, int>();
        for (int f = 0; f < 4; f++)
        {
            best[Key(start.X, start.Y, f)] = 0;
            open.Enqueue(Key(start.X, start.Y, f), 0);
        }
        while (open.TryDequeue(out int key, out int soFar))
        {
            if (soFar > best[key])
                continue;
            int facing = key % 4, x = key / 4 % width, y = key / 4 / width;
            if (Math.Abs(x - to.X) + Math.Abs(y - to.Y) <= 1)
                return Walk(key, cameFrom, width);
            for (int f = 0; f < 4; f++)
            {
                int nx = x + Steps[f].X, ny = y + Steps[f].Y;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height || cost(nx, ny) is not (> 0 and var c))
                    continue;
                int next = Key(nx, ny, f), total = soFar + c + (f == facing ? 0 : TurnCost);
                if (best.TryGetValue(next, out int known) && known <= total)
                    continue;
                best[next] = total;
                cameFrom[next] = key;
                open.Enqueue(next, total);
            }
        }
        return Array.Empty<Print>();
    }

    private static IReadOnlyList<Print> Walk(int key, Dictionary<int, int> cameFrom, int width)
    {
        var prints = new List<Print>();
        for (int? at = key; at is { } k; at = cameFrom.TryGetValue(k, out int before) ? before : null)
            prints.Add(new Print(k / 4 % width, k / 4 / width, k % 4));
        prints.Reverse();
        // The first tile has no step into it: it points the way the trail leaves.
        if (prints.Count > 1)
            prints[0] = prints[0] with { Facing = prints[1].Facing };
        return prints;
    }

    private static (int X, int Y)? NearestOpen(int width, int height, Func<int, int, int> cost, (int X, int Y) near)
    {
        for (int r = 0; r <= 6; r++)
            for (int y = Math.Max(0, near.Y - r); y <= Math.Min(height - 1, near.Y + r); y++)
                for (int x = Math.Max(0, near.X - r); x <= Math.Min(width - 1, near.X + r); x++)
                    if (Math.Max(Math.Abs(x - near.X), Math.Abs(y - near.Y)) == r && cost(x, y) > 0)
                        return (x, y);
        return null;
    }
}
