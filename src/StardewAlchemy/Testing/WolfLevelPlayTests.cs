using Microsoft.Xna.Framework;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Core.Witchcraft;
using StardewAlchemy.Forms;
using StardewAlchemy.Witchcraft;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;
using StardewModdingAPI;
using SObject = StardewValley.Object;

namespace StardewAlchemy.Testing;

/// <summary>Play tests for the wolf levels (docs/wolf-levels.md).</summary>
internal static class WolfLevelPlayTests
{
    public static void Register(IModMasterTestApi tests)
    {
        tests.AddScenario("wolf-level-xp", "The wolf starts from the farmer's XP (at most level 5), then grows from combat (full as a wolf, half as a human) and farming (a quarter, capped a day), with a message and the new perk on a level up", Xp);
        tests.AddScenario("wolf-level-claws", "The claws hit harder with the wolf's level, in the Mines too; Moon Blood heals over time and Blood Frenzy on a kill", Claws);
        tests.AddScenario("wolf-level-moonfang", "At wolf level 10 a held pounce lands Moonfang: a shockwave that hits a monster two tiles away", Moonfang);
        tests.AddScenario("wolf-level-grimoire", "The Grimoire's Wolf level page shows the level, XP, claws and perks, and fits the page", Page);
        tests.AddScenario("wolf-claws-tools", "The claws mine stones and ore, chop a tree to a stump and away, and break a large stump once the wolf is strong enough, with the tools' drops and XP; a controller swipes the faced tile, a click turns the wolf", ClawTools);
        tests.AddScenario("wolf-sheds-fur", "A werewolf sheds wolf fur now and then (for brewing); a human doesn't", Fur);
        tests.AddCoverage("wolf-levels", "Wolf levels: XP, damage scaling and perks (docs/wolf-levels.md)",
            new[] { "wolf-level-xp", "wolf-level-claws", "wolf-level-moonfang", "wolf-level-grimoire", "wolf-claws-tools", "wolf-sheds-fur" });
    }

    private static Farmer Who => Game1.player;
    private static WerewolfAbilities Abilities => WerewolfAbilities.Instance;

    /// <summary>Runs a body with the wolf's saved level put back after (the selftest never saves, but later tests read it).</summary>
    private static string? saved;

    private static void Keep() => saved = Who.modData.TryGetValue(WolfLevel.ModDataKey, out string? s) ? s : null;

    private static void PutBack()
    {
        if (saved == null)
            Who.modData.Remove(WolfLevel.ModDataKey);
        else
            Who.modData[WolfLevel.ModDataKey] = saved;
    }

    private static int WolfXp => WolfLevels.State(Who)?.Xp ?? -1;

    private static IEnumerable<object?> Xp(IPlayTest t)
    {
        t.Reset();
        Keep();
        var who = Who;
        try
        {
            who.mailReceived.Add(Grimoire.FirstChange);
            Werewolf.Revert(who, quiet: true);

            t.Step("a new wolf starts from the farmer's XP");
            WolfLevels.Reset(who);
            yield return t.WaitTicks(20);
            int combat = who.experiencePoints[WolfLevels.CombatSkill], farming = who.experiencePoints[WolfLevels.FarmingSkill];
            t.Require("the wolf started", WolfLevels.State(who) != null);
            t.Check("seeded from combat and farming XP", WolfXp == WolfLevel.SeedXp(combat, farming), $"{WolfXp} from combat {combat}, farming {farming}");
            t.Check("at most level 5", WolfLevels.Of(who) <= 5);

            t.Step("combat XP as a human counts half");
            WolfLevels.SetLevel(who, 1);
            yield return t.WaitTicks(20);
            int before = WolfXp;
            who.gainExperience(WolfLevels.CombatSkill, 40);
            yield return t.WaitTicks(20);
            t.Check("+20 wolf XP", WolfXp - before == 20, $"{before} -> {WolfXp}");

            t.Step("farming XP counts a quarter");
            before = WolfXp;
            int todayBefore = WolfLevels.State(who)!.FarmingToday;
            who.gainExperience(WolfLevels.FarmingSkill, 40);
            yield return t.WaitTicks(20);
            int expected = Math.Min(10, WolfLevel.FarmingDailyCap - todayBefore);
            t.Check("+10 wolf XP (or up to the day's cap)", WolfXp - before == expected, $"{before} -> {WolfXp}, farming today was {todayBefore}");
            who.gainExperience(WolfLevels.FarmingSkill, 4000);
            yield return t.WaitTicks(20);
            t.Check("farming stops at the day's cap", WolfLevels.State(who)!.FarmingToday == WolfLevel.FarmingDailyCap, $"{WolfLevels.State(who)!.FarmingToday}");

            t.Step("combat XP as a wolf counts in full, and levels up");
            WolfLevels.SetLevel(who, 2);
            Werewolf.Transform(who, quiet: true);
            yield return t.WaitTicks(20);
            float speed2 = who.buffs.Speed;
            who.modData[WolfLevel.ModDataKey] = (WolfLevels.State(who)! with { Xp = WolfLevel.XpFor[3] - 10 }).Encode();
            who.gainExperience(WolfLevels.CombatSkill, 30);
            yield return t.WaitTicks(20);
            t.Check("+30 wolf XP", WolfXp == WolfLevel.XpFor[3] + 20, $"{WolfXp}");
            t.Check("reached level 3", WolfLevels.Of(who) == 3 && WolfLevels.LastLevelUp == 3);
            t.Check("the level 3 flag", who.mailReceived.Contains(WolfLevels.LevelFlag(3)));
            t.Check("Fleet Paws: one more speed", who.buffs.Speed >= speed2 + 1 - 0.01f, $"{speed2} -> {who.buffs.Speed}");
            t.Check("Thick Fur: defense", who.buffs.Defense >= 1, $"{who.buffs.Defense}");
            yield return t.Screenshot("level up message");
        }
        finally
        {
            Werewolf.Revert(who, quiet: true);
            PutBack();
        }
    }

