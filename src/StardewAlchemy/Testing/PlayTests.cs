using Microsoft.Xna.Framework;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Forms;
using StardewAlchemy.Story;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Tools;

namespace StardewAlchemy.Testing;

/// <summary>
/// In-game play tests, run through Stardew Mod Master's test API (nothing happens without Mod Master).
/// Run them with <c>alchemy_test</c> in the SMAPI console, or on the PC: <c>deploy\selftest.bat -Pack -Only alchemy:*</c>
/// in the stardewmodmaster repo.
/// </summary>
internal static class PlayTests
{
    /// <summary>Werewolf fur colours from artwork/source/draw_werewolf.py (FUR_D, FUR, FUR_L).</summary>
    private static readonly Color[] Fur = { new(82, 66, 64), new(112, 92, 84), new(146, 124, 106) };

    private static IModMasterTestApi? api;

    public static void Register(IModHelper helper, IMonitor monitor)
    {
        var tests = helper.ModRegistry.GetApi<IModMasterTestApi>("afterian.StardewModMaster");
        if (tests == null)
            return;
        api = tests;

        tests.AddScenario("wolf-transform", "The Moonlit Draught turns you into a werewolf: faster, no tools; turning back undoes it", Transform);
        tests.AddScenario("wolf-render", "A werewolf is drawn from the werewolf sheet instead of the farmer, facing every way", Render);
        tests.AddScenario("wolf-new-day", "A werewolf wakes up human the next morning", NewDay, launchedOnly: true);
        tests.AddScenario("map-busstop", "Logs the bus stop's warps and walkable tiles (for writing cutscenes)", MapProbe.BusStop, onlyWhenNamed: true);
        tests.AddScenario("story-data", "The story's letter, cutscene script and werewolf actor load", StoryData);
        tests.AddScenario("story-intro", "Walking from the farm to the bus stop plays the werewolf scene once; Abigail's letter comes the next morning", StoryIntro, launchedOnly: true);
        tests.AddCoverage("story", "Story test: bus stop werewolf, Abigail's letter", new[] { "story-data", "story-intro" });
        tests.AddCoverage("werewolf", "Werewolf for a day (Phase 1)", new[] { "wolf-transform", "wolf-render", "wolf-new-day" });

        helper.ConsoleCommands.Add("alchemy_test", "Runs Stardew Alchemy's play tests (needs Stardew Mod Master). Optional: scenario ids.", (_, args) =>
        {
            string why = tests.Run(string.Join(",", args),
                onDone: json => monitor.Log("Play test finished:\n" + json, LogLevel.Info),
                onEvent: line => monitor.Log(line, line.StartsWith("FAIL") || line.StartsWith("CRASH") ? LogLevel.Error : LogLevel.Info));
            if (why != "")
                monitor.Log("Couldn't start: " + why, LogLevel.Warn);
        });
    }

