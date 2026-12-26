using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.Mods;
using xTile;
using xTile.Layers;
using xTile.Tiles;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;

namespace StardewAlchemy.Story;

/// <summary>
/// The Hollow Den (scene 5.3-5.6): a 20 x 16 cave built from the art team's tiles and layout (art list row 95), reached
/// through a crack behind the falling water in Cindersap (row 96) once a player has reached scene 5.3.
/// </summary>
internal static class HollowDen
{
    private static IModHelper helper = null!;
    public static readonly string MapAsset = "Maps/" + HollowWolf.DenLocation;
    private static readonly string SheetAsset = Core.Witchcraft.Ids.Texture("hollow-den-combined");

    /// <summary>The crack in the Forest (its bottom-left tile) and the tile you stand on to go in.</summary>
    public const int CrackX = HollowWolf.CrackX, CrackY = HollowWolf.CrackY, EnterX = HollowWolf.EnterX, EnterY = HollowWolf.EnterY;

    private sealed class Layout
    {
        public int[][] Ground { get; set; } = Array.Empty<int[]>();
        public int[][] Cliff { get; set; } = Array.Empty<int[]>();
        public int[][] Details { get; set; } = Array.Empty<int[]>();
        public int[][] Collision { get; set; } = Array.Empty<int[]>();
    }

    private static Layout? layout;
    private static readonly List<(int Ground, int Detail)> combos = new();

    public static void Init(IModHelper modHelper)
    {
        helper = modHelper;
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.GameLoop.UpdateTicked += (_, _) => WalkIn();
        helper.Events.Player.Warped += (_, e) => { if (e.IsLocalPlayer && e.NewLocation?.Name == "Forest") ClearFront(e.NewLocation); };
        // Sorted with the world, over the cliff and behind whoever stands in front of it.
        helper.Events.Display.RenderedStep += (_, e) =>
        {
            if (e.Step == RenderSteps.World_Sorted)
                DrawWayIn(e.SpriteBatch);
        };
    }

