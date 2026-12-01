using System.Text;
using System.Text.Json;
using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Story.Cutscenes;
using StardewValley;
using StardewValley.Menus;

namespace StardewAlchemy.Testing;

/// <summary>
/// Photographs a cutscene's key moments (<see cref="Keyframes"/>) while it plays in the game, checks each moment
/// (night or day, outfits, where actors stand, the line on screen) and writes a review sheet beside the pictures:
/// <c>files/alchemy_keyframes-&lt;id&gt;/keyframes.html</c> (pictures with the script beat, what should be seen and the
/// checks), <c>keyframes.json</c> and <c>review.md</c> (a checklist a reviewer fills in while looking at each picture).
/// A scene with a <see cref="SceneTest"/> is set up and triggered the way that test does, so it plays at its real
/// time of day; others are started where they happen.
/// </summary>
internal static class KeyframeShots
{
    public const int PictureWidth = 960;

    private sealed class Shot
    {
        public PlannedKeyframe Plan = null!;
        public bool Taken;
        public string File = "", FullPath = "", WholeFile = "";
        public int Tick, Command = -1;
        public string CommandText = "", Line = "", Location = "";
        public int Time;
        public bool DarkOut;
        public double Brightness;
        public readonly List<(string Check, bool Passed, string Detail)> Checks = new();
        public readonly List<string> Actors = new();
    }

    public static IEnumerable<object?> Run(IPlayTest t, Cutscene scene)
    {
        if (StoryTestKit.Api.ApiVersion < 4)
        {
            t.Skip("needs Mod Master's story API (test API version 4)");
            yield break;
        }
        t.KeepProgress();
        // A scene that ends the day (the victory) would save the game, which closes a play-test run: end it plainly.
        string script = scene.Build(StoryTestKit.Translate).Replace("/end newDay", "/end");
        var plan = Keyframes.Plan(scene, CutsceneSim.Run(script, null, scene.Answers, scene.ExtraCommands));
        foreach (var k in plan.Where(k => k.Command < 0))
            t.Check($"keyframe {k.Order} {k.Name}: its command is in the script", false, "nothing in the script matches it; fix Keyframes.cs");

        // Get to the scene: as its play test does (real time of day), or straight to its place.
        var test = StoryScenes.All.FirstOrDefault(s => s.Id == scene.Id);
        if (test != null)
        {
            if (test.LaunchedOnly && !t.Launched)
            {
                t.Skip("this scene's setup changes the date or clock, so it only runs in a launched session");
                yield break;
            }
            t.Step("prepare as scene-" + scene.Id);
            test.Prepare(t);
            yield return t.WaitTicks(2);
            foreach (var s in test.Trigger(t))
                yield return s;
        }
        else
        {
            // Scenes the story plays on a full night (the den, the falls, the epilogue): at night, in clear weather.
            // No scene sets weather of its own, so photograph in clear weather rather than the save's.
            t.SetWeather("Sun");
            if (NightScenes.Contains(scene.Id) && t.Launched)
            {
                foreach (var s in t.SetClock(2200))
                    yield return s;
            }
            // Entering the den starts the confrontation (and the fight) until the wolf is beaten; for the later den
            // scenes, step in as if it already was (KeepProgress puts the flag back).
            if (scene.Location == Core.Story.HollowWolf.DenLocation && scene.Id != "confront" && !Game1.player.mailReceived.Contains(Core.Story.HollowIds.Victory))
                Game1.player.mailReceived.Add(Core.Story.HollowIds.Victory);
            var start = EventScript.Parse(script).Actors.FirstOrDefault(a => a.Name == "farmer");
            Game1.warpFarmer(scene.Location, start?.X ?? 0, start?.Y ?? 0, start?.Facing ?? 2);
            yield return t.WaitUntil(() => Game1.currentLocation?.Name == scene.Location && !Game1.isWarping && Game1.fadeToBlackAlpha <= 0, "arrive at " + scene.Location, 600);
            yield return t.WaitTicks(10);
            Game1.currentLocation.startEvent(new Event(script, null, scene.EventId));
        }
        yield return t.WaitUntil(() => Game1.CurrentEvent?.id == scene.EventId, $"the scene {scene.EventId} starts", 600);

        var shots = plan.Where(k => k.Command >= 0).Select(k => new Shot { Plan = k }).ToList();
        int next = 0, seen = 0, armedAt = -1;
        var playing = t.PlayEvent(t.Arg("answers") ?? scene.Answers, timeoutTicks: StoryTestKit.TimeoutFor(scene)).GetEnumerator();
        while (true)
        {
            // Arm the next keyframe when its command is reached (also when the game passed it within one tick).
            var ev = Game1.CurrentEvent;
            if (ev != null && ev.id == scene.EventId && next < shots.Count && armedAt < 0)
            {
                int now = ev.CurrentCommand;
                var want = shots[next].Plan;
                bool first = want.Command == 3; // the script's first command (parts 0-2 are music, camera, actors)
                int i = seen;
                for (; i <= now && i < ev.eventCommands.Length; i++)
                {
                    if ((first && i >= 3) || Keyframes.Normalize(ev.eventCommands[i]) == Keyframes.Normalize(want.CommandText))
                    {
                        armedAt = Game1.ticks;
                        shots[next].Command = i;
                        shots[next].CommandText = ev.eventCommands[i];
                        break;
                    }
                }
                seen = armedAt >= 0 ? i + 1 : now;
            }

            // Take it once the delay has passed and any line has typed out.
            if (armedAt >= 0 && Game1.ticks - armedAt >= Ms(shots[next].Plan.DelayMs) && Ready(shots[next], Game1.ticks - armedAt))
            {
                var shot = shots[next];
                string name = $"k{shot.Plan.Order:00}-{Slug(shot.Plan.Name)}";
                var closeUp = CloseUpArea(t);
                yield return t.Capture(name);
                Describe(t, scene, shot, t.Captured(name), name, closeUp);
                WriteSheets(t, scene, shots); // after every picture, so a scene that stops halfway still has its sheet
                next++;
                armedAt = -1;
                continue;
            }

            if (!playing.MoveNext())
                break;
            yield return playing.Current;
        }

        foreach (var missed in shots.Where(s => !s.Taken))
            t.Check($"keyframe {missed.Plan.Order} {missed.Plan.Name}: photographed", false, $"the scene ended before \"{missed.Plan.CommandText}\" was reached");
        WriteSheets(t, scene, shots);
        // The confrontation starts the real fight when it ends; leave the den quiet for the next scene.
        if (Story.HollowWolfFight.Active)
            Story.HollowWolfFight.Stop(Game1.getLocationFromName(Core.Story.HollowWolf.DenLocation));
    }