    private static IEnumerable<object?> Transform(IPlayTest t)
    {
        var who = Game1.player;
        Werewolf.Revert(who, quiet: true);

        t.Step("the test potion exists and is a drink");
        var potion = ItemRegistry.Create(BuildInfo.MoonlitDraughtQualifiedId) as StardewValley.Object;
        t.Require("Moonlit Draught item exists", potion != null && !potion.Name.Contains("Error"), potion?.Name ?? "null");
        t.Check("it can be drunk", potion!.Edibility > 0 && Game1.objectData[BuildInfo.MoonlitDraughtId].IsDrink, $"edibility {potion.Edibility}");

        t.Step("turn into a werewolf");
        float speedBefore = who.buffs.Speed;
        t.Require("transform works", Werewolf.Transform(who, quiet: true));
        yield return t.WaitTicks(5);
        t.Check("form is stored on the player", who.modData.TryGetValue(FormState.ModDataKey, out string? stored) && FormState.Decode(stored).ActiveOn(Werewolf.Today) == FormState.Werewolf, stored ?? "missing");
        t.Check("speed buff is on", who.buffs.IsApplied(BuildInfo.WerewolfBuffId));
        t.Check("speed is higher", who.buffs.Speed >= speedBefore + FormRules.Werewolf.SpeedBonus, $"before {speedBefore}, now {who.buffs.Speed}");
        t.Check("drinking again changes nothing", !Werewolf.Transform(who, quiet: true));

        t.Step("try to use a hoe");
        t.StandAt(t.Tile(4, 3), 2);
        t.Hold("(T)Hoe");
        yield return t.WaitTicks(2);
        Game1.pressUseToolButton();
        yield return t.WaitTicks(10);
        t.Check("the hoe isn't used", !who.UsingTool && who.CurrentTool is Hoe, t.State());

        t.Step("turn back");
        t.Check("revert works", Werewolf.Revert(who, quiet: true));
        yield return t.WaitTicks(5);
        t.Check("form is gone", !Werewolf.IsWerewolf(who) && !who.modData.ContainsKey(FormState.ModDataKey));
        t.Check("speed buff is gone", !who.buffs.IsApplied(BuildInfo.WerewolfBuffId));
        t.HoldNothing();
    }

