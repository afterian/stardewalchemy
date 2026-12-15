using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.Crops;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;

namespace StardewAlchemy.Witchcraft;

/// <summary>Adds the witchcraft's items, furniture, crops, crafting recipes, seeds in Krobus's shop and textures to the game.</summary>
internal sealed class WitchContent
{
    private readonly IModHelper helper;

    /// <summary>The delivered crop sheet repacked into the game's crop layout (see <see cref="WitchCrops.GameColumnToFrame"/>).</summary>
    public static readonly string CropTexture = Ids.Texture("crops-witch-game");

    public WitchContent(IModHelper helper)
    {
        this.helper = helper;
        helper.Events.Content.AssetRequested += OnAssetRequested;
    }

    private string T(string key) => helper.Translation.Get(key);

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        var name = e.NameWithoutLocale;
        if (name.IsEquivalentTo(CropTexture))
            e.LoadFrom(BuildCropTexture, AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo("Data/Objects"))
            e.Edit(asset => AddObjects(asset.AsDictionary<string, ObjectData>().Data));
        else if (name.IsEquivalentTo("Data/Furniture"))
            e.Edit(asset => AddFurniture(asset.AsDictionary<string, string>().Data));
        else if (name.IsEquivalentTo("Data/Crops"))
            e.Edit(asset => AddCrops(asset.AsDictionary<string, CropData>().Data));
        else if (name.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(asset => AddRecipes(asset.AsDictionary<string, string>().Data));
        else if (name.IsEquivalentTo("Data/Shops"))
            e.Edit(asset => AddSeedsToKrobus(asset.AsDictionary<string, ShopData>().Data));
    }

    /// <summary>Furniture and recipe data split on "/", so their texture names use backslashes.</summary>
    private static string Slashed(string sheet) => Ids.Texture(sheet).Replace("/", "\\");

    private void AddObjects(IDictionary<string, ObjectData> data)
    {
        foreach (var item in WitchItems.Objects)
        {
            var o = new ObjectData
            {
                Name = "Alchemy " + item.Name,
                DisplayName = T($"item.{item.Name}.name"),
                Description = T($"item.{item.Name}.text"),
                Type = "Basic",
                Category = 0,
                Price = item.Price,
                Edibility = -300,
                Texture = ShowsStandIn(item) ? null : Ids.Texture(item.Sheet),
                SpriteIndex = ShowsStandIn(item) ? item.StandIn : item.Frame,
                ExcludeFromShippingCollection = true,
            };
            switch (item.Kind)
            {
                case WitchItems.Seed:
                    o.Type = "Seeds";
                    o.Category = StardewValley.Object.SeedsCategory;
                    break;
                case WitchItems.Brew:
                    o.Category = StardewValley.Object.artisanGoodsCategory;
                    o.Type = "Basic";
                    // Pranks are thrown at someone, not drunk.
                    if (Brewing.All.First(r => r.Output == item).Kind != BrewKind.Prank)
                    {
                        o.Edibility = 1;
                        o.IsDrink = true;
                    }
                    break;
                case WitchItems.Ingredient:
                    o.Category = item == WitchItems.WolfFur ? StardewValley.Object.monsterLootCategory
                        : item == WitchItems.MandrakeRoot ? StardewValley.Object.VegetableCategory
                        : item == WitchItems.EmptyVial ? StardewValley.Object.CraftingCategory
                        : StardewValley.Object.flowersCategory;
                    break;
                case WitchItems.Tool:
                    o.CanBeTrashed = false;
                    o.CanBeGivenAsGift = false;
                    break;
            }
            data[item.Id] = o;
        }
    }

    /// <summary>An item whose sheet the art team hasn't delivered yet shows its base-game stand-in (no texture = Maps/springobjects).</summary>
    private bool ShowsStandIn(WitchItem item) =>
        item.StandIn >= 0 && !File.Exists(Path.Combine(helper.DirectoryPath, "assets", "sprites", item.Sheet + ".png"));

