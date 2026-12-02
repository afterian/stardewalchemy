using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;

namespace StardewAlchemy.Forms;

/// <summary>
/// Turns a player into a werewolf for the rest of the day and back. The form is kept in the player's <c>modData</c>
/// (so co-op players see it); the speed buffs are local to the player who changed.
/// </summary>
internal static class Werewolf
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;

    /// <summary>A change waiting for the transform burst to cover the player: when (game ms) and which way.</summary>
    private static (double At, bool ToWolf)? pendingSwap;

    public static void Init(IModHelper modHelper, IMonitor modMonitor)
    {
        helper = modHelper;
        monitor = modMonitor;
    }

    /// <summary>Today's form for any player, read from what's stored on them.</summary>
    public static string FormOf(Farmer who)
    {
        who.modData.TryGetValue(FormState.ModDataKey, out string? stored);
        return FormState.Decode(stored).ActiveOn(Today);
    }

    public static bool IsWerewolf(Farmer who) => FormOf(who) == FormState.Werewolf;

    /// <summary>True while a change waits for the burst to cover the player.</summary>
    public static bool SwapPending => pendingSwap != null;

    /// <summary>True while the change sequence is playing (the player is frozen).</summary>
    public static bool Changing => pendingSwap != null || (IsWerewolf(Game1.player) && WolfActors.For(Game1.player).Action == WerewolfActions.ChangeIn);

    public static int Today => (int)Game1.Date.TotalDays;

    /// <summary>
    /// Changes the local player. <paramref name="animate"/> plays the change: the transform burst (the swap happens
    /// behind it), then the shake and the howl, with the player frozen (about 2 s). False (with a message) if they
    /// already are one.
    /// </summary>
    public static bool Transform(Farmer who, bool quiet = false, bool animate = false)
    {
        if (IsWerewolf(who) || pendingSwap is { ToWolf: true })
        {
            if (!quiet)
                Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolf.already")));
            return false;
        }
        if (animate && who.currentLocation != null)
        {
            Burst(who);
            who.freezePause = WerewolfRules.ChangeInMs;
            pendingSwap = (WolfActor.Now + WerewolfEffect.BurstSwapMs, true);
            if (!quiet)
                who.currentLocation.playSound("wind");
            return true;
        }
        SetWolf(who, quiet);
        return true;
    }

    /// <summary>Back to human. <paramref name="animate"/> plays the transform burst first. False if they weren't changed.</summary>
    public static bool Revert(Farmer who, bool quiet = false, bool animate = false)
    {
        if (animate && FormOf(who).Length > 0 && who.currentLocation != null)
        {
            Burst(who);
            who.freezePause = WerewolfRules.ChangeOutMs;
            pendingSwap = (WolfActor.Now + WerewolfEffect.BurstSwapMs, false);
            return true;
        }
        if (who.IsLocalPlayer)
            pendingSwap = null;
        bool was = who.modData.ContainsKey(FormState.ModDataKey);
        who.modData.Remove(FormState.ModDataKey);
        who.modData.Remove(WolfActor.ActionKey);
        SmallForms.Clear(who);
        WolfActors.Forget(who);
        if (who.IsLocalPlayer)
        {
            who.buffs.Remove(BuildInfo.WerewolfBuffId);
            who.buffs.Remove(LopeBuffId);
        }
        if (was && !quiet)
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolf.human")));
        if (was)
            monitor.Log($"{who.Name} is human again.", LogLevel.Debug);
        return was;
    }

    /// <summary>Once a tick: finishes a change when the burst covers the player.</summary>
    public static void Tick()
    {
        if (pendingSwap is not { } swap || WolfActor.Now < swap.At)
            return;
        pendingSwap = null;
        var who = Game1.player;
        if (swap.ToWolf)
        {
            SetWolf(who, quiet: false);
            WolfActors.For(who).Start(who, WerewolfActions.ChangeIn);
            DelayedAction.playSoundAfterDelay("dog_bark", WerewolfSets.Shake.DurationMs + 360);
        }
        else
            Revert(who);
    }

    private static void SetWolf(Farmer who, bool quiet)
    {
        SmallForms.Clear(who);
        who.modData[FormState.ModDataKey] = new FormState(FormState.Werewolf, Today).Encode();
        if (who.IsLocalPlayer)
            who.mailReceived.Add(Core.Witchcraft.Grimoire.FirstChange);
        WolfActors.Forget(who);
        ApplyBuff(who);
        if (!quiet)
        {
            who.currentLocation?.playSound("wind");
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolf.changed")));
        }
        monitor.Log($"{who.Name} turned into a werewolf (day {Today}).", LogLevel.Debug);
    }

    /// <summary>The transform burst over the player, its pin point on the feet, above the player (shared with co-op players).</summary>
    internal static void Burst(Farmer who)
    {
        var fx = WerewolfEffect.TransformBurst;
        var at = WerewolfRenderer.FeetInWorld(who) - new Vector2(WerewolfEffect.BurstOriginX, WerewolfEffect.BurstOriginY) * 4f;
        var sprite = new TemporaryAnimatedSprite(fx.Asset, new Rectangle(0, 0, fx.CellWidth, fx.CellHeight), fx.FrameMs, fx.Frames, 0, at,
            false, false, WerewolfRenderer.Layer(who) + 0.01f, 0f, Color.White, 4f, 0f, 0f, 0f);
        Game1.Multiplayer.broadcastSprites(who.currentLocation, sprite);
    }

    /// <summary>Puts the buff back if the form is on but the buff is missing (e.g. after the game cleared buffs).</summary>
    public static void KeepBuff(Farmer who)
    {
        if (IsWerewolf(who) && !who.buffs.IsApplied(BuildInfo.WerewolfBuffId))
            ApplyBuff(who);
    }

    public const string LopeBuffId = BuildInfo.UniqueId + "_Lope";

    /// <summary>The lope's extra speed (hidden from the buff bar; the werewolf buff already shows).</summary>
    public static void SetLoping(Farmer who, bool loping)
    {
        bool on = who.buffs.IsApplied(LopeBuffId);
        if (loping == on)
            return;
        if (!loping)
        {
            who.buffs.Remove(LopeBuffId);
            return;
        }
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Lope"));
        var effects = new BuffEffects();
        effects.Speed.Value = WolfLevel.LopeSpeedBonus(WolfLevels.Of(who));
        who.applyBuff(new Buff(LopeBuffId, BuildInfo.ModName, duration: Buff.ENDLESS, effects: effects) { visible = false });
    }

    /// <summary>Puts the werewolf buff on again (after a level up changes its speed or defense).</summary>
    public static void RefreshBuff(Farmer who)
    {
        if (!IsWerewolf(who) || !who.IsLocalPlayer)
            return;
        who.buffs.Remove(BuildInfo.WerewolfBuffId);
        who.buffs.Remove(LopeBuffId);
        ApplyBuff(who);
    }

    private static void ApplyBuff(Farmer who)
    {
        var rules = FormRules.Werewolf;
        int level = WolfLevels.Of(who);
        var effects = new BuffEffects();
        effects.Speed.Value = rules.SpeedBonus + WolfLevel.SpeedBonus(level);
        effects.Defense.Value = WolfLevel.Defense(level);
        Texture2D? icon = null;
        try
        {
            icon = WerewolfArt.Texture(WerewolfItems.BuffIcon);
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't load the werewolf buff icon: " + ex.Message, LogLevel.Warn);
        }
        who.applyBuff(new Buff(
            id: BuildInfo.WerewolfBuffId,
            source: BuildInfo.ModName,
            displaySource: helper.Translation.Get("wolf.buff"),
            duration: Buff.ENDLESS,
            iconTexture: icon,
            iconSheetIndex: icon == null ? -1 : 0,
            effects: effects,
            displayName: helper.Translation.Get("wolf.buff"),
            description: helper.Translation.Get("wolf.buff.description") + " " + helper.Translation.Get("wolflevel.buff", new { level })));
    }
}
