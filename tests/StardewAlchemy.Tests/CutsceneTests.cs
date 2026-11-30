using StardewAlchemy.Core;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Core.Story.Cutscenes;

namespace StardewAlchemy.Tests;

public class EventScriptTests
{
    [Fact]
    public void SplitsLikeTheGame()
    {
        Assert.Equal(new[] { "speak", "Abigail", "Hi, @! Shut the door." }, EventScript.Split("speak Abigail \"Hi, @! Shut the door.\""));
        Assert.Equal(new[] { "message", "" }, EventScript.Split("message \"\""));
    }

    [Fact]
    public void ReadsTheHeaderAndNumbersCommandsAsTheGameDoes()
    {
        var s = EventScript.Parse("none/22 21/farmer 11 23 1 Abigail 4 5 2/skippable/pause 500/end");
        Assert.Empty(s.Problems);
        Assert.Equal((22, 21), (s.ViewportX, s.ViewportY));
        Assert.Equal(new[] { "farmer", "Abigail" }, s.Actors.Select(a => a.Name));
        Assert.Equal(3, s.Commands[0].Index);
        Assert.Equal("pause", s.Commands[1].Name);
        Assert.Equal(500, s.Commands[1].IntArg(0));
    }

    [Fact]
    public void ABadHeaderIsAProblem()
    {
        Assert.NotEmpty(EventScript.Parse("none/22/Abigail 4 5 2/end").Problems);
    }
}

public class CutsceneSimTests
{
    private static string Script(params string[] commands) => "none/10 10/farmer 5 5 2/" + string.Join("/", commands);

    [Fact]
    public void WalkingTakesTheGameSpeed()
    {
        var sim = CutsceneSim.Run(Script("move farmer 3 0 1", "end"));
        Assert.Empty(sim.Errors);
        var last = sim.Actors["farmer"].Last();
        Assert.Equal((8.0, 5.0), (last.X, last.Y));
        Assert.Equal(3 * CutsceneSim.TilePixels / CutsceneSim.DefaultSpeed, sim.LengthTicks);
    }

    [Fact]
    public void CarryOnMovesDontWait()
    {
        var sim = CutsceneSim.Run(Script("move farmer 3 0 1 true", "pause 100", "end"));
        Assert.Equal(sim.CommandTicks[4], CutsceneSim.Ms(0));
        Assert.Equal(96, sim.LengthTicks);
    }

    [Fact]
    public void AnUnknownCommandIsAnError()
    {
        var sim = CutsceneSim.Run(Script("doTheThing farmer", "end"));
        Assert.Contains(sim.Errors, i => i.Command == 3 && i.Text.Contains("doTheThing"));
        Assert.Empty(CutsceneSim.Run(Script("doTheThing farmer", "end"), extraCommands: new[] { "doTheThing" }).Errors);
    }

    [Fact]
    public void AnActorMustBeAddedBeforeItIsUsed()
    {
        var sim = CutsceneSim.Run(Script("move Wolf 1 0 1", "addTemporaryActor Wolf 32 32 9 5 3 false Character Wolf", "end"));
        Assert.Contains(sim.Errors, i => i.Command == 3 && i.Text.Contains("Wolf"));
    }

    [Fact]
    public void AScriptWithoutEndIsAnError()
    {
        Assert.Contains(CutsceneSim.Run(Script("pause 100")).Errors, i => i.Text.Contains("end"));
    }

    [Fact]
    public void WalkingThroughAWallIsAWarningAndOffTheMapANote()
    {
        var map = new MapGrid("Test", 8, 8, new[] { "........", "........", "........", "........", "........", "......#.", "........", "........" });
        var sim = CutsceneSim.Run(Script("move farmer 4 0 1", "end"), map);
        Assert.Contains(sim.Issues, i => i.Severity == "warning" && i.Text.Contains("(6, 5)"));
        Assert.Contains(sim.Issues, i => i.Severity == "note" && i.Text.Contains("off the map"));
        Assert.Empty(sim.Errors);
    }

