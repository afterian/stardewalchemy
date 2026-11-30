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
    };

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
}
