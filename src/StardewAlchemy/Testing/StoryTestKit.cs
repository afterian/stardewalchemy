using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story.Cutscenes;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Testing;

/// <summary>
/// One story scene's play test: how to get the world ready, what the player does to trigger it, and what it must
/// change. The kit turns each into two scenarios: <c>alchemy:scene-&lt;id&gt;</c> (play it through) and
/// <c>alchemy:scene-&lt;id&gt;-skip</c> (skip it: story rule 5, the same flags must still be set).
/// </summary>
/// <param name="Id">Lower case, digits and dashes ("abigail-room").</param>
/// <param name="EventId">The event the trigger must start.</param>
/// <param name="Prepare">Sets up everything before the scene (earlier steps' flags, time, villagers). Runs before the
/// baseline, so what it changes isn't counted. Call <c>t.Skip</c> here when the scene can't run today.</param>
/// <param name="Trigger">Does what the player does to start the scene (walk in, talk, pick up). Yield every step.</param>
/// <param name="Expect">Mod Master's ExpectProgress list, compared among the mod's own keys ("+event {mod}_Intro").</param>
/// <param name="Answers">The choices to pick (Mod Master's answers syntax: "2", "~fur", "*").</param>
/// <param name="After">Extra checks once the scene has ended (after both the played and the skipped run).</param>
/// <param name="OnlyOnce">Trigger again afterwards and check the scene doesn't play twice.</param>
internal sealed record SceneTest(
    string Id,
    string Title,
    string EventId,
    Action<IPlayTest> Prepare,
    Func<IPlayTest, IEnumerable<object?>> Trigger,
    string Expect,
    string Answers = "",
    Action<IPlayTest>? After = null,
    bool OnlyOnce = true,
    bool LaunchedOnly = false);

