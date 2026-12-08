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

    // Episode 2
    public const string WizardLore = P + "E2_WizardLore";
    public const string Tracks = P + "F2_Tracks";
    /// <summary>
    /// The episode an id belongs to, from its kind-and-episode tag ("E4_Promise" is episode 4; prologue ids are 0, the Witch's
    /// extras count as episode 6). -1 for an id that isn't the story's.
    /// </summary>
    public static int EpisodeOf(string id)
    {
        if (!id.StartsWith(P) || id.Length < P.Length + 3 || id[P.Length + 2] != '_')
            return -1;
        char e = id[P.Length + 1];
        return e == 'X' ? 6 : char.IsDigit(e) ? e - '0' : -1;
    }

    /// <summary>The release gate: an id runs when its episode is within <paramref name=lastEpisode/> (story pieces outside the tags always run).</summary>
    public static bool Released(string id, int lastEpisode) => EpisodeOf(id) is var e && (e < 0 || e <= lastEpisode);

    public static string Print(int n) => P + "F2_Print" + n;
    public const string SuspectLetter = P + "L2_Suspect";
    public const string Lake = P + "E2_Lake";
    public const string LinusMissing = P + "F2_LinusMissing";
    public const string EmptyTent = P + "E2_EmptyTent";
    public static string TownTalk(string npc) => P + "F2_Town" + npc;
    public const string QuestWizard = P + "Q2_Wizard", QuestTracks = P + "Q2_Tracks", QuestSuspect = P + "Q2_Suspect", QuestLinus = P + "Q3_Linus";

    // Episode 3
    public static string GotPage(int n) => P + "F3_GotPage" + n;
    public static string PageRead(int n) => P + "F3_Page" + n;
    public static string PageItem(int n) => "(O)" + P + "HunterPage" + n;
    public const string Pages = P + "F3_Pages";
    public const string GuntherPage = P + "E3_GuntherPage", GusPage = P + "E3_GusPage";
    public const string WizardWarden = P + "E3_WizardWarden";
    public const string LinusReturns = P + "E3_LinusReturns";
    public static string TownTalk3(string npc) => P + "F3_Town" + npc;
    public const string QuestCountdown = P + "Q4_Countdown";

    // Episode 4
    public const string ClintAsked = P + "F4_ClintAsked", SilverOrdered = P + "F4_SilverOrdered", SilverShotFlag = P + "F4_SilverShot";
    public const string WizardWolfsbaneLetter = P + "L4_WizardWolfsbane", CharmLetter = P + "L4_Charm";
    public const string WizardBrews = P + "E4_WizardBrews", DraughtScene = P + "E4_Draught", DraughtGiven = P + "F4_Draught";
    public const string LinusDraught = P + "E4_LinusDen";
    public const string Promise = P + "E4_Promise";
    public const string QuestFullMoon = P + "Q5_FullMoon";

    // Episode 5
    public const string AbigailGone = P + "E5_AbigailGone", CarolineLetter = P + "L5_Caroline";
    public static string TrailMark(int n) => P + "F5_Mark" + n;
    public const string Trail = P + "F5_Trail", DenEntrance = P + "E5_DenEntrance", Confront = P + "E5_Confront", Victory = P + "E5_Victory";
    public const string FullMoonRetry = P + "F5_Retry";

    // Episode 6
    public const string MarnieLetter = P + "L6_Marnie", WizardFurLetter = P + "L6_Wizard", Episode6Title = P + "F6_Title";
    public const string LinusFree = P + "E6_LinusFree", WizardLesson = P + "E6_WizardLesson", SaloonParty = P + "E6_Saloon", NotebookScene = P + "E6_Notebook";
    public const string StoryComplete = P + "F6_Complete", Epilogue = P + "E6_Epilogue";
    public const string WitchScene = P + "EX_WitchRemembers", WitchTip = P + "FX_WitchTip", WitchMet = P + "FX_WitchMet";
    public const string QuestFur = P + "Q6_Fur";

    // The secret bite (user, 2026-12-01): drinking the Werewolf Draught before the story ends. No episode tag, so the
    // release gate never holds it; the Wolfsbane Draught cures it. Abigail never finds out.
    public const string Bitten = P + "Bitten", BiteCured = P + "BiteCured";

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
        WizardLore, Tracks, Print(1), Print(2), Print(3), Print(4), Print(5), SuspectLetter, Lake, LinusMissing, EmptyTent,
        TownTalk("Lewis"), TownTalk("Marnie"), TownTalk("Gus"), TownTalk("Pam"), LinusReturns,
        GotPage(1), GotPage(2), GotPage(3), PageRead(1), PageRead(2), PageRead(3), Pages, GuntherPage, GusPage, WizardWarden,
        TownTalk3("Lewis"), TownTalk3("Marnie"), TownTalk3("Robin"), LinusDraught,
        ClintAsked, SilverOrdered, SilverShotFlag, WizardWolfsbaneLetter, CharmLetter, WizardBrews, DraughtScene, DraughtGiven, Promise,
        AbigailGone, CarolineLetter, TrailMark(1), TrailMark(2), TrailMark(3), TrailMark(4), TrailMark(5), TrailMark(6), TrailMark(7), TrailMark(8),
        Trail, DenEntrance, Confront, Victory, FullMoonRetry, MarnieLetter, WizardFurLetter,
        Episode6Title, LinusFree, WizardLesson, SaloonParty, NotebookScene, StoryComplete, Epilogue, WitchScene, WitchTip, WitchMet,
    };

    public static readonly string[] AllQuests = { QuestWitnesses, QuestStakeout, QuestWizard, QuestTracks, QuestSuspect, QuestLinus, QuestCountdown, QuestFullMoon, QuestFur };

    public static readonly string[] AllItems = { StrangeFur, GreyFurTuft, AbigailsNotebook, HunterPage + "1", HunterPage + "2", HunterPage + "3", SilverShot, AbigailsNote, AbigailsLure, HollowWolfFur };
}

/// <summary>Story items: clue-items.png frames (art list row 50).</summary>
public static class StoryItems
{
    public static readonly (string Id, string Name, int Frame)[] Clues =
    {
        (HollowIds.StrangeFur, "StrangeFur", 0), (HollowIds.GreyFurTuft, "GreyFurTuft", 1),
        (HollowIds.HunterPage + "1", "HunterPage1", 2), (HollowIds.HunterPage + "2", "HunterPage2", 2), (HollowIds.HunterPage + "3", "HunterPage3", 2),
        (HollowIds.SilverShot, "SilverShot", 3), (HollowIds.HollowWolfFur, "HollowWolfFur", 4), (HollowIds.AbigailsNote, "AbigailsNote", 5),
        (HollowIds.AbigailsLure, "AbigailsLure", 6),
    };
}
