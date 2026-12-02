using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Core.Witchcraft;
using StardewAlchemy.Forms;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;

namespace StardewAlchemy.Testing;

/// <summary>Play tests for the extra forms: the Wolfman underground and the cat, crow and toad tonics (art list rows 54-56).</summary>
internal static class FormPlayTests
{
    private static IModMasterTestApi api = null!;
    private static Farmer Who => Game1.player;

    public static void Register(IModMasterTestApi tests)
    {
        api = tests;
        tests.AddScenario("forms-small", "Each tonic turns you into its small form (drawn from its sheet, no tools), its trick works, villagers react, Wolfsbane and the clock turn you back", Small);
        tests.AddScenario("forms-wolfman", "A werewolf in the Mines keeps the same werewolf art (the Wolfman art is switched off), and the claw swipe hits twice as hard", WolfmanTest);
        tests.AddCoverage("forms", "More forms: the Wolfman and the small forms", new[] { "forms-small", "forms-wolfman" });
    }

    private static Rectangle AreaAround(Farmer who)
    {
        var feet = WerewolfRenderer.FeetInWorld(who);
        return new Rectangle((int)feet.X - 128, (int)feet.Y - 224, 256, 256);
    }

    private static IEnumerable<object?> Small(IPlayTest t)
    {
        t.Reset();
        var who = Who;
        foreach (var (recipe, form) in Brewing.FormTonics)
        {
            t.Step("drink the " + recipe.Name);
            Werewolf.Revert(who, quiet: true);
            t.StandAt(t.Tile(4, 3), 2);
            t.HoldNothing();
            yield return t.WaitTicks(2);
            var human = api.ApiVersion >= 3 ? t.RenderWorld(AreaAround(who), b => who.draw(b)) : null;
            Witchcraft.Witchcraft.Drink(who, recipe.Output, 0);
            yield return t.WaitTicks(5);
            t.Require($"is a {form.Name}", SmallForms.Of(who) == form, Werewolf.FormOf(who));
            t.Check("it lasts the tonic's hours", SmallForms.Until(who) == form.EndsAt(Game1.timeOfDay, 0) || SmallForms.Until(who) == form.EndsAt(Game1.timeOfDay - 10, 0), $"until {SmallForms.Until(who)}");
            t.Check("the form's speed buff is on", who.buffs.IsApplied(SmallForms.BuffId));
            t.Check("no tools", FormRules.For(form.Name).BlocksTools);

            if (human != null)
            {
                var drawn = t.RenderWorld(AreaAround(who), b => who.draw(b));
                t.Check($"the {form.Name} is drawn, not the farmer", drawn.Compare(human).ChangedPixels > 200, drawn.Compare(human).Summary);
                t.Check($"the {form.Name} is small (under a tile and a half tall)", drawn.Bounds().Height <= 96, drawn.Bounds().ToString());
            }
            for (int facing = 0; facing < 4; facing++)
            {
                who.FacingDirection = facing;
                yield return t.WaitTicks(2);
            }
            who.FacingDirection = 2;
            yield return t.Screenshot($"the {form.Name} form");

            t.Step("the " + form.Name + "'s trick");
            NPC? lewis = null;
            if (form == SmallForm.Cat && Game1.getCharacterFromName("Lewis") is { } npc)
            {
                lewis = npc;
                t.PlaceNpc(npc, t.Location, t.Tile(5, 4), 3);
                yield return t.WaitTicks(5);
            }
            int before = who.friendshipData.TryGetValue("Lewis", out var f0) ? f0.Points : 0;
            // The tool button goes through the game's own handler (the patch turns it into the trick).
            Game1.pressUseToolButton();
            yield return t.WaitTicks(10);
            t.Check("the tool button does the trick", who.mailReceived.Contains(Grimoire.Used("Trick_" + form.Name)));
            if (lewis != null)
            {
                t.Check("Lewis melts (a heart)", lewis.isEmoting && lewis.CurrentEmote == Character.heartEmote, $"emoting {lewis.isEmoting}, {lewis.CurrentEmote}");
                if (who.friendshipData.TryGetValue("Lewis", out var f1))
                    t.Check("a little friendship, once a day", f1.Points == Math.Min(before + SmallFormRules.MeowFriendship, f1.Points), $"{before} -> {f1.Points}");
                yield return t.Screenshot("the cat meows at Lewis");
                t.Step("talk to Lewis as a cat");
                lewis.isEmoting = false;
                t.Check("talking makes Lewis react instead", lewis.checkAction(who, t.Location) && lewis.isEmoting);
                yield return t.WaitTicks(10);
                t.Check("no dialogue box", Game1.activeClickableMenu == null, Game1.activeClickableMenu?.GetType().Name ?? "");
                Game1.activeClickableMenu = null;
                t.Location.characters.Remove(lewis);
                lewis.currentLocation = null;
                Game1.warpCharacter(lewis, lewis.DefaultMap, new Point((int)lewis.DefaultPosition.X / 64, (int)lewis.DefaultPosition.Y / 64));
            }
            yield return t.WaitTicks(50);
            if (form == SmallForm.Crow)
            {
                for (int i = 0; i < 30; i++)
                {
                    SmallForms.Trick(who);
                    yield return t.WaitTicks(45);
                }
                int shinies = who.modData.TryGetValue(SmallForms.ShiniesKey, out string? s) && int.TryParse(s, out int n) ? n : 0;
                t.Check("cawing turns up shiny things, three a day at most", shinies is > 0 and <= SmallFormRules.ShiniesPerDay, $"{shinies} found");
                t.Location.debris.Clear();
            }

            t.Step("turn back");
            if (form == SmallForm.Toad)
            {
                // The clock: the tonic wears off on its own.
                who.modData[SmallForms.UntilKey] = Game1.timeOfDay.ToString();
                yield return t.WaitTicks(60);
                t.Check("the toad wears off when its time is up", SmallForms.Of(who) == null, Werewolf.FormOf(who));
            }
            else
            {
                Witchcraft.Witchcraft.Drink(who, WitchItems.WolfsbaneDraught, 0);
                yield return t.WaitTicks(60);
                t.Check("Wolfsbane turns the " + form.Name + " back", SmallForms.Of(who) == null, Werewolf.FormOf(who));
            }
            t.Check("the buff goes with it", !who.buffs.IsApplied(SmallForms.BuffId));
        }
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> WolfmanTest(IPlayTest t)
    {
        t.Reset();
        var who = Who;
        var mine = MineShaft.GetMine("UndergroundMine5");
        var tile = mine.tileBeneathLadder;
        foreach (var s in t.Visit(mine, tile - new Vector2(2, 2)))
            yield return s;
        yield return t.WaitTicks(30);
        t.Require("in the Mines", who.currentLocation is MineShaft, who.currentLocation?.Name ?? "");
        mine.characters.Clear();
        t.StandAt(tile, 2);
        t.HoldNothing();
        Werewolf.Transform(who, quiet: true);
        who.Stamina = who.MaxStamina;
        yield return t.WaitTicks(10);
        t.Require("is a werewolf", Werewolf.IsWerewolf(who));
        t.Check("counts as underground (double damage)", WerewolfRenderer.IsUnderground(who));
        t.Check("keeps the werewolf art (no Wolfman)", !WerewolfRenderer.IsWolfman(who));
        if (api.ApiVersion >= 3)
        {
            var drawn = t.RenderWorld(AreaAround(who), b => who.draw(b));
            int cell = WerewolfRenderer.Frame(who).Source.Height * 4;
            t.Check("draws the werewolf sheet, not the taller Wolfman", drawn.Bounds().Height is > 0 && drawn.Bounds().Height <= cell + 8,
                $"{drawn.Bounds()}, werewolf cell {cell}px");
        }
        for (int facing = 0; facing < 4; facing++)
        {
            who.FacingDirection = facing;
            yield return t.WaitTicks(2);
        }
        who.FacingDirection = 2;
        yield return t.Screenshot("the werewolf in the Mines");

        t.Step("claw swipe");
        var front = Utility.getTranslatedVector2(who.Tile, 2, 1);
        var slime = new GreenSlime(front * 64f, 0);
        mine.characters.Add(slime);
        slime.stunTime.Value = 60_000;
        slime.Health = slime.MaxHealth = 500;
        slime.resilience.Value = 0;
        int health = slime.Health;
        t.Check("swipe starts", WerewolfAbilities.Instance.Swipe());
        yield return t.WaitTicks(12);
        yield return t.Screenshot("the werewolf's claw swipe in the Mines");
        yield return t.WaitTicks(30);
        int lost = health - slime.Health;
        var (min, _) = WolfLevel.SwipeDamage(WolfLevels.Of(who), underground: true);
        t.Check("the swipe hits harder underground", lost >= min, $"lost {lost}, underground minimum {min} per hit");
        t.Check("the Grimoire's Wolfman goal", who.mailReceived.Contains(Grimoire.Used("Wolfman")));
        mine.characters.Remove(slime);
        Werewolf.Revert(who, quiet: true);
        foreach (var s in t.GoHome())
            yield return s;
    }
}