    private void AddFurniture(IDictionary<string, string> data)
    {
        foreach (var f in WitchDecor.All)
        {
            string type = f.Mount switch { Mount.Wall => "painting", Mount.Rug => "rug", _ => "decor" };
            int tilesW = f.Width / 16, tilesH = f.Height / 16;
            string box = f.Mount == Mount.Floor ? $"{f.FootprintWidth} {f.FootprintHeight}" : $"{tilesW} {tilesH}";
            int price = f == WitchDecor.Cauldron ? 2000 : 150 * f.Tier;
            // name/type/sprite size/bounding box/rotations/price/placement (2 = indoors and out)/display name/sprite index/texture/off limits for random sale
            data[f.Id] = $"Alchemy {f.Name}/{type}/{tilesW} {tilesH}/{box}/1/{price}/2/{T($"item.{f.Name}.name")}/{f.FirstFrame * tilesW}/{Slashed(f.Sheet)}/true";
        }
    }

    private static void AddCrops(IDictionary<string, CropData> data)
    {
        for (int i = 0; i < WitchCrops.All.Length; i++)
        {
            var c = WitchCrops.All[i];
            data[c.Seed.Id] = new CropData
            {
                Seasons = new List<Season> { Season.Spring, Season.Summer, Season.Fall, Season.Winter },
                DaysInPhase = c.DaysInPhase.ToList(),
                HarvestItemId = c.Harvest.QualifiedId,
                HarvestMinStack = 1,
                HarvestMaxStack = 1,
                Texture = CropTexture,
                SpriteIndex = i,
            };
        }
    }

    private void AddRecipes(IDictionary<string, string> data)
    {
        foreach (var f in WitchDecor.All)
        {
            string inputs = string.Join(' ', f.Recipe.Select(r => $"{r.Item} {r.Count}"));
            data[f.Id] = $"{inputs}/Home/{f.QualifiedId}/false/none/{T($"item.{f.Name}.name")}";
        }
        data[WitchItems.EmptyVial.Id] = $"(O)338 1/Home/{WitchItems.EmptyVial.QualifiedId} 3/false/none/{T("item.EmptyVial.name")}";
    }

    /// <summary>Krobus sells the witch seeds to players who have the cauldron (wolfsbane after the story gives the first ones).</summary>
    private static void AddSeedsToKrobus(IDictionary<string, ShopData> data)
    {
        if (!data.TryGetValue("ShadowShop", out var shop))
            return;
        foreach (var c in WitchCrops.All)
            shop.Items.Add(new ShopItemData
            {
                Id = c.Seed.Id,
                ItemId = c.Seed.QualifiedId,
                Price = c.Seed.Price,
                Condition = $"PLAYER_HAS_MAIL Current {Witchcraft.CauldronFlag}",
            });
    }

    /// <summary>Rebuilds the crop sheet in the game's layout: crop i is half-row i (8 columns of 16 x 32).</summary>
    private Texture2D BuildCropTexture()
    {
        var src = helper.ModContent.Load<IRawTextureData>("assets/sprites/" + WitchCrops.Sheet + ".png");
        int rows = (WitchCrops.All.Length + 1) / 2;
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, 256, rows * 32);
        var outData = new Color[256 * rows * 32];
        for (int crop = 0; crop < WitchCrops.All.Length; crop++)
        {
            int srcRow = WitchCrops.All[crop].SheetRow;
            for (int col = 0; col < 8; col++)
            {
                int frame = WitchCrops.GameColumnToFrame[col];
                int dx = (crop % 2) * 128 + col * 16, dy = crop / 2 * 32;
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int sx = frame * 16 + x, sy = srcRow * 32 + y;
                        if (sx < src.Width && sy < src.Height)
                            outData[(dy + y) * 256 + dx + x] = src.Data[sy * src.Width + sx];
                    }
            }
        }
        tex.SetData(outData);
        return tex;
    }
}
