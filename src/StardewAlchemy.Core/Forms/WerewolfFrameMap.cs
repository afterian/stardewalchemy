using System.Text.Json;

namespace StardewAlchemy.Core.Forms;

/// <summary>
/// The art team's frame map, artwork/exports/werewolf-frame-layout.json (art list row 77): for every frame of every
/// werewolf body sheet, the eyes (night-eyes glow) and front paw (held item) points in cell pixels. Null means the point
/// is hidden in that frame. The file also states each sheet's cell, origin and frames, which a test checks against
/// <see cref="WerewolfSets"/>.
/// </summary>
public sealed class WerewolfFrameMap
{
    public const string FileName = "werewolf-frame-layout.json";

    public sealed record Sheet(string File, int CellWidth, int CellHeight, int OriginX, int OriginY, int FrameMs, string Kind, IReadOnlyList<(string Facing, int Frames)> Rows);

    private readonly Dictionary<(string File, int Row, int Col), (int X, int Y)?> eyes = new();
    private readonly Dictionary<(string File, int Row, int Col), (int X, int Y)?> paws = new();

    public IReadOnlyDictionary<string, Sheet> Sheets { get; }

    private WerewolfFrameMap(Dictionary<string, Sheet> sheets) => Sheets = sheets;

    /// <summary>The eyes point in a frame, or null if hidden (or the frame isn't in the map).</summary>
    public (int X, int Y)? Eyes(string file, int row, int col) => eyes.TryGetValue((file, row, col), out var p) ? p : null;

    /// <summary>The front paw point in a frame, or null if hidden (or the frame isn't in the map).</summary>
    public (int X, int Y)? Paw(string file, int row, int col) => paws.TryGetValue((file, row, col), out var p) ? p : null;

    public int SocketCount => eyes.Count;

    public static WerewolfFrameMap Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var sheets = new Dictionary<string, Sheet>();
        var map = new WerewolfFrameMap(sheets);
        if (!doc.RootElement.TryGetProperty("sheets", out var all))
            return map;
        foreach (var prop in all.EnumerateObject())
        {
            var s = prop.Value;
            string file = s.TryGetProperty("file", out var f) ? f.GetString() ?? prop.Name : prop.Name;
            var cell = Pair(s, "cell") ?? (32, 32);
            var origin = Pair(s, "origin") ?? (cell.X / 2, cell.Y - 1);
            int ms = s.TryGetProperty("frame_ms", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetInt32() : 0;
            string kind = s.TryGetProperty("kind", out var k) ? k.GetString() ?? "" : "";
            var rows = new List<(string, int)>();
            if (s.TryGetProperty("rows", out var rs))
                foreach (var r in rs.EnumerateArray())
                    rows.Add((r.GetProperty("facing").GetString() ?? "", r.GetProperty("frames").GetInt32()));
            sheets[file] = new Sheet(file, cell.X, cell.Y, origin.X, origin.Y, ms, kind, rows);
            if (s.TryGetProperty("sockets", out var sockets))
                foreach (var so in sockets.EnumerateArray())
                {
                    var key = (file, so.GetProperty("row").GetInt32(), so.GetProperty("col").GetInt32());
                    map.eyes[key] = Pair(so, "eyes");
                    map.paws[key] = Pair(so, "paw");
                }
        }
        return map;
    }

    private static (int X, int Y)? Pair(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Array && p.GetArrayLength() >= 2
            ? (p[0].GetInt32(), p[1].GetInt32())
            : null;
}
