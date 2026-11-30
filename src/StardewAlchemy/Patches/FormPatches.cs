using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Forms;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Patches;

/// <summary>
/// The Harmony patches for transformations:
/// drawing (a werewolf instead of the farmer), tools (a werewolf can't use them) and drinking the test potion.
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
    }

    /// <summary>Draws the werewolf and skips the farmer.</summary>
    private static bool Before_Draw(Farmer __instance, SpriteBatch b)
    {
        try
        {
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

    /// <summary>Paws can't hold tools or weapons: the tool button does nothing while holding one.</summary>
    private static bool Before_UseTool(ref bool __result)
    {
        var who = Game1.player;
        if (who == null || !FormRules.For(Werewolf.FormOf(who)).BlocksTools || who.CurrentItem is not Tool)
            return true;
        if (!who.UsingTool && Game1.activeClickableMenu == null)
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(helper.Translation.Get("wolf.no-tools")));
        __result = false;
        return false;
    }

    /// <summary>The Moonlit Draught's effect, as the drink finishes (the game has already used up the item).</summary>
    private static void Before_DoneEating(Farmer __instance)
    {
        try
        {
            if (__instance.IsLocalPlayer && __instance.itemToEat?.QualifiedItemId == BuildInfo.MoonlitDraughtQualifiedId)
                Werewolf.Transform(__instance);
        }
        catch (Exception ex)
        {
            monitor.Log("Couldn't apply the Moonlit Draught: " + ex, LogLevel.Error);
        }
    }
}
