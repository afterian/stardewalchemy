using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Forms;
using StardewValley;
using StardewValley.Locations;

namespace StardewAlchemy.Forms;

/// <summary>
/// Draws a player in werewolf form from the art team's sheets (the clip the animator picks), standing where the farmer's
/// feet are, with the night-eyes glow at the frame map's eye point.
/// </summary>
internal static class WerewolfRenderer
{
    /// <summary>True when this player should be drawn as a werewolf right now. Cutscenes and festivals show the human
    /// (werewolf-design.md); so does riding (a werewolf can't ride).</summary>
    public static bool ShouldDraw(Farmer who) =>
        Werewolf.IsWerewolf(who)
        && !Game1.eventUp
        && !who.isRidingHorse();

    /// <summary>Where the sheet's origin goes on screen: the middle of the farmer's feet.</summary>
    public static Vector2 FeetOnScreen(Farmer who) =>
        Game1.GlobalToLocal(Game1.viewport, FeetInWorld(who)) + new Vector2(0, who.yJumpOffset);

    /// <summary>The feet in world pixels.</summary>
    public static Vector2 FeetInWorld(Farmer who)
    {
        var box = who.GetBoundingBox();
        return new Vector2(box.Center.X, box.Bottom);
    }

    public static float Layer(Farmer who) => Math.Max(0f, (who.GetBoundingBox().Bottom + 1) / 10000f);

    /// <summary>What this player shows now: the clip, the source cell, and its row and column (for the frame map).</summary>
    public static (WerewolfClip Clip, Rectangle Source, int Row, int Col) Frame(Farmer who)
    {
        var (clip, ms) = WolfActors.For(who).Choose(who);
        var (x, y, w, h) = clip.Source(who.FacingDirection, ms);
        var (row, col) = clip.Cell(who.FacingDirection, ms);
        return (clip, new Rectangle(x, y, w, h), row, col);
    }

    /// <summary>Underground (the Mines and the Volcano), where the werewolf's claws hit twice as hard.</summary>
    public static bool IsUnderground(Farmer who) => who.currentLocation is MineShaft or VolcanoDungeon;

    /// <summary>The Wolfman art (rows 54-55) is switched off: the werewolf looks the same everywhere (user, 2026-12-02).
    /// The sheets and drawing code stay for a possible rage form later.</summary>
    public const bool ShowWolfmanArt = false;

    /// <summary>True when the Wolfman body draws instead of the werewolf (never while <see cref="ShowWolfmanArt"/> is off).</summary>
    public static bool IsWolfman(Farmer who) => ShowWolfmanArt && IsUnderground(who);

    private static void DrawWolfman(SpriteBatch b, Farmer who, WerewolfClip clip, double ms)
    {
        var feet = FeetOnScreen(who);
        float layer = Layer(who);
        b.Draw(Game1.shadowTexture, Game1.GlobalToLocal(Game1.viewport, FeetInWorld(who)), Game1.shadowTexture.Bounds, Color.White * 0.6f, 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), 4f, SpriteEffects.None, layer - 0.0001f);
        if (clip == WerewolfSets.Swipe)
        {
            var (ax, ay) = Wolfman.AttackSource(who.FacingDirection, ms, WerewolfSets.Swipe.DurationMs);
            b.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture(Wolfman.AttackSheet)), feet, new Rectangle(ax, ay, Wolfman.AttackWidth, Wolfman.AttackHeight),
                Color.White, 0f, new Vector2(Wolfman.AttackOriginX, Wolfman.AttackOriginY), 4f, SpriteEffects.None, layer);
            return;
        }
        var (x, y) = Wolfman.Source(who.FacingDirection, who.isMoving(), WolfActor.Now);
        b.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture(Wolfman.Sheet)), feet, new Rectangle(x, y, Wolfman.Width, Wolfman.Height),
            Color.White, 0f, new Vector2(Wolfman.OriginX, Wolfman.OriginY), 4f, SpriteEffects.None, layer);
    }

    public static void Draw(SpriteBatch b, Farmer who)
    {
        if (IsWolfman(who))
        {
            var (wolfClip, wolfMs) = WolfActors.For(who).Choose(who);
            DrawWolfman(b, who, wolfClip, wolfMs);
            return;
        }
        var (clip, source, row, col) = Frame(who);
        var sheet = clip.Sheet;
        var feet = FeetOnScreen(who);
        float layer = Layer(who);

        b.Draw(WerewolfArt.Texture(sheet), feet, source, Color.White, 0f, new Vector2(sheet.OriginX, sheet.OriginY), 4f, SpriteEffects.None, layer);

        if (NightEyesOn(who) && WerewolfArt.Map.Eyes(sheet.File, row, col) is { } eye)
        {
            var glow = WerewolfEffect.NightEyes;
            int frame = (int)(WolfActor.Now / glow.FrameMs % glow.Frames);
            var at = feet + new Vector2(eye.X - sheet.OriginX, eye.Y - sheet.OriginY) * 4f;
            b.Draw(WerewolfArt.Texture(glow), at, new Rectangle(frame * glow.CellWidth, 0, glow.CellWidth, glow.CellHeight), Color.White, 0f,
                new Vector2(glow.CellWidth / 2f, glow.CellHeight / 2f), 4f, SpriteEffects.None, layer + 0.0001f);
        }
    }

    /// <summary>Night eyes: at night and underground.</summary>
    public static bool NightEyesOn(Farmer who)
    {
        var location = who.currentLocation;
        if (location == null)
            return false;
        return location is MineShaft || location is VolcanoDungeon || Game1.isDarkOut(location);
    }

    /// <summary>The front paw on the current frame, in world pixels (for a held-up item); null if the frame map has none.</summary>
    public static Vector2? PawInWorld(Farmer who)
    {
        var (clip, _, row, col) = Frame(who);
        if (WerewolfArt.Map.Paw(clip.Sheet.File, row, col) is not { } paw)
            return null;
        return FeetInWorld(who) + new Vector2(paw.X - clip.Sheet.OriginX, paw.Y - clip.Sheet.OriginY) * 4f;
    }
}
