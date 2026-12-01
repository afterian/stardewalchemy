using StardewAlchemy.Core.Story;

namespace StardewAlchemy.Tests;

public class StoryLineTests
{
    private static readonly StoryLine Story = Stories.Werewolf;

    [Fact]
    public void StartsAtTheBusStop() => Assert.Equal("bus-stop", Story.Current(_ => false)!.Id);

    [Fact]
    public void LetterComesAfterTheScene()
    {
        var done = new HashSet<string> { Stories.IntroEventId };
        Assert.Equal("abigail-letter", Story.Current(s => done.Contains(s.Key))!.Id);
        Assert.Equal(1, Story.DoneCount(s => done.Contains(s.Key)));
    }

    [Fact]
    public void ALetterOutOfOrderDoesntSkipTheScene()
    {
        var done = new HashSet<string> { Stories.AbigailLetterId };
        Assert.Equal("bus-stop", Story.Current(s => done.Contains(s.Key))!.Id);
        Assert.Equal(0, Story.DoneCount(s => done.Contains(s.Key)));
    }

    [Fact]
    public void StopsAtTheUnbuiltStep()
    {
        var done = new HashSet<string> { Stories.IntroEventId, Stories.AbigailLetterId };
        Assert.Equal("see-abigail", Story.Current(s => done.Contains(s.Key))!.Id);
        Assert.Equal(2, Story.DoneCount(s => done.Contains(s.Key)));
    }

    [Fact]
    public void IdsAreUnderTheModId()
    {
        Assert.StartsWith("afterian.StardewAlchemy_", Stories.IntroEventId);
        Assert.StartsWith("afterian.StardewAlchemy_", Stories.AbigailLetterId);
    }
}

public class IntroSceneTests
{
    private static readonly string[] Commands = IntroScene.Script("What was that?").Split('/');

    [Fact]
    public void HeaderPutsTheFarmerAtTheFarmEntrance()
    {
        Assert.Equal("none", Commands[0]);
        Assert.Equal($"farmer {IntroScene.FarmerStartX} {IntroScene.Row} 1", Commands[2]);
    }

    [Fact]
    public void WerewolfIsAddedBeforeItIsUsed()
    {
        int add = Array.FindIndex(Commands, c => c.StartsWith("addTemporaryActor " + IntroScene.ActorSprite + " 32 32"));
        int first = Array.FindIndex(Commands, c => c.Contains(" " + IntroScene.Actor + " ") && !c.StartsWith("addTemporaryActor"));
        Assert.True(add > 0 && first > add, string.Join("/", Commands));
    }

    [Fact]
    public void WerewolfRunsRightOffThePath() => Assert.Contains(Commands, c => c.Contains("werewolf-lope") && c.Contains("motion 8 0"));

    [Fact]
    public void EndsWithTheFarmerFreeOnThePath() => Assert.Equal($"end position {IntroScene.FarmerStopX} {IntroScene.Row}", Commands[^1]);

    [Fact]
    public void ThoughtIsQuoted() => Assert.Contains("message \"What was that?\"", Commands);

    [Theory]
    [InlineData("a/b")]
    [InlineData("say \"hi\"")]
    public void RejectsTextThatBreaksTheScript(string text) => Assert.Throws<ArgumentException>(() => IntroScene.Script(text));

