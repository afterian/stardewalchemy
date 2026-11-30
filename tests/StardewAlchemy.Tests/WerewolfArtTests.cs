using StardewAlchemy.Core.Forms;

namespace StardewAlchemy.Tests;

/// <summary>The art team's delivered werewolf files match what the code plays (art list batch 1, row 59).</summary>
public class WerewolfArtTests
{
    private static string Exports => Path.Combine(RepoPaths.Root, "artwork", "exports");

    private static readonly Lazy<WerewolfFrameMap> Map = new(() => WerewolfFrameMap.Parse(File.ReadAllText(Path.Combine(Exports, WerewolfFrameMap.FileName))));

    public static IEnumerable<object[]> Sheets => WerewolfSets.BodySheets.Select(s => new object[] { s.File });
    public static IEnumerable<object[]> Effects => WerewolfEffect.All.Select(e => new object[] { e.File });

    [Theory]
    [MemberData(nameof(Sheets))]
    public void BodySheetIsTheSizeTheCodeReads(string file)
    {
        var s = WerewolfSets.BodySheets.Single(x => x.File == file);
        Assert.Equal((s.Width, s.Height), Png.Size(Path.Combine(Exports, file)));
    }

    [Theory]
    [MemberData(nameof(Effects))]
    public void EffectSheetIsTheSizeTheCodeReads(string file)
    {
        var e = WerewolfEffect.All.Single(x => x.File == file);
        Assert.Equal((e.CellWidth * e.Frames, e.CellHeight * e.Rows), Png.Size(Path.Combine(Exports, file)));
    }

    [Fact]
    public void ItemPicturesAre16Pixels()
    {
        foreach (var f in WerewolfItems.All)
            Assert.Equal((16, 16), Png.Size(Path.Combine(Exports, f)));
    }

    [Theory]
    [MemberData(nameof(Sheets))]
    public void FrameMapAgreesWithTheCode(string file)
    {
        var s = WerewolfSets.BodySheets.Single(x => x.File == file);
        Assert.True(Map.Value.Sheets.TryGetValue(file, out var m), file + " is missing from the frame map");
        Assert.Equal((s.CellWidth, s.CellHeight), (m!.CellWidth, m.CellHeight));
        Assert.Equal((s.OriginX, s.OriginY), (m.OriginX, m.OriginY));
        Assert.Equal(s.Rows, m.Rows.Count);
        Assert.All(m.Rows, r => Assert.True(r.Frames <= s.Columns, $"{file}: {r.Frames} frames but {s.Columns} columns"));
        if (s.Facings == 4)
            Assert.Equal(new[] { "down", "right", "up", "left" }, m.Rows.Take(4).Select(r => r.Facing));
    }

    [Fact]
    public void ClipsFitTheirSheetsAndFrameMap()
    {
        foreach (var clip in WerewolfSets.All)
        {
            Assert.All(clip.Frames, f => Assert.InRange(f.Column, 0, clip.Sheet.Columns - 1));
            if (Map.Value.Sheets.TryGetValue(clip.Sheet.File, out var m))
                Assert.True(clip.Frames.Max(f => f.Column) < m.Rows[clip.Sheet.RowFor(2, clip.Row)].Frames, $"{clip.Name} plays a frame the art team didn't draw");
        }
    }

    [Fact]
    public void SpeedsMatchTheFrameMap()
    {
        var expect = new Dictionary<WerewolfClip, string>
        {
            [WerewolfSets.Walk] = "werewolf.png", [WerewolfSets.Idle] = "werewolf-idle.png", [WerewolfSets.Howl] = "werewolf-howl.png",
            [WerewolfSets.Sniff] = "werewolf-sniff.png", [WerewolfSets.Hurt] = "werewolf-hurt.png", [WerewolfSets.Faint] = "werewolf-faint.png",
            [WerewolfSets.Lope] = "werewolf-lope.png", [WerewolfSets.Swipe] = "werewolf-swipe.png", [WerewolfSets.PounceLeap] = "werewolf-pounce.png",
            [WerewolfSets.Dig] = "werewolf-dig.png", [WerewolfSets.Eat] = "werewolf-eat.png", [WerewolfSets.Sleep] = "werewolf-sleep.png",
            [WerewolfSets.Swim] = "werewolf-swim.png", [WerewolfSets.Shake] = "werewolf-shake.png", [WerewolfSets.FidgetA] = "werewolf-fidget.png",
        };
        foreach (var (clip, file) in expect)
            Assert.Equal(Map.Value.Sheets[file].FrameMs, clip.Frames[0].Ms);
    }

