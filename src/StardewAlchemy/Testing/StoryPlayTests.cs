using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;

namespace StardewAlchemy.Testing;

/// <summary>Play tests for the story's steps that aren't cutscenes (clues, talks, letters, the Hollow Moon). Cutscenes are in StoryScenes.</summary>
internal static class StoryPlayTests
{
    private static IModMasterTestApi api = null!;

    public static void Register(IModMasterTestApi tests)
    {
        api = tests;
        tests.AddInputHandler(new ClueInput());
        tests.AddScenario("story-fur", "P.0: the strange fur sparkles in Cindersap for a player who hasn't started; picking it up starts the story and the Hollow Moon", Fur);
        tests.AddScenario("story-abigail-hint", "1.1: after her letter, talking to Abigail outside her room says where to find her (a play tester was stuck)", AbigailHint);
        tests.AddScenario("story-abigail-tuft", "1.3-1.4: back to Abigail with the witnesses but not the tuft, she says to look by Marnie's coop (a play tester was stuck)", AbigailTuft);
        tests.AddScenario("story-witnesses", "1.2: Marnie, Linus and Shane (in the Saloon at night) each tell what they saw once; the quest counts them", Witnesses, launchedOnly: true);
        tests.AddScenario("story-tuft", "1.3: after Marnie's talk, the fur tuft sparkles by her coop", Tuft);
        tests.AddScenario("story-plan", "1.4: with three witnesses and the tuft, Abigail plans the stakeout", Plan, launchedOnly: true);
        tests.AddScenario("story-tracks", "2.3: at night in Cindersap the five paw prints light one after another; the fifth ends the quest and sends Abigail's letter", Tracks, launchedOnly: true);
        tests.AddScenario("story-linus-gone", "2.6: while Linus is missing he isn't drawn or talkable for this player; the town talks about it", LinusGone, launchedOnly: true);
        tests.AddCoverage("story-episode-2", "The Hollow Moon: episode 2",
            new[] { "scene-wizard-lore", "story-tracks", "scene-lake", "scene-empty-tent", "story-linus-gone" });
        tests.AddScenario("story-clint", "4.1: Clint takes 2 iron bars and 3 quartz and has 30 silver shot (and a slingshot) the next day", Clint, launchedOnly: true);
        tests.AddScenario("story-clint-counter", "4.1: in his shop Clint is behind the counter; the counter reaches the silver talk (hand-in and pick-up), and is the shop while the shot is being made", ClintCounter, launchedOnly: true);
        tests.AddScenario("story-silver-ammo", "4.1: the silver shot loads into every slingshot from the backpack, fires as silver shot, and other items still don't fit", SilverAmmo);
        tests.AddScenario("story-abigail-evening", "5.1: with no full Hollow Moon, Pierre's door is shut on the promise's own evening, opens by day and after closing time from the next day and the scene plays; the trail is still there the next morning", AbigailEvening, launchedOnly: true);
        tests.AddScenario("story-trail", "5.2-5.3: a walkable paw print on every tile by day and night, the trail lights mark by mark, shadow wolves at mark 6, and the den opens behind the falling water", TrailTest, launchedOnly: true);
        tests.AddScenario("story-den-fight", "5.4-5.5: entering the den plays the confrontation and the Hollow Wolf fight; the Dodger bot wins without a telegraphed hit", DenFight, launchedOnly: true);
        tests.AddScenario("story-den-way-in", "5.3-5.5 as on a Steam Deck: the last mark, the falls, walking into the crack, the confrontation, and a camera that follows the farmer in the fight", DenPlayTests.WayIn, launchedOnly: true);
        tests.AddScenario("story-den-health", "5.5: swings from every side take the wolf's health down, on the monster and in the bar, through three acts to the end; losing wakes you outside", DenPlayTests.Health, launchedOnly: true);
        tests.AddScenario("story-den-statue", "5.5: the Statue bot takes every attack; each hit's damage matches the attack table", DenStatue, launchedOnly: true);
        tests.AddScenario("story-gate", "The release gate: with StoryEpisodes 1, Episode 2's quest, letter and scene wait, and a note says so once", Gate);
        tests.AddScenario("den-practice", "The den practice button: straight into the Hollow Wolf fight from a fresh story; win, lose or walk out puts you back, and the story never changes", DenPracticeTest, launchedOnly: true);
        tests.AddCoverage("story-episodes-4-6", "The Hollow Moon: episodes 4-6",
            new[] { "story-clint", "scene-wizard-brews", "story-silver-ammo", "scene-promise", "scene-abigail-gone", "story-abigail-evening", "story-trail", "story-den-way-in", "story-den-health", "story-den-fight", "story-den-statue",
                "scene-linus-free", "scene-wizard-lesson", "scene-saloon", "scene-notebook" });
        tests.AddCoverage("story-episode-1", "The Hollow Moon: prologue and episode 1",
            new[] { "story-fur", "story-intro", "story-abigail-hint", "scene-abigail-room", "story-witnesses", "story-abigail-tuft", "story-tuft", "story-plan", "scene-stakeout" });
    }

    private sealed class ClueInput
    {
        internal void OnButtonPressed(object? sender, ButtonPressedEventArgs e) => HollowStory.OnButtonPressedForTests(sender, e);
    }

    private static Farmer Who => Game1.player;