    private static readonly HashSet<string> NightScenes = new() { "den-entrance", "confront", "victory", "epilogue" };

    /// <summary>Most a keyframe waits for its line to show or a fade to clear (6 s), so a scene never stalls on it.</summary>
    private const int MaxWaitTicks = 360;

    /// <summary>Ready to photograph: a line's box is up and typed out, and the screen isn't fading (unless the moment is
    /// the fade itself), or it has waited long enough.</summary>
    private static bool Ready(Shot shot, int waited)
    {
        if (waited >= MaxWaitTicks)
            return true;
        string name = EventScript.Split(shot.CommandText).FirstOrDefault()?.ToLowerInvariant() ?? "";
        bool fadeMoment = name is "fade" or "globalfade" or "globalfadetoclear" || shot.Plan.Name.StartsWith("fade");
        if (!fadeMoment && (Game1.globalFade || Game1.fadeToBlackAlpha > 0.05f))
            return false;
        if (name is "speak" or "message" or "question" or "quickquestion" or "splitspeak" && Game1.activeClickableMenu is not DialogueBox)
            return false;
        return LineReady();
    }

    /// <summary>The window area a 1280x720 screen would show around the actors (20 x 12 tiles), for the close-up picture:
    /// on a big monitor the game shows the whole map, so the full picture alone makes everyone tiny.</summary>
    private static Rectangle CloseUpArea(IPlayTest t)
    {
        var points = new List<Vector2> { Game1.player.Tile };
        if (Game1.CurrentEvent != null)
            points.AddRange(Game1.CurrentEvent.actors.Where(a => !a.IsInvisible && a.Tile.X >= 0 && a.Tile.Y >= 0).Select(a => a.Tile)); // not ones warped away (-99, -99)
        var mid = new Vector2(points.Average(p => p.X), points.Average(p => p.Y));
        return t.ScreenArea(new Vector2(MathF.Round(mid.X - 10), MathF.Round(mid.Y - 6)), 20, 12);
    }

