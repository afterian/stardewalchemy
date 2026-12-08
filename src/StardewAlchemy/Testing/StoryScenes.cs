using StardewAlchemy.Core;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Story;
using StardewValley;

namespace StardewAlchemy.Testing;

/// <summary>
/// The play test of every story scene that is a cutscene (docs/story-testing.md). Add one entry per scene as it is
/// built: Prepare sets the steps before it as done, Trigger does what the player does, Expect is what it must change.
/// </summary>
internal static class StoryScenes
{
    private const string Mod = BuildInfo.UniqueId + "_";

    public static readonly IReadOnlyList<SceneTest> All = new[]
    {
        // Scene P.1: walking from the farm into the bus stop, after picking up the fur (P.0).
        new SceneTest("bus-stop", "P.1 The bus stop", Stories.IntroEventId,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("the scene never starts on a festival day");
                if (Game1.timeOfDay >= 2400)
                    t.Skip("the scene never starts after midnight");
                var who = Game1.player;
                StoryService.Reset(who);
                who.mailReceived.Add(Mod + "F0_FoundFur"); // P.0 done (the bus stop will wait for it)
            },
            Trigger: WalkFromFarmToBusStop,
            Expect: "+event {mod}_Intro",
            After: t => t.Check("you're on the path at the bus stop",
                Game1.currentLocation?.Name == IntroScene.Location && Game1.player.TilePoint.Y is >= 22 and <= 25, t.State())),