    [Fact]
    public void QuickQuestionFollowsTheChosenBranch()
    {
        string q = "quickQuestion Fur or feather?#Fur#Feather(break)emote farmer 16(break)emote farmer 8\\\\addMailReceived SA_Feather";
        var sim = CutsceneSim.Run(Script(q, "end"), answers: "2");
        Assert.Contains(sim.Beats, b => b.Kind == "answer" && b.Text == "Feather");
        Assert.Contains(sim.Beats, b => b.Kind == "emote" && b.Text == "?");
        Assert.Contains(sim.Beats, b => b.Kind == "flag" && b.Text.Contains("SA_Feather"));
        Assert.DoesNotContain(sim.Beats, b => b.Kind == "emote" && b.Text == "!");

        var byWords = CutsceneSim.Run(Script(q, "end"), answers: "~fur");
        Assert.Contains(byWords.Beats, b => b.Kind == "answer" && b.Text == "Fur");
        Assert.Contains(CutsceneSim.Run(Script(q, "end"), answers: "~wings").Errors, i => i.Text.Contains("wings"));
    }

    [Fact]
    public void QuickQuestionBranchesReadEscapedQuotesAsTheGameDoes()
    {
        // As the story scenes write it: speak Abigail \"text\"\\friendship Abigail 25
        string q = "quickQuestion #Yes#No(break)speak Abigail \\\"Same, @.$h\\\"\\\\friendship Abigail 25(break)speak Abigail \\\"Okay.\\\"";
        var sim = CutsceneSim.Run("none/1 1/farmer 1 1 2 Abigail 2 1 3/" + q + "/end", answers: "1");
        Assert.Empty(sim.Errors);
        Assert.Contains(sim.Beats, b => b.Kind == "speak" && b.Text == "Same, @.");
        Assert.Contains(sim.Beats, b => b.Kind == "flag" && b.Text == "friendship Abigail 25");
    }

    [Fact]
    public void LinesArePagedAndCleaned()
    {
        var sim = CutsceneSim.Run("none/1 1/farmer 1 1 2 Abigail 2 1 3/speak Abigail \"Hi!$h#$b#Bye.$s\"/end");
        Assert.Equal(new[] { "Hi!", "Bye." }, sim.Beats.Where(b => b.Kind == "speak").Select(b => b.Text));
    }

    [Fact]
    public void ReadsAModMasterMapExport()
    {
        var map = MapGrid.Parse("""
            { "location": "BusStop", "width": 3, "height": 2, "tileSize": 16, "grid": [ "W.#", ".D~" ],
              "warps": [ { "x": 0, "y": 0, "target": "Farm", "targetX": 79, "targetY": 17 } ], "picture": "x" }
            """);
        Assert.Equal(("BusStop", 3, 2), (map.Location, map.Width, map.Height));
        Assert.True(map.CanStand(0, 0) && map.CanStand(1, 1) && !map.CanStand(2, 0) && !map.CanStand(2, 1));
        Assert.Equal("Farm", map.Warps.Single().Target);
    }
}