    private static bool LineReady()
    {
        if (Game1.activeClickableMenu is not DialogueBox box)
            return true;
        string text = box.getCurrentString() ?? "";
        return !box.transitioning && box.characterIndexInDialogue >= text.Length;
    }

    private static void Describe(IPlayTest t, Cutscene scene, Shot shot, IRenderImage? frame, string name, Rectangle closeUp)
    {
        shot.Taken = true;
        shot.Tick = Game1.ticks;
        shot.Time = Game1.timeOfDay;
        shot.Location = Game1.currentLocation?.Name ?? "";
        shot.DarkOut = Game1.currentLocation != null && Game1.isDarkOut(Game1.currentLocation);
        shot.Line = Game1.activeClickableMenu is DialogueBox box ? box.getCurrentString() ?? "" : "";
        if (frame != null)
        {
            // The close-up (what a 1280x720 screen shows around the actors) is the review picture and its brightness
            // is the light check; the whole window (with the dialogue box) is kept beside it.
            var area = Rectangle.Intersect(closeUp, new Rectangle(0, 0, frame.Width, frame.Height));
            var close = area.Width >= 64 && area.Height >= 64 && (area.Width < frame.Width || area.Height < frame.Height) ? frame.Crop(area) : frame;
            var avg = close.Average();
            shot.Brightness = (0.299 * avg.R + 0.587 * avg.G + 0.114 * avg.B) / 255.0;
            shot.FullPath = Scaled(close).Save(name);
            shot.File = Path.GetFileName(shot.FullPath);
            shot.WholeFile = close == frame ? "" : Path.GetFileName(Scaled(frame).Save(name + "-whole"));
        }
        var ev = Game1.CurrentEvent;
        if (ev != null)
        {
            shot.Actors.Add($"farmer at {Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} facing {Game1.player.FacingDirection}");
            foreach (var a in ev.actors)
                shot.Actors.Add($"{a.Name} at {a.TilePoint.X},{a.TilePoint.Y} facing {a.FacingDirection}, frame {a.Sprite.CurrentFrame}, sprite {a.Sprite.textureName.Value}{(string.IsNullOrEmpty(a.LastAppearanceId) ? "" : ", outfit " + a.LastAppearanceId)}{(a.IsInvisible ? ", hidden" : "")}");
        }
        foreach (string check in shot.Plan.Checks)
        {
            var (passed, detail) = Evaluate(check, shot);
            shot.Checks.Add((check, passed, detail));
            t.Check($"{scene.Id} keyframe {shot.Plan.Order} {shot.Plan.Name}: {check}", passed, detail);
        }
    }

    private static (bool, string) Evaluate(string check, Shot shot)
    {
        if (KeyframeChecks.Problem(check) is { } bad)
            return (false, bad);
        var p = check.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string Rest() => check[(p[0].Length + 1)..].Trim();
        switch (p[0])
        {
            case "night":
                return (shot.DarkOut && shot.Brightness < 0.22, $"dark out {shot.DarkOut} at {shot.Time}, picture brightness {shot.Brightness:0.00} (night is under 0.22)");
            case "day":
                return (!shot.DarkOut && shot.Brightness > 0.3, $"dark out {shot.DarkOut} at {shot.Time}, picture brightness {shot.Brightness:0.00} (day is over 0.30)");
            case "place":
                return (shot.Location == p[1], "in " + shot.Location);
            case "line":
                return (shot.Line.Contains(Rest(), StringComparison.OrdinalIgnoreCase), $"on screen: \"{shot.Line}\"");
        }
        Character? actor = p[1] == "farmer" ? Game1.player : Game1.CurrentEvent?.getActorByName(p[1]) ?? Game1.getCharacterFromName(p[1]);
        if (actor == null)
            return (p[0] == "hidden", $"{p[1]} isn't in the scene");
        switch (p[0])
        {
            case "at":
                return (actor.TilePoint.X == int.Parse(p[2]) && actor.TilePoint.Y == int.Parse(p[3]), $"{p[1]} at {actor.TilePoint.X},{actor.TilePoint.Y}");
            case "facing":
                return (actor.FacingDirection == int.Parse(p[2]), $"{p[1]} facing {actor.FacingDirection}");
            case "visible":
                return (!Hidden(actor), Hidden(actor) ? "hidden" : "drawn");
            case "hidden":
                return (Hidden(actor), Hidden(actor) ? "hidden" : "drawn");
            case "outfit":
                if (actor is not NPC npc)
                    return (false, p[1] + " isn't a villager");
                string texture = npc.Sprite.textureName.Value ?? "";
                // Its own sprite, or one of the mod's story pose sheets for that villager (Mods/<mod>/<name>-..., such as
                // abigail-story-poses); anything else (a seasonal outfit, a hat) is a costume bug.
                string tex = texture.Replace((char)92, '/');
                bool own = tex.Equals("Characters/" + npc.Name, StringComparison.OrdinalIgnoreCase)
                    || tex.StartsWith($"Mods/{StardewAlchemy.Core.BuildInfo.UniqueId}/{npc.Name}-", StringComparison.OrdinalIgnoreCase);
                bool plain = string.IsNullOrEmpty(npc.LastAppearanceId) && own;
                return (plain, $"sprite {texture}, outfit {(string.IsNullOrEmpty(npc.LastAppearanceId) ? "(none)" : npc.LastAppearanceId)}");
        }
        return (false, "not checked");
    }