/// <summary>
/// Story testing on Mod Master's test API version 4 (docs/story-testing.md): the scene tests in <see cref="StoryScenes"/>,
/// in-game checks of every cutscene in <see cref="CutsceneCatalog"/>, a flipbook recording of each, map exports for the
/// offline previewer, and the cutscene lab files (cutscenes/&lt;id&gt;.txt in the mod folder) for <c>mm_cutscene</c>.
/// </summary>
internal static class StoryTestKit
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;
    private static IModMasterTestApi api = null!;

    internal static IModMasterTestApi Api => api;

    public static void Register(IModMasterTestApi tests, IModHelper modHelper, IMonitor modMonitor)
    {
        api = tests;
        helper = modHelper;
        monitor = modMonitor;
        bool v4 = tests.ApiVersion >= 4;

        foreach (var scene in StoryScenes.All)
        {
            tests.AddScenario("scene-" + scene.Id, scene.Title + ": plays through and sets its flags", t => PlayScene(t, scene, skip: false), scene.LaunchedOnly);
            tests.AddScenario("scene-" + scene.Id + "-skip", scene.Title + ": skipped, it still sets its flags", t => PlayScene(t, scene, skip: true), scene.LaunchedOnly);
        }
        tests.AddScenario("cutscenes-load", "Every cutscene's script, sounds, actors and place load in the game", CutscenesLoad);
        foreach (var c in CutsceneCatalog.All)
            tests.AddScenario("cutscene-" + c.Id, $"Records {c.Title} as a flipbook (args: every=<ticks>)", t => Record(t, c), onlyWhenNamed: true);
        foreach (var c in CutsceneCatalog.All)
            tests.AddScenario("keyframes-" + c.Id, $"Photographs {c.Title}'s key moments and checks light, outfits and blocking (review sheet in the run's files)", t => KeyframeShots.Run(t, c), onlyWhenNamed: true);
        tests.AddScenario("map-export", "Exports the walkable grid of every cutscene's place for the offline previewer (args: locations=A,B)", MapExport, onlyWhenNamed: true);
        tests.AddCoverage("story-scenes", "Every story scene plays, sets its flags, and still sets them when skipped",
            StoryScenes.All.SelectMany(s => new[] { "scene-" + s.Id, "scene-" + s.Id + "-skip" }).Append("cutscenes-load").ToArray());

        if (v4)
            WriteLabFiles(log: false);
        helper.ConsoleCommands.Add("alchemy_cutscenes", "Writes every cutscene as a cutscene lab file and lists the mm_cutscene commands to play them.", (_, _) => WriteLabFiles(log: true));
    }

    // ---- scene tests ----

    private static IEnumerable<object?> PlayScene(IPlayTest t, SceneTest scene, bool skip)
    {
        if (api.ApiVersion < 4)
        {
            t.Skip("needs Mod Master's story API (test API version 4)");
            yield break;
        }
        t.KeepProgress();
        t.Step("prepare");
        scene.Prepare(t);
        yield return t.WaitTicks(2);
        t.MarkProgress();

        t.Step("trigger: " + scene.Title);
        foreach (var s in scene.Trigger(t))
            yield return s;
        yield return t.WaitUntil(() => Game1.CurrentEvent?.id == scene.EventId, $"the scene {scene.EventId} starts", 600);

        if (!skip && (t.Arg("record") != null || t.Slow))
            yield return t.RecordEvent(scene.Id);
        // Skipping answers nothing, so no answers then (PlayEvent fails on unused ones).
        foreach (var s in t.PlayEvent(skip ? "" : scene.Answers, skip, TimeoutFor(scene.EventId)))
            yield return s;
        yield return t.WaitUntil(() => !Game1.eventUp && !Game1.isWarping && Game1.player.CanMove, "you get control back", 600);

        t.ExpectProgress(scene.Expect, "{mod}");
        string log = t.StoryLog();
        string how = HowEnded(log, scene.EventId);
        t.Check(skip ? "the scene was skipped" : "the scene played to its end", how == (skip ? "skipped" : "finished"),
            $"story log says how={(how == "" ? "(not in the log)" : how)}; {Shorten(log)}");
        scene.After?.Invoke(t);

        if (scene.OnlyOnce)
        {
            t.Step("trigger again");
            foreach (var s in scene.Trigger(t))
                yield return s;
            yield return t.WaitTicks(120);
            t.Check("the scene plays only once", Game1.CurrentEvent?.id != scene.EventId, t.State());
        }
    }

    // ---- every cutscene, in the game ----

    private static IEnumerable<object?> CutscenesLoad(IPlayTest t)
    {
        foreach (var c in CutsceneCatalog.All)
        {
            t.Step(c.Title);
            string script = c.Build(Translate);
            var parsed = EventScript.Parse(script);
            t.Check($"{c.Id}: the place {c.Location} exists", Game1.getLocationFromName(c.Location) != null);
            Event? ev = null;
            try
            {
                ev = new Event(script, null, c.EventId);
            }
            catch (Exception e)
            {
                t.Check($"{c.Id}: the game reads the script", false, e.Message);
            }
            if (ev != null)
                t.Check($"{c.Id}: the game reads the script", ev.eventCommands.Length == parsed.Commands.Count + 3, $"{ev.eventCommands.Length} parts");

            foreach (var cmd in parsed.Commands)
            {
                switch (cmd.Name.ToLowerInvariant())
                {
                    case "playsound":
                        t.Check($"{c.Id}: sound {cmd.Arg(0)} is one of the game's (command {cmd.Index})", Game1.soundBank.Exists(cmd.Arg(0)));
                        break;
                    case "playmusic":
                        t.Check($"{c.Id}: music {cmd.Arg(0)} is one of the game's (command {cmd.Index})", cmd.Arg(0) is "none" or "silence" || Game1.soundBank.Exists(cmd.Arg(0)));
                        break;
                    case "addtemporaryactor":
                        t.Check($"{c.Id}: actor sprite {cmd.Arg(0)} loads (command {cmd.Index})", TryLoad("Characters/" + cmd.Arg(0)), "Characters/" + cmd.Arg(0));
                        break;
                }
            }
            foreach (var a in parsed.Actors.Where(a => a.Name != "farmer"))
                t.Check($"{c.Id}: villager {a.Name} exists", Game1.getCharacterFromName(a.Name) != null);
            if (parsed.Music is not ("none" or "continue" or ""))
                t.Check($"{c.Id}: music {parsed.Music} is one of the game's", Game1.soundBank.Exists(parsed.Music));
            yield return t.WaitTicks(1);
        }
    }

    private static IEnumerable<object?> Record(IPlayTest t, Cutscene c)
    {
        if (api.ApiVersion < 4)
        {
            t.Skip("needs Mod Master's story API (test API version 4)");
            yield break;
        }
        t.KeepProgress();
        var parsed = EventScript.Parse(c.Build(Translate));
        var start = parsed.Actors.FirstOrDefault(a => a.Name == "farmer");
        t.Step($"go to {c.Location}");
        Game1.warpFarmer(c.Location, start?.X ?? 0, start?.Y ?? 0, start?.Facing ?? 2);
        yield return t.WaitUntil(() => Game1.currentLocation?.Name == c.Location && !Game1.isWarping && Game1.fadeToBlackAlpha <= 0, "arrive at " + c.Location, 600);
        yield return t.WaitTicks(10);
        t.Step("play " + c.Title);
        Game1.currentLocation.startEvent(new Event(c.Build(Translate), null, c.EventId));
        int every = int.TryParse(t.Arg("every"), out int e) && e > 0 ? e : 6;
        yield return t.RecordEvent(c.Id, every);
        foreach (var s in t.PlayEvent(t.Arg("answers") ?? c.Answers, timeoutTicks: TimeoutFor(c)))
            yield return s;
    }

    private static IEnumerable<object?> MapExport(IPlayTest t)
    {
        if (api.ApiVersion < 4)
        {
            t.Skip("needs Mod Master's story API (test API version 4)");
            yield break;
        }
        var names = (t.Arg("locations") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Concat(CutsceneCatalog.All.Select(c => c.Location)).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (string name in names)
        {
            var loc = Game1.getLocationFromName(name);
            if (!t.Check($"{name} exists", loc != null))
                continue;
            string path = t.ExportLocation(loc!, name.ToLowerInvariant());
            t.Log($"{name}: {path} (copy it into the repo's cutscenes/maps/)");
            yield return t.WaitTicks(1);
        }
    }

    // ---- cutscene lab files ----

    /// <summary>Writes cutscenes/&lt;id&gt;.txt into the mod folder from the code (so they always match it).</summary>
    private static void WriteLabFiles(bool log)
    {
        try
        {
            string dir = Path.Combine(helper.DirectoryPath, "cutscenes");
            Directory.CreateDirectory(dir);
            string mods = Path.GetDirectoryName(helper.DirectoryPath) ?? "";
            foreach (var c in CutsceneCatalog.All)
            {
                string file = Path.Combine(dir, c.Id + ".txt");
                File.WriteAllText(file, CutsceneCatalog.LabFile(c, Translate));
                if (log)
                    monitor.Log($"{c.Title}: mm_cutscene {Path.GetRelativePath(mods, file).Replace('\\', '/')}", LogLevel.Info);
            }
            if (log)
                monitor.Log("Edit a file and save it to watch it again; copy what you keep into the scene's code (the files are rewritten each time the game starts).", LogLevel.Info);
        }
        catch (Exception e)
        {
            monitor.Log("Couldn't write the cutscene lab files: " + e.Message, log ? LogLevel.Warn : LogLevel.Trace);
        }
    }

    /// <summary>How long PlayEvent may take for a scene: three times its simulated length (recording and pictures slow
    /// the game down) plus a minute, and never under Mod Master's default minute.</summary>
    internal static int TimeoutFor(Cutscene c)
    {
        try
        {
            return Math.Max(3600, CutsceneSim.Run(c.Build(Translate), null, c.Answers, c.ExtraCommands).LengthTicks * 3 + 3600);
        }
        catch (Exception)
        {
            return 3600 * 3;
        }
    }

    internal static int TimeoutFor(string eventId) => CutsceneCatalog.All.FirstOrDefault(c => c.EventId == eventId) is { } c ? TimeoutFor(c) : 3600 * 3;

    internal static string Translate(string key) => helper.Translation.Get(key).ToString();

    private static bool TryLoad(string asset)
    {
        try
        {
            return Game1.content.Load<Texture2D>(asset) != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>How the story log says the last run of an event ended ("finished", "skipped"...), or "" if it isn't there.</summary>
    internal static string HowEnded(string storyLog, string eventId)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(storyLog);
            string how = "";
            foreach (var e in doc.RootElement.GetProperty("events").EnumerateArray())
                if (e.TryGetProperty("id", out var id) && id.GetString() == eventId && e.TryGetProperty("how", out var h))
                    how = h.GetString() ?? "";
            return how;
        }
        catch (Exception)
        {
            return "";
        }
    }

    private static string Shorten(string s) => s.Length > 600 ? s[..600] + "..." : s;
}
