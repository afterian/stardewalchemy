using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Mods;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;
using Sc = StardewAlchemy.Core.Story.Episode5Scenes;

namespace StardewAlchemy.Story;

/// <summary>
/// Scene 5.2's glowing paw prints, one on every tile from the roads into Cindersap (from town and from the farm) to the
/// mark to look at next, by day and by night (user, 2026-12-26). The way is worked out on the map as it stands, so the
/// prints go around water, cliffs and bushes. Drawn for this player only.
/// </summary>
internal static class AbigailsTrail
{
    private const string Map = "Forest";
    private static IMonitor monitor = null!;

    /// <summary>The prints of each leg: 0 is the ways in, then leg n runs from mark n to mark n + 1. Null until the forest is entered.</summary>
    private static List<IReadOnlyList<TrailRoute.Print>>[]? legs;
    private static Texture2D? glow;
    private static int glowFrame;

    public static void Register(IModHelper helper, IMonitor modMonitor)
    {
        monitor = modMonitor;
        helper.Events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) legs = null; };
        helper.Events.GameLoop.DayStarted += (_, _) => legs = null;
        // On the ground, under the trees and the farmer; then faintly over everything, so a tree or the dark can't hide a print.
        helper.Events.Display.RenderedStep += (_, e) =>
        {
            if (e.Step == RenderSteps.World_Background)
                Draw(e.SpriteBatch, ground: true);
        };
        helper.Events.Display.RenderedWorld += (_, e) => Draw(e.SpriteBatch, ground: false);
    }

    /// <summary>The prints show from Abigail's note until the Hollow Wolf is beaten (they lead back to the den too).</summary>
    public static bool Shows(Farmer who) => S.Has(who, Ids.AbigailGone) && !S.Has(who, Ids.Victory) && S.Released(who, Ids.TrailMark(1));

    /// <summary>The mark to look at next (1-8), or 8 once all are found.</summary>
    public static int NextMark(Farmer who)
    {
        int n = 1;
        while (n < Sc.Trail.Length && S.Has(who, Ids.TrailMark(n)))
            n++;
        return n;
    }

    /// <summary>Each leg's prints in the forest as it is now.</summary>
    public static IReadOnlyList<List<IReadOnlyList<TrailRoute.Print>>> Legs(GameLocation forest) => legs ??= Lay(forest);

    private static List<IReadOnlyList<TrailRoute.Print>>[] Lay(GameLocation forest)
    {
        int w = forest.Map.Layers[0].LayerWidth, h = forest.Map.Layers[0].LayerHeight;
        var cost = Costs(forest, w, h);
        IReadOnlyList<TrailRoute.Print> Find((int, int) from, (int, int) to)
        {
            var found = TrailRoute.Find(w, h, (x, y) => cost[x, y], from, to);
            if (found.Count == 0)
                monitor.Log($"Abigail's trail: no way from {from} to {to} in {forest.Name}.", LogLevel.Warn);
            return found;
        }
        var laid = new List<IReadOnlyList<TrailRoute.Print>>[Sc.Trail.Length];
        laid[0] = new();
        foreach (string road in new[] { "Town", "Farm" })
            if (forest.warps.FirstOrDefault(p => p.TargetName == road) is { } warp)
                laid[0].Add(Find((Math.Clamp(warp.X, 0, w - 1), Math.Clamp(warp.Y, 0, h - 1)), Sc.Trail[0]));
        for (int n = 1; n < Sc.Trail.Length; n++)
            laid[n] = new() { Find(Sc.Trail[n - 1], Sc.Trail[n]) };
        return laid;
    }

    /// <summary>1 for open ground, more next to a wall or on something in the way, 0 for blocked.</summary>
    private static int[,] Costs(GameLocation forest, int w, int h)
    {
        var open = new bool[w, h];
        var bushes = forest.largeTerrainFeatures.Select(f => f.getBoundingBox()).ToList();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                open[x, y] = forest.isTilePassable(new xTile.Dimensions.Location(x, y), Game1.viewport)
                    && !forest.resourceClumps.Any(c => c.occupiesTile(x, y))
                    && !bushes.Any(b => b.Intersects(new Rectangle(x * 64, y * 64, 64, 64)));
        var cost = new int[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!open[x, y])
                    continue;
                int c = 1;
                if (x == 0 || y == 0 || x == w - 1 || y == h - 1 || !open[x - 1, y] || !open[x + 1, y] || !open[x, y - 1] || !open[x, y + 1])
                    c += 2;
                var tile = new Vector2(x, y);
                if (forest.terrainFeatures.ContainsKey(tile))
                    c += 1;
                // A tree, stone or stump in the way can be cleared, but only go through one if there's no other way.
                if (forest.isCollidingPosition(new Rectangle(x * 64 + 8, y * 64 + 32, 48, 28), Game1.viewport, true, 0, false, Game1.player))
                    c += 60;
                cost[x, y] = c;
            }
        return cost;
    }

    private static void Draw(SpriteBatch b, bool ground)
    {
        if (!Context.IsWorldReady || Game1.eventUp || Game1.currentLocation is not { Name: Map } forest || !Shows(Game1.player))
            return;
        var who = Game1.player;
        int next = NextMark(who);
        bool dark = Game1.isDarkOut(forest);
        var laid = Legs(forest);
        var sheet = Glow();
        double ms = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
        for (int n = 0; n < next; n++)
        {
            float strength = n == next - 1 ? 1f : 0.7f; // the part already followed is a little fainter
            foreach (var leg in laid[n])
                for (int i = 0; i < leg.Count; i++)
                {
                    var p = leg[i];
                    var world = new Vector2(p.X, p.Y) * 64f;
                    if (!Utility.isOnScreen(world, 128))
                        continue;
                    // Over the top only as much as needed, and never on the farmer.
                    if (!ground && Vector2.Distance(who.Tile, new Vector2(p.X, p.Y)) < 2f)
                        continue;
                    // A glow that runs along the trail, towards the next mark.
                    float alpha = strength * (0.8f + 0.2f * (float)Math.Sin(ms / 200 - i * 0.7)) * (ground ? 1f : dark ? 0.8f : 0.35f);
                    b.Draw(sheet, Game1.GlobalToLocal(Game1.viewport, world), new Rectangle((glowFrame + p.Facing) * 16, 0, 16, 16),
                        Color.White * alpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
                }
        }
    }

    /// <summary>The art team's glowing prints (art list row 51, frames 5-8); until they're drawn, the plain ones lit up in code: pale moon blue with a dark rim.</summary>
    private static Texture2D Glow()
    {
        var art = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("paw-prints"));
        if (art.Width >= 128)
        {
            glowFrame = 4;
            return art;
        }
        if (glow is { IsDisposed: false })
            return glow;
        var from = new Color[art.Width * art.Height];
        art.GetData(from);
        bool Paw(int cell, int x, int y) => x >= 0 && y >= 0 && x < 16 && y < 16 && from[y * art.Width + cell * 16 + x].A > 0;
        var to = new Color[from.Length];
        for (int i = 0; i < to.Length; i++)
        {
            int cell = i % art.Width / 16, x = i % art.Width % 16, y = i / art.Width;
            if (Paw(cell, x, y))
                to[i] = new Color(205, 240, 255);
            else if (Paw(cell, x - 1, y) || Paw(cell, x + 1, y) || Paw(cell, x, y - 1) || Paw(cell, x, y + 1))
                to[i] = new Color(40, 40, 110);
        }
        glow = new Texture2D(Game1.graphics.GraphicsDevice, art.Width, art.Height);
        glow.SetData(to);
        return glow;
    }
}