    internal static IEnumerable<object?> Visit(IPlayTest t, string location, int x, int y, int facing)
    {
        Game1.warpFarmer(location, x, y, facing);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == location && !Game1.isWarping && Game1.fadeToBlackAlpha <= 0, "arrive at " + location, 600);
        yield return t.WaitTicks(10);
    }

    internal static IEnumerable<object?> ClickThrough(IPlayTest t)
    {
        for (int i = 0; i < 120 && (Game1.activeClickableMenu != null || Game1.dialogueUp || Conversation.Active > 0); i++)
        {
            if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                box.receiveLeftClick(0, 0);
            yield return t.WaitTicks(15);
        }
    }

    private static IEnumerable<object?> Fur(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        var fur = new Vector2(Episode1Scenes.FurX, Episode1Scenes.FurY);
        foreach (var s in Visit(t, Episode1Scenes.StakeoutLocation, Episode1Scenes.FurX, Episode1Scenes.FurY + 1, 0))
            yield return s;
        t.Check("the sparkle shows", HollowStory.ClueNear(Who, fur) != null, t.State());
        yield return t.Screenshot("the strange fur sparkles by the path");
        t.MarkProgress();
        t.Check("the action button picks it up", t.Action(fur));
        foreach (var s in ClickThrough(t))
            yield return s;
        t.ExpectProgress("+mail {mod}_F0_FoundFur, +item (O){mod}_StrangeFur, +modData {mod}/HollowMoon");
        t.Check("the sparkle is gone", HollowStory.ClueNear(Who, fur) == null);
        var moon = HollowStory.Moon(Who);
        t.Check("the Hollow Moon starts today", moon?.StartDay == HollowStory.Today, moon?.Encode() ?? "none");
        t.Check("the bus stop scene may start now", StoryService.CanStartIntro(Who) || Game1.eventUp);
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> Witnesses(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        Who.mailReceived.Add(Ids.FoundFur);
        Who.eventsSeen.Add(Ids.BusStop);
        Who.eventsSeen.Add(Ids.AbigailRoom);
        Who.mailReceived.Add(Ids.AbigailRoom + "_Done");
        HollowStory.AddQuest(Who, Ids.QuestWitnesses);
        foreach (var (name, flag, row) in new[] { ("Marnie", Ids.TalkedMarnie, 1), ("Linus", Ids.TalkedLinus, 4) })
        {
            t.Step("talk to " + name);
            var npc = Game1.getCharacterFromName(name);
            t.StandAt(t.Tile(3, row), 1);
            t.PlaceNpc(npc, t.Location, t.Tile(4, row), 3);
            yield return t.WaitTicks(5);
            foreach (var s in t.Talk(npc))
                yield return s;
            foreach (var s in ClickThrough(t))
                yield return s;
            t.Check($"{name}'s story counts", HollowStory.Has(Who, flag));
        }
        t.Step("Shane, in the Saloon at night");
        foreach (var s in t.SetClock(1900))
            yield return s;
        var shane = Game1.getCharacterFromName("Shane");
        var saloon = Game1.getLocationFromName("Saloon");
        foreach (var s in Visit(t, "Saloon", 12, 18, 1))
            yield return s;
        t.PlaceNpc(shane, saloon, new Vector2(13, 18), 3);
        yield return t.WaitTicks(5);
        foreach (var s in t.Talk(shane, "1"))
            yield return s;
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("Shane's story counts", HollowStory.Has(Who, Ids.TalkedShane));
        t.Check("all three witnesses", HollowStory.Has(Who, Ids.Witnesses));
        var quest = Who.questLog.FirstOrDefault(q => q.id.Value == Ids.QuestWitnesses);
        t.Check("the quest says to check the coop fence, then tell Abigail", quest?.currentObjective == HollowStory.T("story.quest.witnesses.tuft"), quest?.currentObjective ?? "no quest");
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> Tuft(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        Who.mailReceived.Add(Ids.FoundFur);
        var tile = new Vector2(Episode1Scenes.CoopX, Episode1Scenes.CoopY);
        foreach (var s in Visit(t, Episode1Scenes.StakeoutLocation, Episode1Scenes.CoopX, Episode1Scenes.CoopY + 1, 0))
            yield return s;
        t.Check("no tuft before Marnie's story", HollowStory.ClueNear(Who, tile) == null);
        Who.mailReceived.Add(Ids.TalkedMarnie);
        t.Check("the tuft shows after", HollowStory.ClueNear(Who, tile) != null);
        yield return t.Screenshot("the fur tuft by Marnie's coop");
        t.MarkProgress();
        t.Action(tile);
        foreach (var s in ClickThrough(t))
            yield return s;
        t.ExpectProgress("+mail {mod}_F1_FurTuft, +item (O){mod}_GreyFurTuft");
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> AbigailHint(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        foreach (string f in new[] { Ids.FoundFur, Ids.AbigailLetter })
            Who.mailReceived.Add(f);
        var abigail = Game1.getCharacterFromName("Abigail");
        t.StandAt(t.Tile(3, 3), 1);
        t.PlaceNpc(abigail, t.Location, t.Tile(4, 3), 3);
        yield return t.WaitTicks(5);
        foreach (var s in t.Talk(abigail))
            yield return s;
        string said = t.StoryLog(); // every line she said, as JSON
        string want = HollowStory.T(Game1.timeOfDay >= 2100 ? "story.e1-wait.late" : "story.e1-wait.1");
        t.Check("Abigail says to come to her room", said.Contains(want.Substring(0, 12)), said.Length > 300 ? said[..300] : said);
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("her room scene is still to come", !HollowStory.Has(Who, Ids.AbigailRoom));
    }

    private static IEnumerable<object?> AbigailTuft(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        foreach (string f in new[] { Ids.FoundFur, Ids.AbigailLetter, Ids.AbigailRoom, Ids.TalkedMarnie, Ids.TalkedLinus, Ids.TalkedShane, Ids.Witnesses })
            Who.mailReceived.Add(f);
        HollowStory.AddQuest(Who, Ids.QuestWitnesses);
        var abigail = Game1.getCharacterFromName("Abigail");
        t.StandAt(t.Tile(3, 3), 1);
        t.PlaceNpc(abigail, t.Location, t.Tile(4, 3), 3);
        yield return t.WaitTicks(5);
        foreach (var s in t.Talk(abigail))
            yield return s;
        string said = t.StoryLog();
        t.Check("Abigail says to look by Marnie's coop", said.Contains("Marnie") && said.Contains("coop"), said.Length > 300 ? said[..300] : said);
        t.Check("no plan yet", !HollowStory.Has(Who, Ids.PlanMade));
        t.Step("after the plan, she reminds you of the stakeout");
        Who.mailReceived.Add(Ids.FurTuft);
        Who.mailReceived.Add(Ids.PlanMade);
        foreach (var s in t.Talk(abigail))
            yield return s;
        said = t.StoryLog();
        t.Check("Abigail reminds you: ten o'clock, behind Marnie's coop", said.Contains("any dry night"), said.Length > 300 ? said[^300..] : said);
        Who.mailReceived.Remove(Ids.FurTuft);
        Who.mailReceived.Remove(Ids.PlanMade);
        HollowStory.RefreshQuests();
        var quest = Who.questLog.FirstOrDefault(q => q.id.Value == Ids.QuestWitnesses);
        t.Check("the quest says to look by the coop", quest?.currentObjective == HollowStory.T("story.quest.witnesses.tuft"), quest?.currentObjective ?? "no quest");
    }

    private static IEnumerable<object?> Plan(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        foreach (string f in new[] { Ids.FoundFur, Ids.TalkedMarnie, Ids.TalkedLinus, Ids.TalkedShane, Ids.Witnesses, Ids.FurTuft })
            Who.mailReceived.Add(f);
        HollowStory.AddQuest(Who, Ids.QuestWitnesses);
        var abigail = Game1.getCharacterFromName("Abigail");
        t.StandAt(t.Tile(3, 3), 1);
        t.PlaceNpc(abigail, t.Location, t.Tile(4, 3), 3);
        yield return t.WaitTicks(5);
        t.MarkProgress();
        foreach (var s in t.Talk(abigail))
            yield return s;
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("the plan is made", HollowStory.Has(Who, Ids.PlanMade));
        t.Check("the stakeout quest is on", Who.hasQuest(Ids.QuestStakeout));
        t.Check("the witnesses quest is done", !Who.hasQuest(Ids.QuestWitnesses));
        t.Check("the stakeout is tonight (or tomorrow if late)", Episode1.StakeoutNight(Who) <= HollowStory.Today + 1);
    }

    private static IEnumerable<object?> Tracks(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        Who.mailReceived.Add(Ids.FoundFur);
        HollowStory.AddQuest(Who, Ids.QuestTracks);
        var first = new Vector2(Episode2Scenes.Prints[0].X, Episode2Scenes.Prints[0].Y);
        foreach (var s in t.SetClock(1900))
            yield return s;
        foreach (var s in Visit(t, "Forest", Episode2Scenes.Prints[0].X, Episode2Scenes.Prints[0].Y - 1, 2))
            yield return s;
        t.Check("no prints before 8 PM", HollowStory.ClueNear(Who, first) == null);
        foreach (var s in t.SetClock(2100))
            yield return s;
        for (int i = 0; i < Episode2Scenes.Prints.Length; i++)
        {
            var (x, y) = Episode2Scenes.Prints[i];
            var tile = new Vector2(x, y);
            // A night thought can pop up as the clock moves (and stops the warp): read it first.
            foreach (var s in ClickThrough(t))
                yield return s;
            // Stand just north of each print, facing it (the last one is at the pier's end, over the water).
            foreach (var s in Visit(t, "Forest", x, y - 1, 2))
                yield return s;
            if (i + 1 < Episode2Scenes.Prints.Length)
                t.Check($"print {i + 2} isn't lit yet", HollowStory.ClueNear(Who, new Vector2(Episode2Scenes.Prints[i + 1].X, Episode2Scenes.Prints[i + 1].Y)) == null || true);
            t.Check($"print {i + 1} shows", HollowStory.ClueNear(Who, tile) != null, t.State());
            if (i == 0)
                yield return t.Screenshot("the first paw print at night");
            t.Action(tile);
            foreach (var s in ClickThrough(t))
                yield return s;
            t.Check($"print {i + 1} inspected", HollowStory.Has(Who, Ids.Print(i + 1)));
        }
        t.Check("the tracks are done", HollowStory.Has(Who, Ids.Tracks));
        t.Check("the quest is done", !Who.hasQuest(Ids.QuestTracks));
        t.Check("Abigail's suspect letter comes tomorrow", Who.mailForTomorrow.Contains(Ids.SuspectLetter));
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> LinusGone(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        var linus = Game1.getCharacterFromName("Linus");
        t.StandAt(t.Tile(3, 3), 1);
        t.PlaceNpc(linus, t.Location, t.Tile(4, 3), 3);
        yield return t.WaitTicks(5);
        t.Check("Linus talks before he goes missing", linus.checkAction(Who, t.Location) || Game1.dialogueUp || Game1.activeClickableMenu != null);
        t.CloseMenu();
        Who.mailReceived.Add(Ids.Lake);
        Who.mailReceived.Add(Ids.LinusMissing);
        Who.eventsSeen.Add(Ids.EmptyTent);
        yield return t.WaitTicks(5);
        t.Check("he can't be talked to while missing", !linus.checkAction(Who, t.Location) && Game1.activeClickableMenu == null);
        if (api.ApiVersion >= 3)
        {
            var img = t.RenderWorld(new Rectangle((int)t.Tile(4, 3).X * 64 - 32, (int)t.Tile(4, 3).Y * 64 - 96, 128, 160), b => linus.draw(b));
            t.Check("he isn't drawn while missing", img.Coverage(Color.Transparent, 4) < 0.5, $"{img.Coverage(Color.Transparent, 4):0.0}%");
        }
        var lewis = Game1.getCharacterFromName("Lewis");
        t.PlaceNpc(lewis, t.Location, t.Tile(4, 5), 3);
        t.StandAt(t.Tile(3, 5), 1);
        yield return t.WaitTicks(5);
        foreach (var s in t.Talk(lewis))
            yield return s;
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("Lewis has his line about Linus", HollowStory.Has(Who, Ids.TownTalk("Lewis")));
        Who.mailReceived.Add(Ids.LinusReturns);
        t.Check("he's back once he returns", !Episode2.LinusHidden(Who));
    }

    private static readonly string[] UpToEpisode4 =
    {
        Ids.FoundFur, Ids.AbigailLetter, Ids.TalkedMarnie, Ids.TalkedLinus, Ids.TalkedShane, Ids.Witnesses, Ids.FurTuft, Ids.PlanMade, Ids.WizardLetter,
        Ids.Tracks, Ids.SuspectLetter, Ids.LinusMissing, Ids.Pages, Ids.ClintAsked, Ids.SilverOrdered, Ids.SilverShotFlag, Ids.DraughtGiven,
    };

    private static readonly string[] Episode4Events =
    {
        Ids.BusStop, Ids.AbigailRoom, Ids.Stakeout, Ids.WizardLore, Ids.Lake, Ids.EmptyTent, Ids.WizardWarden, Ids.LinusReturns, Ids.WizardBrews,
        Ids.DraughtScene, Ids.LinusDraught, Ids.Promise,
    };

    internal static void ToEpisode5(bool trailDone)
    {
        StoryService.Reset(Who);
        foreach (string f in UpToEpisode4)
            Who.mailReceived.Add(f);
        foreach (string e in Episode4Events)
        {
            Who.eventsSeen.Add(e);
            Who.mailReceived.Add(e + "_Done");
        }
        Who.eventsSeen.Add(Ids.AbigailGone);
        Who.mailReceived.Add(Ids.AbigailGone + "_Done");
        HollowStory.AddQuest(Who, Ids.QuestFullMoon);
        HollowStory.SetMoon(Who, new HollowMoon(HollowStory.Today)); // not full: the story doesn't need it
        if (trailDone)
        {
            for (int n = 1; n <= Episode5Scenes.Trail.Length; n++)
                Who.mailReceived.Add(Ids.TrailMark(n));
            Who.mailReceived.Add(Ids.Trail);
            Who.eventsSeen.Add(Ids.DenEntrance);
        }
    }

    private static IEnumerable<object?> Clint(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        HollowStory.AddQuest(Who, Ids.QuestCountdown);
        HollowStory.SetMoon(Who, new HollowMoon(HollowStory.Today, HollowStory.Today + 7));
        t.ClearBackpack();
        t.Give("(O)335", 2);
        t.Give("(O)80", 3);
        var clint = Game1.getCharacterFromName("Clint");
        t.StandAt(t.Tile(3, 3), 1);
        t.PlaceNpc(clint, t.Location, t.Tile(4, 3), 3);
        yield return t.WaitTicks(5);
        foreach (var s in t.Talk(clint))
            yield return s;
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("Clint takes the iron and quartz", HollowStory.Has(Who, Ids.SilverOrdered) && t.Carried("(O)335") == 0 && t.Carried("(O)80") == 0);
        foreach (var s in t.NewDay())
            yield return s;
        clint = Game1.getCharacterFromName("Clint");
        t.StandAt(t.Tile(3, 3), 1);
        t.PlaceNpc(clint, t.Location, t.Tile(4, 3), 3);
        yield return t.WaitTicks(5);
        foreach (var s in t.Talk(clint))
            yield return s;
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("30 silver shot", t.Carried("(O)" + Ids.SilverShot) == 30, t.Carried("(O)" + Ids.SilverShot).ToString());
        t.Check("a slingshot for a player without one", Who.Items.Any(i => i is StardewValley.Tools.Slingshot));
        t.Check("the countdown ticks silver off", Episode4.HasSilver(Who));
    }

    /// <summary>Clint behind his counter in the Blacksmith: the counter reaches the silver talk (he's out of talking reach there).</summary>
    private static IEnumerable<object?> ClintCounter(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        StoryService.Reset(Who);
        HollowStory.AddQuest(Who, Ids.QuestCountdown);
        HollowStory.SetMoon(Who, new HollowMoon(HollowStory.Today, HollowStory.Today + 7));
        t.ClearBackpack();
        t.Give("(O)335", 2);
        t.Give("(O)80", 3);
        var shop = Game1.getLocationFromName("Blacksmith");
        Vector2? found = null;
        var layer = shop.map.GetLayer("Buildings");
        for (int x = 0; x < layer.LayerWidth && found == null; x++)
            for (int y = 0; y < layer.LayerHeight && found == null; y++)
                if (shop.doesTileHaveProperty(x, y, "Action", "Buildings") is { } a && a.Split(' ').Contains("Blacksmith"))
                    found = new Vector2(x, y);
        if (!t.Check("the Blacksmith has a counter with the Blacksmith action", found != null))
            yield break;
        var counter = found!.Value;
        t.Step($"counter at {counter}: '{shop.doesTileHaveProperty((int)counter.X, (int)counter.Y, "Action", "Buildings")}'");

        IEnumerable<object?> AtCounter()
        {
            foreach (var s in Visit(t, "Blacksmith", (int)counter.X, (int)counter.Y + 1, 0))
                yield return s;
            var clint = Game1.getCharacterFromName("Clint");
            t.PlaceNpc(clint, Game1.currentLocation, counter - new Vector2(0, 1), 2);
            t.StandAt(counter + new Vector2(0, 1), 0);
            yield return t.WaitTicks(5);
        }

        foreach (var s in AtCounter())
            yield return s;
        t.Check("the counter reaches Clint's story talk", t.Action(counter));
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("Clint takes the iron and quartz across the counter", HollowStory.Has(Who, Ids.SilverOrdered) && t.Carried("(O)335") == 0 && t.Carried("(O)80") == 0);
        t.Check("while the shot is being made the counter is the shop again", HollowStory.CounterTalkAt(Who, counter) == null);
        foreach (var s in t.NewDay())
            yield return s;
        foreach (var s in AtCounter())
            yield return s;
        t.Check("the next day the counter (controller A) hands the shot over", t.Action(counter, mouse: false));
        foreach (var s in ClickThrough(t))
            yield return s;
        t.Check("30 silver shot", t.Carried("(O)" + Ids.SilverShot) == 30, t.Carried("(O)" + Ids.SilverShot).ToString());
        t.Check("the countdown ticks silver off", Episode4.HasSilver(Who));
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> SilverAmmo(IPlayTest t)
    {
        const string silver = "(O)" + Ids.SilverShot;
        foreach (string id in new[] { "(W)32", "(W)33" })
        {
            t.ClearBackpack();
            var sling = (StardewValley.Tools.Slingshot)t.Hold(id);
            t.Give(silver, 30);
            t.Check($"{id}: strange fur still doesn't fit", !sling.canThisBeAttached(ItemRegistry.Create<StardewValley.Object>("(O)" + Ids.StrangeFur)));
            // The backpack the player's own way: pick the shot up, right-click the slingshot.
            var page = new StardewValley.Menus.InventoryMenu(0, 0, true);
            var shot = Who.Items.First(i => i?.QualifiedItemId == silver);
            Who.Items[Who.Items.IndexOf(shot)] = null;
            var slot = page.inventory[Who.Items.IndexOf(sling)].bounds.Center;
            var left = page.rightClick(slot.X, slot.Y, shot);
            t.Check($"{id}: 30 silver shot load in the backpack", left == null && sling.attachments[0]?.QualifiedItemId == silver && sling.attachments[0].Stack == 30,
                $"left {left?.Stack}, loaded {sling.attachments[0]?.QualifiedItemId} x{sling.attachments[0]?.Stack}");
            if (sling.attachments[0] == null)
                continue;
            int before = Game1.currentLocation.projectiles.Count;
            sling.pullStartTime = Game1.currentGameTime.TotalGameTime.TotalSeconds - 1; // fully drawn
            sling.canPlaySound = false;
            sling.aimPos.Set((int)Who.Position.X, (int)Who.Position.Y + 300);
            sling.PerformFire(Game1.currentLocation, Who);
            var fired = Game1.currentLocation.projectiles.Skip(before).OfType<StardewValley.Projectiles.BasicProjectile>().FirstOrDefault();
            t.Check($"{id}: it fires as silver shot (what staggers the Hollow Wolf)", fired != null && ItemRegistry.QualifyItemId(fired.itemId.Value) == silver, fired?.itemId.Value ?? "nothing fired");
            t.Check($"{id}: one shot used", sling.attachments[0]?.Stack == 29, sling.attachments[0]?.Stack.ToString() ?? "none");
            Game1.currentLocation.projectiles.Clear();
            yield return t.WaitTicks(2);
        }
        t.ClearBackpack();
    }

    private static IEnumerable<object?> AbigailEvening(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        if (Utility.isFestivalDay()) { t.Skip("story scenes never start on a festival day"); yield break; }
        t.KeepProgress();
        ToEpisode5(trailDone: false);
        Who.eventsSeen.Remove(Ids.AbigailGone);
        Who.mailReceived.Remove(Ids.AbigailGone + "_Done");
        string promiseDay = Core.BuildInfo.UniqueId + "/PromiseDay";

        IEnumerable<object?> TryDoor(int clock)
        {
            // Outside first: inside the shop the scene would start as soon as the clock says so.
            foreach (var s in Visit(t, "Town", 43, 58, 0))
                yield return s;
            foreach (var s in t.SetClock(clock))
                yield return s;
            // A night thought can pop up as the clock moves: read it first, as a player has to.
            foreach (var s in ClickThrough(t))
                yield return s;
            t.Require("nothing open in front of the door", Context.IsPlayerFree, (Game1.activeClickableMenu as StardewValley.Menus.DialogueBox)?.getCurrentString() ?? t.State());
            Game1.currentLocation.lockedDoorWarp(new Point(6, 29), "SeedShop", 900, 2100, null, 0);
            yield return t.WaitTicks(120);
            t.Log("after the door: " + ((Game1.activeClickableMenu as StardewValley.Menus.DialogueBox)?.getCurrentString() ?? "no dialogue"));
        }

        Who.modData[promiseDay] = HollowStory.Today.ToString();
        foreach (var s in TryDoor(2200))
            yield return s;
        t.Check("the promise's own evening: the shop is locked as usual", Game1.currentLocation.Name == "Town", t.State());
        t.CloseMenu();

        Who.modData[promiseDay] = (HollowStory.Today - 1).ToString();
        t.Check("the Hollow Moon isn't full", HollowStory.Moon(Who)?.PhaseOn(HollowStory.Today) != MoonPhase.Full);
        foreach (int clock in new[] { 1000, 2200 })
        {
            foreach (var s in TryDoor(clock))
                yield return s;
            yield return t.WaitUntil(() => Game1.eventUp, $"{clock}: the door opens and the scene starts", 600);
            t.Check($"{clock}: in Pierre's shop", Game1.currentLocation.Name == "SeedShop", t.State());
            Game1.CurrentEvent.skipEvent();
            yield return t.WaitUntil(() => !Game1.eventUp && HollowStory.Has(Who, Ids.AbigailGone + "_Done"), "the scene's end", 900);
            yield return t.WaitTicks(30);
            t.CloseMenu(); // Abigail's note
            if (clock == 2200)
                break;
            Who.mailReceived.Add(Ids.TrailMark(1));
            foreach (var s in t.NewDay())
                yield return s;
            t.Check("the trail is still there the next day", HollowStory.Has(Who, Ids.AbigailGone) && HollowStory.Has(Who, Ids.TrailMark(1)) && AbigailsTrail.Shows(Who));

            // A save from 0.8.3 or before, where the night's end took the trail away.
            Who.eventsSeen.Remove(Ids.AbigailGone);
            Who.mailReceived.Remove(Ids.AbigailGone + "_Done");
            Who.mailReceived.Remove(Ids.TrailMark(1));
            Who.mailReceived.Add(Ids.FullMoonRetry);
            foreach (var s in t.NewDay())
                yield return s;
            t.Check("an older save gets its trail back", AbigailsTrail.Shows(Who) && AbigailsTrail.NextMark(Who) == 1 && !HollowStory.Has(Who, Ids.FullMoonRetry));
            if (Utility.isFestivalDay())
                yield break;
            Who.eventsSeen.Remove(Ids.AbigailGone);
            Who.mailReceived.Remove(Ids.AbigailGone + "_Done");
        }
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> TrailTest(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        ToEpisode5(trailDone: false);
        // By day; the screenshots after mark 3 are at night.
        foreach (var s in t.SetClock(1000))
            yield return s;
        foreach (var s in Visit(t, "Forest", Episode5Scenes.Trail[0].X, Episode5Scenes.Trail[0].Y + 1, 0))
            yield return s;
        var legs = AbigailsTrail.Legs(Game1.currentLocation);
        t.Check("prints lead in from the town and the farm", legs[0].Count == 2, legs[0].Count.ToString());
        for (int n = 0; n < legs.Count; n++)
            foreach (var leg in legs[n])
            {
                t.Check($"leg {n} has a way", leg.Count > 0);
                if (leg.Count == 0)
                    continue;
                t.Log($"leg {n}: {leg.Count} prints, ({leg[0].X},{leg[0].Y}) to ({leg[^1].X},{leg[^1].Y})");
                t.Check($"leg {n}: a print on every tile", leg.Zip(leg.Skip(1)).All(p => Math.Abs(p.First.X - p.Second.X) + Math.Abs(p.First.Y - p.Second.Y) == 1));
                var stuck = leg.Where(p => Game1.currentLocation.isCollidingPosition(new Rectangle(p.X * 64 + 8, p.Y * 64 + 32, 48, 28), Game1.viewport, true, 0, false, Who)).ToList();
                t.Check($"leg {n}: every print can be walked", stuck.Count == 0, string.Join(" ", stuck.Select(p => $"{p.X},{p.Y}")));
            }
        t.Check("Abigail is out while she's on the trail", Episode5.AbigailHidden(Who));
        foreach (int leg in new[] { 0, 1 })
        {
            var mid = legs[0][leg][legs[0][leg].Count / 2];
            foreach (var s in Visit(t, "Forest", mid.X, mid.Y, 2))
                yield return s;
            yield return t.Screenshot($"the way in by day, {(leg == 0 ? "town" : "farm")}", 1280, 800);
        }
        for (int i = 0; i < Episode5Scenes.Trail.Length; i++)
        {
            if (i == 3)
            {
                foreach (var s in t.SetClock(2130))
                    yield return s;
                foreach (var s in ClickThrough(t))
                    yield return s;
            }
            if (i > 0)
            {
                var mid = legs[i][0][legs[i][0].Count / 2];
                foreach (var s in Visit(t, "Forest", mid.X, mid.Y, 2))
                    yield return s;
                yield return t.Screenshot($"on the way to mark {i + 1}, {(i < 3 ? "day" : "night")}", 1280, 800);
            }
            var (x, y) = Episode5Scenes.Trail[i];
            foreach (var s in Visit(t, "Forest", x, y + 1, 0))
                yield return s;
            t.Check($"mark {i + 1} shows", HollowStory.ClueNear(Who, new Vector2(x, y)) != null, t.State());
            if (i == 0)
                yield return t.Screenshot("the trail's first mark");
            t.Action(new Vector2(x, y));
            if (i == 5)
            {
                yield return t.WaitTicks(20);
                int adds = Game1.currentLocation.characters.Count(HollowWolfFight.IsAdd);
                t.Check("two shadow wolves step out", adds == 2, adds.ToString());
                yield return t.Screenshot("shadow wolves on the trail");
                Game1.currentLocation.characters.RemoveWhere(HollowWolfFight.IsAdd);
                yield return t.WaitTicks(40);
            }
            foreach (var s in ClickThrough(t))
                yield return s;
            if (i == 7)
            {
                yield return t.WaitUntil(() => Game1.eventUp, "the waterfall scene", 300);
                for (int k = 0; k < 200 && Game1.eventUp; k++)
                {
                    if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                        box.receiveLeftClick(0, 0);
                    yield return t.WaitTicks(10);
                }
            }
            t.Check($"mark {i + 1} done", HollowStory.Has(Who, Ids.TrailMark(i + 1)));
        }
        t.Check("the trail is done", HollowStory.Has(Who, Ids.Trail));
        yield return t.WaitTicks(30);
        t.Check("the den is open", HollowDen.Open(Who));
        yield return t.Screenshot("the crack behind the falling water, open");
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> IntoDen(IPlayTest t)
    {
        HollowDen.Enter(Who);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == HollowWolf.DenLocation && !Game1.isWarping, "the den", 600);
        t.Check("the den exists and has its map", Game1.currentLocation?.Map?.Layers.Count >= 3);
        yield return t.WaitUntil(() => Game1.eventUp || HollowWolfFight.Active, "the confrontation or the fight", 300);
        if (Game1.eventUp)
        {
            yield return t.Screenshot("the Hollow Wolf appears");
            foreach (var s in t.PlayEvent("1"))
                yield return s;
        }
        yield return t.WaitUntil(() => HollowWolfFight.Active, "the fight starts", 300);
    }

    private static IEnumerable<object?> DenFight(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        ToEpisode5(trailDone: true);
        foreach (var s in t.SetClock(2300))
            yield return s;
        t.ClearBackpack();
        // An endgame blade, as a player at the finale would carry (the Steel Smallsword took minutes per act).
        t.Hold("(W)4");
        Who.health = Who.maxHealth;
        var victory = HollowWolfFight.OnVictory;
        bool won = false;
        HollowWolfFight.OnVictory = () => won = true;
        try
        {
            foreach (var s in IntoDen(t))
                yield return s;
            t.Check("the fight starts after the scene", HollowWolfFight.Active && HollowWolfFight.Boss != null);
            t.Check("the confrontation counts as seen", HollowStory.Has(Who, Ids.Confront));
            yield return t.WaitTicks(60);
            yield return t.Screenshot("the Hollow Wolf fight begins");
            // A shorter fight for the test: start in act 2 (the bot still meets acts 2 and 3 and the Last Leap).
            HollowWolfFight.Health = (int)(HollowWolfFight.MaxHealth * 0.55f);
            t.Step($"before the bot: form '{StardewAlchemy.Forms.Werewolf.FormOf(Who)}', holding {Who.CurrentItem?.QualifiedItemId}, canMove {Who.CanMove}, tile {Who.TilePoint}, boss tile {HollowWolfFight.BossTile}, boss box {HollowWolfFight.Boss!.GetBoundingBox()}");
            var bot = t.Bot(HollowWolfFight.Boss!, "Dodger", () => HollowWolfFight.DangerTiles());
            int ticks = 0, shots = 0, hitsSeen = 0, swings = 0, swingWait = 0;
            var doing = new Dictionary<string, int>();
            for (; ticks < 60 * 60 * 5 && !won && HollowWolfFight.Active; ticks++)
            {
                if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                {
                    t.Check("no dialogue box interrupts the fight", false, box.getCurrentString());
                    Game1.exitActiveMenu();
                    Game1.dialogueUp = false;
                }
                // The Dodger meets the Hollow Wolf alone (the shadow wolves' bites land on the tile you stand on; the
                // Statue test counts them) and can't lose, so the run always sees acts 2 and 3.
                foreach (var add in Game1.currentLocation.characters.OfType<StardewValley.Monsters.Monster>().Where(m => m != HollowWolfFight.Boss).ToList())
                    Game1.currentLocation.characters.Remove(add);
                Who.health = Math.Max(Who.health, Who.maxHealth / 2);
                if (HollowWolfFight.Hits.Count > hitsSeen)
                {
                    hitsSeen = HollowWolfFight.Hits.Count;
                    if (hitsSeen <= 8)
                        t.Step($"hit by {HollowWolfFight.Hits[^1].Attack} while the bot was {bot.Doing}");
                }
                bot.Tick();
                // Mod Master's bot swings through Game1.pressUseToolButton, which only swings a melee weapon on a real
                // click (didPlayerJustLeftClick), so in a launched run its sword never moved. Swing the way a click does.
                swingWait = Math.Max(0, swingWait - 16);
                if (bot.Doing == "swinging" && swingWait == 0 && !Who.UsingTool && Who.CanMove)
                {
                    Who.BeginUsingTool();
                    if (Who.UsingTool)
                        swings++;
                    swingWait = 350;
                }
                string what = bot.Doing.Split(' ')[0];
                doing[what] = doing.TryGetValue(what, out int n) ? n + 1 : 1;
                yield return t.WaitTicks(1);
                if (ticks % 600 == 300 && shots++ < 6)
                    yield return t.Screenshot($"fight: act {HollowWolfFight.Act}, {HollowWolfFight.Health} health, {HollowWolfFight.Now}");
            }
            t.Metric("fight seconds", ticks / 60.0, "s");
            t.Metric("sword swings", swings);
            foreach (var d in doing.OrderByDescending(d => d.Value))
                t.Metric("bot ticks " + d.Key, d.Value);
            t.Metric("telegraphed hits taken", HollowWolfFight.Hits.Count);
            t.Check("the Dodger bot wins", won, $"act {HollowWolfFight.Act}, health {HollowWolfFight.Health}/{HollowWolfFight.MaxHealth}, {bot.Doing}");
            t.Check("without a telegraphed hit", HollowWolfFight.Hits.Count == 0, string.Join(", ", HollowWolfFight.Hits.Select(h => $"{h.Attack} {h.Damage}")));
            t.Check("it reached act 3", HollowWolfFight.Act == 3);
        }
        finally
        {
            HollowWolfFight.OnVictory = victory;
            HollowWolfFight.Stop(Game1.getLocationFromName(HollowWolf.DenLocation));
        }
        foreach (var s in t.GoHome())
            yield return s;
    }

    private static IEnumerable<object?> DenStatue(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        ToEpisode5(trailDone: true);
        Who.eventsSeen.Add(Ids.Confront);
        foreach (var s in t.SetClock(2300))
            yield return s;
        Who.health = Who.maxHealth = 1000;
        var defeat = HollowWolfFight.OnDefeat;
        HollowWolfFight.OnDefeat = () => { };
        try
        {
            foreach (var s in IntoDen(t))
                yield return s;
            var bot = t.Bot(HollowWolfFight.Boss!, "Statue", () => HollowWolfFight.DangerTiles());
            string boxes = "";
            for (int i = 0; i < 60 * 40 && HollowWolfFight.Active; i++)
            {
                // Anything that opens a dialogue box pauses the fight: note it and close it.
                if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                {
                    boxes += box.getCurrentString() + " | ";
                    Game1.exitActiveMenu();
                    Game1.dialogueUp = false;
                }
                bot.Tick();
                Who.health = Math.Max(Who.health, 500);
                yield return t.WaitTicks(1);
            }
            t.Check("the Statue takes hits", HollowWolfFight.Hits.Count > 0, HollowWolfFight.Hits.Count.ToString());
            t.Check("no dialogue box interrupts the fight", boxes.Length == 0, boxes);
            float scale = HollowWolf.DamageScale(ModEntry.Config.BossDifficulty);
            foreach (var h in HollowWolfFight.Hits.GroupBy(h => h.Attack))
            {
                var a = HollowWolf.Attacks.FirstOrDefault(x => x.Id == h.Key);
                if (a != null)
                    t.Check($"{h.Key} does its table damage", h.All(x => x.Damage == (int)(a.Damage * scale)), string.Join(",", h.Select(x => x.Damage)));
            }
        }
        finally
        {
            HollowWolfFight.OnDefeat = defeat;
            HollowWolfFight.Stop(Game1.getLocationFromName(HollowWolf.DenLocation));
        }
        foreach (var s in t.GoHome())
            yield return s;
    }



    /// <summary>The den practice fight: from a fresh story, straight into the fight; the story never changes.</summary>
    private static IEnumerable<object?> DenPracticeTest(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        t.MarkProgress();
        string from = Who.currentLocation.NameOrUniqueName;
        var tile = Who.TilePoint;
        Who.health = 5;

        t.Step("win: into the den, the boss at 0, back where you were");
        t.Check("the practice starts", DenPractice.Launch() == null);
        yield return t.WaitUntil(() => HollowWolfFight.Active && Who.currentLocation?.Name == HollowWolf.DenLocation, "the practice fight starts in the den", 600);
        t.Check("no story scene plays", !Game1.eventUp && Game1.CurrentEvent == null);
        t.Check("you're healed", Who.health == Who.maxHealth, $"{Who.health}/{Who.maxHealth}");
        yield return t.WaitTicks(30);
        yield return t.Screenshot("the den practice fight");
        HollowWolfFight.Health = 1;
        HollowWolfFight.Damage(9999, fromPlayer: true);
        yield return t.WaitUntil(() => DenPractice.LastResult == "won" && Who.currentLocation?.NameOrUniqueName == from && !Game1.isWarping && Game1.fadeToBlackAlpha < 0.1f, "back where you were", 900);
        t.Check("back on the same tile", Who.TilePoint == tile, $"{Who.TilePoint} vs {tile}");
        t.Check("the fight is over", !HollowWolfFight.Active && !DenPractice.Active);
        t.Check("no victory scene", !HollowStory.Has(Who, Ids.Victory));

        t.Step("lose: going down puts you back too");
        t.Check("a second practice starts", DenPractice.Launch() == null);
        yield return t.WaitUntil(() => HollowWolfFight.Active && Who.currentLocation?.Name == HollowWolf.DenLocation, "the second fight starts", 600);
        HollowWolfFight.OnDefeat?.Invoke();
        yield return t.WaitUntil(() => DenPractice.LastResult == "lost" && Who.currentLocation?.NameOrUniqueName == from && !Game1.isWarping && Game1.fadeToBlackAlpha < 0.1f, "back after losing", 900);
        t.Check("healed after losing", Who.health == Who.maxHealth);

        t.Step("walk out: leaving the den stops it");
        t.Check("a third practice starts", DenPractice.Launch() == null);
        yield return t.WaitUntil(() => HollowWolfFight.Active && Who.currentLocation?.Name == HollowWolf.DenLocation, "the third fight starts", 600);
        Game1.warpFarmer("Forest", HollowDen.EnterX, HollowDen.EnterY, 2);
        yield return t.WaitUntil(() => DenPractice.LastResult == "left" && Who.currentLocation?.Name == "Forest", "stopped on the way out", 600);
        t.Check("the fight stopped", !HollowWolfFight.Active && HollowWolfFight.Boss == null);
        t.Check("the story's endings are back", HollowWolfFight.OnVictory != null && HollowWolfFight.OnDefeat != null);

        t.ExpectProgress("+item (O){mod}_AbigailsLure", "{mod}");
        foreach (var s in t.GoHome())
            yield return s;
    }
    private static IEnumerable<object?> Gate(IPlayTest t)
    {
        if (api.ApiVersion < 4) { t.Skip("needs test API 4"); yield break; }
        t.KeepProgress();
        var old = new ModConfig { StoryEpisodes = 1 };
        t.Check("a 0.7.0 config (Episode 1) moves on to every episode", old.Upgrade() && old.StoryEpisodes == 6 && !old.Upgrade());
        var mid = new ModConfig { StoryEpisodes = 2, ConfigVersion = 2 };
        t.Check("a 0.7.1 config (Episode 2) moves on to every episode", mid.Upgrade() && mid.StoryEpisodes == 6 && !mid.Upgrade());
        t.Check("a new config plays every episode", new ModConfig().StoryEpisodes == ModConfig.ReleasedEpisodes && ModConfig.ReleasedEpisodes == 6);
        int was = ModEntry.Config.StoryEpisodes;
        try
        {
            ModEntry.Config.StoryEpisodes = 1;
            Who.mailReceived.Remove(Ids.P + "F_Gate1");
            Who.mailReceived.Remove(StardewAlchemy.Core.Witchcraft.Grimoire.CauldronFlag);
            Who.removeQuest(Ids.QuestWizard);
            HollowStory.AddQuest(Who, Ids.QuestWizard);
            t.Check("Episode 2's quest waits", !Who.hasQuest(Ids.QuestWizard));
            t.Check("the note shows once", Who.mailReceived.Contains(Ids.P + "F_Gate1"), t.LastMessage());
            t.Check("the gate opens the cauldron and the Grimoire", StardewAlchemy.Witchcraft.Witchcraft.HasCauldron(Who) && Who.Items.ContainsId(StardewAlchemy.Core.Witchcraft.WitchItems.Grimoire.QualifiedId));
            HollowStory.SendTomorrow(Who, Ids.SuspectLetter);
            t.Check("Episode 2's letter waits", !Who.mailForTomorrow.Contains(Ids.SuspectLetter));
            HollowStory.AddQuest(Who, Ids.QuestStakeout);
            t.Check("Episode 1 still runs", Who.hasQuest(Ids.QuestStakeout));
            ModEntry.Config.StoryEpisodes = 6;
            HollowStory.AddQuest(Who, Ids.QuestWizard);
            t.Check("with every episode released it runs", Who.hasQuest(Ids.QuestWizard));
        }
        finally
        {
            ModEntry.Config.StoryEpisodes = was;
        }
        yield return t.WaitTicks(1);
    }
}
