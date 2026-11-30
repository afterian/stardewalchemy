using System.Text.Json;

namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>A warp tile from a map export.</summary>
public sealed record MapWarp(int X, int Y, string Target, int TargetX, int TargetY);

/// <summary>
/// A location's walkable grid, read from the <c>&lt;name&gt;.map.json</c> that Mod Master's <c>ExportLocation</c> (or
/// <c>mm_export_map</c>, or the <c>alchemy:map-export</c> play test) writes. Only the grid and warps are kept: never
/// the map picture, which is game art.
/// </summary>
public sealed class MapGrid
{
    public const char Walkable = '.', Blocked = '#', Water = '~', Warp = 'W', Door = 'D';

    private readonly string[] rows;

    public MapGrid(string location, int width, int height, IEnumerable<string> grid, IEnumerable<MapWarp>? warps = null)
    {
        Location = location;
        Width = width;
        Height = height;
        rows = grid.ToArray();
        Warps = (warps ?? Array.Empty<MapWarp>()).ToList();
    }

    public string Location { get; }

    public int Width { get; }

    public int Height { get; }

    public IReadOnlyList<MapWarp> Warps { get; }

    public IReadOnlyList<string> Rows => rows;

    /// <summary>The tile's letter (see the constants), or ' ' off the map.</summary>
    public char At(int x, int y) => y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length ? rows[y][x] : ' ';

    public bool IsOnMap(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>Somewhere an actor can stand: walkable, a warp or a door.</summary>
    public bool CanStand(int x, int y) => At(x, y) is Walkable or Warp or Door;

    public static MapGrid Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var grid = root.GetProperty("grid").EnumerateArray().Select(r => r.GetString() ?? "").ToList();
        var warps = new List<MapWarp>();
        if (root.TryGetProperty("warps", out var w))
            foreach (var e in w.EnumerateArray())
                warps.Add(new MapWarp(e.GetProperty("x").GetInt32(), e.GetProperty("y").GetInt32(),
                    e.TryGetProperty("target", out var t) ? t.GetString() ?? "" : "",
                    e.TryGetProperty("targetX", out var tx) ? tx.GetInt32() : 0,
                    e.TryGetProperty("targetY", out var ty) ? ty.GetInt32() : 0));
        return new MapGrid(root.GetProperty("location").GetString() ?? "",
            root.TryGetProperty("width", out var wi) ? wi.GetInt32() : grid.Count > 0 ? grid.Max(r => r.Length) : 0,
            root.TryGetProperty("height", out var he) ? he.GetInt32() : grid.Count, grid, warps);
    }

    /// <summary>The export for a location in a folder of <c>*.map.json</c> files (file names are lower case), or null.</summary>
    public static MapGrid? Load(string folder, string location)
    {
        if (!Directory.Exists(folder))
            return null;
        var file = Directory.GetFiles(folder, "*.map.json")
            .FirstOrDefault(f => Path.GetFileName(f).Equals(location + ".map.json", StringComparison.OrdinalIgnoreCase));
        return file == null ? null : Parse(File.ReadAllText(file));
    }
}
