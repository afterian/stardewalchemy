namespace StardewAlchemy.Core.Witchcraft;

/// <summary>A goal on a Grimoire entry: ticks when its flag is set.</summary>
public sealed record GrimoireGoal(string Key, string Flag);

/// <summary>
/// A Grimoire entry (design plan, "The Grimoire"): its chapter, the icon it shows (a qualified item id, or null for the
/// chapter icon), the flags that open it (any one), and its goals. Text is i18n <c>grimoire.&lt;Id&gt;.title/.text</c>.
/// Flags are mail flags or event ids the player has (story ids are <c>afterian.StardewAlchemy_&lt;id&gt;</c>).
/// </summary>
public sealed record GrimoireEntry(string Id, int Chapter, string? Icon, string[] OpensWhen, GrimoireGoal[] Goals)
{
    /// <summary>For a cauldron recipe entry: the recipe it shows live (ingredients, power, time).</summary>
    public BrewRecipe? Recipe { get; init; }

    /// <summary>For a witch's room entry: the decoration it shows (tier, power, crafting materials).</summary>
    public WitchFurniture? Decoration { get; init; }

    /// <summary>The wolf level page: shows the player's wolf level, XP, claw damage and perks live.</summary>
    public bool WolfLevelPage { get; init; }

    public bool IsOpen(Func<string, bool> has) => OpensWhen.Length == 0 || OpensWhen.Any(has);
}

public static class Grimoire
{
    public const int Chapters = 7;
    public const int Mystery = 1, Werewolf = 2, Cauldron = 3, WitchRoom = 4, Brews = 5, PranksChapter = 6, OtherForms = 7;

    /// <summary>A story id as the game stores it (the script writes SA_E1_AbigailRoom; the prologue's built ids are Intro and AbigailLetter).</summary>
    public static string Story(string id) => Ids.Prefix + id;

    /// <summary>Set the first time the player becomes a werewolf: opens chapter 2.</summary>
    public static readonly string FirstChange = Ids.Flag("FirstChange");
    public static string Used(string ability) => Ids.Flag("Used_" + ability);
    public static string Brewed(BrewRecipe r) => Ids.Flag("Brewed_" + r.Name);
    public static string TierFlag(int tier) => Ids.Flag("RoomTier" + tier);
    public static string PowerFlag(int power) => Ids.Flag("Power" + power);
    public static readonly string CauldronFlag = Ids.Flag("Cauldron");

    /// <summary>The power goals in the witch's room chapter.</summary>
    public static readonly int[] PowerGoals = { 4, 12, 24, 48 };

    private static GrimoireGoal[] None => Array.Empty<GrimoireGoal>();
    private static string[] Opens(params string[] flags) => flags;

    private static GrimoireEntry E(string id, int chapter, string? icon, string[] opens, params GrimoireGoal[] goals) => new(id, chapter, icon, opens, goals);

    public static readonly GrimoireEntry[] Entries = Build().ToArray();

