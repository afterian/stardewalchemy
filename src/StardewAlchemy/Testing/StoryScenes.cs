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
}