        // Scene 1.1: Abigail's room, the day after her letter, in Pierre's shop with her at home.
        new SceneTest("abigail-room", "1.1 Abigail's room", HollowIds.AbigailRoom,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter);
            },
            Trigger: t => AbigailRoom(t),
            Expect: "+event {mod}_E1_AbigailRoom, +mail {mod}_E1_AbigailRoom_Done, +item (O){mod}_AbigailsNotebook, +quest {mod}_Q1_Witnesses",
            Answers: "1", LaunchedOnly: true),

        // Scene 1.5: the stakeout, near Marnie's coop between 10 PM and midnight, once the plan is made.
        new SceneTest("stakeout", "1.5 The stakeout", HollowIds.Stakeout,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus,
                    HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade);
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.modData[HollowIds.StakeoutNightKey] = ((int)Game1.Date.TotalDays).ToString();
            },
            Trigger: t => Stakeout(t),
            Expect: "+event {mod}_E1_Stakeout, +mail {mod}_E1_Stakeout_Done, +mailTomorrow {mod}_L1_Wizard",
            Answers: "1", LaunchedOnly: true),

        // Scene 2.2: the Wizard's lore, in his tower after Abigail's second letter.
        new SceneTest("wizard-lore", "2.2 The Wizard's lore", HollowIds.WizardLore,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter);
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                StardewAlchemy.Story.HollowStory.SetMoon(Game1.player, new HollowMoon((int)Game1.Date.TotalDays));
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestWizard);
            },
            Trigger: t => Tower(t),
            Expect: "+event {mod}_E2_WizardLore, +mail {mod}_E2_WizardLore_Done, +quest {mod}_Q2_Tracks, -quest {mod}_Q2_Wizard",
            Answers: "1", LaunchedOnly: true),

        // Scene 2.5: the suspect at the lake, on the Mountain at 11:30 PM.
        new SceneTest("lake", "2.5 The suspect at the lake", HollowIds.Lake,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.Tracks, HollowIds.SuspectLetter);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestSuspect);
            },
            Trigger: t => Lake(t),
            Expect: "+event {mod}_E2_Lake, +mail {mod}_E2_Lake_Done, -quest {mod}_Q2_Suspect",
            Answers: "1", LaunchedOnly: true),

        // Scene 2.6: Linus is gone, on the Mountain the day after the lake.
        new SceneTest("empty-tent", "2.6 Linus is gone", HollowIds.EmptyTent,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.LinusMissing);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
            },
            Trigger: t => Tent(t),
            Expect: "+event {mod}_E2_EmptyTent, +mail {mod}_E2_EmptyTent_Done, +quest {mod}_Q3_Linus",
            Answers: "1", LaunchedOnly: true),

        // Scene 3.1b: Gunther calls you over in the museum and gives page III. Prepared like a save that got stuck here
        // before the scene existed (pages I and II read, the quest on, page III never given), so it checks the fix works on old saves.
        new SceneTest("gunther-page", "3.1 Gunther's page", HollowIds.GuntherPage,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.GotPage(1), HollowIds.PageRead(1), HollowIds.GotPage(2), HollowIds.PageRead(2));
                foreach (string e in new[] { HollowIds.AbigailRoom, HollowIds.Stakeout, HollowIds.WizardLore, HollowIds.Lake, HollowIds.EmptyTent })
                    Game1.player.eventsSeen.Add(e);
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestLinus);
            },
            Trigger: t => Museum(t),
            Expect: "+event {mod}_E3_GuntherPage, +mail {mod}_E3_GuntherPage_Done, +mail {mod}_F3_GotPage3, +item (O){mod}_HunterPage3",
            After: t => t.Check("Gunther's page is in the backpack", Game1.player.Items.ContainsId(HollowIds.PageItem(3)), t.State()),
            LaunchedOnly: true),

        // Scene 3.1c: Gus calls you over in the Saloon and gives page II. Prepared like a save that got stuck here
        // before the scene existed (page I read, the quest on, page II never given), so it checks the fix works on old saves.
        new SceneTest("gus-page", "3.1 Gus's page", HollowIds.GusPage,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.GotPage(1), HollowIds.PageRead(1));
                foreach (string e in new[] { HollowIds.AbigailRoom, HollowIds.Stakeout, HollowIds.WizardLore, HollowIds.Lake, HollowIds.EmptyTent })
                    Game1.player.eventsSeen.Add(e);
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestLinus);
            },
            Trigger: t => Saloon(t),
            Expect: "+event {mod}_E3_GusPage, +mail {mod}_E3_GusPage_Done, +mail {mod}_F3_GotPage2, +item (O){mod}_HunterPage2",
            After: t => t.Check("Gus's page is in the backpack", Game1.player.Items.ContainsId(HollowIds.PageItem(2)), t.State()),
            LaunchedOnly: true),

        // Scene 3.2: the Wizard and the warden, with the three pages read.
        new SceneTest("wizard-warden", "3.2 The Wizard and the warden", HollowIds.WizardWarden,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.PageRead(1), HollowIds.PageRead(2), HollowIds.PageRead(3), HollowIds.Pages);
                foreach (string e in new[] { HollowIds.AbigailRoom, HollowIds.Stakeout, HollowIds.WizardLore, HollowIds.Lake, HollowIds.EmptyTent })
                    Game1.player.eventsSeen.Add(e);
            },
            Trigger: t => Tower(t),
            Expect: "+event {mod}_E3_WizardWarden, +mail {mod}_E3_WizardWarden_Done, +item (O){mod}_WolfsbaneSeeds, +modData {mod}/WardenDay",
            Answers: "1", LaunchedOnly: true),

        // Scene 3.4: Linus comes back, the morning after the warden scene; the countdown starts.
        new SceneTest("linus-returns", "3.4 Linus comes back", HollowIds.LinusReturns,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.PageRead(1), HollowIds.PageRead(2), HollowIds.PageRead(3), HollowIds.Pages);
                foreach (string e in new[] { HollowIds.AbigailRoom, HollowIds.Stakeout, HollowIds.WizardLore, HollowIds.Lake, HollowIds.EmptyTent, HollowIds.WizardWarden })
                    Game1.player.eventsSeen.Add(e);
                Game1.player.modData[BuildInfo.UniqueId + "/WardenDay"] = ((int)Game1.Date.TotalDays - 1).ToString();
                StardewAlchemy.Story.HollowStory.SetMoon(Game1.player, new HollowMoon((int)Game1.Date.TotalDays - 3));
            },
            Trigger: t => Tent(t),
            Expect: "+event {mod}_E3_LinusReturns, +mail {mod}_E3_LinusReturns_Done, +quest {mod}_Q4_Countdown, ~modData {mod}/HollowMoon",
            Answers: "1,1", LaunchedOnly: true),
        new SceneTest("wizard-brews", "4.3 The Wizard brews the draught", HollowIds.WizardBrews,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestCountdown);
                Game1.player.addItemToInventory(ItemRegistry.Create(StardewAlchemy.Core.Witchcraft.WitchItems.Wolfsbane.QualifiedId, 3));
                Game1.player.mailReceived.Remove(StardewAlchemy.Core.Witchcraft.Brewing.WolfsbaneDraught.LearnFlag);
            },
            Trigger: t => Tower(t),
            // Watching him brew it teaches the Wolfsbane Draught (the cure for the secret bite).
            Expect: "+event {mod}_E4_WizardBrews, +mail {mod}_E4_WizardBrews_Done, +modData {mod}/BrewDay, -item (O){mod}_Wolfsbane, +mail {mod}_F_Recipe_WolfsbaneDraught",
            Answers: "", LaunchedOnly: true),
        new SceneTest("promise", "4.5 Abigail's promise", HollowIds.Promise,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns, HollowIds.ClintAsked, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtScene, HollowIds.DraughtGiven, HollowIds.LinusDraught);
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.WizardBrews);
                Game1.player.eventsSeen.Add(HollowIds.DraughtScene);
                Game1.player.eventsSeen.Add(HollowIds.LinusDraught);
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestCountdown);
                StardewAlchemy.Story.HollowStory.SetMoon(Game1.player, new HollowMoon((int)Game1.Date.TotalDays, (int)Game1.Date.TotalDays + 5));
            },
            Trigger: t => Graveyard(t),
            Expect: "+event {mod}_E4_Promise, +mail {mod}_E4_Promise_Done, -quest {mod}_Q4_Countdown, +quest {mod}_Q5_FullMoon",
            Answers: "1,1", LaunchedOnly: true),
        new SceneTest("abigail-gone", "5.1 Abigail is gone", HollowIds.AbigailGone,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns, HollowIds.ClintAsked, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtScene, HollowIds.DraughtGiven, HollowIds.LinusDraught, HollowIds.Promise);
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.WizardBrews);
                Game1.player.eventsSeen.Add(HollowIds.DraughtScene);
                Game1.player.eventsSeen.Add(HollowIds.LinusDraught);
                Game1.player.eventsSeen.Add(HollowIds.Promise);
                StardewAlchemy.Story.HollowStory.AddQuest(Game1.player, HollowIds.QuestFullMoon);
                StardewAlchemy.Story.HollowStory.SetMoon(Game1.player, new HollowMoon((int)Game1.Date.TotalDays - 7));
            },
            Trigger: t => Store(t),
            Expect: "+event {mod}_E5_AbigailGone, +mail {mod}_E5_AbigailGone_Done, +item (O){mod}_AbigailsNote",
            Answers: "1", LaunchedOnly: true),
        new SceneTest("linus-free", "6.2 Linus is himself", HollowIds.LinusFree,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns, HollowIds.ClintAsked, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtScene, HollowIds.DraughtGiven, HollowIds.LinusDraught, HollowIds.Promise, HollowIds.AbigailGone, HollowIds.Trail, HollowIds.DenEntrance, HollowIds.Confront, HollowIds.Victory, HollowIds.MarnieLetter, HollowIds.WizardFurLetter);
                E6Ready();
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.WizardBrews);
                Game1.player.eventsSeen.Add(HollowIds.DraughtScene);
                Game1.player.eventsSeen.Add(HollowIds.LinusDraught);
                Game1.player.eventsSeen.Add(HollowIds.Promise);
                Game1.player.eventsSeen.Add(HollowIds.AbigailGone);
                Game1.player.eventsSeen.Add(HollowIds.DenEntrance);
                Game1.player.eventsSeen.Add(HollowIds.Confront);
                Game1.player.eventsSeen.Add(HollowIds.Victory);
                Game1.player.modData[BuildInfo.UniqueId + "/VictoryDay"] = ((int)Game1.Date.TotalDays - 1).ToString();
            },
            Trigger: t => Tent(t),
            Expect: "+event {mod}_E6_LinusFree, +mail {mod}_E6_LinusFree_Done, +item (O)136",
            Answers: "2", LaunchedOnly: true),
        new SceneTest("wizard-lesson", "6.3 The Wizard's lesson", HollowIds.WizardLesson,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns, HollowIds.ClintAsked, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtScene, HollowIds.DraughtGiven, HollowIds.LinusDraught, HollowIds.Promise, HollowIds.AbigailGone, HollowIds.Trail, HollowIds.DenEntrance, HollowIds.Confront, HollowIds.Victory, HollowIds.MarnieLetter, HollowIds.WizardFurLetter, HollowIds.LinusFree);
                E6Ready();
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.WizardBrews);
                Game1.player.eventsSeen.Add(HollowIds.DraughtScene);
                Game1.player.eventsSeen.Add(HollowIds.LinusDraught);
                Game1.player.eventsSeen.Add(HollowIds.Promise);
                Game1.player.eventsSeen.Add(HollowIds.AbigailGone);
                Game1.player.eventsSeen.Add(HollowIds.DenEntrance);
                Game1.player.eventsSeen.Add(HollowIds.Confront);
                Game1.player.eventsSeen.Add(HollowIds.Victory);
                Game1.player.eventsSeen.Add(HollowIds.LinusFree);
                Game1.player.addItemToInventory(ItemRegistry.Create("(O)" + HollowIds.HollowWolfFur));
                Game1.player.mailReceived.Remove(StardewAlchemy.Core.Witchcraft.Grimoire.CauldronFlag);
                // A player who never had the early cauldron (or a test save): the lesson teaches both draughts.
                foreach (string f in new[] { StardewAlchemy.Core.Witchcraft.Brewing.WerewolfDraught.LearnFlag, StardewAlchemy.Core.Witchcraft.Brewing.WolfsbaneDraught.LearnFlag, StardewAlchemy.Core.Witchcraft.Grimoire.TierFlag(1) })
                    Game1.player.mailReceived.Remove(f);
            },
            Trigger: t => Tower(t),
            Expect: "+event {mod}_E6_WizardLesson, +mail {mod}_E6_WizardLesson_Done, +mail {mod}_F_Cauldron, -quest {mod}_Q6_Fur, +item (F){mod}_WitchsCauldron, +mail {mod}_F_Recipe_WerewolfDraught, +mail {mod}_F_Recipe_WolfsbaneDraught, +mail {mod}_F_RoomTier1",
            Answers: "2", LaunchedOnly: true),
        new SceneTest("saloon", "6.4 The town talks", HollowIds.SaloonParty,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns, HollowIds.ClintAsked, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtScene, HollowIds.DraughtGiven, HollowIds.LinusDraught, HollowIds.Promise, HollowIds.AbigailGone, HollowIds.Trail, HollowIds.DenEntrance, HollowIds.Confront, HollowIds.Victory, HollowIds.MarnieLetter, HollowIds.WizardFurLetter, HollowIds.LinusFree);
                E6Ready();
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.WizardBrews);
                Game1.player.eventsSeen.Add(HollowIds.DraughtScene);
                Game1.player.eventsSeen.Add(HollowIds.LinusDraught);
                Game1.player.eventsSeen.Add(HollowIds.Promise);
                Game1.player.eventsSeen.Add(HollowIds.AbigailGone);
                Game1.player.eventsSeen.Add(HollowIds.DenEntrance);
                Game1.player.eventsSeen.Add(HollowIds.Confront);
                Game1.player.eventsSeen.Add(HollowIds.Victory);
                Game1.player.eventsSeen.Add(HollowIds.LinusFree);

            },
            Trigger: t => SaloonNight(t),
            Expect: "+event {mod}_E6_Saloon, +mail {mod}_E6_Saloon_Done, +item (O)206, friendship Abigail >= +50",
            Answers: "", LaunchedOnly: true),
        new SceneTest("notebook", "6.5 Abigail's notebook", HollowIds.NotebookScene,
            Prepare: t =>
            {
                if (Utility.isFestivalDay())
                    t.Skip("story scenes never start on a festival day");
                Before(HollowIds.FoundFur, HollowIds.AbigailLetter, HollowIds.AbigailRoom, HollowIds.TalkedMarnie, HollowIds.TalkedLinus, HollowIds.TalkedShane, HollowIds.Witnesses, HollowIds.FurTuft, HollowIds.PlanMade, HollowIds.Stakeout, HollowIds.WizardLetter, HollowIds.WizardLore, HollowIds.Tracks, HollowIds.SuspectLetter, HollowIds.Lake, HollowIds.LinusMissing, HollowIds.EmptyTent, HollowIds.Pages, HollowIds.WizardWarden, HollowIds.LinusReturns, HollowIds.ClintAsked, HollowIds.SilverOrdered, HollowIds.SilverShotFlag, HollowIds.WizardBrews, HollowIds.DraughtScene, HollowIds.DraughtGiven, HollowIds.LinusDraught, HollowIds.Promise, HollowIds.AbigailGone, HollowIds.Trail, HollowIds.DenEntrance, HollowIds.Confront, HollowIds.Victory, HollowIds.MarnieLetter, HollowIds.WizardFurLetter, HollowIds.LinusFree, HollowIds.WizardLesson, HollowIds.SaloonParty);
                E6Ready();
                Game1.player.eventsSeen.Add(HollowIds.AbigailRoom);
                Game1.player.eventsSeen.Add(HollowIds.Stakeout);
                Game1.player.eventsSeen.Add(HollowIds.WizardLore);
                Game1.player.eventsSeen.Add(HollowIds.Lake);
                Game1.player.eventsSeen.Add(HollowIds.EmptyTent);
                Game1.player.eventsSeen.Add(HollowIds.WizardWarden);
                Game1.player.eventsSeen.Add(HollowIds.LinusReturns);
                Game1.player.eventsSeen.Add(HollowIds.WizardBrews);
                Game1.player.eventsSeen.Add(HollowIds.DraughtScene);
                Game1.player.eventsSeen.Add(HollowIds.LinusDraught);
                Game1.player.eventsSeen.Add(HollowIds.Promise);
                Game1.player.eventsSeen.Add(HollowIds.AbigailGone);
                Game1.player.eventsSeen.Add(HollowIds.DenEntrance);
                Game1.player.eventsSeen.Add(HollowIds.Confront);
                Game1.player.eventsSeen.Add(HollowIds.Victory);
                Game1.player.eventsSeen.Add(HollowIds.LinusFree);
                Game1.player.eventsSeen.Add(HollowIds.WizardLesson);
                Game1.player.eventsSeen.Add(HollowIds.SaloonParty);
                Game1.player.addItemToInventory(ItemRegistry.Create("(O)" + HollowIds.AbigailsNotebook));
            },
            Trigger: t => AbigailRoom(t),
            Expect: "+event {mod}_E6_Notebook, +mail {mod}_E6_Notebook_Done, +mail {mod}_F6_Complete, -item (O){mod}_AbigailsNotebook, +item (O){mod}_Grimoire, friendship Abigail >= +250",
            Answers: "1", LaunchedOnly: true),
    };

    private static IEnumerable<object?> WarpTo(IPlayTest t, string location, int x, int y, int facing)
    {
        Game1.warpFarmer(location, x, y, facing);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == location && !Game1.isWarping && Game1.fadeToBlackAlpha <= 0, "arrive at " + location, 600);
    }

    /// <summary>Marks every story step before a scene as done (and the bus stop letter as read yesterday).</summary>
    private static void Before(params string[] done)
    {
        var who = Game1.player;
        StoryService.Reset(who);
        foreach (string id in done)
            who.mailReceived.Add(id);
        who.eventsSeen.Add(Stories.IntroEventId);
        who.modData[BuildInfo.UniqueId + "/AbigailLetterRead"] = ((int)Game1.Date.TotalDays - 1).ToString();
    }

    private static IEnumerable<object?> WalkFromFarmToBusStop(IPlayTest t)
    {
        if (Game1.currentLocation is not Farm)
        {
            Game1.warpFarmer("Farm", 78, 17, 1);
            yield return t.WaitUntil(() => Game1.currentLocation is Farm && !Game1.isWarping && Game1.fadeToBlackAlpha <= 0, "arrive on the farm", 600);
        }
        Game1.warpFarmer(IntroScene.Location, IntroScene.FarmerStartX, IntroScene.Row, 1);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == IntroScene.Location && !Game1.isWarping, "arrive at the bus stop", 600);
    }

    private static IEnumerable<object?> AbigailRoom(IPlayTest t)
    {
        foreach (var s in t.SetClock(1000))
            yield return s;
        var abigail = Game1.getCharacterFromName("Abigail");
        var shop = Game1.getLocationFromName(Episode1Scenes.RoomLocation);
        if (abigail != null && shop != null)
            t.PlaceNpc(abigail, shop, new Microsoft.Xna.Framework.Vector2(Episode1Scenes.RoomAbigailX, Episode1Scenes.RoomAbigailY), 0);
        foreach (var s in WarpTo(t, Episode1Scenes.RoomLocation, 13, 28, 0))
            yield return s;
    }

    private static IEnumerable<object?> Stakeout(IPlayTest t)
    {
        t.SetWeather("Sun");
        foreach (var s in t.SetClock(2210))
            yield return s;
        foreach (var s in WarpTo(t, Episode1Scenes.StakeoutLocation, Episode1Scenes.CoopX, Episode1Scenes.CoopY + 3, 2))
            yield return s;
    }

    private static IEnumerable<object?> Tower(IPlayTest t)
    {
        foreach (var s in t.SetClock(1100))
            yield return s;
        foreach (var s in WarpTo(t, Episode2Scenes.TowerLocation, Episode2Scenes.TowerFarmerX, Episode2Scenes.TowerFarmerY, 0))
            yield return s;
    }

    /// <summary>Walks in through the museum's front door during opening hours.</summary>
    private static IEnumerable<object?> Museum(IPlayTest t) => WalkIn(t, Episode3Scenes.MuseumLocation, 1000);

    /// <summary>Walks in through the Saloon's front door while Gus is behind the bar.</summary>
    private static IEnumerable<object?> Saloon(IPlayTest t) => WalkIn(t, Episode3Scenes.SaloonLocation, 1300);

    /// <summary>Arrives just inside a building's door to Town (its own warp back out), as a player walking in does.</summary>
    private static IEnumerable<object?> WalkIn(IPlayTest t, string location, int time)
    {
        foreach (var s in t.SetClock(time))
            yield return s;
        var door = Game1.getLocationFromName(location).warps.First(w => w.TargetName == "Town");
        t.Log($"{location} door at {door.X},{door.Y}");
        foreach (var s in WarpTo(t, location, door.X, door.Y - 1, 0))
            yield return s;
    }

    private static IEnumerable<object?> Lake(IPlayTest t)
    {
        t.SetWeather("Sun");
        foreach (var s in t.SetClock(2330))
            yield return s;
        foreach (var s in WarpTo(t, Episode2Scenes.MountainLocation, Episode2Scenes.HideX - 3, Episode2Scenes.HideY + 2, 1))
            yield return s;
    }

    private static IEnumerable<object?> Tent(IPlayTest t)
    {
        t.SetWeather("Sun");
        foreach (var s in t.SetClock(900))
            yield return s;
        foreach (var s in WarpTo(t, Episode2Scenes.MountainLocation, Episode2Scenes.CampfireX - 4, Episode2Scenes.CampfireY + 3, 1))
            yield return s;
    }

    /// <summary>Episode 6 as the letters leave it: the title card seen, the fight's day noted, the Wizard's fur quest given.</summary>
    private static void E6Ready()
    {
        var who = Game1.player;
        who.mailReceived.Add(HollowIds.Episode6Title);
        string day = BuildInfo.UniqueId + "/VictoryDay";
        if (!who.modData.ContainsKey(day))
            who.modData[day] = ((int)Game1.Date.TotalDays - 1).ToString();
        if (!who.eventsSeen.Contains(HollowIds.WizardLesson) && !who.hasQuest(HollowIds.QuestFur))
            StardewAlchemy.Story.HollowStory.AddQuest(who, HollowIds.QuestFur);
    }

    private static IEnumerable<object?> Graveyard(IPlayTest t)
    {
        t.SetWeather("Sun");
        foreach (var s in t.SetClock(1900))
            yield return s;
        foreach (var s in WarpTo(t, Episode4Scenes.TownLocation, Episode4Scenes.GraveX + 5, Episode4Scenes.GraveY + 3, 3))
            yield return s;
    }

    private static IEnumerable<object?> Store(IPlayTest t)
    {
        foreach (var s in t.SetClock(2100))
            yield return s;
        foreach (var s in WarpTo(t, Episode1Scenes.RoomLocation, 6, 28, 0))
            yield return s;
    }

    private static IEnumerable<object?> SaloonNight(IPlayTest t)
    {
        foreach (var s in t.SetClock(2000))
            yield return s;
        foreach (var s in WarpTo(t, Episode6Scenes.SaloonLocation, 14, 23, 0))
            yield return s;
    }
}
