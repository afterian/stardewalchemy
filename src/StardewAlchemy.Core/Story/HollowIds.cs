namespace StardewAlchemy.Core.Story;

/// <summary>
/// The Hollow Moon story's ids (docs/story/00-conventions.md: the script writes them as SA_..., expanded here).
/// Events are seen-events; letters and F_ flags are mail flags; quests are Data/Quests ids; items are object ids.
/// </summary>
public static class HollowIds
{
    public const string P = BuildInfo.UniqueId + "_";

    // Prologue
    public const string FoundFur = P + "F0_FoundFur";
    public const string BusStop = Stories.IntroEventId;          // built: SA_E0_BusStop
    public const string AbigailLetter = Stories.AbigailLetterId; // built: SA_L0_Abigail
    public const string LinusFurHint = P + "F0_LinusHint";

    // Episode 1
    public const string AbigailRoom = P + "E1_AbigailRoom";
    public const string TalkedMarnie = P + "F1_TalkedMarnie", TalkedLinus = P + "F1_TalkedLinus", TalkedShane = P + "F1_TalkedShane";
    public const string Witnesses = P + "F1_Witnesses";
    public const string FurTuft = P + "F1_FurTuft";
    public const string PlanMade = P + "F1_PlanMade";
    public const string Stakeout = P + "E1_Stakeout";
    public const string StakeoutRainLetter = P + "L1_Rain";
    public const string MarnieAfterStakeout = P + "F1_MarnieAfter";
    public const string WizardLetter = P + "L1_Wizard";

    public const string QuestWitnesses = P + "Q1_Witnesses", QuestStakeout = P + "Q1_Stakeout";

    // Items (art list row 50, clue-items frames)
    public const string StrangeFur = P + "StrangeFur", GreyFurTuft = P + "GreyFurTuft", HunterPage = P + "HunterPage",
        SilverShot = P + "SilverShot", HollowWolfFur = P + "HollowWolfFur", AbigailsNote = P + "AbigailsNote", AbigailsLure = P + "AbigailsLure",
        AbigailsNotebook = P + "AbigailsNotebook";

    /// <summary>Per-player modData: the Hollow Moon (start day, and a set full-moon day).</summary>
    public const string MoonKey = BuildInfo.UniqueId + "/HollowMoon";

    /// <summary>Per-player modData: the night the stakeout is set for (total days).</summary>
    public const string StakeoutNightKey = BuildInfo.UniqueId + "/StakeoutNight";

    /// <summary>Every flag, event and letter id the story can set, for <c>alchemy_story reset</c>.</summary>
    public static readonly string[] AllProgress =
    {
        FoundFur, BusStop, AbigailLetter, LinusFurHint, AbigailRoom, TalkedMarnie, TalkedLinus, TalkedShane, Witnesses, FurTuft,
        PlanMade, Stakeout, StakeoutRainLetter, MarnieAfterStakeout, WizardLetter,
    };

    public static readonly string[] AllQuests = { QuestWitnesses, QuestStakeout };

    public static readonly string[] AllItems = { StrangeFur, GreyFurTuft, AbigailsNotebook };
}

/// <summary>Story items: clue-items.png frames (art list row 50).</summary>
public static class StoryItems
{
    public static readonly (string Id, string Name, int Frame)[] Clues =
    {
        (HollowIds.StrangeFur, "StrangeFur", 0), (HollowIds.GreyFurTuft, "GreyFurTuft", 1), (HollowIds.HunterPage, "HunterPage", 2),
        (HollowIds.SilverShot, "SilverShot", 3), (HollowIds.HollowWolfFur, "HollowWolfFur", 4), (HollowIds.AbigailsNote, "AbigailsNote", 5),
        (HollowIds.AbigailsLure, "AbigailsLure", 6),
    };
}
