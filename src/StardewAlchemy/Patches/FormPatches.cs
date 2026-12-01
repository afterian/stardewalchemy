using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Forms;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Patches;

/// <summary>
/// The Harmony patches for transformations: drawing (a werewolf instead of the farmer, and the werewolf picture in the
/// inventory), tools (a werewolf can't use them), villagers (surprised, no talking or gifts), a held-up item in the paw,
/// and drinking the test potion.
/// </summary>
internal static class FormPatches
{
    private static IMonitor monitor = null!;
    private static IModHelper helper = null!;

    public static void Apply(Harmony harmony, IModHelper modHelper, IMonitor modMonitor)
    {
        helper = modHelper;
        monitor = modMonitor;
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.draw), new[] { typeof(SpriteBatch) }),
            prefix: new HarmonyMethod(typeof(FormPatches), nameof(Before_Draw)));
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.pressUseToolButton)),
            prefix: new HarmonyMethod(typeof(FormPatches), nameof(Before_UseTool)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.doneEating)),
            prefix: new HarmonyMethod(typeof(FormPatches), nameof(Before_DoneEating)));
        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.checkAction)),
            prefix: new HarmonyMethod(typeof(FormPatches), nameof(Before_NpcCheckAction)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.showHoldingItem)),
            postfix: new HarmonyMethod(typeof(FormPatches), nameof(After_ShowHoldingItem)));
        harmony.Patch(AccessTools.Method(typeof(FarmerRenderer), nameof(FarmerRenderer.draw), new[]
            {
                typeof(SpriteBatch), typeof(FarmerSprite.AnimationFrame), typeof(int), typeof(Rectangle), typeof(Vector2), typeof(Vector2),
                typeof(float), typeof(int), typeof(Color), typeof(float), typeof(float), typeof(Farmer),
            }),
            prefix: new HarmonyMethod(typeof(FormPatches), nameof(Before_RendererDraw)));
    }

    /// <summary>Draws the werewolf and skips the farmer.</summary>
    private static bool Before_Draw(Farmer __instance, SpriteBatch b)
    {
        try
        {
            if (SmallForms.ShouldDraw(__instance))
            {
                SmallForms.Draw(b, __instance);
                return false;
            }
            if (!WerewolfRenderer.ShouldDraw(__instance))
                return true;
            WerewolfRenderer.Draw(b, __instance);
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't draw the werewolf; drawing the farmer instead: " + ex, LogLevel.Error);
            return true;
        }
    }

    /// <summary>The player picture in menus (the inventory page) while a werewolf: the art team's portrait (art list row 10).</summary>
    private static bool Before_RendererDraw(SpriteBatch b, Vector2 position, float layerDepth, Color overrideColor, float scale, Farmer who)
    {
        try
        {
            if (!FarmerRenderer.isDrawingForUI || who == null)
                return true;
            if (SmallForms.Of(who) != null)
            {
                SmallForms.DrawPortrait(b, who, position, scale, overrideColor, layerDepth);
                return false;
            }
            if (!Werewolf.IsWerewolf(who))
                return true;
            var portrait = WerewolfSets.Portrait;
            b.Draw(WerewolfArt.Texture(portrait), position, new Rectangle(0, 0, portrait.CellWidth, portrait.CellHeight), overrideColor, 0f,
                Vector2.Zero, 4f * scale, SpriteEffects.None, layerDepth);
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't draw the werewolf portrait: " + ex.Message, LogLevel.Error);
            return true;
        }
    }

    /// <summary>Paws can't hold tools or weapons: the tool button does nothing while holding one.</summary>
    private static bool Before_UseTool(ref bool __result)
    {
        var who = Game1.player;
        // A small form's tool button is its trick, whatever it holds.
        if (who != null && SmallForms.Of(who) != null && Game1.activeClickableMenu == null && !Game1.eventUp)
        {
            SmallForms.Trick(who);
            __result = false;
            return false;
        }
        if (who == null || !FormRules.For(Werewolf.FormOf(who)).BlocksTools || who.CurrentItem is not Tool)
            return true;
        if (!who.UsingTool && Game1.activeClickableMenu == null)
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(helper.Translation.Get("wolf.no-tools")));
        __result = false;
        return false;
    }

    /// <summary>
    /// A werewolf can't talk to, gift or show items to villagers: they're surprised instead. Cutscenes and festivals are
    /// untouched (the player is human in them).
    /// </summary>
    private static bool Before_NpcCheckAction(NPC __instance, Farmer who, ref bool __result)
    {
        try
        {
            if (!who.IsLocalPlayer || !__instance.IsVillager || Game1.eventUp || Game1.isFestival())
                return true;
            if (SmallForms.Of(who) is { } small)
            {
                SmallForms.React(__instance, who, small);
                __result = true;
                return false;
            }
            if (!Werewolf.IsWerewolf(who))
                return true;
            WerewolfAbilities.Instance?.React(__instance, force: true);
            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't stop a werewolf talking: " + ex.Message, LogLevel.Error);
            return true;
        }
    }

    /// <summary>A held-up item ("you got...") sits in the werewolf's paw, at the frame map's paw point.</summary>
    private static void After_ShowHoldingItem(Farmer who)
    {
        try
        {
            if (!Werewolf.IsWerewolf(who) || Game1.currentLocation?.temporarySprites.Count is not > 0)
                return;
            var paw = WerewolfArt.Map.Paw(WerewolfSets.HoldUpSheet.File, 0, WerewolfSets.HoldUp.Frames[^1].Column);
            if (paw is not { } p)
                return;
            var sheet = WerewolfSets.HoldUpSheet;
            var at = WerewolfRenderer.FeetInWorld(who) + new Vector2(p.X - sheet.OriginX, p.Y - sheet.OriginY) * 4f;
            var sprite = Game1.currentLocation.temporarySprites[^1];
            sprite.position = at - new Vector2(32, 48);
            sprite.motion = Vector2.Zero;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't put the held item in the werewolf's paw: " + ex.Message, LogLevel.Warn);
        }
    }

    /// <summary>The Moonlit Draught's effect, as the drink finishes (the game has already used up the item).</summary>
    private static void Before_DoneEating(Farmer __instance)
    {
        try
        {
            if (__instance.IsLocalPlayer && __instance.itemToEat?.QualifiedItemId == BuildInfo.MoonlitDraughtQualifiedId)
                Werewolf.Transform(__instance, animate: true);
        }
        catch (Exception ex)
        {
            monitor.Log("Couldn't apply the Moonlit Draught: " + ex, LogLevel.Error);
        }
    }
}
