using StardewAlchemy.Core.Forms;

namespace StardewAlchemy.Tests;

public class FormStateTests
{
    [Fact]
    public void RoundTrips() => Assert.Equal(new FormState("werewolf", 123), FormState.Decode(new FormState("werewolf", 123).Encode()));

    [Fact]
    public void HumanStoresNothing() => Assert.Equal("", FormState.None.Encode());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("werewolf")]
    [InlineData("werewolf@")]
    [InlineData("werewolf@-1")]
    [InlineData("dragon@5")]
    [InlineData("@5")]
    public void BadValuesAreHuman(string? stored) => Assert.Equal(FormState.None, FormState.Decode(stored));

    [Fact]
    public void LastsOnlyTheDayItStarted()
    {
        var wolf = new FormState(FormState.Werewolf, 40);
        Assert.Equal(FormState.Werewolf, wolf.ActiveOn(40));
        Assert.Equal(FormState.Human, wolf.ActiveOn(41));
        Assert.Equal(FormState.Human, wolf.ActiveOn(39));
    }

    [Fact]
    public void KeyIsUnderTheModId() => Assert.StartsWith("afterian.StardewAlchemy/", FormState.ModDataKey);
}

public class FormRulesTests
{
    [Fact]
    public void WerewolfIsFasterAndCantUseTools()
    {
        Assert.Equal(2, FormRules.Werewolf.SpeedBonus);
        Assert.True(FormRules.Werewolf.BlocksTools);
        Assert.Same(FormRules.Werewolf, FormRules.For(FormState.Werewolf));
    }

    [Fact]
    public void HumanChangesNothing()
    {
        Assert.Equal(0, FormRules.For(FormState.Human).SpeedBonus);
        Assert.False(FormRules.For(FormState.Human).BlocksTools);
    }
}

public class WerewolfSheetTests
{
    [Theory]
    [InlineData(2, 0)]
    [InlineData(1, 32)]
    [InlineData(0, 64)]
    [InlineData(3, 96)]
    public void RowFollowsFacing(int facing, int y) => Assert.Equal(y, WerewolfSheet.Source(facing, false, 0).Y);

    [Fact]
    public void StandingUsesFirstColumn() => Assert.Equal(0, WerewolfSheet.Source(2, false, 999).X);

    [Fact]
    public void WalkingCyclesColumnsOneToFour()
    {
        var cols = Enumerable.Range(0, 8).Select(i => WerewolfSheet.Source(2, true, i * WerewolfSheet.WalkFrameMs).X / WerewolfSheet.Cell).ToArray();
        Assert.Equal(new[] { 1, 2, 3, 4, 1, 2, 3, 4 }, cols);
    }

    [Fact]
    public void UnknownFacingFacesDown() => Assert.Equal(0, WerewolfSheet.Source(7, false, 0).Y);

    [Fact]
    public void ExportMatchesLayout()
    {
        var (w, h) = PngSize(Path.Combine(RepoPaths.Root, "artwork", "exports", WerewolfSheet.FileName));
        Assert.Equal(WerewolfSheet.Cell * WerewolfSheet.Columns, w);
        Assert.Equal(WerewolfSheet.Cell * WerewolfSheet.Rows, h);
    }

    [Fact]
    public void PotionIconIs16Pixels() => Assert.Equal((16, 16), PngSize(Path.Combine(RepoPaths.Root, "artwork", "exports", "moonlit-draught.png")));

    private static (int, int) PngSize(string path)
    {
        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length > 24 && bytes[1] == 'P' && bytes[2] == 'N' && bytes[3] == 'G', path + " is not a PNG");
        int Read(int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
        return (Read(16), Read(20));
    }
}

public class SmallFormTests
{
    [Theory]
    [InlineData("cat")]
    [InlineData("crow")]
    [InlineData("toad")]
    public void SmallFormsAreKnownForms(string form) => Assert.Equal(new FormState(form, 7), FormState.Decode(new FormState(form, 7).Encode()));

    [Fact]
    public void SheetRowsAreDownRightUpLeft()
    {
        Assert.Equal(0, SmallForm.Row(2));
        Assert.Equal(1, SmallForm.Row(1));
        Assert.Equal(2, SmallForm.Row(0));
        Assert.Equal(3, SmallForm.Row(3));
    }

    [Fact]
    public void StandsInColumnZeroAndWalksThroughFour()
    {
        var cat = SmallForm.Cat;
        Assert.Equal(0, cat.Column(false, 999));
        Assert.Equal(new[] { 1, 2, 3, 4, 1 }, new[] { 0, 1, 2, 3, 4 }.Select(i => cat.Column(true, i * cat.WalkFrameMs)));
        Assert.Equal((32, 48), cat.Source(3, true, cat.WalkFrameMs));
    }

    [Fact]
    public void TonicsLastHoursAndStopAtTwo()
    {
        Assert.Equal(1300, SmallForm.Crow.EndsAt(900, 0));
        Assert.Equal(1700, SmallForm.Crow.EndsAt(900, 2));
        Assert.Equal(2600, SmallForm.Toad.EndsAt(2400, 1));
    }

    [Fact]
    public void ToadIsQuickInTheRain()
    {
        Assert.Equal(0, SmallForm.Toad.Speed(raining: false));
        Assert.Equal(2, SmallForm.Toad.Speed(raining: true));
        Assert.Equal(2, SmallForm.Crow.Speed(raining: true));
    }

    [Fact]
    public void SmallFormsCantUseTools() => Assert.All(SmallForm.All, f => Assert.True(FormRules.For(f.Name).BlocksTools));

    [Fact]
    public void EachSmallFormHasATonic() =>
        Assert.Equal(SmallForm.All, StardewAlchemy.Core.Witchcraft.Brewing.FormTonics.Select(t => t.Form));

    [Fact]
    public void UndergroundHitsTwiceAsHardAtFirst() => Assert.Equal((10, 16), WolfLevel.SwipeDamage(0, underground: true));

    [Fact]
    public void WolfmanSwipeRunsItsFiveFrames()
    {
        Assert.Equal((0, 0), Wolfman.AttackSource(2, 0, 480));
        Assert.Equal((96, 48), Wolfman.AttackSource(1, 200, 480));
        Assert.Equal((192, 144), Wolfman.AttackSource(3, 479, 480));
        Assert.Equal((192, 0), Wolfman.AttackSource(2, 9999, 480));
    }

    [Fact]
    public void FormSheetsMatchTheHandoff()
    {
        foreach (var f in SmallForm.All)
            Assert.Equal((80, 64), Png(f.Sheet));
        Assert.Equal((160, 192), Png(Wolfman.Sheet));
        Assert.Equal((240, 192), Png(Wolfman.AttackSheet));
    }

    private static (int, int) Png(string sheet)
    {
        var bytes = File.ReadAllBytes(Path.Combine(RepoPaths.Root, "artwork", "exports", sheet + ".png"));
        int W(int o) => bytes[o] << 24 | bytes[o + 1] << 16 | bytes[o + 2] << 8 | bytes[o + 3];
        return (W(16), W(20));
    }
}
