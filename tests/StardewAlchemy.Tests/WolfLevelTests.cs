using StardewAlchemy.Core.Forms;

namespace StardewAlchemy.Tests;

public class WolfLevelTests
{
    [Fact]
    public void LevelsFromXp()
    {
        Assert.Equal(0, WolfLevel.LevelFor(0));
        Assert.Equal(0, WolfLevel.LevelFor(99));
        Assert.Equal(1, WolfLevel.LevelFor(100));
        Assert.Equal(5, WolfLevel.LevelFor(1850));
        Assert.Equal(9, WolfLevel.LevelFor(9999));
        Assert.Equal(10, WolfLevel.LevelFor(10_000));
        Assert.Equal(10, WolfLevel.LevelFor(1_000_000));
        Assert.Equal((50, 350), WolfLevel.Progress(350));
        Assert.Equal((0, 0), WolfLevel.Progress(20_000));
    }

    [Fact]
    public void EachLevelNeedsMoreThanTheLast()
    {
        for (int l = 2; l <= WolfLevel.Max; l++)
            Assert.True(WolfLevel.XpFor[l] - WolfLevel.XpFor[l - 1] > WolfLevel.XpFor[l - 1] - WolfLevel.XpFor[l - 2], $"level {l}");
    }

    [Fact]
    public void OnePerkPerLevel()
    {
        Assert.Equal(Enumerable.Range(1, WolfLevel.Max), WolfLevel.Perks.Select(p => p.Level));
        Assert.Equal(WolfLevel.Perks.Length, WolfLevel.Perks.Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public void DamageRisesEveryLevel()
    {
        for (int l = 1; l <= WolfLevel.Max; l++)
            foreach (bool under in new[] { false, true })
            {
                var (min, max) = WolfLevel.SwipeDamage(l, under);
                var (pmin, pmax) = WolfLevel.SwipeDamage(l - 1, under);
                Assert.True(min > pmin && max > pmax, $"level {l} underground {under}");
                Assert.True(min <= max);
            }
    }

    [Fact]
    public void UndergroundBonusFadesFromDoubleToAQuarter()
    {
        for (int l = 0; l <= WolfLevel.Max; l++)
        {
            double mult = Avg(WolfLevel.SwipeDamage(l, true)) / Avg(WolfLevel.SwipeDamage(l, false));
            double expected = 2.0 - 0.075 * l;
            Assert.InRange(mult, expected - 0.08, expected + 0.08);
        }
        Assert.Equal(2.0, Avg(WolfLevel.SwipeDamage(0, true)) / Avg(WolfLevel.SwipeDamage(0, false)), 1);
        Assert.Equal(1.25, Avg(WolfLevel.SwipeDamage(10, true)) / Avg(WolfLevel.SwipeDamage(10, false)), 2);
    }

    [Fact]
    public void MaxLevelHitsLikeTheBestSwords()
    {
        // Galaxy Sword 60-80 above ground, Infinity Blade 80-100 underground (per hit).
        Assert.Equal((60, 80), WolfLevel.SwipeDamage(10, false));
        Assert.InRange(Avg(WolfLevel.SwipeDamage(10, true)), 85, 90);
        Assert.Equal((90, 120), WolfLevel.PounceDamage(10, false));
        Assert.Equal((224, 300), WolfLevel.MoonfangDamage(10, true));
    }

    [Fact]
    public void LevelZeroMatchesTheOldStartingClaws()
    {
        // The old claws: 5-5 to 10-15 by Combat level, twice that underground. Level 0 sits at the bottom of that range.
        Assert.Equal((5, 8), WolfLevel.SwipeDamage(0, false));
        Assert.Equal((10, 16), WolfLevel.SwipeDamage(-3, true));
    }

    [Fact]
    public void PerksTurnOnAtTheirLevel()
    {
        Assert.Equal((0, 1), (WolfLevel.Defense(0), WolfLevel.Defense(1)));
        Assert.Equal((8, 12), (WolfLevel.SniffRadiusTiles(1), WolfLevel.SniffRadiusTiles(2)));
        Assert.Equal((0, 1), (WolfLevel.SpeedBonus(2), WolfLevel.SpeedBonus(3)));
        Assert.Equal((3000, 2000), (WolfLevel.PounceCooldownMs(3), WolfLevel.PounceCooldownMs(4)));
        Assert.Equal((0, 1), (WolfLevel.PounceRadiusTiles(3), WolfLevel.PounceRadiusTiles(4)));
        Assert.Equal((0, 2000), (WolfLevel.RegenEveryMs(4), WolfLevel.RegenEveryMs(5)));
        Assert.Equal((5, 2000, 10_000), WolfLevel.Howl(5));
        Assert.Equal((8, 3000, 7000), WolfLevel.Howl(6));
        Assert.Equal((0.02f, 2f), WolfLevel.Crit(6));
        Assert.Equal((0.08f, 3f), WolfLevel.Crit(7));
        Assert.Equal((0, 5), (WolfLevel.KillHeal(7), WolfLevel.KillHeal(8)));
        Assert.Equal((1500, 750), (WolfLevel.LopeAfterMs(8), WolfLevel.LopeAfterMs(9)));
        Assert.Equal((2, 3), (WolfLevel.LopeSpeedBonus(8), WolfLevel.LopeSpeedBonus(9)));
        Assert.False(WolfLevel.Has(9, WolfLevel.Moonfang));
        Assert.True(WolfLevel.Has(10, WolfLevel.Moonfang));
    }

    [Fact]
    public void LopeTimingFollowsThePose()
    {
        Assert.False(FormAnimator.IsLoping(new WolfPose { Moving = true, MovingOneWayMs = 1000 }));
        Assert.True(FormAnimator.IsLoping(new WolfPose { Moving = true, MovingOneWayMs = 1000, LopeAfterMs = 750 }));
    }

    // ---- XP ----

    [Fact]
    public void CombatAsAWolfCountsFullAsAHumanHalfFarmingAQuarter()
    {
        int rem = 0;
        Assert.Equal((100, 0), WolfLevel.Gain(100, asWolf: true, 0, 0, ref rem));
        Assert.Equal((50, 0), WolfLevel.Gain(100, asWolf: false, 0, 0, ref rem));
        Assert.Equal((25, 25), WolfLevel.Gain(0, asWolf: false, 100, 0, ref rem));
        Assert.Equal(0, rem);
    }

    [Fact]
    public void FarmingStopsAtTheDailyCap()
    {
        int rem = 0;
        Assert.Equal((75, 75), WolfLevel.Gain(0, false, 10_000, 0, ref rem));
        Assert.Equal((10, 75), WolfLevel.Gain(10, true, 10_000, 75, ref rem));
        Assert.Equal((20, 75), WolfLevel.Gain(0, false, 10_000, 55, ref rem));
    }

    [Fact]
    public void SmallGainsCarry()
    {
        int rem = 0;
        int total = 0;
        for (int i = 0; i < 4; i++)
            total += WolfLevel.Gain(0, false, 1, 0, ref rem).Gained;
        Assert.Equal(1, total);
        Assert.Equal(0, rem);
    }

    [Fact]
    public void ExistingSavesStartFromTheFarmerAtMostLevelFive()
    {
        Assert.Equal(0, WolfLevel.SeedXp(0, 0));
        Assert.Equal(3, WolfLevel.LevelFor(WolfLevel.SeedXp(770, 1300)));   // Combat 3, Farming 4.
        Assert.Equal(5, WolfLevel.LevelFor(WolfLevel.SeedXp(15_000, 15_000)));
        Assert.Equal(1850, WolfLevel.SeedXp(100_000, 100_000));
    }

    [Fact]
    public void StateRoundTripsAndTracks()
    {
        var s = WolfXpState.Start(combatXp: 400, farmingXp: 400, day: 10);
        Assert.Equal(300, s.Xp);
        Assert.Equal(s, WolfXpState.Decode(s.Encode()));
        Assert.Null(WolfXpState.Decode("junk"));
        Assert.Null(WolfXpState.Decode(null));

        s = s.Update(combatXp: 500, farmingXp: 400, asWolf: true, day: 10);
        Assert.Equal(400, s.Xp);
        s = s.Update(combatXp: 600, farmingXp: 400, asWolf: false, day: 10);
        Assert.Equal(450, s.Xp);
        s = s.Update(600, 2000, false, 10);                        // Farming caps at 75 today.
        Assert.Equal((525, 75), (s.Xp, s.FarmingToday));
        s = s.Update(600, 2400, false, 10);
        Assert.Equal(525, s.Xp);
        s = s.Update(600, 2640, false, 11);                        // A new day: 240 farming XP is 60 wolf XP.
        Assert.Equal((585, 60), (s.Xp, s.FarmingToday));
        Assert.Same(s, s.Update(600, 2640, false, 11));
    }

    // ---- Balance: how long the levels take (docs/wolf-levels.md, "Pacing") ----

    /// <summary>Days of play to reach a level, from a fresh wolf, at a steady daily combat (as a wolf) and farming XP.</summary>
    private static int DaysTo(int level, int wolfCombatPerDay, int farmingPerDay, int startXp = 0)
    {
        var s = new WolfXpState(startXp, 0, 0, 0, 0, 0);
        int combat = 0, farming = 0;
        for (int day = 1; day < 2000; day++)
        {
            combat += wolfCombatPerDay;
            farming += farmingPerDay;
            s = s.Update(combat, farming, asWolf: true, day);
            if (s.Level >= level)
                return day;
        }
        return int.MaxValue;
    }

    [Fact]
    public void PacingEarlyMinesPlayer()
    {
        // Year 1 spring: a Mines trip as a wolf every other day (~120 combat XP), a small farm (~200 farming XP a day).
        int toFive = DaysTo(5, 60, 200);
        Assert.InRange(toFive, 14, 28);                            // About a season.
    }

    [Fact]
    public void PacingFarmingAloneIsSlow()
    {
        // Farming alone (any size of farm) tops out at 75 a day: level 10 takes over a year of play.
        Assert.InRange(DaysTo(10, 0, 100_000), 112, 140);
    }

    [Fact]
    public void PacingLateGameSkullCavern()
    {
        // A seeded late-game wolf (level 5) diving the Skull Cavern as a wolf (~500 combat XP a day) and farming big.
        int days = DaysTo(10, 500, 100_000, startXp: WolfLevel.XpFor[5]);
        Assert.InRange(days, 12, 18);                              // Two weeks of real work to reach Moonfang.
    }

    [Fact]
    public void DamagePerSecondMatchesTheSwords()
    {
        // A swipe is two hits in 480 ms; a sword swing at speed 0 takes about 390 ms (6 frames of 65 ms) and hits once
        // (though over a wider arc, with forges and enchantments on top). At level 10 underground the claws roughly
        // match a forged Infinity Blade; at level 5 a plain Galaxy Sword.
        double swipeS = WerewolfSets.Swipe.DurationMs / 1000.0, swordS = 0.39;
        double wolf10 = 2 * Avg(WolfLevel.SwipeDamage(10, true)) / swipeS;
        double infinity = 90 / swordS, forgedInfinity = 90 * 1.3 / swordS;
        Assert.InRange(wolf10, infinity, forgedInfinity * 1.3);
        double wolf5 = 2 * Avg(WolfLevel.SwipeDamage(5, true)) / swipeS;
        Assert.InRange(wolf5, 70 / swordS * 0.85, 70 / swordS * 1.15);
    }

    [Fact]
    public void EveryPerkHasItsText()
    {
        var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "i18n", "default.json")),
            new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true }).RootElement;
        foreach (var p in WolfLevel.Perks)
            foreach (string part in new[] { "name", "text" })
                Assert.True(json.TryGetProperty($"wolflevel.perk.{p.Id}.{part}", out _), $"{p.Id}.{part}");
        foreach (string key in new[] { "wolflevel.up", "wolflevel.start", "wolflevel.buff", "wolflevel.page.level", "wolflevel.page.xp", "wolflevel.page.max",
                     "wolflevel.page.claws", "wolflevel.page.tools", "wolf.claws-too-weak", "wolflevel.page.next", "wolflevel.page.have", "grimoire.wolf.level.title", "grimoire.wolf.level.text" })
            Assert.True(json.TryGetProperty(key, out _), key);
        foreach (int tool in WolfLevel.ClawTool.Distinct())
            Assert.True(json.TryGetProperty($"wolflevel.tool.{tool}", out _), $"wolflevel.tool.{tool}");
    }

    [Fact]
    public void ClawsGrowFromPlainToIridiumTools()
    {
        Assert.Equal(WolfLevel.Max + 1, WolfLevel.ClawTool.Length);
        Assert.Equal(0, WolfLevel.ClawToolLevel(0));
        Assert.Equal(4, WolfLevel.ClawToolLevel(WolfLevel.Max));
        for (int l = 1; l <= WolfLevel.Max; l++)
            Assert.True(WolfLevel.ClawTool[l] >= WolfLevel.ClawTool[l - 1], $"level {l}");
        Assert.Equal(0, WolfLevel.LevelForClawTool(0));
        Assert.Equal(2, WolfLevel.LevelForClawTool(1));  // large stumps
        Assert.Equal(4, WolfLevel.LevelForClawTool(2));  // large logs, boulders
        Assert.Equal(7, WolfLevel.LevelForClawTool(3));  // meteorites
        Assert.Equal(10, WolfLevel.LevelForClawTool(4));
        Assert.Equal(0, WolfLevel.ClawToolLevel(-3));
        Assert.Equal(4, WolfLevel.ClawToolLevel(99));
    }

    [Fact]
    public void ClawTargetsAskForTheGamesToolLevels()
    {
        Assert.Equal((ClawTool.Axe, 1), ClawTargets.Clump(600));
        Assert.Equal((ClawTool.Axe, 2), ClawTargets.Clump(602));
        Assert.Equal((ClawTool.Pickaxe, 2), ClawTargets.Clump(672));
        Assert.Equal((ClawTool.Pickaxe, 3), ClawTargets.Clump(622));
        Assert.Equal((ClawTool.Pickaxe, 0), ClawTargets.Clump(756));
        Assert.Null(ClawTargets.Clump(190)); // a giant cauliflower stays
        // Every clump the claws can break is breakable by some wolf level.
        foreach (int index in new[] { 600, 602, 672, 148, 622, 752, 754, 756, 758 })
            Assert.True(WolfLevel.LevelForClawTool(ClawTargets.Clump(index)!.Value.Level) <= WolfLevel.Max, index.ToString());
    }

    private static double Avg((int Min, int Max) d) => (d.Min + d.Max) / 2.0;
}
