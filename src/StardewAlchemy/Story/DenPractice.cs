using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using W = StardewAlchemy.Core.Story.HollowWolf;

namespace StardewAlchemy.Story;

/// <summary>
/// The den practice fight, a play-test shortcut (user, 2026-12-02; modelled on Mod Master's Combat lab "Fight the chosen
/// boss" button): heals you and takes you straight into the Hollow Wolf fight from anywhere, at any point in the story.
/// Nothing in the story changes: no scenes, no flags, no rewards. Win, lose or walk out and you're put back where you
/// were. It shows as a button in Mod Master's settings (Debug tools on), and as the console command <c>alchemy_den</c>.
/// </summary>
internal static class DenPractice
{
    public const string ButtonLabel = "Fight the Hollow Wolf (practice)";
    public const string ButtonTooltip = "Heals you and takes you straight into the den boss fight, at any point in the story. "
        + "Nothing in the story changes. Win, lose or walk out and you're back where you were.";

    private static IMonitor monitor = null!;
    private static (string Location, Point Tile, int Facing)? returnTo;
    private static double startedMs;

    /// <summary>True from the launch until you're back where you were.</summary>
    public static bool Active { get; private set; }

    /// <summary>The last practice's result, for the play tests: "won", "lost" or "left".</summary>
    public static string LastResult { get; private set; } = "";

    private static Action? storyVictory, storyDefeat;

    public static void Init(IModHelper helper, IMonitor modMonitor)
    {
        monitor = modMonitor;
        helper.Events.Player.Warped += OnWarped;
        helper.Events.GameLoop.DayEnding += (_, _) => End("left", warpBack: false);
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => { Active = false; returnTo = null; };
        helper.ConsoleCommands.Add("alchemy_den", "Practice the Hollow Wolf fight: heals you and takes you into the den fight now. The story doesn't change; you're put back after.", (_, _) =>
        {
            string? why = Launch();
            if (why != null)
                monitor.Log(why, LogLevel.Warn);
        });
    }

    /// <summary>Starts a practice fight. Returns why it can't, or null.</summary>
    public static string? Launch()
    {
        if (!Context.IsWorldReady)
            return Say("Load a save first, then start the practice fight.");
        if (!Context.IsMainPlayer)
            return Say("Only the host (or a single player) can start the practice fight.");
        if (Game1.eventUp || Game1.CurrentEvent != null || Game1.isFestival())
            return Say("Finish the scene or festival first.");
        if (Active || HollowWolfFight.Active)
            return Say("A Hollow Wolf fight is already on.");
        var who = Game1.player;
        Game1.exitActiveMenu();
        Forms.Werewolf.Revert(who, quiet: true);
        if (who.isRidingHorse())
            who.mount?.dismount();
        if (who.currentLocation?.Name != W.DenLocation)
            returnTo = (who.currentLocation?.NameOrUniqueName ?? "Farm", who.TilePoint, who.FacingDirection);
        Active = true;
        LastResult = "";
        Heal(who);
        // Abigail's lure is part of the fight; a spare for practice.
        if (!who.Items.ContainsId("(O)" + Ids.AbigailsLure))
            who.addItemByMenuIfNecessary(ItemRegistry.Create("(O)" + Ids.AbigailsLure));
        monitor.Log("Den practice: into the Hollow Wolf fight.", LogLevel.Info);
        if (who.currentLocation?.Name == W.DenLocation)
            StartFight(who.currentLocation);
        else
            HollowDen.Enter(who);
        return null;
    }

    /// <summary>Episode 5 asks this before playing the den's story: true while a practice runs, so the story stays out of it.</summary>
    public static bool Handles(GameLocation den)
    {
        if (!Active)
            return false;
        DelayedAction.functionAfterDelay(() => StartFight(den), 600);
        return true;
    }

    private static void StartFight(GameLocation den)
    {
        if (!Active || Game1.player.currentLocation != den)
            return;
        // The story's own endings wait until the practice is over.
        storyVictory = HollowWolfFight.OnVictory;
        storyDefeat = HollowWolfFight.OnDefeat;
        HollowWolfFight.OnVictory = () => End("won", warpBack: true);
        HollowWolfFight.OnDefeat = () => End("lost", warpBack: true);
        HollowWolfFight.Start(den);
        startedMs = Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;
        Game1.addHUDMessage(new HUDMessage("Practice fight: the story won't change. Walk out of the den to stop."));
    }

    private static void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (Active && e.IsLocalPlayer && e.OldLocation?.Name == W.DenLocation && e.NewLocation?.Name != W.DenLocation)
            End("left", warpBack: false);
    }

    private static void End(string result, bool warpBack)
    {
        if (!Active)
            return;
        Active = false;
        LastResult = result;
        var den = Game1.getLocationFromName(W.DenLocation);
        if (result != "won")
            HollowWolfFight.Stop(den);
        if (storyVictory != null || storyDefeat != null)
        {
            HollowWolfFight.OnVictory = storyVictory;
            HollowWolfFight.OnDefeat = storyDefeat;
            storyVictory = storyDefeat = null;
        }
        double secs = ((Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0) - startedMs) / 1000;
        string text = result switch
        {
            "won" => $"Practice fight won in {(int)secs / 60}:{(int)secs % 60:00}.",
            "lost" => "Practice fight lost. Try again from the settings.",
            _ => "Practice fight stopped.",
        };
        monitor.Log("Den practice: " + text, LogLevel.Info);
        var who = Game1.player;
        var back = returnTo;
        returnTo = null;
        if (!warpBack)
        {
            Game1.addHUDMessage(new HUDMessage(text));
            return;
        }
        DelayedAction.functionAfterDelay(() =>
        {
            HollowWolfFight.Stop(den);
            Game1.globalFadeToBlack(() =>
            {
                if (back is { } b)
                    Game1.warpFarmer(b.Location, b.Tile.X, b.Tile.Y, b.Facing);
                else
                    Game1.warpFarmer("Forest", HollowDen.EnterX, HollowDen.EnterY, 2);
                Heal(who);
                Game1.addHUDMessage(new HUDMessage(text));
            });
        }, result == "won" ? 1500 : 300);
    }

    private static void Heal(Farmer who)
    {
        who.health = who.maxHealth;
        who.stamina = who.MaxStamina;
    }

    private static string Say(string why)
    {
        if (Context.IsWorldReady)
            Game1.addHUDMessage(new HUDMessage(why, HUDMessage.error_type));
        return why;
    }
}
