using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Forms;

/// <summary>The art team's werewolf sheets and frame map, loaded through the game's content pipeline (so other mods can edit them).</summary>
internal static class WerewolfArt
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;
    private static WerewolfFrameMap? map;

    public static void Init(IModHelper modHelper, IMonitor modMonitor)
    {
        helper = modHelper;
        monitor = modMonitor;
    }

    /// <summary>The mod-folder file behind each asset name this mod adds (sheets, effects, item pictures).</summary>
    public static IEnumerable<(string Asset, string File)> Files()
    {
        foreach (var s in WerewolfSets.BodySheets)
            yield return (s.Asset, s.File);
        foreach (var e in WerewolfEffect.All)
            yield return (e.Asset, e.File);
        foreach (var f in WerewolfItems.All)
            yield return (AssetFor(f), f);
    }

    public static string AssetFor(string file) => "Mods/" + StardewAlchemy.Core.BuildInfo.UniqueId + "/" + Path.GetFileNameWithoutExtension(file);

    public static Texture2D Texture(WerewolfSheetInfo sheet) => Game1.content.Load<Texture2D>(sheet.Asset);
    public static Texture2D Texture(WerewolfEffect effect) => Game1.content.Load<Texture2D>(effect.Asset);
    public static Texture2D Texture(string file) => Game1.content.Load<Texture2D>(AssetFor(file));

    /// <summary>The frame map, or an empty one if it's missing (then there's no eye glow and held items use the game's spot).</summary>
    public static WerewolfFrameMap Map
    {
        get
        {
            if (map != null)
                return map;
            string path = Path.Combine(helper.DirectoryPath, "assets", "sprites", WerewolfFrameMap.FileName);
            try
            {
                map = WerewolfFrameMap.Parse(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                monitor.Log($"Couldn't read the werewolf frame map ({path}): {ex.Message}", LogLevel.Warn);
                map = WerewolfFrameMap.Parse("{}");
            }
            return map;
        }
    }
}
