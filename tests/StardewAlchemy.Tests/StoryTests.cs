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
    public void WerewolfRunsRightOffThePath() => Assert.Contains($"move {IntroScene.Actor} {IntroScene.ExitX - IntroScene.WolfX} 0 1", Commands);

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
