using StardewAlchemy.Core;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Forms;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Objects;

namespace StardewAlchemy.Content;

/// <summary>Adds the mod's textures and items to the game's data.</summary>
internal sealed class AlchemyContent
{
    public const string PotionTexture = "Mods/afterian.StardewAlchemy/MoonlitDraught";

    private readonly IModHelper helper;

    public AlchemyContent(IModHelper helper)
    {
        this.helper = helper;
        helper.Events.Content.AssetRequested += OnAssetRequested;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        foreach (var (asset, file) in WerewolfArt.Files())
            if (e.NameWithoutLocale.IsEquivalentTo(asset))
            {
                e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/" + file, AssetLoadPriority.Exclusive);
                return;
            }
        // Any other art team sheet: Mods/afterian.StardewAlchemy/<file name without .png>.
        const string prefix = "Mods/" + BuildInfo.UniqueId + "/";
        string asked = e.NameWithoutLocale.BaseName.Replace('\\', '/');
        if (asked.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            string file = asked[prefix.Length..] + ".png";
            if (File.Exists(Path.Combine(helper.DirectoryPath, "assets", "sprites", file)))
            {
                e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/" + file, AssetLoadPriority.Exclusive);
                return;
            }
        }
        if (e.NameWithoutLocale.IsEquivalentTo(PotionTexture))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/moonlit-draught.png", AssetLoadPriority.Exclusive);
        else if (e.NameWithoutLocale.IsEquivalentTo("Characters/" + IntroScene.ActorSprite))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/werewolf-actor.png", AssetLoadPriority.Exclusive);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/mail"))
            e.Edit(asset => asset.AsDictionary<string, string>().Data[Stories.AbigailLetterId] = helper.Translation.Get("story.abigail-letter"));
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, ObjectData>().Data;
                data[BuildInfo.MoonlitDraughtId] = new ObjectData
                {
                    Name = "Moonlit Draught",
                    DisplayName = helper.Translation.Get("potion.name"),
                    Description = helper.Translation.Get("potion.description"),
                    Type = "Basic",
                    Category = -7,
                    Price = 100,
                    Texture = PotionTexture,
                    SpriteIndex = 0,
                    Edibility = 5,
                    IsDrink = true,
                };
            });
    }
}