    private static void WriteSheets(IPlayTest t, Cutscene scene, List<Shot> shots)
    {
        var taken = shots.Where(s => s.Taken && s.File.Length > 0).ToList();
        if (taken.Count == 0)
            return;
        // The pictures' folder: where Save put them (files/<scenario>/).
        string? folder = Path.GetDirectoryName(taken[0].FullPath);
        if (string.IsNullOrEmpty(folder))
            return;

        var look = Keyframes.For(scene.Id);
        var json = new
        {
            scene = scene.Id,
            title = scene.Title,
            eventId = scene.EventId,
            look = look.Look,
            keyframes = shots.Select(s => new
            {
                order = s.Plan.Order, name = s.Plan.Name, taken = s.Taken, file = s.File, whole = s.WholeFile, look = s.Plan.Look, command = s.Command, commandText = s.CommandText,
                plannedLine = s.Plan.Line, line = s.Line, time = s.Time, location = s.Location, darkOut = s.DarkOut, brightness = Math.Round(s.Brightness, 3),
                actors = s.Actors, checks = s.Checks.Select(c => new { check = c.Check, passed = c.Passed, detail = c.Detail }),
            }),
        };
        File.WriteAllText(Path.Combine(folder, "keyframes.json"), JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }));

        var md = new StringBuilder();
        md.AppendLine($"# Keyframe review: {scene.Title}").AppendLine();
        md.AppendLine($"Event `{scene.EventId}`. Scene look: {(look.Look.Length > 0 ? look.Look : "(none written)")}").AppendLine();
        md.AppendLine("For each picture: open it, compare it with the beat and what should be seen, then tick or write what's wrong.").AppendLine();
        foreach (var s in shots)
        {
            md.AppendLine($"## {s.Plan.Order}. {s.Plan.Name}").AppendLine();
            md.AppendLine(s.Taken ? $"- Picture: `{s.File}`{(s.WholeFile.Length > 0 ? $" (whole window with the dialogue box: `{s.WholeFile}`)" : "")}" : "- Picture: **not taken** (the scene ended first)");
            md.AppendLine($"- Beat: command {s.Command} `{s.CommandText.Replace("`", "'")}`");
            if (s.Line.Length > 0)
                md.AppendLine($"- On screen: \"{s.Line}\"");
            md.AppendLine($"- Should see: {(s.Plan.Look.Length > 0 ? s.Plan.Look : "(nothing written: judge against the script)")}");
            md.AppendLine($"- Light: {(s.DarkOut ? "dark out" : "daylight")} at {s.Time}, brightness {s.Brightness:0.00}");
            foreach (var c in s.Checks)
                md.AppendLine($"- Check `{c.Check}`: {(c.Passed ? "pass" : "**FAIL**")} ({c.Detail})");
            foreach (var a in s.Actors)
                md.AppendLine($"- {a}");
            md.AppendLine("- [ ] Blocking right   - [ ] Light right   - [ ] Costumes right   - [ ] Beat lands")
              .AppendLine("- Notes: ").AppendLine();
        }
        File.WriteAllText(Path.Combine(folder, "review.md"), md.ToString());

        var html = new StringBuilder();
        html.Append("<!doctype html><html lang=en><head><meta charset=utf-8><meta name=viewport content=\"width=device-width,initial-scale=1\"><title>")
            .Append(Esc(scene.Title)).Append(" keyframes</title><style>body{margin:0;background:#17161a;color:#ecebef;font:14px/1.45 system-ui,sans-serif}main{max-width:1000px;margin:0 auto;padding:16px}")
            .Append("figure{margin:0 0 22px;background:#211f25;border:1px solid #38353e;border-radius:8px;overflow:hidden}img{display:block;width:100%;height:auto}figcaption{padding:10px 12px}")
            .Append(".ok{color:#81c784}.bad{color:#ff8a80}code{font-size:12px;color:#c9c3ff}.m{color:#a3a1aa;font-size:12.5px}</style></head><body><main>")
            .Append($"<h1>{Esc(scene.Title)}: keyframes</h1><p class=m>Event {Esc(scene.EventId)}. {Esc(look.Look)}</p>");
        foreach (var s in shots)
        {
            html.Append("<figure>");
            if (s.Taken && s.File.Length > 0)
                html.Append($"<img src=\"{Esc(s.File)}\" alt=\"{Esc(s.Plan.Name)}\">{(s.WholeFile.Length > 0 ? $"<img src=\"{Esc(s.WholeFile)}\" alt=\"whole window\">" : "")}");
            html.Append($"<figcaption><b>{s.Plan.Order}. {Esc(s.Plan.Name)}</b> <span class=m>command {s.Command} at {s.Time}, {(s.DarkOut ? "dark out" : "daylight")}, brightness {s.Brightness:0.00}</span><br><code>{Esc(s.CommandText)}</code>");
            if (s.Line.Length > 0)
                html.Append($"<br>&ldquo;{Esc(s.Line)}&rdquo;");
            if (s.Plan.Look.Length > 0)
                html.Append($"<br><span class=m>Should see:</span> {Esc(s.Plan.Look)}");
            foreach (var c in s.Checks)
                html.Append($"<br><span class={(c.Passed ? "ok" : "bad")}>{(c.Passed ? "pass" : "FAIL")}</span> {Esc(c.Check)} <span class=m>({Esc(c.Detail)})</span>");
            html.Append($"<br><span class=m>{Esc(string.Join(" · ", s.Actors))}</span></figcaption></figure>");
        }
        html.Append("</main></body></html>");
        File.WriteAllText(Path.Combine(folder, "keyframes.html"), html.ToString());
        Keep(folder, scene, taken);
    }

    /// <summary>A copy that the next play-test run doesn't wipe: %LOCALAPPDATA%\StardewAlchemy\keyframes\&lt;scene&gt;\ (on
    /// the PC that's where a reviewer reads them). Emptied when a new run of the scene takes its first picture.</summary>
    private static void Keep(string folder, Cutscene scene, List<Shot> taken)
    {
        try
        {
            string keep = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StardewAlchemy", "keyframes", scene.Id);
            if (taken.Count == 1 && Directory.Exists(keep))
                Directory.Delete(keep, recursive: true);
            Directory.CreateDirectory(keep);
            foreach (string f in taken.SelectMany(s => new[] { s.FullPath, s.WholeFile.Length > 0 ? Path.Combine(folder, s.WholeFile) : "" }).Where(f => f.Length > 0).Append(Path.Combine(folder, "keyframes.html")).Append(Path.Combine(folder, "review.md")).Append(Path.Combine(folder, "keyframes.json")))
                if (File.Exists(f))
                    File.Copy(f, Path.Combine(keep, Path.GetFileName(f)), overwrite: true);
        }
        catch (Exception)
        {
            // The run's own files are still there.
        }
    }

    private static IRenderImage Scaled(IRenderImage img) =>
        img.Width > PictureWidth ? img.Resize(PictureWidth, Math.Max(1, img.Height * PictureWidth / img.Width)) : img;

    private static bool Hidden(Character c) => c is NPC npc && npc.IsInvisible;

    private static int Ms(int ms) => (int)Math.Round(ms * 60 / 1000.0);

    private static string Slug(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
            sb.Append(char.IsLetterOrDigit(c) ? c : '-');
        string slug = sb.ToString().Trim('-');
        while (slug.Contains("--"))
            slug = slug.Replace("--", "-");
        return slug.Length > 30 ? slug[..30] : slug;
    }

    private static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s ?? "");
}