    [Fact]
    public void ActorSheetHasTheFramesTheSceneUses()
    {
        var bytes = File.ReadAllBytes(Path.Combine(RepoPaths.Root, "artwork", "exports", "werewolf-actor.png"));
        int Read(int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
        int frames = (Read(16) / 32) * (Read(20) / 32);
        Assert.Equal(128, Read(16));
        Assert.True(frames > IntroScene.CrouchLeft, $"{frames} frames");
    }
}

public class HollowMoonTests
{
    [Fact]
    public void FullSevenDaysAfterTheStartThenEveryFourteen()
    {
        var m = new StardewAlchemy.Core.Story.HollowMoon(100);
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Full, m.PhaseOn(107));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Full, m.PhaseOn(121));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Waxing, m.PhaseOn(104));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Waning, m.PhaseOn(110));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.New, m.PhaseOn(114));
        Assert.Equal(7, m.NightsToFull(100));
        Assert.Equal(0, m.NightsToFull(107));
        Assert.Equal(13, m.NightsToFull(108));
    }

    [Fact]
    public void ACountdownSetsTheNextFull()
    {
        var m = new StardewAlchemy.Core.Story.HollowMoon(100, 130);
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.New, m.PhaseOn(120));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Waxing, m.PhaseOn(128));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Full, m.PhaseOn(130));
        Assert.Equal(7, m.NightsToFull(123));
        Assert.Equal(StardewAlchemy.Core.Story.MoonPhase.Full, m.PhaseOn(144));
    }

    [Fact]
    public void FullNightIsEightPmToTwoAm()
    {
        var m = new StardewAlchemy.Core.Story.HollowMoon(0);
        Assert.False(m.IsFullNight(7, 1950));
        Assert.True(m.IsFullNight(7, 2000));
        Assert.True(m.IsFullNight(7, 2550));
        Assert.True(m.IsFullNight(8, 300));
        Assert.False(m.IsFullNight(8, 2100));
    }

    [Fact]
    public void RoundTripsAndTwoPlayersDiffer()
    {
        var a = new StardewAlchemy.Core.Story.HollowMoon(5, 40);
        Assert.Equal(a, StardewAlchemy.Core.Story.HollowMoon.Decode(a.Encode()));
        Assert.Null(StardewAlchemy.Core.Story.HollowMoon.Decode("x"));
        Assert.NotEqual(new StardewAlchemy.Core.Story.HollowMoon(3).PhaseOn(10), new StardewAlchemy.Core.Story.HollowMoon(10).PhaseOn(10));
    }
}

public class HollowWolfTests
{
    private static readonly StardewAlchemy.Core.Story.BossDifficulty[] All =
        { StardewAlchemy.Core.Story.BossDifficulty.Relaxed, StardewAlchemy.Core.Story.BossDifficulty.Normal, StardewAlchemy.Core.Story.BossDifficulty.Souls };

    [Fact]
    public void EveryAttackIsFairAtEveryDifficulty()
    {
        foreach (var a in StardewAlchemy.Core.Story.HollowWolf.Attacks.Append(StardewAlchemy.Core.Story.HollowWolf.Bite))
            foreach (var d in All)
            {
                Assert.True(StardewAlchemy.Core.Story.HollowWolf.CanEscape(a, d), $"{a.Id} at {d}");
                Assert.True(a.WindupMs > 0, a.Id + " needs a windup pose");
                Assert.True(StardewAlchemy.Core.Story.HollowWolf.HoldMs(a, d, true) >= StardewAlchemy.Core.Story.HollowWolf.MinHoldMs(d));
            }
    }

    [Fact]
    public void RelaxedHoldsLonger() =>
        Assert.Equal(1500, StardewAlchemy.Core.Story.HollowWolf.HoldMs(StardewAlchemy.Core.Story.HollowWolf.Lunge, StardewAlchemy.Core.Story.BossDifficulty.Relaxed, false));

    [Fact]
    public void HealthByCombatAndPlayers()
    {
        Assert.Equal(2250, StardewAlchemy.Core.Story.HollowWolf.Health(3, 1));
        Assert.Equal(3600, StardewAlchemy.Core.Story.HollowWolf.Health(3, 2));
    }

    [Theory]
    [InlineData(1f, 1)]
    [InlineData(0.61f, 1)]
    [InlineData(0.6f, 2)]
    [InlineData(0.26f, 2)]
    [InlineData(0.25f, 3)]
    public void Acts(float health, int act) => Assert.Equal(act, StardewAlchemy.Core.Story.HollowWolf.ActFor(health));