    private static Layout Load()
    {
        if (layout != null)
            return layout;
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(helper.DirectoryPath, "assets", "hollow-den-layout.json")));
        int[][] Grid(string name) => doc.RootElement.GetProperty("layers").GetProperty(name).EnumerateArray().Select(r => r.EnumerateArray().Select(c => c.GetInt32()).ToArray()).ToArray();
        layout = new Layout { Ground = Grid("Ground"), Cliff = Grid("Cliff"), Details = Grid("Details"), Collision = Grid("Collision") };
        combos.Clear();
        for (int y = 0; y < HollowWolf.Height; y++)
            for (int x = 0; x < HollowWolf.Width; x++)
                if (layout.Details[y][x] >= 0 && !combos.Contains((Math.Max(0, layout.Ground[y][x]), layout.Details[y][x])))
                    combos.Add((Math.Max(0, layout.Ground[y][x]), layout.Details[y][x]));
        return layout;
    }

    public static bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < HollowWolf.Width && y < HollowWolf.Height && Load().Collision[y][x] == 0;

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo("Data/Locations"))
            e.Edit(asset => asset.AsDictionary<string, LocationData>().Data[HollowWolf.DenLocation] = new LocationData
            {
                DisplayName = S.T("story.den.name"),
                DefaultArrivalTile = new Point(HollowWolf.FarmerSpawn.X, HollowWolf.FarmerSpawn.Y - 1),
                ExcludeFromNpcPathfinding = true,
                CreateOnLoad = new CreateLocationData { MapPath = MapAsset, AlwaysActive = false },
            });
        else if (e.NameWithoutLocale.IsEquivalentTo(MapAsset))
            e.LoadFrom(BuildMap, AssetLoadPriority.Exclusive);
        else if (e.NameWithoutLocale.IsEquivalentTo(SheetAsset))
            e.LoadFrom(BuildSheet, AssetLoadPriority.Exclusive);
    }

    /// <summary>The art team's 16 tiles, then one tile for each ground tile with a detail (a nest, a mushroom) drawn on it.</summary>
    private static Texture2D BuildSheet()
    {
        Load();
        var src = helper.ModContent.Load<IRawTextureData>("assets/sprites/hollow-den.png");
        int count = 16 + combos.Count, cols = 4, rows = (count + cols - 1) / cols;
        var data = new Color[cols * 16 * rows * 16];
        void Blit(int tile, int dest, bool over)
        {
            int sx = tile % 4 * 16, sy = tile / 4 * 16, dx = dest % cols * 16, dy = dest / cols * 16;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    var c = src.Data[(sy + y) * src.Width + sx + x];
                    if (!over || c.A > 0)
                        data[(dy + y) * cols * 16 + dx + x] = c;
                }
        }
        for (int i = 0; i < 16; i++)
            Blit(i, i, false);
        for (int i = 0; i < combos.Count; i++)
        {
            Blit(combos[i].Ground, 16 + i, false);
            Blit(combos[i].Detail, 16 + i, true);
        }
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, cols * 16, rows * 16);
        tex.SetData(data);
        return tex;
    }

    private static Map BuildMap()
    {
        var l = Load();
        var map = new Map(HollowWolf.DenLocation);
        int count = 16 + combos.Count;
        var sheet = new TileSheet("den", map, SheetAsset, new xTile.Dimensions.Size(4, (count + 3) / 4), new xTile.Dimensions.Size(16, 16));
        map.AddTileSheet(sheet);
        var size = new xTile.Dimensions.Size(HollowWolf.Width, HollowWolf.Height);
        // Layers count in world pixels (64 a tile; only the sheet is 16), as the game's own map loader does. With 16 the game
        // took the den for a room 5 x 4 tiles big, so the camera sat in its corner and never followed the farmer.
        var tileSize = new xTile.Dimensions.Size(64, 64);
        var back = new Layer("Back", map, size, tileSize);
        var buildings = new Layer("Buildings", map, size, tileSize);
        var front = new Layer("Front", map, size, tileSize);
        var always = new Layer("AlwaysFront", map, size, tileSize);
        foreach (var layer in new[] { back, buildings, front, always })
            map.AddLayer(layer);
        for (int y = 0; y < HollowWolf.Height; y++)
            for (int x = 0; x < HollowWolf.Width; x++)
            {
                int g = l.Ground[y][x], d = l.Details[y][x], c = l.Cliff[y][x];
                if (d >= 0)
                    back.Tiles[x, y] = new StaticTile(back, sheet, BlendMode.Alpha, 16 + combos.IndexOf((Math.Max(0, g), d)));
                else if (g >= 0)
                    back.Tiles[x, y] = new StaticTile(back, sheet, BlendMode.Alpha, g);
                if (c >= 0)
                    buildings.Tiles[x, y] = new StaticTile(buildings, sheet, BlendMode.Alpha, c);
                else if (l.Collision[y][x] == 1 && g >= 0)
                    buildings.Tiles[x, y] = new StaticTile(buildings, sheet, BlendMode.Alpha, 4);
            }
        // The way out at the bottom of the den.
        map.Properties["Warp"] = $"8 16 Forest {EnterX} {EnterY} 9 16 Forest {EnterX} {EnterY} 10 16 Forest {EnterX} {EnterY} 11 16 Forest {EnterX} {EnterY}";
        map.Properties["Light"] = "";
        return map;
    }

    /// <summary>The crack is open for a player once they've reached scene 5.3, and stays open after the story.</summary>
    public static bool Open(Farmer who) => S.Has(who, Ids.DenEntrance);

    private static Texture2D? crack;
    private const float WallDepth = (CrackY + 1) * 64 / 10000f;

    /// <summary>The falls down the cliff, and the crack behind them: rock until the last mark, then the dark way in.</summary>
    private static void DrawWayIn(SpriteBatch b)
    {
        if (!Context.IsWorldReady || Game1.currentLocation is not { Name: "Forest" } forest)
            return;
        var at = new Vector2(CrackX, CrackY - 2) * 64f;
        if (!Utility.isOnScreen(at + new Vector2(64, 96), 320))
            return;
        bool open = Open(Game1.player);
        DrawFalls(b, forest, 1f, WallDepth);
        if (!open)
            return;
        // The water parts around the mouth, with a thin veil still falling over it.
        crack ??= CliffMouth();
        b.Draw(crack, Game1.GlobalToLocal(Game1.viewport, new Vector2((CrackX + 1) * 64 - crack.Width * 2, (CrackY + 1) * 64 - crack.Height * 4 + 8)), null, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, WallDepth + 0.00003f);
        DrawFalls(b, forest, 0.22f, WallDepth + 0.00004f);
    }

    /// <summary>The forest's own narrow waterfall (its water only, animated, in the season's colours), drawn a second time down this cliff.</summary>
    private static void DrawFalls(SpriteBatch b, GameLocation forest, float alpha, float depth)
    {
        const int fromX = 62, fromY = 96, columns = 2, rows = 6;
        foreach (string id in new[] { "Front", "AlwaysFront" })
        {
            var layer = forest.Map.GetLayer(id);
            if (layer == null || layer.LayerWidth < fromX + columns || layer.LayerHeight < fromY + rows)
                continue;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    if (layer.Tiles[fromX + x, fromY + y] is not { } tile || !tile.TileSheet.ImageSource.Contains("Waterfalls"))
                        continue;
                    var src = tile.TileSheet.GetTileImageBounds(tile.TileIndex);
                    // Nudged so the water falls over the middle of the mouth.
                    var pos = new Vector2(CrackX + x, CrackY - 3 + y) * 64f + new Vector2(8, 0);
                    b.Draw(Game1.content.Load<Texture2D>(tile.TileSheet.ImageSource), Game1.GlobalToLocal(Game1.viewport, pos), new Rectangle(src.X, src.Y, src.Width, src.Height),
                        Color.White * alpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, depth + (id == "Front" ? 0f : 0.00001f));
                }
        }
    }

    /// <summary>
    /// The open way in, made in code: a dark, uneven mouth with a rim in the cliff's browns, wide enough to walk into. The
    /// art team's crack (row 96) is a square of blue river rock for the old spot, so it waits for a version for this wall.
    /// </summary>
    private static Texture2D CliffMouth()
    {
        const int w = 24, h = 34;
        var data = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            // An arch: narrow at the top, full width from a third of the way down, each row a little uneven.
            float half = 8.5f * (float)Math.Sqrt(Math.Clamp((y - 2) / 13f, 0f, 1f));
            float lean = (h - y) * 0.06f + (y * 7 % 5 - 2) * 0.35f;
            for (int x = 0; x < w; x++)
            {
                float off = Math.Abs(x + 0.5f - (w / 2f + lean));
                int grain = (x * 13 + y * 29 + x * y) % 7;
                if (y >= 3 && off < half)
                    data[y * w + x] = off > half - 2 ? new Color(38, 20, 18) : new Color(12, 8, 14);
                else if (off < half + (y < 3 ? 3 : 2.2f) && y > 0 && y < h - 1)
                    data[y * w + x] = grain < 2 ? new Color(150, 104, 40) : grain < 5 ? new Color(104, 66, 24) : new Color(66, 34, 16);
            }
        }
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, w, h);
        tex.SetData(data);
        return tex;
    }

    /// <summary>Weeds, twigs, stones and wild trees grow anywhere in the forest: keep the four tiles before the crack open.</summary>
    private static void ClearFront(GameLocation forest)
    {
        if (!Context.IsMainPlayer || !Open(Game1.player) && !S.Has(Game1.player, Ids.AbigailGone))
            return;
        for (int x = EnterX - 1; x <= EnterX; x++)
            for (int y = EnterY; y <= EnterY + 1; y++)
            {
                var tile = new Vector2(x, y);
                if (forest.objects.TryGetValue(tile, out var o) && (o.IsWeeds() || o.IsTwig() || o.IsBreakableStone()))
                    forest.objects.Remove(tile);
                if (forest.terrainFeatures.TryGetValue(tile, out var f) && f is StardewValley.TerrainFeatures.Tree tree && !tree.tapped.Value)
                    forest.terrainFeatures.Remove(tile);
            }
    }

    private static bool AtCrack(Farmer who) => who.TilePoint.Y == EnterY && who.TilePoint.X is EnterX - 1 or EnterX;

    /// <summary>Walking up into the crack goes in, as at any cave mouth.</summary>
    private static void WalkIn()
    {
        if (!Context.IsPlayerFree || Game1.currentLocation?.Name != "Forest" || Game1.isWarping)
            return;
        var who = Game1.player;
        if (AtCrack(who) && who.FacingDirection == 0 && who.movementDirections.Contains(0) && who.GetBoundingBox().Top <= EnterY * 64 + 12 && Open(who))
            Enter(who);
    }

    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton() || Game1.currentLocation?.Name != "Forest" || !Open(Game1.player))
            return;
        var who = Game1.player;
        // Facing it from just in front, or clicking it from close by.
        var click = e.Cursor.Tile;
        bool clicked = click.X is >= CrackX and <= CrackX + 1 && click.Y is >= CrackY - 2 and <= CrackY && Vector2.Distance(who.Tile, new Vector2(EnterX, EnterY)) <= 2.5f;
        if (!clicked && !(AtCrack(who) && who.FacingDirection == 0))
            return;
        helper.Input.Suppress(e.Button);
        Enter(who);
    }

    internal static void PressForTests(ButtonPressedEventArgs e) => OnButtonPressed(null, e);

    public static void Enter(Farmer who)
    {
        Game1.playSound("stairsdown");
        Game1.warpFarmer(HollowWolf.DenLocation, HollowWolf.FarmerSpawn.X, HollowWolf.FarmerSpawn.Y - 1, 0);
    }
}