/// <summary>Every scene in the mod, checked without the game.</summary>
public class CutsceneCatalogTests
{
    private static readonly Translations I18n = Translations.Load(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "i18n", "default.json"));

    public static IEnumerable<object[]> Scenes => CutsceneCatalog.All.Select(s => new object[] { s.Id });

    private static MapGrid? Map(Cutscene s) => MapGrid.Load(Path.Combine(RepoPaths.Root, "cutscenes", "maps"), s.Location);

    [Theory]
    [MemberData(nameof(Scenes))]
    public void SimulatesWithoutErrors(string id)
    {
        var scene = CutsceneCatalog.Get(id)!;
        var sim = CutsceneSim.Run(scene.Build(I18n.Get), Map(scene), scene.Answers, scene.ExtraCommands);
        Assert.True(!sim.Errors.Any(), string.Join("\n", sim.Errors));
        Assert.InRange(sim.Seconds, 1, 180);
    }

    [Theory]
    [MemberData(nameof(Scenes))]
    public void EveryLineIsInI18n(string id)
    {
        var tr = Translations.Load(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "i18n", "default.json"));
        CutsceneCatalog.Get(id)!.Build(tr.Get);
        Assert.Empty(tr.Missing);
    }

    [Theory]
    [MemberData(nameof(Scenes))]
    public void TheLabFileHoldsTheWholeScript(string id)
    {
        var scene = CutsceneCatalog.Get(id)!;
        string file = CutsceneCatalog.LabFile(scene, I18n.Get);
        Assert.Contains($"# location: {scene.Location}", file);
        var commands = file.Split('\n').Where(l => l.Length > 0 && !l.StartsWith('#')).ToList();
        Assert.Equal(scene.Build(I18n.Get), string.Join("/", commands));
    }

    [Fact]
    public void IdsAreUniqueAndEventsAreTheMods()
    {
        Assert.Equal(CutsceneCatalog.All.Count, CutsceneCatalog.All.Select(s => s.Id).Distinct().Count());
        Assert.All(CutsceneCatalog.All, s => Assert.StartsWith(BuildInfo.UniqueId + "_", s.EventId));
        Assert.All(CutsceneCatalog.All, s => Assert.Matches("^[a-z0-9-]+$", s.Id));
    }

    [Fact]
    public void TheBusStopPlaysAsScripted()
    {
        var scene = CutsceneCatalog.Get("bus-stop")!;
        var sim = CutsceneSim.Run(scene.Build(I18n.Get), Map(scene));
        Assert.True(sim.Skippable);
        var farmer = sim.Actors["farmer"];
        Assert.Equal(IntroScene.FarmerStopX, farmer.Last().X);
        // It runs off to town: walking there (move), or posed, warped to the town edge and then away while a lope sprite runs.
        var wolf = sim.Actors[IntroScene.Actor];
        bool walked = wolf.Last().X >= IntroScene.ExitX;
        bool warpedAway = wolf.Any(k => k.Visible && k.X >= IntroScene.ExitX - 1) && !wolf.Last().Visible;
        Assert.True(walked || warpedAway, "the werewolf runs off to town");
        var emotes = sim.Beats.Where(b => b.Kind == "emote").Select(b => $"{b.Actor} {b.Text}").ToList();
        Assert.Equal(new[] { "farmer ?", "Werewolf !", "farmer !" }, emotes);
        Assert.Equal("...What was THAT?", sim.Beats.Single(b => b.Kind == "message").Text);
        Assert.InRange(sim.Seconds, 8, 20);
    }

    [Fact]
    public void ThePreviewPageNeedsNoNetwork()
    {
        var scene = CutsceneCatalog.Get("bus-stop")!;
        string html = PreviewPage.Build(scene, CutsceneSim.Run(scene.Build(I18n.Get)), DateTime.Now);
        Assert.DoesNotContain("src=\"http", html);
        Assert.DoesNotContain("href=\"http", html);
        Assert.Contains("\"eventId\":\"" + scene.EventId + "\"", html);
    }
}

/// <summary>The key moments the game photographs for review.</summary>
public class KeyframeTests
{
    private static readonly Translations I18n = Translations.Load(Path.Combine(RepoPaths.Root, "src", "StardewAlchemy", "i18n", "default.json"));

    [Fact]
    public void EveryCheckCanBeRead() => Assert.Empty(Keyframes.Problems());

    [Theory]
    [MemberData(nameof(CutsceneCatalogTests.Scenes), MemberType = typeof(CutsceneCatalogTests))]
    public void EveryKeyframeFindsItsCommand(string id)
    {
        var scene = CutsceneCatalog.Get(id)!;
        var plan = Keyframes.Plan(scene, CutsceneSim.Run(scene.Build(I18n.Get), null, scene.Answers, scene.ExtraCommands));
        Assert.NotEmpty(plan);
        Assert.All(plan, k => Assert.True(k.Command >= 3, $"keyframe {k.Order} {k.Name} matches no command"));
        Assert.True(plan.Count <= Math.Max(Keyframes.MaxAuto, Keyframes.For(id).Keyframes?.Count ?? 0));
        Assert.Equal(plan.Select(k => k.SimTick).OrderBy(x => x), plan.Select(k => k.SimTick));
    }

    [Fact]
    public void TheBusStopKeyframesAreItsBeats()
    {
        var scene = CutsceneCatalog.Get("bus-stop")!;
        var plan = Keyframes.Plan(scene, CutsceneSim.Run(scene.Build(I18n.Get)));
        Assert.Equal(new[] { "arrive", "farmer stops", "werewolf sees you", "werewolf runs", "what was that" }, plan.Select(k => k.Name));
        Assert.Equal(3, plan[0].Command);
        Assert.StartsWith("emote Werewolf 16", plan[2].CommandText);
        Assert.True(plan[3].CommandText.Contains("werewolf-lope") || plan[3].CommandText.StartsWith("move Werewolf"), plan[3].CommandText);
        Assert.Equal("...What was THAT?", plan[4].Line);
    }

