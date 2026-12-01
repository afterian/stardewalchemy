using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Locations;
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

    /// <summary>The crack in the Forest: the cliff tile it's drawn on and the tile you stand on to go in.</summary>
    public const int CrackX = 6, CrackY = 88, EnterX = 8, EnterY = 89;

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
        helper.Events.Display.RenderedWorld += (_, e) => DrawCrack(e.SpriteBatch);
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
        var tileSize = new xTile.Dimensions.Size(16, 16);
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

    private static void DrawCrack(SpriteBatch b)
    {
        if (Game1.currentLocation?.Name != "Forest" || !Context.IsWorldReady || !(S.Has(Game1.player, Ids.Trail) || Open(Game1.player)))
            return;
        var pos = Game1.GlobalToLocal(Game1.viewport, new Vector2(CrackX, CrackY - 2) * 64f);
        b.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("den-crack")), pos, new Rectangle(Open(Game1.player) ? 32 : 0, 0, 32, 48), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, (CrackY + 1) * 64 / 10000f);
    }

    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton() || Game1.currentLocation?.Name != "Forest" || !Open(Game1.player))
            return;
        var who = Game1.player;
        if (Vector2.Distance(who.Tile, new Vector2(EnterX, EnterY)) > 2.5f && Vector2.Distance(e.Cursor.GrabTile, new Vector2(CrackX + 1, CrackY)) > 1.5f)
            return;
        helper.Input.Suppress(e.Button);
        Enter(who);
    }

    public static void Enter(Farmer who) =>
        Game1.warpFarmer(HollowWolf.DenLocation, HollowWolf.FarmerSpawn.X, HollowWolf.FarmerSpawn.Y - 1, 0);
}