    private static IEnumerable<object?> Render(IPlayTest t)
    {
        if (api!.ApiVersion < 3)
        {
            t.Skip("needs Mod Master's render API (test API version 3)");
            yield break;
        }
        var who = Game1.player;
        Werewolf.Revert(who, quiet: true);
        t.StandAt(t.Tile(4, 3), 2);
        yield return t.WaitTicks(5);

        var box = who.GetBoundingBox();
        var area = new Rectangle(box.Center.X - 96, box.Bottom - 192, 192, 224);

        t.Step("draw the human farmer");
        var human = t.RenderWorld(area, b => who.draw(b));
        int humanFur = FurPixels(human);
        t.Check("the farmer drew something", human.Coverage(Color.Transparent, 4) > 0.5, $"{human.Coverage(Color.Transparent, 4):0.0}%");

        t.Step("draw the werewolf");
        Werewolf.Transform(who, quiet: true);
        yield return t.WaitTicks(2);
        for (int facing = 0; facing < 4; facing++)
        {
            who.FacingDirection = facing;
            var wolf = t.RenderWorld(area, b => who.draw(b));
            int fur = FurPixels(wolf);
            var bounds = wolf.Bounds(Color.Transparent, 4);
            t.Check($"facing {facing}: werewolf fur is drawn", fur > 400 && fur > humanFur * 4, $"fur pixels {fur} (human {humanFur})");
            t.Check($"facing {facing}: feet stand where the farmer's do", Math.Abs(bounds.Bottom - (box.Bottom - area.Y)) <= 8, $"bottom {bounds.Bottom}, feet {box.Bottom - area.Y}");
            t.Metric($"werewolf height facing {facing}", bounds.Height, "px");
        }
        who.FacingDirection = 2;
        yield return t.Screenshot("werewolf in the scratch room");
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> NewDay(IPlayTest t)
    {
        var who = Game1.player;
        Werewolf.Transform(who, quiet: true);
        t.Require("is a werewolf", Werewolf.IsWerewolf(who));
        foreach (var s in t.NewDay())
            yield return s;
        t.Check("human the next morning", !Werewolf.IsWerewolf(who) && !who.modData.ContainsKey(FormState.ModDataKey));
        t.Check("speed buff is gone", !who.buffs.IsApplied(BuildInfo.WerewolfBuffId));
    }

    private static IEnumerable<object?> StoryData(IPlayTest t)
    {
        t.Step("the letter");
        var mail = DataLoader.Mail(Game1.content);
        t.Check("Abigail's letter is in the game's mail", mail.TryGetValue(Stories.AbigailLetterId, out string? letter) && letter.Contains("Abigail"), letter ?? "missing");

        t.Step("the werewolf actor");
        var sheet = Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>("Characters/" + IntroScene.ActorSprite);
        t.Check("actor sheet is 4 frames wide and has the pose row", sheet.Width == 128 && sheet.Height >= 160, $"{sheet.Width}x{sheet.Height}");

        t.Step("the script");
        var ev = new Event(IntroScene.Script("test"), null, Stories.IntroEventId);
        t.Check("the game reads the script", ev.eventCommands.Length > 10, $"{ev.eventCommands.Length} commands");
        yield return t.WaitTicks(1);
    }

    private static IEnumerable<object?> StoryIntro(IPlayTest t)
    {
        var who = Game1.player;
        StoryService.Reset(who);

        t.Step("walk from the farm to the bus stop");
        Game1.warpFarmer("Farm", 78, 17, 1);
        yield return t.WaitUntil(() => Game1.currentLocation is Farm && Game1.fadeToBlackAlpha <= 0 && !Game1.isWarping, "arrive on the farm", 600);
        Game1.warpFarmer(IntroScene.Location, IntroScene.FarmerStartX, IntroScene.Row, 1);
        yield return t.WaitUntil(() => Game1.CurrentEvent?.id == Stories.IntroEventId, "the werewolf scene starts", 600);
        t.Check("the scene took control", Game1.eventUp && !who.CanMove);

        yield return t.WaitTicks(150);
        t.Check("the werewolf is in the scene", Game1.CurrentEvent?.getActorByName(IntroScene.Actor) != null);
        yield return t.Screenshot("werewolf hunched at the bus stop");
        yield return t.WaitUntil(() => Game1.CurrentEvent?.getActorByName(IntroScene.Actor)?.Sprite.CurrentFrame == IntroScene.Startled, "the werewolf sees you", 600);
        yield return t.Screenshot("the werewolf sees you");
        yield return t.WaitUntil(() => Game1.CurrentEvent?.getActorByName(IntroScene.Actor) is { } w && w.TilePoint.X > IntroScene.WolfX + 3, "the werewolf runs off right", 600);
        yield return t.Screenshot("the werewolf runs to town");

        t.Step("let the scene finish");
        for (int i = 0; i < 900 && (Game1.eventUp || Game1.activeClickableMenu != null); i++)
        {
            if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                box.receiveLeftClick(0, 0);
            yield return t.WaitTicks(10);
        }
        t.Check("the scene ended", !Game1.eventUp);
        t.Check("it counts as seen", StoryService.IntroSeen(who));
        yield return t.WaitUntil(() => !Game1.isWarping && who.CanMove, "you get control back", 600);
        t.Check("you're back in control on the path at the bus stop", Game1.currentLocation?.Name == IntroScene.Location && who.CanMove && who.TilePoint.Y >= 22 && who.TilePoint.Y <= 25, t.State());

        t.Step("walk back and forth again");
        Game1.warpFarmer("Farm", 78, 17, 1);
        yield return t.WaitUntil(() => Game1.currentLocation is Farm && !Game1.isWarping, "back on the farm", 600);
        Game1.warpFarmer(IntroScene.Location, IntroScene.FarmerStartX, IntroScene.Row, 1);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == IntroScene.Location && !Game1.isWarping, "at the bus stop", 600);
        yield return t.WaitTicks(60);
        t.Check("the scene plays only once", Game1.CurrentEvent == null);

        t.Step("the next morning");
        foreach (var s in t.NewDay())
            yield return s;
        t.Check("Abigail's letter is in the mailbox", who.mailbox.Contains(Stories.AbigailLetterId), string.Join(", ", who.mailbox));
        var current = Stories.Werewolf.Current(step => StoryService.IsDone(who, step) || who.mailbox.Contains(step.Key));
        t.Check("the story moves on to seeing Abigail", current?.Id == "see-abigail", current?.Id ?? "finished");
    }

    private static int FurPixels(IRenderImage image) => Fur.Sum(c => image.Count(c, 3));
}