    [Fact]
    public void AutomaticKeyframesCoverStartLinesAndEnd()
    {
        var scene = new Cutscene("test-auto", "Test", "Town", BuildInfo.UniqueId + "_Test",
            _ => "none/1 1/farmer 1 1 2 Abigail 2 1 3/speak Abigail \"One\"/emote Abigail 16/speak Abigail \"Two#$b#Three\"/end");
        var plan = Keyframes.Plan(scene, CutsceneSim.Run(scene.Build(_ => "")));
        Assert.Equal(new[] { "start", "speak Abigail One", "emote Abigail !", "speak Abigail Two", "end" }, plan.Select(k => k.Name));
    }

    [Theory]
    [InlineData("night", true)]
    [InlineData("outfit Abigail default", true)]
    [InlineData("at farmer 20 23", true)]
    [InlineData("facing Werewolf 4", false)]
    [InlineData("outfit Abigail", false)]
    [InlineData("sunny", false)]
    public void ChecksAreRead(string check, bool ok) => Assert.Equal(ok, KeyframeChecks.Problem(check) == null);

    [Fact]
    public void CommandsCompareIgnoringQuotesAndEscapes() =>
        Assert.Equal(Keyframes.Normalize("speak Abigail \"Hi there\""), Keyframes.Normalize("speak Abigail \\\"Hi there\\\""));
}

public class CutsceneCameraTests
{
    [Fact]
    public void LookingAwayIsNotAPlace()
    {
        var sim = CutsceneSim.Run("none/10 10/farmer 10 10 2/viewport -1000 -1000/end");
        Assert.DoesNotContain(sim.Camera, c => c.X < 0);
        Assert.Contains(sim.Beats, b => b.Text.Contains("looks away"));
    }
}

public class ModCommandTests
{
    private const string Mod = "afterian.StardewAlchemy_";
    // An asset path as scripts write it (backslashes; a slash would end the command).
    private static readonly string Dir = "Mods" + (char)92 + "x" + (char)92;
    private static readonly string[] Extra = { Mod + "card", Mod + "pose", Mod + "unpose", Mod + "overlay", Mod + "overlayOff", Mod + "title" };

    [Fact]
    public void TheModsCommandsArePreviewed()
    {
        string script = "none/10 10/farmer 10 10 2 Abigail 12 10 3/"
            + Mod + "title 1/"
            + Mod + "card " + Dir + "story-cards 2 1000/"
            + Mod + "pose Abigail " + Dir + "abigail-poses 3 0 16 32/pause 500/" + Mod + "unpose Abigail/"
            + Mod + "overlay fog " + Dir + "fog 0 0.4/pause 500/" + Mod + "overlayOff/end";
        var sim = CutsceneSim.Run(script, extraCommands: Extra);
        Assert.Empty(sim.Errors);
        Assert.Contains(sim.Beats, b => b.Kind == "title" && b.Text == "Episode 1");
        var card = sim.Beats.Single(b => b.Kind == "card");
        Assert.Equal("story-cards #2", card.Text);
        Assert.Equal(CutsceneSim.Ms(1000), card.EndTick - card.Tick);
        Assert.Contains(sim.Actors["Abigail"], k => k.Pose == "abigail-poses #3");
        Assert.Equal("", sim.Actors["Abigail"].Last().Pose);
        var fog = sim.Beats.Single(b => b.Kind == "overlay");
        Assert.True(fog.EndTick > fog.Tick && fog.EndTick < sim.LengthTicks + 1);
    }

    [Fact]
    public void TemporarySpritesMoveAndWarpingAwayHides()
    {
        string script = "none/10 10/farmer 10 10 2/addTemporaryActor Wolf 32 32 12 10 1 false Character Wolf/"
            + "temporaryAnimatedSprite " + Dir + "werewolf-lope 0 32 48 32 90 6 4 11 9 false false 10 0 1 0 0 0 motion 8 0/"
            + "pause 1000/warp Wolf -100 -100/end";
        var sim = CutsceneSim.Run(script);
        Assert.Empty(sim.Errors);
        var lope = sim.Sprites.Single();
        Assert.Equal("werewolf-lope", lope.Sheet);
        Assert.Equal(8.0 / CutsceneSim.TilePixels, lope.Dx);
        Assert.Equal(CutsceneSim.Ms(90 * 6 * 5), lope.EndTick - lope.Tick);
        Assert.False(sim.Actors["Wolf"].Last().Visible);
    }
}
