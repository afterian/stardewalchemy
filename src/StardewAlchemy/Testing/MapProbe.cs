using Microsoft.Xna.Framework;
using StardewValley;

namespace StardewAlchemy.Testing;

/// <summary>Writes a location's warps and walkable tiles to the log, for authoring cutscenes (run only when named).</summary>
internal static class MapProbe
{
    public static IEnumerable<object?> BusStop(IPlayTest t)
    {
        var loc = Game1.getLocationFromName("BusStop");
        t.Require("bus stop exists", loc != null);
        var map = loc!.Map.Layers[0];
        t.Log($"BusStop size {map.LayerWidth}x{map.LayerHeight}");
        foreach (var w in loc.warps)
            t.Log($"warp {w.X},{w.Y} -> {w.TargetName} {w.TargetX},{w.TargetY}");
        var farm = Game1.getFarm();
        foreach (var w in farm.warps.Where(w => w.TargetName == "BusStop"))
            t.Log($"farm warp {w.X},{w.Y} -> BusStop {w.TargetX},{w.TargetY}");
        for (int y = 0; y < map.LayerHeight; y++)
        {
            var row = new System.Text.StringBuilder();
            for (int x = 0; x < map.LayerWidth; x++)
            {
                var tile = new Vector2(x, y);
                row.Append(!loc.isCollidingPosition(new Rectangle(x * 64 + 8, y * 64 + 8, 48, 48), Game1.viewport, true, 0, false, Game1.player) ? '.' : '#');
            }
            t.Log($"{y,3} {row}");
        }
        yield return t.WaitTicks(1);
    }
}