    private static IEnumerable<GrimoireEntry> Build()
    {
        // 1. The Mystery: one page per clue, opened by the story.
        foreach (var (id, flag) in new[]
        {
            ("fur", "F0_FoundFur"), ("busstop", "Intro"), ("letter", "AbigailLetter"), ("notebook", "E1_AbigailRoom"),
            ("witnesses", "F1_Witnesses"), ("tuft", "F1_FurTuft"), ("stakeout", "E1_Stakeout"), ("moon", "E2_WizardLore"),
            ("tracks", "F2_Tracks"), ("lake", "E2_Lake"), ("tent", "E2_EmptyTent"), ("pages", "F3_Pages"), ("warden", "E3_WizardWarden"),
            ("bitten", "E3_LinusReturns"), ("silver", "F4_SilverShot"), ("draught", "E4_WizardBrews"), ("den", "E4_LinusDen"),
            ("promise", "E4_Promise"), ("hollowwolf", "E5_Confront"), ("victory", "E5_Victory"), ("lesson", "E6_WizardLesson"),
        })
            yield return E("mystery." + id, Mystery, null, Opens(Story(flag)));

        // 2. The Werewolf: opens on the first change; a goal for each ability tried.
        yield return E("wolf.change", Werewolf, WitchItems.WerewolfDraught.QualifiedId, Opens(FirstChange));
        yield return E("wolf.level", Werewolf, null, Opens(FirstChange)) with { WolfLevelPage = true };
        foreach (var ability in new[] { "Lope", "Swipe", "Pounce", "Sniff", "Dig", "Howl" })
            yield return E("wolf." + ability.ToLowerInvariant(), Werewolf, null, Opens(FirstChange), new GrimoireGoal("try", Used(ability)));
        yield return E("wolf.nighteyes", Werewolf, null, Opens(FirstChange));
        yield return E("wolf.limits", Werewolf, null, Opens(FirstChange));

        // 3. The Witch's Cauldron: how to brew, then every recipe once it's been brewed (live: ingredients, power, time).
        yield return E("cauldron.basics", Cauldron, WitchDecor.Cauldron.QualifiedId, Opens(CauldronFlag), new GrimoireGoal("first", Ids.Flag("FirstBrew")));
        yield return E("cauldron.addins", Cauldron, WitchItems.Moonpetal.QualifiedId, Opens(CauldronFlag));
        yield return E("cauldron.bottling", Cauldron, WitchItems.EmptyVial.QualifiedId, Opens(CauldronFlag));
        yield return E("cauldron.seeds", Cauldron, WitchItems.MandrakeSeeds.QualifiedId, Opens(CauldronFlag));
        foreach (var r in Brewing.All.Where(r => r.Kind is BrewKind.Transform or BrewKind.Cure && Brewing.FormFor(r.Output) == null))
            yield return E("recipe." + r.Name, Cauldron, r.Output.QualifiedId, Opens(r.LearnFlag, Brewed(r)), new GrimoireGoal("brew", Brewed(r))) with { Recipe = r };

        // 4. The Witch's Room: power, and every piece once its tier is open.
        yield return E("room.power", WitchRoom, WitchDecor.CandleCluster.QualifiedId, Opens(CauldronFlag),
            PowerGoals.Select(p => new GrimoireGoal("power" + p, PowerFlag(p))).ToArray());
        foreach (var d in WitchDecor.Decorations.Where(d => d.Kind == d.Name))
            yield return E("room." + d.Name, WitchRoom, d.QualifiedId, Opens(TierFlag(d.Tier))) with { Decoration = d };

        // 5. Brews and 6. Pranks: found by trying ingredients.
        foreach (var r in Brewing.All.Where(r => r.Kind is BrewKind.Buff or BrewKind.Debuff))
            yield return E("recipe." + r.Name, Brews, r.Output.QualifiedId, Opens(Brewed(r)), new GrimoireGoal("brew", Brewed(r))) with { Recipe = r };
        yield return E("pranks.how", PranksChapter, WitchItems.ToadJar.QualifiedId, Opens(CauldronFlag));
        foreach (var r in Brewing.All.Where(r => r.Kind == BrewKind.Prank))
            yield return E("recipe." + r.Name, PranksChapter, r.Output.QualifiedId, Opens(Brewed(r)), new GrimoireGoal("brew", Brewed(r))) with { Recipe = r };

        // 7. Other Forms: the Wolfman (the werewolf in the Mines) and the small forms, each once its tonic is brewed.
        yield return E("forms.wolfman", OtherForms, null, Opens(FirstChange), new GrimoireGoal("try", Used("Wolfman")));
        foreach (var (r, form) in Brewing.FormTonics)
        {
            yield return E("recipe." + r.Name, OtherForms, r.Output.QualifiedId, Opens(Brewed(r)), new GrimoireGoal("brew", Brewed(r))) with { Recipe = r };
            yield return E("forms." + form.Name, OtherForms, r.Output.QualifiedId, Opens(Brewed(r), Used("Form_" + form.Name)), new GrimoireGoal("trick", Used("Trick_" + form.Name)));
        }
    }

    public static IEnumerable<GrimoireEntry> InChapter(int chapter) => Entries.Where(e => e.Chapter == chapter);

    /// <summary>A chapter opens when any of its entries does.</summary>
    public static bool ChapterOpen(int chapter, Func<string, bool> has) => InChapter(chapter).Any(e => e.IsOpen(has));

    /// <summary>How many of a chapter's goals are done, of how many.</summary>
    public static (int Done, int Total) Goals(int chapter, Func<string, bool> has)
    {
        var goals = InChapter(chapter).SelectMany(e => e.Goals).ToList();
        return (goals.Count(g => has(g.Flag)), goals.Count);
    }
}