    [Fact]
    public void MoonlightShafts()
    {
        Assert.True(StardewAlchemy.Core.Story.HollowWolf.InMoonlight(1, 5, 5));
        Assert.True(StardewAlchemy.Core.Story.HollowWolf.InMoonlight(1, 6, 6));
        Assert.False(StardewAlchemy.Core.Story.HollowWolf.InMoonlight(1, 8, 12));
        Assert.True(StardewAlchemy.Core.Story.HollowWolf.InMoonlight(3, 11, 9));
        Assert.False(StardewAlchemy.Core.Story.HollowWolf.InMoonlight(3, 3, 3));
    }

    [Fact]
    public void ZonesPointAtTheTarget()
    {
        var line = StardewAlchemy.Core.Story.HollowWolf.Zone(StardewAlchemy.Core.Story.HollowWolf.Lunge, 9, 8, 9, 14);
        Assert.Equal(14, line.Count);
        Assert.All(line, t => Assert.True(t.Y > 8));
        var leap = StardewAlchemy.Core.Story.HollowWolf.Zone(StardewAlchemy.Core.Story.HollowWolf.Leap, 9, 8, 4, 12);
        Assert.Contains((4, 12), leap);
        var last = StardewAlchemy.Core.Story.HollowWolf.Zone(StardewAlchemy.Core.Story.HollowWolf.LastLeap, 9, 8, 0, 0);
        Assert.DoesNotContain(StardewAlchemy.Core.Story.HollowWolf.SafeTile, last);
        Assert.Contains((10, 8), last);
        var swipe = StardewAlchemy.Core.Story.HollowWolf.Zone(StardewAlchemy.Core.Story.HollowWolf.Swipe, 9, 8, 12, 8);
        Assert.All(swipe, t => Assert.True(t.X >= 9));
    }

    [Fact]
    public void MovesByAct()
    {
        Assert.Equal(new[] { "lunge", "swipe" }, StardewAlchemy.Core.Story.HollowWolf.Moves(1).Select(m => m.Id));
        Assert.Contains("howl", StardewAlchemy.Core.Story.HollowWolf.Moves(2).Select(m => m.Id));
        Assert.DoesNotContain("howl", StardewAlchemy.Core.Story.HollowWolf.Moves(3).Select(m => m.Id));
        Assert.DoesNotContain("last-leap", StardewAlchemy.Core.Story.HollowWolf.Moves(3).Select(m => m.Id));
    }
}

public class ReleaseGateTests
{
    private static string Id(string tag) => StardewAlchemy.Core.Story.HollowIds.P + tag;

    [Theory]
    [InlineData("F0_FoundFur", 0)]
    [InlineData("E1_AbigailRoom", 1)]
    [InlineData("Q2_Wizard", 2)]
    [InlineData("E4_Promise", 4)]
    [InlineData("L6_Marnie", 6)]
    [InlineData("EX_WitchRemembers", 6)]
    [InlineData("HunterPage", -1)]
    public void EpisodeComesFromTheTag(string tag, int episode) => Assert.Equal(episode, StardewAlchemy.Core.Story.HollowIds.EpisodeOf(Id(tag)));

    [Fact]
    public void LaterEpisodesWait()
    {
        Assert.True(StardewAlchemy.Core.Story.HollowIds.Released(Id("E2_Lake"), 2));
        Assert.False(StardewAlchemy.Core.Story.HollowIds.Released(Id("Q3_Linus"), 2));
        Assert.True(StardewAlchemy.Core.Story.HollowIds.Released("(O)136", 1));
    }

    [Fact]
    public void EveryStoryIdHasAnEpisode() =>
        // The prologue's bus stop and Abigail's first letter (older ids) always run.
        Assert.All(StardewAlchemy.Core.Story.HollowIds.AllProgress.Concat(StardewAlchemy.Core.Story.HollowIds.AllQuests)
                .Where(id => id != Id("Intro") && id != Id("AbigailLetter")),
            id => Assert.InRange(StardewAlchemy.Core.Story.HollowIds.EpisodeOf(id), 0, 6));
}
