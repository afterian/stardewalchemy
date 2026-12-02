using StardewAlchemy.Core.Forms;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Forms;

/// <summary>
/// The wolf's level for each player (docs/wolf-levels.md): kept in the player's modData (so co-op players see it),
/// fed by the local player's combat and farming XP (polled, so XP from anywhere counts), with a message on each level up.
/// The wolf starts at its first change; an existing save's wolf is seeded from the farmer's XP (at most level 5).
/// </summary>
internal static class WolfLevels
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;
    private static int ticks;

    public const int CombatSkill = 4, FarmingSkill = 0;

    public static string LevelFlag(int level) => Ids.Flag("WolfLevel" + level);

    /// <summary>For play tests: the last level reached by levelling up (not by a set).</summary>
    public static int LastLevelUp { get; private set; } = -1;

    public static void Init(IModHelper modHelper, IMonitor modMonitor)
    {
        helper = modHelper;
        monitor = modMonitor;
        helper.Events.GameLoop.UpdateTicked += (_, _) =>
        {
            if (Context.IsWorldReady && ++ticks % 15 == 0)
                Track(Game1.player);
        };
        helper.Events.GameLoop.SaveLoaded += (_, _) => Track(Game1.player);
        helper.ConsoleCommands.Add("alchemy_wolflevel", "Shows your wolf level and XP, or sets it: alchemy_wolflevel <0-10>.", (_, args) =>
        {
            if (!Context.IsWorldReady)
            {
                monitor.Log("Load a save first.", LogLevel.Info);
                return;
            }
            if (args.Length > 0 && int.TryParse(args[0], out int level))
                SetLevel(Game1.player, level);
            var s = State(Game1.player);
            monitor.Log(s == null ? "No wolf yet (it starts at the first change)." : $"Wolf level {s.Level}, {s.Xp} wolf XP (next level at {(s.Level >= WolfLevel.Max ? "-" : WolfLevel.XpFor[s.Level + 1])}), farming gave {s.FarmingToday}/{WolfLevel.FarmingDailyCap} today.", LogLevel.Info);
        });
    }

    public static WolfXpState? State(Farmer who) =>
        who.modData.TryGetValue(WolfLevel.ModDataKey, out string? stored) ? WolfXpState.Decode(stored) : null;

    /// <summary>Any player's wolf level (0 before the wolf starts).</summary>
    public static int Of(Farmer who) => State(who)?.Level ?? 0;

    private static bool HasWolf(Farmer who) => who.mailReceived.Contains(Grimoire.FirstChange) || Werewolf.IsWerewolf(who);

    /// <summary>Catches the local player's wolf up with their XP, starting it on the first change.</summary>
    public static void Track(Farmer who)
    {
        if (!who.IsLocalPlayer || !HasWolf(who))
            return;
        int combat = who.experiencePoints[CombatSkill], farming = who.experiencePoints[FarmingSkill];
        var old = State(who);
        if (old == null)
        {
            var start = WolfXpState.Start(combat, farming, Werewolf.Today);
            Save(who, start);
            Flags(who, start.Level);
            monitor.Log($"{who.Name}'s wolf starts at level {start.Level} ({start.Xp} wolf XP from {combat} combat and {farming} farming XP).", LogLevel.Debug);
            Werewolf.RefreshBuff(who);
            if (start.Level > 0)
                Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolflevel.start", new { level = start.Level }), 1));
            return;
        }
        var now = old.Update(combat, farming, Werewolf.IsWerewolf(who), Werewolf.Today);
        if (ReferenceEquals(now, old))
            return;
        Save(who, now);
        if (now.Level > old.Level)
            LevelUp(who, old.Level, now.Level);
    }

    private static void Save(Farmer who, WolfXpState s) => who.modData[WolfLevel.ModDataKey] = s.Encode();

    private static void LevelUp(Farmer who, int from, int to)
    {
        LastLevelUp = to;
        Flags(who, to);
        for (int l = from + 1; l <= to; l++)
        {
            string perk = WolfLevel.PerkAt(l) is { } p ? helper.Translation.Get($"wolflevel.perk.{p.Id}.name") : "";
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("wolflevel.up", new { level = l, perk }), 1));
        }
        Game1.playSound("achievement");
        if (Werewolf.IsWerewolf(who))
        {
            DelayedAction.playSoundAfterDelay("dog_bark", 400);
            Werewolf.RefreshBuff(who);
        }
        monitor.Log($"{who.Name}'s wolf reached level {to}.", LogLevel.Debug);
    }

    private static void Flags(Farmer who, int level)
    {
        for (int l = 1; l <= level; l++)
            who.mailReceived.Add(LevelFlag(l));
    }

    /// <summary>Sets the local player's wolf to the start of a level (console and play tests); no level-up message.</summary>
    public static void SetLevel(Farmer who, int level)
    {
        level = Math.Clamp(level, 0, WolfLevel.Max);
        var s = State(who) ?? WolfXpState.Start(who.experiencePoints[CombatSkill], who.experiencePoints[FarmingSkill], Werewolf.Today);
        Save(who, s with { Xp = WolfLevel.XpFor[level], LastCombat = who.experiencePoints[CombatSkill], LastFarming = who.experiencePoints[FarmingSkill] });
        Flags(who, level);
        if (Werewolf.IsWerewolf(who))
            Werewolf.RefreshBuff(who);
    }

    /// <summary>For play tests: forgets the wolf's level (the next tick starts it again from the farmer's XP).</summary>
    public static void Reset(Farmer who)
    {
        who.modData.Remove(WolfLevel.ModDataKey);
        LastLevelUp = -1;
    }
}
