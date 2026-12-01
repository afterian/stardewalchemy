namespace StardewAlchemy.Core.Story;

/// <summary>
/// "What to do next" for the notebook (play-test feedback, 2026-12-01: "I got kind of lost with who I was supposed to talk
/// to next"). From the story flags, the next step as i18n keys under <c>story.next.</c>: one heading line plus, where a
/// step has several parts (the witnesses, the pages), one line for each part still to do. Who, where and when are in the
/// text. Steps past the release gate read as "coming in a later update".
/// </summary>
public static class StoryNext
{
    private sealed record Step(string Done, string Key, Func<Func<string, bool>, IEnumerable<string>>? Parts = null);

    /// <summary>The steps in story order: a step is next while its flag is missing.</summary>
    private static readonly Step[] Steps =
    {
        new(HollowIds.FoundFur, "fur"),
        new(HollowIds.AbigailLetter, "letter"),
        new(HollowIds.AbigailRoom, "room"),
        new(HollowIds.Witnesses, "witnesses", has => Parts(has,
            (HollowIds.TalkedMarnie, "witness.marnie"), (HollowIds.TalkedLinus, "witness.linus"), (HollowIds.TalkedShane, "witness.shane"))),
        new(HollowIds.FurTuft, "tuft"),
        new(HollowIds.PlanMade, "plan"),
        new(HollowIds.Stakeout, "stakeout"),
        new(HollowIds.WizardLetter, "wizard-letter"),
        new(HollowIds.WizardLore, "wizard-lore"),
        new(HollowIds.Tracks, "tracks"),
        new(HollowIds.SuspectLetter, "suspect-letter"),
        new(HollowIds.Lake, "lake"),
        new(HollowIds.EmptyTent, "empty-tent"),
        new(HollowIds.Pages, "pages", has => Enumerable.Range(1, 3).Where(n => !has(HollowIds.PageRead(n)))
            .Select(n => has(HollowIds.GotPage(n)) ? "page.read." + n : "page." + n)),
        new(HollowIds.WizardWarden, "wizard-warden"),
        new(HollowIds.LinusReturns, "linus-returns"),
        new(HollowIds.SilverShotFlag, "silver", has => new[] { has(HollowIds.SilverOrdered) ? "silver.pickup" : "silver.order" }),
        new(HollowIds.WizardBrews, "wizard-brews"),
        new(HollowIds.DraughtGiven, "draught"),
        new(HollowIds.LinusDraught, "linus-draught"),
        new(HollowIds.Promise, "promise"),
        new(HollowIds.AbigailGone, "full-moon"),
        new(HollowIds.Trail, "trail"),
        new(HollowIds.Victory, "den"),
        new(HollowIds.LinusFree, "linus-free"),
        new(HollowIds.WizardLesson, "wizard-lesson"),
        new(HollowIds.SaloonParty, "saloon"),
        new(HollowIds.NotebookScene, "notebook"),
    };

    private static IEnumerable<string> Parts(Func<string, bool> has, params (string Flag, string Key)[] parts) =>
        parts.Where(p => !has(p.Flag)).Select(p => p.Key);

    /// <summary>
    /// The next step's keys (without the <c>story.next.</c> prefix): heading first, then its parts. <paramref name="lastEpisode"/>
    /// is the release gate; a step from a later episode gives <c>gate</c>, and the finished story gives <c>done</c>.
    /// </summary>
    public static IReadOnlyList<string> For(Func<string, bool> has, int lastEpisode = 6)
    {
        var keys = Story(has, lastEpisode).ToList();
        // The player's own secret, under the story: the bite, and whether they know how to cure it yet.
        if (has(HollowIds.Bitten) && !has(HollowIds.BiteCured))
            keys.Add(has(Witchcraft.Brewing.WolfsbaneDraught.LearnFlag) ? "bite.brew" : "bite");
        return keys;
    }

    private static IReadOnlyList<string> Story(Func<string, bool> has, int lastEpisode)
    {
        foreach (var step in Steps)
        {
            if (has(step.Done))
                continue;
            if (!HollowIds.Released(step.Done, lastEpisode))
                return new[] { "gate" };
            var keys = new List<string> { step.Key };
            if (step.Parts != null)
                keys.AddRange(step.Parts(has));
            // The witnesses and the tuft run side by side (1.2 and 1.3): show both together.
            if (step.Key == "witnesses" && !has(HollowIds.FurTuft))
                keys.Add(has(HollowIds.TalkedMarnie) ? "tuft" : "tuft.after-marnie");
            return keys;
        }
        return new[] { "done" };
    }
}
