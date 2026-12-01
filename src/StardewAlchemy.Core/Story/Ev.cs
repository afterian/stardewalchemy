using StardewAlchemy.Core.Cinematics;

namespace StardewAlchemy.Core.Story;

/// <summary>
/// Helpers for writing the story's event scripts with the art team's cutscene art (art list batch 6b), and the custom
/// event commands the mod registers (<see cref="Commands"/>; the previewer and Core tests must know them).
/// </summary>
public static class Ev
{
    public const string Card = BuildInfo.UniqueId + "_card";
    public const string Pose = BuildInfo.UniqueId + "_pose";
    public const string Unpose = BuildInfo.UniqueId + "_unpose";
    public const string Overlay = BuildInfo.UniqueId + "_overlay";
    public const string OverlayOff = BuildInfo.UniqueId + "_overlayOff";
    public const string Title = BuildInfo.UniqueId + "_title";

    /// <summary>5.6: the Hollow Wolf's extra line for players the Witch told about the moonlight (optional scene, version A).</summary>
    public const string WitchTip = BuildInfo.UniqueId + "_witchTip";

    /// <summary>The mod's own event commands, for <c>Cutscene.ExtraCommands</c>.</summary>
    public static readonly IReadOnlyList<string> Commands = new[] { Card, Pose, Unpose, Overlay, OverlayOff, Title, WitchTip, HollowCinematics.EventCommand };

    /// <summary>A sheet's asset name as event scripts need it (slashes would end the command, so backslashes).</summary>
    public static string Sheet(string file) => ("Mods/" + BuildInfo.UniqueId + "/" + file).Replace('/', '\\');

    /// <summary>
    /// A temporary sprite from an art sheet at a tile: frames run left to right from (x, y) in the sheet, each w x h,
    /// <paramref name="interval"/> ms each. Extra flags: "hold_last_frame", "motion dx dy", "color Red"...
    /// </summary>
    public static string Sprite(string file, int x, int y, int w, int h, int interval, int frames, int loops, float tileX, float tileY,
        float sortTileY = -1, float alphaFade = 0, bool flip = false, params string[] extra)
    {
        string t(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        string s = $"temporaryAnimatedSprite {Sheet(file)} {x} {y} {w} {h} {interval} {frames} {loops} {(int)tileX} {(int)tileY} false {(flip ? "true" : "false")} {t(sortTileY < 0 ? tileY + 1 : sortTileY)} {t(alphaFade)} 1 0 0 0";
        return extra.Length == 0 ? s : s + " " + string.Join(" ", extra);
    }

    /// <summary>A full-screen card (320 x 180 frames of a sheet) held for <paramref name="ms"/>, then faded out.</summary>
    public static string ShowCard(string file, int frame, int ms) => $"{Card} {Sheet(file)} {frame} {ms}";

    /// <summary>Swaps an actor's look for one frame of a pose sheet (16 x 32 cells, frames left to right, rows by <paramref name="row"/>).</summary>
    public static string PoseAs(string actor, string file, int frame, int row = 0, int width = 16, int height = 32) =>
        $"{Pose} {actor} {Sheet(file)} {frame} {row} {width} {height}";

    public static string Unposed(string actor) => $"{Unpose} {actor}";

    /// <summary>A screen-wide overlay: "fog" (tiles left to right, drifting) or "vignette" (one 320 x 180 frame), with its alpha.</summary>
    public static string OverlayOn(string kind, string file, int frame, float alpha) =>
        $"{Overlay} {kind} {Sheet(file)} {frame} {alpha.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>The episode title card (art list row 104 backing; the code draws the name).</summary>
    public static string EpisodeTitle(int episode) => $"{Title} {episode}";
}