    [Fact]
    public void FrameMapHasEyesForTheBaseSheet()
    {
        Assert.True(Map.Value.SocketCount > 100);
        Assert.NotNull(Map.Value.Eyes("werewolf.png", 0, 0));
        Assert.NotNull(Map.Value.Paw("werewolf-hold-up.png", 0, 1));
    }

    [Fact]
    public void ModCopiesTheFrameMap()
    {
        string csproj = File.ReadAllText(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "StardewAlchemy.csproj"));
        Assert.Contains(WerewolfFrameMap.FileName, csproj);
    }

    [Fact]
    public void AssetNamesAreUnderTheMod()
    {
        Assert.Equal("Mods/afterian.StardewAlchemy/werewolf-lope", WerewolfSets.LopeSheet.Asset);
        Assert.All(WerewolfSets.BodySheets.Select(s => s.Asset).Concat(WerewolfEffect.All.Select(e => e.Asset)), a => Assert.DoesNotContain(".png", a));
    }
}

public class WerewolfClipTests
{
    [Fact]
    public void HowlHoldsFrameFourFor600Ms()
    {
        var h = WerewolfSets.Howl;
        Assert.Equal(3, h.ColumnAt(360));
        Assert.Equal(3, h.ColumnAt(959));
        Assert.Equal(4, h.ColumnAt(960));
        Assert.Equal(5 * 120 + 600, h.DurationMs);
        Assert.Equal(5, h.ColumnAt(5000));
    }

    [Fact]
    public void LoopsWrap() => Assert.Equal(0, WerewolfSets.Lope.ColumnAt(6 * 90));

    [Fact]
    public void OnceHoldsTheLastFrame()
    {
        Assert.Equal(2, WerewolfSets.Faint.ColumnAt(10_000));
        Assert.True(WerewolfSets.Faint.IsDone(450));
        Assert.False(WerewolfSets.Lope.IsDone(1e9));
    }

    [Fact]
    public void DigPlaysTwice()
    {
        Assert.Equal(12 * 80, WerewolfSets.Dig.DurationMs);
        Assert.Equal(0, WerewolfSets.Dig.ColumnAt(480));
    }

    [Fact]
    public void SwipeHitsLandOnFramesThreeAndSeven() => Assert.Equal(new[] { 120, 360 }, WerewolfSets.SwipeHitTimes());

    [Fact]
    public void PounceChargeHoldsFrameTwoAndLeapStartsAtThree()
    {
        Assert.Equal(1, WerewolfSets.PounceCharge.ColumnAt(99_999));
        Assert.Equal(2, WerewolfSets.PounceLeap.ColumnAt(0));
        Assert.Equal(6, WerewolfSets.PounceLeap.ColumnAt(99_999));
        Assert.Equal(240, WerewolfSets.LeapMs);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(1, 1)]
    [InlineData(0, 2)]
    [InlineData(3, 3)]
    public void FacingPicksTheRow(int facing, int row) => Assert.Equal(row * 48, WerewolfSets.Swipe.Source(facing, 0).Y);

    [Fact]
    public void DownOnlySheetsIgnoreFacing()
    {
        Assert.Equal(0, WerewolfSets.Eat.Source(1, 0).Y);
        Assert.Equal(64, WerewolfSets.FidgetC.Source(0, 0).Y);
    }

    [Fact]
    public void LopeCellIsWide() => Assert.Equal((48, 32), (WerewolfSets.Lope.Source(1, 0).Width, WerewolfSets.Lope.Source(1, 0).Height));
}

public class FormAnimatorTests
{
    private static WerewolfClip Pick(WolfPose p) => FormAnimator.Choose(p).Clip;

    [Fact]
    public void StandingStillIdles() => Assert.Same(WerewolfSets.Idle, Pick(new WolfPose()));

    [Fact]
    public void MovingWalksThenLopes()
    {
        Assert.Same(WerewolfSets.Walk, Pick(new WolfPose { Moving = true, MovingOneWayMs = 1499 }));
        Assert.Same(WerewolfSets.Lope, Pick(new WolfPose { Moving = true, MovingOneWayMs = 1500 }));
        Assert.True(FormAnimator.IsLoping(new WolfPose { Moving = true, MovingOneWayMs = 2000 }));
    }

    [Fact]
    public void ChangingComesFirstShakeThenHowl()
    {
        var hurtToo = new WolfPose { Action = WerewolfActions.ChangeIn, ActionMs = 100, SinceHurtMs = 10 };
        Assert.Same(WerewolfSets.Shake, Pick(hurtToo));
        Assert.Same(WerewolfSets.Howl, Pick(hurtToo with { ActionMs = 500 }));
    }

