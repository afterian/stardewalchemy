using StardewAlchemy.Core.Story;
using StardewAlchemy.Core.Story.Cutscenes;

namespace StardewAlchemy.Tests;

public class StoryNextTests
{
    private static IReadOnlyList<string> Next(params string[] flags) => StoryNext.For(flags.Contains, 6);

    [Fact]
    public void StartsWithTheFur() => Assert.Equal(new[] { "fur" }, Next());

    [Fact]
    public void AfterTheLetterItSaysWhereAndWhenToFindAbigail() =>
        Assert.Equal(new[] { "room" }, Next(HollowIds.FoundFur, HollowIds.AbigailLetter));

    [Fact]
    public void ListsOnlyTheWitnessesStillToSee()
    {
        var next = Next(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedLinus);
        Assert.Equal(new[] { "witnesses", "witness.marnie", "witness.shane", "tuft.after-marnie" }, next);
    }

    [Fact]
    public void AfterMarnieTheTuftIsNext()
    {
        var next = Next(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie,
            HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses);
        Assert.Equal(new[] { "tuft" }, next);
    }

    [Fact]
    public void PagesSayToReadOnesAlreadyFound()
    {
        var next = StoryNext.For(f => f != HollowIds.Pages && f != HollowIds.PageRead(2) && f != HollowIds.PageRead(3) && f != HollowIds.GotPage(3)
            && !f.Contains("E3_") && !f.Contains("E4_") && !f.Contains("E5_") && !f.Contains("E6_") && !f.Contains("F4_") && !f.Contains("F5_"), 6);
        Assert.Equal(new[] { "pages", "page.read.2", "page.3" }, next);
    }

    [Fact]
    public void TheGateStopsAfterEpisodeOne()
    {
        var done = new[] { HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus,
            HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter };
        Assert.Equal(new[] { "gate" }, StoryNext.For(done.Contains, 1));
        Assert.Equal(new[] { "wizard-lore" }, StoryNext.For(done.Contains, 6));
    }

    [Fact]
    public void TheFinishedStorySaysSo() => Assert.Equal(new[] { "done" }, StoryNext.For(_ => true, 6));

    [Fact]
    public void EveryStepHasEnglishText()
    {
        var tr = Translations.Load(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "i18n", "default.json"));
        // Walk the story one flag at a time, as a player does, and every key shown along the way.
        var keys = new HashSet<string> { "title", "gate", "done" };
        var done = new HashSet<string>();
        string[] order =
        {
            HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane,
            HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore,
            HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.EmptyTent, HollowIds.GotPage(1), HollowIds.PageRead(1),
            HollowIds.GotPage(2), HollowIds.PageRead(2), HollowIds.GotPage(3), HollowIds.PageRead(3), HollowIds.Pages, HollowIds.WizardWarden,
            HollowIds.LinusReturns, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtGiven,
            HollowIds.LinusDraught, HollowIds.Promise, HollowIds.AbigailGone, HollowIds.Trail, HollowIds.Victory, HollowIds.LinusFree,
            HollowIds.WizardLesson, HollowIds.SaloonParty, HollowIds.NotebookScene,
        };
        foreach (string flag in order.Prepend(""))
        {
            done.Add(flag);
            keys.UnionWith(StoryNext.For(done.Contains, 6));
        }
        keys.UnionWith(new[] { "bite", "bite.brew", "witness.marnie", "witness.linus", "witness.shane", "tuft", "tuft.after-marnie", "page.1", "page.2", "page.3", "silver.order" });
        Assert.Contains("done", StoryNext.For(done.Contains, 6));
        foreach (string k in keys)
            tr.Get("story.next." + k);
        Assert.Empty(tr.Missing);
    }
}

public class SecretBiteTests
{
    [Fact]
    public void TheWerewolfDraughtIsAnEarlyBrew()
    {
        var r = StardewAlchemy.Core.Witchcraft.Brewing.WerewolfDraught;
        Assert.Equal(0, r.Power);
        Assert.Contains("(O)" + HollowIds.GreyFurTuft, r.Mains);
        Assert.Contains("(O)" + HollowIds.StrangeFur, r.Mains);
    }

    [Fact]
    public void TheNotebookKeepsTheSecretUntilItsCured()
    {
        var flags = new HashSet<string> { HollowIds.Bitten };
        Assert.Equal("bite", StoryNext.For(flags.Contains, 6)[^1]);
        flags.Add(StardewAlchemy.Core.Witchcraft.Brewing.WolfsbaneDraught.LearnFlag);
        Assert.Equal("bite.brew", StoryNext.For(flags.Contains, 6)[^1]);
        flags.Add(HollowIds.BiteCured);
        Assert.DoesNotContain(StoryNext.For(flags.Contains, 6), k => k.StartsWith("bite"));
    }

    [Fact]
    public void TheBiteIsNeverHeldByTheReleaseGate()
    {
        Assert.True(HollowIds.Released(HollowIds.Bitten, 1));
        Assert.True(HollowIds.Released(HollowIds.BiteCured, 1));
    }
}
