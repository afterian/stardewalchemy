using StardewAlchemy.Core.Witchcraft;

namespace StardewAlchemy.Tests;

public class WitchArtTests
{
    private static (int, int) Size(string sheet) => Png.Size(Path.Combine(RepoPaths.Root, "artwork", "exports", sheet + ".png"));

    public static IEnumerable<object[]> Furniture => WitchDecor.All.Select(f => new object[] { f.Name });

    [Theory]
    [MemberData(nameof(Furniture))]
    public void FurnitureSheetsHoldTheirFrames(string name)
    {
        var f = WitchDecor.All.Single(x => x.Name == name);
        var (w, h) = Size(f.Sheet);
        Assert.Equal(f.Height, h);
        Assert.True(w >= f.Width * (f.FirstFrame + f.Frames), $"{f.Sheet}: {w} wide");
    }

    [Fact]
    public void CauldronSheetsMatchTheHandoff()
    {
        Assert.Equal((480, 32), Size("witchs-cauldron"));
        Assert.Equal((192, 32), Size("cauldron-brew"));
        Assert.Equal((128, 16), Size("cauldron-fire"));
        Assert.Equal((192, 32), Size("cauldron-bottle"));
        Assert.Equal((48, 48), Size("cauldron-menu"));
        Assert.Equal((72, 18), Size("cauldron-slots"));
        Assert.Equal((32, 64), Size("power-gauge"));
        Assert.Equal((96, 16), Size("power-aura"));
    }

    [Fact]
    public void ItemPicturesHoldTheirFrames()
    {
        foreach (var item in WitchItems.Objects)
        {
            // Items with a base-game stand-in wait for the art team's sheet.
            if (item.StandIn >= 0 && !File.Exists(Path.Combine(RepoPaths.Root, "artwork", "exports", item.Sheet + ".png")))
                continue;
            var (w, h) = Size(item.Sheet);
            Assert.True(h >= 16 && h % 16 == 0, item.Name); // a form sheet (the tonics) is several rows of 16
            Assert.True(w >= (item.Frame + 1) * 16, item.Name);
        }
    }

    [Fact]
    public void CropSheetIsThreeRowsOfSeven() => Assert.Equal((7 * 16, 3 * 32), Size(WitchCrops.Sheet));

    [Fact]
    public void PrankSheets()
    {
        Assert.Equal((192, 32), Size("toad-cloud"));
        Assert.Equal((96, 16), Size("toad"));
        Assert.Equal((64, 16), Size("sneeze-puff"));
        Assert.Equal((64, 16), Size("squeak-notes"));
        Assert.Equal((96, 16), Size("buff-icons"));
    }
}

public class WitchItemTests
{
    [Fact]
    public void IdsAreUnique()
    {
        var ids = WitchItems.Objects.Select(i => i.Id).Concat(WitchDecor.All.Select(f => f.Id)).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.StartsWith("afterian.StardewAlchemy_", id));
    }

    [Fact]
    public void EveryBrewHasARecipe() =>
        Assert.All(WitchItems.Objects.Where(i => i.Kind == WitchItems.Brew), b => Assert.Contains(Brewing.All, r => r.Output == b));

    [Fact]
    public void MainsDontClash()
    {
        var mains = Brewing.All.SelectMany(r => r.Mains).ToList();
        Assert.Equal(mains.Count, mains.Distinct().Count());
    }

    [Fact]
    public void CropColumnsUseEveryFrame()
    {
        Assert.Equal(8, WitchCrops.GameColumnToFrame.Length);
        Assert.Equal(Enumerable.Range(0, 7), WitchCrops.GameColumnToFrame.Distinct().OrderBy(x => x));
        Assert.Equal(6, WitchCrops.Wolfsbane.Days);
        Assert.All(WitchCrops.All, c => Assert.Equal(5, c.DaysInPhase.Length));
    }
}