    private static GreenSlime Slime(GameLocation location, Vector2 tile, int health)
    {
        var slime = new GreenSlime(tile * 64f, 0);
        location.characters.Add(slime);
        slime.stunTime.Value = 60_000;
        slime.Health = slime.MaxHealth = health;
        slime.resilience.Value = 0;
        return slime;
    }

    /// <summary>Health a stunned slime in front loses to one swipe (two hits) at a wolf level.</summary>
    private static IEnumerable<object?> SwipeAt(IPlayTest t, GameLocation location, int level, List<int> lost)
    {
        var who = Who;
        WolfLevels.SetLevel(who, level);
        var slime = Slime(location, Utility.getTranslatedVector2(who.Tile, who.FacingDirection, 1), 100_000);
        yield return t.WaitTicks(2);
        t.Check($"swipe starts at level {level}", Abilities.Swipe());
        yield return t.WaitTicks(40);
        lost.Add(100_000 - slime.Health);
        location.characters.Remove(slime);
    }

    private static IEnumerable<object?> Claws(IPlayTest t)
    {
        t.Reset();
        Keep();
        var who = Who;
        try
        {
            t.Step("on the surface");
            Werewolf.Revert(who, quiet: true);
            t.StandAt(t.Tile(3, 3), 1);
            t.HoldNothing();
            Werewolf.Transform(who, quiet: true);
            yield return t.WaitTicks(10);
            var lost = new List<int>();
            foreach (int level in new[] { 0, 5, 10 })
                foreach (var s in SwipeAt(t, t.Location, level, lost))
                    yield return s;
            t.Check("level 0 swipe: two hits of 5-8", lost[0] >= 10, $"lost {lost[0]}");
            t.Check("level 5 swipe: two hits of 24-32", lost[1] >= 48, $"lost {lost[1]}");
            t.Check("level 10 swipe: two hits of 60-80 (Galaxy Sword)", lost[2] >= 120, $"lost {lost[2]}");
            t.Check("each level hits harder", lost[0] < lost[1] && lost[1] < lost[2], string.Join(", ", lost));

            t.Step("Moon Blood heals over time (level 5)");
            WolfLevels.SetLevel(who, 5);
            who.health = who.maxHealth - 10;
            int health = who.health;
            yield return t.WaitTicks(60 * 5);
            t.Check("healed about 1 every 2 seconds", who.health - health is >= 2 and <= 4, $"{health} -> {who.health}");

            t.Step("Blood Frenzy heals on a kill (level 8)");
            WolfLevels.SetLevel(who, 8);
            yield return t.WaitTicks(2);
            who.health = who.maxHealth - 20;
            health = who.health;
            Slime(t.Location, Utility.getTranslatedVector2(who.Tile, who.FacingDirection, 1), 1);
            int healedBefore = Abilities.KillHealed;
            t.Check("swipe starts", Abilities.Swipe());
            yield return t.WaitTicks(40);
            t.Check("the kill healed 5", Abilities.KillHealed - healedBefore == 5 && who.health >= health + 5, $"{health} -> {who.health}");

            t.Step("in the Mines");
            Werewolf.Revert(who, quiet: true);
            var mine = MineShaft.GetMine("UndergroundMine5");
            var tile = mine.tileBeneathLadder;
            foreach (var s in t.Visit(mine, tile - new Vector2(2, 2)))
                yield return s;
            yield return t.WaitTicks(30);
            t.Require("in the Mines", who.currentLocation is MineShaft);
            mine.characters.Clear();
            t.StandAt(tile, 2);
            t.HoldNothing();
            Werewolf.Transform(who, quiet: true);
            yield return t.WaitTicks(10);
            var under = new List<int>();
            foreach (int level in new[] { 0, 10 })
                foreach (var s in SwipeAt(t, mine, level, under))
                    yield return s;
            t.Check("level 0 underground: two hits of 10-16 (twice the surface)", under[0] >= 20, $"lost {under[0]}");
            t.Check("level 10 underground: two hits of 75-100 (Infinity Blade)", under[1] >= 150, $"lost {under[1]}");
            yield return t.Screenshot("a level 10 swipe in the Mines");
        }
        finally
        {
            Werewolf.Revert(who, quiet: true);
            PutBack();
        }
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> Moonfang(IPlayTest t)
    {
        t.Reset();
        Keep();
        var who = Who;
        try
        {
            Werewolf.Revert(who, quiet: true);
            t.StandAt(t.Tile(1, 2), 1);
            t.HoldNothing();
            Werewolf.Transform(who, quiet: true);
            who.Stamina = who.MaxStamina;
            yield return t.WaitTicks(10);
            // Two tiles below where the pounce lands (3 tiles right): out of a plain pounce's reach, inside Moonfang's.
            var far = t.Tile(1 + WerewolfRules.PounceTiles, 4);

            t.Step("a plain pounce at level 3 misses it");
            WolfLevels.SetLevel(who, 3);
            var slime = Slime(t.Location, far, 100_000);
            t.Require("pounce starts", Abilities.Pounce(moonfang: true));
            t.Check("no Moonfang before level 10", !Abilities.LastPounceMoonfang);
            yield return t.WaitTicks(45);
            t.Check("the slime two tiles off is untouched", slime.Health == 100_000, $"{slime.Health}");
            t.Location.characters.Remove(slime);

            t.Step("Moonfang at level 10 hits it");
            WolfLevels.SetLevel(who, 10);
            t.StandAt(t.Tile(1, 2), 1);
            yield return t.WaitTicks(60 * 3);
            slime = Slime(t.Location, far, 100_000);
            slime.stunTime.Value = 0;
            who.Stamina = who.MaxStamina;
            t.Require("pounce starts again", Abilities.Pounce(moonfang: true));
            t.Check("it is a Moonfang", Abilities.LastPounceMoonfang);
            yield return t.WaitTicks(25);
            yield return t.Screenshot("Moonfang shockwave");
            yield return t.WaitTicks(20);
            var (min, _) = WolfLevel.MoonfangDamage(10, underground: false);
            t.Check("the slime two tiles off is hit hard", 100_000 - slime.Health >= min, $"lost {100_000 - slime.Health}, minimum {min}");
            t.Check("and stunned", slime.stunTime.Value > 0);
            t.Check("the Moonfang flag", who.mailReceived.Contains(Grimoire.Used("Moonfang")));
            t.Location.characters.Remove(slime);
        }
        finally
        {
            Werewolf.Revert(who, quiet: true);
            PutBack();
        }
    }

    private static IEnumerable<object?> Fur(IPlayTest t)
    {
        t.Reset();
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        t.StandAt(t.Tile(3, 3), 2);
        yield return t.WaitTicks(5);
        t.Check("a human sheds nothing", !Witchcraft.Witchcraft.ShedFur(force: true));
        Werewolf.Transform(who, quiet: true);
        yield return t.WaitTicks(5);
        t.Check("about 4-5 tufts a full wolf day", Witchcraft.Witchcraft.ShedChance * 6 * 20 is >= 3 and <= 6);
        int before = who.Items.CountId(WitchItems.WolfFur.QualifiedId);
        t.Require("a werewolf sheds", Witchcraft.Witchcraft.ShedFur(force: true));
        yield return t.WaitTicks(5);
        yield return t.Screenshot("a tuft of wolf fur shed");
        yield return t.WaitTicks(120);
        bool onGround = t.Location.debris.Any(d => d.item?.QualifiedItemId == WitchItems.WolfFur.QualifiedId);
        t.Check("the fur drops and is picked up (or lies by the wolf)", who.Items.CountId(WitchItems.WolfFur.QualifiedId) > before || onGround);
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Page(IPlayTest t)
    {
        t.Reset();
        Keep();
        var who = Who;
        try
        {
            who.mailReceived.Add(Grimoire.FirstChange);
            foreach (int level in new[] { 4, 10 })
            {
                WolfLevels.SetLevel(who, level);
                who.modData[WolfLevel.ModDataKey] = (WolfLevels.State(who)! with { Xp = WolfLevel.XpFor[level] + (level < 10 ? 200 : 0) }).Encode();
                GrimoireBook.Open(Grimoire.Werewolf);
                yield return t.WaitTicks(5);
                if (Game1.activeClickableMenu is not GrimoireMenu menu)
                {
                    t.Check("the Grimoire is open", false);
                    yield break;
                }
                menu.Choose("wolf.level");
                yield return t.WaitTicks(3);
                t.Check($"level {level}: the page fits", menu.PageBottom <= menu.yPositionOnScreen + menu.height - 16, $"ends {menu.PageBottom}, book ends {menu.yPositionOnScreen + menu.height}");
                yield return t.Screenshot($"the Wolf level page at level {level}");
                Game1.exitActiveMenu();
                yield return t.WaitTicks(5);
            }
        }
        finally
        {
            if (Game1.activeClickableMenu is GrimoireMenu)
                Game1.exitActiveMenu();
            PutBack();
        }
    }

    // ---- Claws as tools ----

    /// <summary>How many of an item the player has picked up or is lying on the ground.</summary>
    private static int Dropped(IPlayTest t, string qualifiedId) =>
        t.Carried(qualifiedId) + t.Location.debris.Where(d => (d.item?.QualifiedItemId ?? ItemRegistry.QualifyItemId(d.itemId.Value)) == qualifiedId)
            .Sum(d => d.item?.Stack ?? Math.Max(1, d.Chunks.Count));

    /// <summary>Swipes until <paramref name="gone"/> holds (at most <paramref name="max"/> swipes); the number of swipes.</summary>
    private static IEnumerable<object?> SwipeUntil(IPlayTest t, Func<bool> gone, int max, List<int> swipes, Func<bool>? swipe = null)
    {
        int n = 0;
        while (!gone() && n < max)
        {
            Who.Stamina = Who.MaxStamina;
            bool started = swipe?.Invoke() ?? Abilities.Swipe();
            if (started)
                n++;
            yield return t.WaitTicks(36);
        }
        swipes.Add(n);
    }

    private static IEnumerable<object?> ClawTools(IPlayTest t)
    {
        t.Reset();
        Keep();
        var who = Who;
        var location = t.Location;
        var front = t.Tile(4, 3);
        int mining = who.experiencePoints[3], foraging = who.experiencePoints[2];
        try
        {
            Werewolf.Revert(who, quiet: true);
            t.StandAt(t.Tile(3, 3), 1);
            t.HoldNothing();
            t.ClearBackpack();
            WolfLevels.SetLevel(who, 0);
            Werewolf.Transform(who, quiet: true);
            yield return t.WaitTicks(10);
            var swipes = new List<int>();

            t.Step("a controller swipe mines a stone in front (the cursor elsewhere)");
            location.objects.Remove(front);
            location.objects.Add(front, ItemRegistry.Create<SObject>("(O)343"));
            // (A plain stone drops stone and Mining XP only outdoors, by the game's rules; the scratch room is indoors, so the ore checks them.)
            float stamina = who.Stamina;
            t.Check("the controller's tool button swipes", t.Press(SButton.ControllerX, t.Tile(3, 5), mouse: false));
            yield return t.WaitTicks(2);
            t.Check("still facing the stone", who.FacingDirection == 1, $"{who.FacingDirection}");
            yield return t.WaitTicks(36);
            foreach (var s in SwipeUntil(t, () => !location.objects.ContainsKey(front), 6, swipes))
                yield return s;
            t.Check("the stone is mined", !location.objects.ContainsKey(front), $"{swipes[^1]} more swipes");
            t.Check("it cost energy", who.Stamina < who.MaxStamina || who.Stamina < stamina);

            t.Step("copper ore");
            location.objects.Add(front, ItemRegistry.Create<SObject>("(O)751"));
            int copper = Dropped(t, "(O)378");
            foreach (var s in SwipeUntil(t, () => !location.objects.ContainsKey(front), 8, swipes))
                yield return s;
            t.Check("the node is mined", !location.objects.ContainsKey(front), $"{swipes[^1]} swipes");
            t.Check("it dropped copper ore", Dropped(t, "(O)378") > copper, $"{copper} -> {Dropped(t, "(O)378")}");
            t.Check("Mining XP", who.experiencePoints[3] > mining, $"{mining} -> {who.experiencePoints[3]}");

            t.Step("a click on the tile below turns the wolf and cuts the weed there");
            var below = t.Tile(3, 4);
            location.objects.Remove(below);
            location.objects.Add(below, ItemRegistry.Create<SObject>("(O)784"));
            t.Check("the click swipes", t.Press(SButton.MouseLeft, below));
            yield return t.WaitTicks(40);
            t.Check("faces down", who.FacingDirection == 2, $"{who.FacingDirection}");
            t.Check("the weed is cut", !location.objects.ContainsKey(below));
            who.faceDirection(1);

            t.Step("chop a tree, then its stump");
            location.terrainFeatures.Remove(front);
            var tree = new StardewValley.TerrainFeatures.Tree("1", 5);
            location.terrainFeatures.Add(front, tree);
            int wood = Dropped(t, "(O)388");
            foreach (var s in SwipeUntil(t, () => tree.stump.Value || tree.health.Value <= 0, 10, swipes))
                yield return s;
            yield return t.Screenshot("the tree falls");
            yield return t.WaitUntil(() => tree.stump.Value && !tree.falling.Value, "the tree to fall", 300);
            t.Check("the tree falls to a stump", tree.stump.Value, $"{swipes[^1]} swipes");
            yield return t.WaitTicks(30);
            t.Check("it dropped wood", Dropped(t, "(O)388") > wood, $"{wood} -> {Dropped(t, "(O)388")}");
            t.Check("Foraging XP", who.experiencePoints[2] > foraging, $"{foraging} -> {who.experiencePoints[2]}");
            foreach (var s in SwipeUntil(t, () => !location.terrainFeatures.ContainsKey(front), 8, swipes))
                yield return s;
            t.Check("the stump is gone", !location.terrainFeatures.ContainsKey(front), $"{swipes[^1]} swipes");

            t.Step("a large stump is too much at wolf level 0");
            var clump = new StardewValley.TerrainFeatures.ResourceClump(600, 2, 2, front);
            location.resourceClumps.Add(clump);
            WolfClaws.LastNeededLevel = 0;
            t.Require("swipe", Abilities.Swipe());
            yield return t.WaitTicks(40);
            t.Check("still there", location.resourceClumps.Contains(clump));
            t.Check("it asks for wolf level 2", WolfClaws.LastNeededLevel == 2, $"{WolfClaws.LastNeededLevel}");

            t.Step("at wolf level 2 the claws chop it");
            WolfLevels.SetLevel(who, 2);
            int hardwood = Dropped(t, "(O)709");
            foraging = who.experiencePoints[2];
            foreach (var s in SwipeUntil(t, () => !location.resourceClumps.Contains(clump), 10, swipes))
                yield return s;
            t.Check("the large stump is gone", !location.resourceClumps.Contains(clump), $"{swipes[^1]} swipes");
            yield return t.WaitTicks(30);
            t.Check("it dropped hardwood", Dropped(t, "(O)709") > hardwood, $"{hardwood} -> {Dropped(t, "(O)709")}");
            t.Check("Foraging XP", who.experiencePoints[2] > foraging, $"{foraging} -> {who.experiencePoints[2]}");
        }
        finally
        {
            location.resourceClumps.RemoveWhere(c => c.getBoundingBox().Intersects(new Rectangle((int)front.X * 64, (int)front.Y * 64, 128, 128)));
            location.terrainFeatures.Remove(front);
            location.objects.Remove(front);
            Werewolf.Revert(who, quiet: true);
            PutBack();
        }
    }
}
