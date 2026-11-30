using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Story;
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
        tests.AddScenario("story-witnesses", "1.2: Marnie, Linus and Shane (in the Saloon at night) each tell what they saw once; the quest counts them", Witnesses, launchedOnly: true);
        tests.AddScenario("story-tuft", "1.3: after Marnie's talk, the fur tuft sparkles by her coop", Tuft);
        tests.AddScenario("story-plan", "1.4: with three witnesses and the tuft, Abigail plans the stakeout", Plan, launchedOnly: true);
        tests.AddCoverage("story-episode-1", "The Hollow Moon: prologue and episode 1",
            new[] { "story-fur", "story-intro", "scene-abigail-room", "story-witnesses", "story-tuft", "story-plan", "scene-stakeout" });
    }

    private sealed class ClueInput
    {
        internal void OnButtonPressed(object? sender, ButtonPressedEventArgs e) => HollowStory.OnButtonPressedForTests(sender, e);
    }

    private static Farmer Who => Game1.player;

    private static IEnumerable<object?> Visit(IPlayTest t, string location, int x, int y, int facing)
    {
        Game1.warpFarmer(location, x, y, facing);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == location && !Game1.isWarping && Game1.fadeToBlackAlpha <= 0, "arrive at " + location, 600);
        yield return t.WaitTicks(10);
    }

    private static IEnumerable<object?> ClickThrough(IPlayTest t)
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
        t.Check("the quest says to tell Abigail", quest?.currentObjective == HollowStory.T("story.quest.witnesses.done"), quest?.currentObjective ?? "no quest");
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
}
