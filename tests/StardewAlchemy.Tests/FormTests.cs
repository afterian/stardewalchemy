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
    [InlineData(0, 0)]
    [InlineData(1, 32)]
    [InlineData(2, 64)]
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
    public void UnknownFacingFacesDown() => Assert.Equal(64, WerewolfSheet.Source(7, false, 0).Y);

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