public class CauldronPowerTests
{
    [Fact]
    public void EachPieceCountsItsTierUpToTwoOfAKind()
    {
        string candle = WitchDecor.CandleCluster.Id, skull = WitchDecor.SkullCandle.Id, ball = WitchDecor.CrystalBall.Id;
        Assert.Equal(0, WitchDecor.Power(Array.Empty<string>()));
        Assert.Equal(1, WitchDecor.Power(new[] { candle }));
        Assert.Equal(2, WitchDecor.Power(new[] { candle, candle, candle, candle }));
        Assert.Equal(2 + 2 + 3, WitchDecor.Power(new[] { candle, candle, skull, ball }));
    }

    [Fact]
    public void BothCobwebsAreOneKind() =>
        Assert.Equal(2, WitchDecor.Power(new[] { WitchDecor.CobwebCorner.Id, WitchDecor.CobwebCornerRight.Id, WitchDecor.CobwebCorner.Id }));

    [Fact]
    public void TheCauldronAndOtherFurnitureGiveNothing() => Assert.Equal(0, WitchDecor.Power(new[] { WitchDecor.Cauldron.Id, "1226" }));

    [Fact]
    public void AFullRoomReachesEveryRecipe()
    {
        Assert.Equal(48, WitchDecor.MaxPower);
        Assert.All(Brewing.All, r => Assert.True(r.Power + Brewing.MaxPotency * Brewing.PowerPerPotency <= WitchDecor.MaxPower, r.Name));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 2)]
    [InlineData(10, 3)]
    public void TiersOpenWithBrews(int brews, int tier) => Assert.Equal(tier, WitchDecor.TierUnlocked(brews));
}

public class BrewingTests
{
    private static readonly Func<BrewRecipe, bool> All = _ => true;

    [Fact]
    public void ABrewNeedsABaseAMainAndPower()
    {
        var s = CauldronState.Empty;
        Assert.Equal("no-base", Brewing.WhyNot(s, 99, All));
        s = s.WithBase(BrewBase.Water);
        Assert.Equal("no-main", Brewing.WhyNot(s, 99, All));
        s = s.WithMain(WitchItems.Moonpetal.QualifiedId);
        Assert.Equal("low-power", Brewing.WhyNot(s, 3, All));
        Assert.Equal("", Brewing.WhyNot(s, 4, All));
        Assert.Equal("unknown-recipe", Brewing.WhyNot(s, 4, _ => false));
        Assert.Equal("unknown-main", Brewing.WhyNot(CauldronState.Empty.WithBase(BrewBase.Water).WithMain("(O)388"), 99, All));
    }

    [Fact]
    public void MilkBrewsNeedMilk()
    {
        var s = CauldronState.Empty.WithBase(BrewBase.Water).WithMain(WitchItems.MandrakeRoot.QualifiedId);
        Assert.Equal("needs-milk", Brewing.WhyNot(s, 99, All));
        Assert.Equal("", Brewing.WhyNot(s with { Base = BrewBase.Milk }, 99, All));
        Assert.Equal(BrewBase.Milk, Brewing.BaseOf("(O)436"));
    }

    [Fact]
    public void AddInsRaisePotencyAndPower()
    {
        var addIns = new[] { WitchItems.Moonpetal.QualifiedId, "(O)340" };
        Assert.Equal(2, Brewing.Potency(addIns));
        Assert.Equal(Brewing.OwlsEye.Power + 8, Brewing.PowerNeeded(Brewing.OwlsEye, addIns));
        var r = Brewing.Result(Brewing.OwlsEye, addIns.Append("(O)92"));
        Assert.Equal(2, r.Potency);
        Assert.Equal(Brewing.OwlsEye.Doses + 1, r.Doses);
    }

    [Fact]
    public void PotencyCapsAtGold() => Assert.Equal(2, Brewing.Potency(new[] { "(O)340", "(O)340", "(O)340" }));

    [Fact]
    public void BrewingRunsInGameTime()
    {
        int start = CauldronState.GameMinutes(10, 900);
        var s = CauldronState.Empty.WithBase(BrewBase.Water).WithMain(WitchItems.Moonpetal.QualifiedId).Start(Brewing.OwlsEye, start);
        Assert.Equal(CauldronPhase.Brewing, s.PhaseAt(start + 119));
        Assert.Equal(CauldronPhase.Ready, s.PhaseAt(start + 120));
        Assert.Equal(CauldronPhase.Ready, s.PhaseAt(CauldronState.GameMinutes(11, 600)));
        Assert.Equal(1, s.MinutesLeft(start + 119));
    }

