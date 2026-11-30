using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;

namespace StardewAlchemy.Forms;

/// <summary>
/// Turns a player into a werewolf for the rest of the day and back. The form is kept in the player's <c>modData</c>
/// (so co-op players see it); the speed buff is local to the player who changed.
/// </summary>
internal static class Werewolf
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;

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

    public static int Today => (int)Game1.Date.TotalDays;

    /// <summary>Changes the local player. False (with a message) if they already are one.</summary>
    public static bool Transform(Farmer who, bool quiet = false)
    {
        if (IsWerewolf(who))
        {
            if (!quiet)
                Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolf.already")));
            return false;
        }
        who.modData[FormState.ModDataKey] = new FormState(FormState.Werewolf, Today).Encode();
        ApplyBuff(who);
        if (!quiet)
        {
            who.currentLocation?.playSound("wind");
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolf.changed")));
        }
        monitor.Log($"{who.Name} turned into a werewolf (day {Today}).", LogLevel.Debug);
        return true;
    }

    /// <summary>Back to human. False if they weren't changed.</summary>
    public static bool Revert(Farmer who, bool quiet = false)
    {
        bool was = who.modData.ContainsKey(FormState.ModDataKey);
        who.modData.Remove(FormState.ModDataKey);
        if (who.IsLocalPlayer)
            who.buffs.Remove(BuildInfo.WerewolfBuffId);
        if (was && !quiet)
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolf.human")));
        if (was)
            monitor.Log($"{who.Name} is human again.", LogLevel.Debug);
        return was;
    }

    /// <summary>Puts the buff back if the form is on but the buff is missing (e.g. after the game cleared buffs).</summary>
    public static void KeepBuff(Farmer who)
    {
        if (IsWerewolf(who) && !who.buffs.IsApplied(BuildInfo.WerewolfBuffId))
            ApplyBuff(who);
    }

    private static void ApplyBuff(Farmer who)
    {
        var rules = FormRules.Werewolf;
        var effects = new BuffEffects();
        effects.Speed.Value = rules.SpeedBonus;
        who.applyBuff(new Buff(
            id: BuildInfo.WerewolfBuffId,
            source: BuildInfo.ModName,
            displaySource: helper.Translation.Get("wolf.buff"),
            duration: Buff.ENDLESS,
            effects: effects,
            displayName: helper.Translation.Get("wolf.buff"),
            description: helper.Translation.Get("wolf.buff.description")));
    }
}
