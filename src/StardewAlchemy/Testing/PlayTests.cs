using Microsoft.Xna.Framework;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Forms;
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

    private static int FurPixels(IRenderImage image) => Fur.Sum(c => image.Count(c, 3));
}