    [Fact]
    public void ClockMinutes()
    {
        Assert.Equal(1440 + 9 * 60 + 30, CauldronState.GameMinutes(1, 930));
        Assert.Equal(26 * 60, CauldronState.GameMinutes(0, 2600));
    }

    [Fact]
    public void BottlingEmptiesThePot()
    {
        var s = CauldronState.Empty.WithBase(BrewBase.Water).WithMain(WitchItems.Wolfsbane.QualifiedId).Start(Brewing.WolfsbaneDraught, 0);
        Assert.Equal(2, s.Doses);
        s = s.Bottle();
        Assert.Equal(1, s.Doses);
        Assert.Same(CauldronState.Empty, s.Bottle());
    }

    [Fact]
    public void StateRoundTrips()
    {
        var s = CauldronState.Empty.WithBase(BrewBase.Milk).WithMain(WitchItems.MandrakeRoot.QualifiedId).WithAddIn("(O)340").Start(Brewing.SleepySyrup, 5000);
        var back = CauldronState.Decode(s.Encode());
        Assert.Equal(s.Encode(), back.Encode());
        Assert.Equal(CauldronPhase.Empty, CauldronState.Decode("junk").PhaseAt(0));
        Assert.Equal(CauldronPhase.Empty, CauldronState.Decode(null).PhaseAt(0));
    }

    [Fact]
    public void TintFollowsTheBrew()
    {
        var s = CauldronState.Empty.WithBase(BrewBase.Water);
        Assert.Equal(((byte)80, (byte)120, (byte)170), s.Tint);
        Assert.Equal(Brewing.OwlsEye.Color, s.WithMain(WitchItems.Moonpetal.QualifiedId).Tint);
    }

    [Fact]
    public void BuffsGrowWithPotency()
    {
        Assert.Equal(1, BrewEffects.For("FeatherStep", 0)!.Speed);
        Assert.Equal(3, BrewEffects.For("FeatherStep", 2)!.Speed);
        Assert.True(BrewEffects.For("SleepySyrup", 0)!.Speed < 0);
        Assert.Null(BrewEffects.For("ToadJar", 0));
        Assert.True(BrewEffects.DurationMs(2) > BrewEffects.DurationMs(0));
        Assert.Equal(240 * 700, BrewEffects.DurationMs(0));
    }

    [Fact]
    public void StinkAndFartPranksLastAllDay()
    {
        Assert.True(BrewEffects.PrankLastsAllDay("UltraSmelling"));
        Assert.True(BrewEffects.PrankLastsAllDay("SuperFartBomb"));
        Assert.False(BrewEffects.PrankLastsAllDay("SneezingSnuff"));
        Assert.Equal(BrewKind.Prank, Brewing.UltraSmelling.Kind);
        Assert.Equal(BrewKind.Prank, Brewing.SuperFartBomb.Kind);
        Assert.Same(Brewing.UltraSmelling, Brewing.ForMain("(O)168"));
        Assert.Same(Brewing.SuperFartBomb, Brewing.ForMain("(O)188"));
    }

    [Fact]
    public void StrongerFartBombsFartMoreAndBigger()
    {
        for (int p = 0; p <= 2; p++)
        {
            var (min, max) = BrewEffects.FartGapMs(p);
            Assert.True(min >= 1500 && min < max, $"potency {p}: {min}-{max}");
        }
        Assert.True(BrewEffects.FartGapMs(2).Max < BrewEffects.FartGapMs(0).Min + 3000);
        Assert.True(BrewEffects.FartCloudScale(2) > BrewEffects.FartCloudScale(0));
        Assert.True(BrewEffects.FartCloudScale(0) >= 4f);
        Assert.True(BrewEffects.StinkGapMs(2) < BrewEffects.StinkGapMs(0));
        Assert.True(BrewEffects.StinkGapMs(2) > 0);
        Assert.Equal(2, BrewEffects.StinkWispsPerBurst(0));
        Assert.Equal(3, BrewEffects.StinkWispsPerBurst(2));
    }

