using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Forms;
using StardewValley;

namespace StardewAlchemy.Forms;

/// <summary>Draws a player in werewolf form from the werewolf sheet, standing where the farmer's feet are.</summary>
internal static class WerewolfRenderer
{
    public const string TextureAsset = "Mods/afterian.StardewAlchemy/Werewolf";

    /// <summary>True when this player should be drawn as a werewolf right now. Cutscenes, festivals, riding, swimming
    /// and sitting show the human for now (Phase 1).</summary>
    public static bool ShouldDraw(Farmer who) =>
        Werewolf.IsWerewolf(who)
        && !Game1.eventUp
        && !who.isRidingHorse()
        && !who.swimming.Value
        && !who.bathingClothes.Value
        && !who.IsSitting();

    public static void Draw(SpriteBatch b, Farmer who)
    {
        var texture = Game1.content.Load<Texture2D>(TextureAsset);
        bool moving = who.isMoving() && !who.UsingTool;
        var (x, y, w, h) = WerewolfSheet.Source(who.FacingDirection, moving, Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0);

        var box = who.GetBoundingBox();
        var feet = Game1.GlobalToLocal(Game1.viewport, new Vector2(box.Center.X, box.Bottom)) + new Vector2(0, who.yJumpOffset);
        float layer = Math.Max(0f, (box.Bottom + 1) / 10000f);

        b.Draw(texture, feet, new Rectangle(x, y, w, h), Color.White, 0f,
            new Vector2(WerewolfSheet.OriginX, WerewolfSheet.OriginY), 4f, SpriteEffects.None, layer);
    }
}
