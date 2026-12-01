using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewAlchemy.Witchcraft;

/// <summary>
/// The Grimoire item: using it opens the book. Also keeps the flags its pages and goals read (first change, abilities
/// tried, brews made, room tiers and power), so the book follows what the player has done.
/// </summary>
internal static class GrimoireBook
{
    private static IModHelper helper = null!;

    public static void Init(IModHelper modHelper)
    {
        helper = modHelper;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.GameLoop.DayStarted += (_, _) => Refresh(Game1.player);
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) =>
        {
            if (Context.IsWorldReady && Game1.ticks % 300 == 0)
                Refresh(Game1.player);
        };
    }

    /// <summary>What the player has: mail flags and events seen.</summary>
    public static Func<string, bool> Has(Farmer who) => flag => who.mailReceived.Contains(flag) || who.eventsSeen.Contains(flag);

    public static void Mark(Farmer who, string flag)
    {
        if (who.IsLocalPlayer)
            who.mailReceived.Add(flag);
    }

    /// <summary>Room tiers and the best power reached near any cauldron in the player's current place.</summary>
    public static void Refresh(Farmer who)
    {
        if (!Witchcraft.HasCauldron(who))
            return;
        int tier = WitchDecor.TierUnlocked(Witchcraft.BrewsMade(who));
        for (int t = 1; t <= tier; t++)
            Mark(who, Grimoire.TierFlag(t));
        if (who.currentLocation is { } location)
            foreach (var cauldron in location.furniture.Where(Witchcraft.IsCauldron))
            {
                int power = Witchcraft.PowerOf(location, cauldron);
                foreach (int goal in Grimoire.PowerGoals.Where(g => power >= g))
                    Mark(who, Grimoire.PowerFlag(goal));
            }
    }

    /// <summary>Nights to the player's next full Hollow Moon (filled in by the story; 0 before it starts).</summary>
    public static Func<Farmer, int> MoonNights = _ => 0;
    public static int NightsToMoon(Farmer who) => MoonNights(who);

    internal static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        string? held = Game1.player.ActiveObject?.QualifiedItemId;
        // Abigail's notebook (Episode 1) is the same book before it becomes the Grimoire: it opens at the mystery.
        bool notebook = held == "(O)" + Core.Story.HollowIds.AbigailsNotebook;
        if (!Context.IsPlayerFree || !e.Button.IsActionButton() || (held != WitchItems.Grimoire.QualifiedId && !notebook))
            return;
        helper.Input.Suppress(e.Button);
        Open(notebook ? Grimoire.Mystery : 0);
    }

    public static void Open(int chapter = 0)
    {
        Refresh(Game1.player);
        Game1.activeClickableMenu = new GrimoireMenu(chapter);
    }
}

/// <summary>Lets Mod Master's play tests press buttons through the Grimoire's input (IPlayTest.Action).</summary>
internal sealed class GrimoireInput
{
    internal void OnButtonPressed(object? sender, ButtonPressedEventArgs e) => GrimoireBook.OnButtonPressed(sender, e);
}