    [Fact]
    public void HurtBeatsFaintAndActions()
    {
        Assert.Same(WerewolfSets.Hurt, Pick(new WolfPose { SinceHurtMs = 50, FaintingMs = 0, Action = WerewolfActions.Swipe }));
        Assert.Same(WerewolfSets.Swipe, Pick(new WolfPose { SinceHurtMs = 500, Action = WerewolfActions.Swipe }));
    }

    [Fact]
    public void FaintThenSleeps()
    {
        Assert.Same(WerewolfSets.Faint, Pick(new WolfPose { FaintingMs = 400 }));
        Assert.Same(WerewolfSets.Sleep, Pick(new WolfPose { FaintingMs = 450 + WerewolfRules.FaintThenSleepMs }));
    }

    [Fact]
    public void FinishedActionsGiveWay()
    {
        Assert.Same(WerewolfSets.Swipe, Pick(new WolfPose { Action = WerewolfActions.Swipe, ActionMs = 479 }));
        Assert.Same(WerewolfSets.Idle, Pick(new WolfPose { Action = WerewolfActions.Swipe, ActionMs = 480 }));
        Assert.Same(WerewolfSets.PounceCharge, Pick(new WolfPose { Action = WerewolfActions.PounceCharge, ActionMs = 1e7 }));
    }

    [Fact]
    public void FidgetsStopWhenYouMove()
    {
        Assert.Same(WerewolfSets.FidgetB, Pick(new WolfPose { Action = WerewolfActions.FidgetB }));
        Assert.Same(WerewolfSets.Walk, Pick(new WolfPose { Action = WerewolfActions.FidgetB, Moving = true }));
    }

    [Fact]
    public void StatesInOrder()
    {
        Assert.Same(WerewolfSets.Eat, Pick(new WolfPose { Eating = true, Sitting = true }));
        Assert.Same(WerewolfSets.HoldUp, Pick(new WolfPose { HoldingUp = true, Sitting = true }));
        Assert.Same(WerewolfSets.Sit, Pick(new WolfPose { Sitting = true, Swimming = true }));
        Assert.Same(WerewolfSets.Sleep, Pick(new WolfPose { InBed = true }));
        Assert.Same(WerewolfSets.Walk, Pick(new WolfPose { InBed = true, Moving = true }));
        Assert.Same(WerewolfSets.Swim, Pick(new WolfPose { Swimming = true, Moving = true, MovingOneWayMs = 5000 }));
    }

    [Fact]
    public void FidgetRollCoversAllThree() => Assert.Equal(3, Enumerable.Range(0, 9).Select(WerewolfActions.Fidget).Distinct().Count());
}

public class WerewolfRulesTests
{
    [Fact]
    public void SwipeDamageGrowsWithCombat()
    {
        Assert.Equal((5, 5), WerewolfRules.SwipeDamage(0));
        Assert.Equal((10, 15), WerewolfRules.SwipeDamage(10));
        Assert.Equal((10, 15), WerewolfRules.SwipeDamage(14));
        Assert.Equal((15, 22), WerewolfRules.PounceDamage(10));
    }

    [Fact]
    public void AbilityNumbersFromTheDesign()
    {
        Assert.Equal(1500, WerewolfRules.LopeAfterMs);
        Assert.Equal(6, WerewolfRules.PounceEnergy);
        Assert.Equal(3000, WerewolfRules.PounceCooldownMs);
        Assert.Equal(3, WerewolfRules.PounceTiles);
        Assert.Equal(8, WerewolfRules.SniffRadiusTiles);
        Assert.Equal(10_000, WerewolfRules.SniffMarkMs);
        Assert.Equal(3, WerewolfRules.DigEnergy);
        Assert.Equal((5, 2000, 10_000), (WerewolfRules.HowlRadiusTiles, WerewolfRules.HowlStunMs, WerewolfRules.HowlCooldownMs));
    }

    [Fact]
    public void ChangingTakesAboutTwoAndAHalfSeconds() => Assert.InRange(WerewolfRules.ChangeInMs, 1800, 2600);

    [Fact]
    public void BurstHidesTheSwap() => Assert.InRange(WerewolfEffect.BurstSwapMs, 2 * 80, 5 * 80 - 1);
}

internal static class Png
{
    public static (int, int) Size(string path)
    {
        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length > 24 && bytes[1] == 'P' && bytes[2] == 'N' && bytes[3] == 'G', path + " is not a PNG");
        int Read(int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
        return (Read(16), Read(20));
    }
}