    [Fact]
    public void BuffIconsAreInSheetOrder() =>
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, new[] { "OwlsEye", "LuckyClover", "FeatherStep", "IronSkin", "MagnetTonic", "SleepySyrup" }.Select(b => BrewEffects.For(b, 0)!.BuffIconIndex));
}

public class GrimoireTests
{
    private static readonly Lazy<Dictionary<string, string>> I18n = new(() =>
        System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "i18n", "default.json")))!);

    [Fact]
    public void EveryPageHasText()
    {
        foreach (var e in Grimoire.Entries)
        {
            Assert.True(I18n.Value.ContainsKey($"grimoire.{e.Id}.title"), e.Id + " title");
            Assert.True(I18n.Value.ContainsKey($"grimoire.{e.Id}.text"), e.Id + " text");
            foreach (var g in e.Goals)
                Assert.True(I18n.Value.ContainsKey(e.Id.StartsWith("recipe.") ? "grimoire.goal.brew" : $"grimoire.goal.{e.Id}.{g.Key}"), e.Id + " goal " + g.Key);
        }
        for (int c = 1; c <= Grimoire.Chapters; c++)
            Assert.True(I18n.Value.ContainsKey($"grimoire.chapter.{c}"));
    }

    [Fact]
    public void IdsAreUnique() => Assert.Equal(Grimoire.Entries.Length, Grimoire.Entries.Select(e => e.Id).Distinct().Count());

    [Fact]
    public void ChaptersOpenWithTheirFlags()
    {
        var flags = new HashSet<string>();
        bool Has(string f) => flags.Contains(f);
        Assert.All(Enumerable.Range(1, Grimoire.Chapters), c => Assert.False(Grimoire.ChapterOpen(c, Has)));
        flags.Add(Grimoire.FirstChange);
        Assert.True(Grimoire.ChapterOpen(Grimoire.Werewolf, Has));
        Assert.False(Grimoire.ChapterOpen(Grimoire.Cauldron, Has));
        flags.Add(Grimoire.CauldronFlag);
        Assert.True(Grimoire.ChapterOpen(Grimoire.Cauldron, Has));
        Assert.False(Grimoire.ChapterOpen(Grimoire.Brews, Has));
        flags.Add(Grimoire.Brewed(Brewing.OwlsEye));
        Assert.True(Grimoire.ChapterOpen(Grimoire.Brews, Has));
        flags.Add(Grimoire.Story("E1_AbigailRoom"));
        Assert.True(Grimoire.ChapterOpen(Grimoire.Mystery, Has));
    }

    [Fact]
    public void GoalsCount()
    {
        var flags = new HashSet<string> { Grimoire.Used("Swipe"), Grimoire.Used("Howl") };
        Assert.Equal((2, 6), Grimoire.Goals(Grimoire.Werewolf, flags.Contains));
    }

    [Fact]
    public void EveryRecipeAndDecorationHasAPage()
    {
        Assert.All(Brewing.All, r => Assert.Contains(Grimoire.Entries, e => e.Recipe == r));
        Assert.All(WitchDecor.Decorations.Where(d => d.Kind == d.Name), d => Assert.Contains(Grimoire.Entries, e => e.Decoration == d));
    }

    [Fact]
    public void GrimoireArt()
    {
        string Sheet(string n) => Path.Combine(RepoPaths.Root, "artwork", "exports", n + ".png");
        Assert.Equal((7 * 16, 16), Png.Size(Sheet("grimoire-chapters")));
        Assert.Equal((3 * 24, 24), Png.Size(Sheet("grimoire-tab")));
        Assert.Equal((18, 9), Png.Size(Sheet("grimoire-goal")));
        Assert.Equal((7 * 128, 32), Png.Size(Sheet("grimoire-headers")));
        Assert.Equal((48, 48), Png.Size(Sheet("grimoire-frame")));
    }
}
