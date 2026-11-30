namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>
/// A key moment of a cutscene to photograph and review against the script.
/// <paramref name="At"/> says when: "start", "end", "cmd:12" (that command index), or text the command contains
/// ("emote Werewolf 16"; "a|b" for either); text is matched in order, after the previous keyframe. The picture is taken once the command
/// has started and <paramref name="DelayMs"/> have passed; for a line, once its box has typed out.
/// <paramref name="Look"/> is what a reviewer should see ("the werewolf hunched at the fence, the farmer at the left").
/// <paramref name="Checks"/> are checked by the game at that moment (see <see cref="KeyframeChecks"/>).
/// </summary>
public sealed record Keyframe(string Name, string At, string Look, IReadOnlyList<string>? Checks = null, int DelayMs = 0);

/// <summary>What a whole scene must look like (checked at every keyframe), and its key moments. With no keyframes
/// listed, they're made from the script: the start, every line, emote and fade, and the end.</summary>
public sealed record SceneLook(IReadOnlyList<string> Checks, string Look, IReadOnlyList<Keyframe>? Keyframes = null);

/// <summary>A keyframe tied to the command it waits for.</summary>
public sealed record PlannedKeyframe(int Order, string Name, int Command, string CommandText, string Look, IReadOnlyList<string> Checks, int DelayMs, int SimTick, string Line);

/// <summary>
/// The checks a keyframe can ask the game for. Each is one short line:
/// <list type="bullet">
/// <item>"night" / "day": dark out (the game's isDarkOut for the place) or not, and the picture's brightness agrees.</item>
/// <item>"outfit &lt;npc&gt; default": the villager wears their normal sprite or one of the mod's pose sheets for them (Mods/afterian.StardewAlchemy/&lt;npc&gt;-...), not a seasonal or festival outfit or a hat.</item>
/// <item>"at &lt;actor&gt; &lt;x&gt; &lt;y&gt;": the actor stands on that tile (farmer included).</item>
/// <item>"facing &lt;actor&gt; &lt;0-3&gt;": up, right, down, left.</item>
/// <item>"visible &lt;actor&gt;" / "hidden &lt;actor&gt;": in the scene and drawn, or not.</item>
/// <item>"line &lt;text&gt;": the dialogue on screen contains the text.</item>
/// <item>"place &lt;location&gt;": the event is in that location.</item>
/// </list>
/// </summary>
public static class KeyframeChecks
{
    public static readonly string[] Kinds = { "night", "day", "outfit", "at", "facing", "visible", "hidden", "line", "place" };

    /// <summary>Why a check line can't be read, or null if it's fine.</summary>
    public static string? Problem(string check)
    {
        var p = check.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length == 0 || !Kinds.Contains(p[0]))
            return $"\"{check}\" isn't a keyframe check (use one of: {string.Join(", ", Kinds)})";
        var args = p.Length > 1 ? p[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
        return p[0] switch
        {
            "night" or "day" => args.Length == 0 ? null : $"\"{check}\": {p[0]} takes nothing after it",
            "outfit" => args.Length == 2 && args[1] == "default" ? null : $"\"{check}\": write outfit <npc> default",
            "at" => args.Length == 3 && int.TryParse(args[1], out _) && int.TryParse(args[2], out _) ? null : $"\"{check}\": write at <actor> <x> <y>",
            "facing" => args.Length == 2 && int.TryParse(args[1], out int f) && f is >= 0 and <= 3 ? null : $"\"{check}\": write facing <actor> <0-3>",
            "visible" or "hidden" or "place" => args.Length == 1 ? null : $"\"{check}\": write {p[0]} <name>",
            "line" => args.Length > 0 ? null : $"\"{check}\": write line <text>",
            _ => null,
        };
    }
}

/// <summary>Every scene's look and key moments. Scenes not listed get the automatic keyframes and no scene checks.</summary>
public static class Keyframes
{
    /// <summary>At most this many automatic keyframes a scene (spread evenly when there are more beats).</summary>
    public const int MaxAuto = 24;

    public static readonly IReadOnlyDictionary<string, SceneLook> Scenes = new Dictionary<string, SceneLook>
    {
        ["bus-stop"] = new(new string[0], "The bus stop path from the farm, the shelter above it. The werewolf stand-in art.", new[]
        {
            new Keyframe("arrive", "start", "The farmer at the farm entrance on the left; the werewolf hunched far right, gnawing.", new[] { "visible Werewolf" }),
            new Keyframe("farmer stops", "emote farmer 8", "The farmer has stopped mid-path with a ? over their head; the werewolf still hunched.", new[] { "at farmer 20 23", "at Werewolf 29 23" }, 300),
            new Keyframe("werewolf sees you", "emote Werewolf 16", "The werewolf startled, facing the farmer, ! over it.", new[] { "at Werewolf 29 23" }, 300),
            new Keyframe("werewolf runs", "werewolf-lope|move Werewolf", "The werewolf running right toward town, the farmer watching.", null, 500),
            new Keyframe("what was that", "message", "Only the farmer on the path; the thought box reads ...What was THAT?", new[] { "line What was THAT" }),
        }),
        ["abigail-room"] = new(new[] { "outfit Abigail default", "place SeedShop" }, "Abigail's bedroom in Pierre's house, curtains drawn, dim. Abigail in her normal clothes (no hat)."),
        ["stakeout"] = new(new[] { "night", "outfit Abigail default" }, "Behind Marnie's coop at night (dark, lamp-lit). Abigail crouched beside the farmer, in her normal clothes (no hat)."),
    };

    public static SceneLook For(string sceneId) => Scenes.TryGetValue(sceneId, out var look) ? look : new SceneLook(new string[0], "");

    /// <summary>The keyframes of a scene, tied to commands: the listed ones, or automatic ones from the simulation.</summary>
    public static List<PlannedKeyframe> Plan(Cutscene scene, SimResult sim)
    {
        var look = For(scene.Id);
        var commands = sim.Script.Commands;
        var plan = new List<PlannedKeyframe>();
        string LineAt(int tick) => sim.Beats.LastOrDefault(b => b.Kind is "speak" or "message" or "question" && b.Tick <= tick + 1)?.Text ?? "";
        int TickOf(int index) => sim.CommandTicks.TryGetValue(index, out int t) ? t : -1;

        if (look.Keyframes is { Count: > 0 } listed)
        {
            int from = 0;
            foreach (var k in listed)
            {
                EventCommand? cmd = k.At switch
                {
                    "start" => commands.FirstOrDefault(),
                    "end" => commands.LastOrDefault(c => c.Name == "end") ?? commands.LastOrDefault(),
                    _ when k.At.StartsWith("cmd:") && int.TryParse(k.At[4..], out int i) => commands.FirstOrDefault(c => c.Index == i),
                    _ => commands.Skip(from).FirstOrDefault(c => k.At.Split('|').Any(a => c.Text.Contains(a.Trim(), StringComparison.OrdinalIgnoreCase))),
                };
                if (cmd == null)
                {
                    plan.Add(new PlannedKeyframe(plan.Count + 1, k.Name, -1, "", k.Look, Merge(look.Checks, k.Checks), k.DelayMs, -1, ""));
                    continue;
                }
                from = commands.ToList().IndexOf(cmd) + 1;
                int tick = TickOf(cmd.Index);
                plan.Add(new PlannedKeyframe(plan.Count + 1, k.Name, cmd.Index, cmd.Text, k.Look, Merge(look.Checks, k.Checks), k.DelayMs, tick, LineAt(tick + CutsceneSim.Ms(k.DelayMs))));
            }
            return plan;
        }

        // Automatic: the start, each line (its first page), emote, jump and fade, and the end.
        var picks = new List<(int Command, string Text, string What, int Tick)>();
        var first = commands.FirstOrDefault();
        if (first != null)
            picks.Add((first.Index, first.Text, "start", 0));
        foreach (var b in sim.Beats.Where(b => b.Kind is "speak" or "message" or "question" or "emote" or "jump" or "fade"))
        {
            if (picks.Any(p => p.Command == b.Command && p.What != "start" && b.Kind is "speak" or "message" or "question"))
                continue; // one picture for a line's first page (and one per answer branch line)
            var cmd = commands.FirstOrDefault(c => c.Index == b.Command);
            // A question's branch lines share its command, and the game shows the choices then: name it for that.
            string what = cmd?.Name is "quickQuestion" or "question"
                ? "question: " + Short(string.Join(" / ", CutsceneSim.Unescape(cmd.Text[cmd.Name.Length..]).Split("(break)")[0].Split('#').Skip(1)))
                : $"{b.Kind} {(b.Actor.Length > 0 ? b.Actor + " " : "")}{Short(b.Text)}";
            picks.Add((b.Command, cmd?.Text ?? "", what, b.Tick));
        }
        var end = commands.LastOrDefault(c => c.Name == "end");
        if (end != null)
            picks.Add((end.Index, end.Text, "end", TickOf(end.Index)));
        if (picks.Count > MaxAuto)
        {
            var keep = new List<(int, string, string, int)>();
            for (int i = 0; i < MaxAuto; i++)
                keep.Add(picks[(int)Math.Round(i * (picks.Count - 1) / (double)(MaxAuto - 1))]);
            picks = keep.Distinct().ToList();
        }
        foreach (var p in picks)
            plan.Add(new PlannedKeyframe(plan.Count + 1, p.What, p.Command, p.Text, look.Look, look.Checks.ToList(), p.What == "start" ? 300 : 0, p.Tick, LineAt(p.Tick)));
        return plan;
    }

    /// <summary>Every check line in the table that can't be read (the Core tests fail on any).</summary>
    public static IEnumerable<string> Problems() =>
        Scenes.SelectMany(s => s.Value.Checks.Concat(s.Value.Keyframes?.SelectMany(k => k.Checks ?? Array.Empty<string>()) ?? Array.Empty<string>())
            .Select(KeyframeChecks.Problem).Where(p => p != null).Select(p => $"{s.Key}: {p}"))!;

    /// <summary>A command as compared between the script and the game: its arguments, quotes and spacing ignored.</summary>
    public static string Normalize(string command) => string.Join("|", EventScript.Split(CutsceneSim.Unescape(command.Trim())));

    private static List<string> Merge(IEnumerable<string> a, IEnumerable<string>? b) => a.Concat(b ?? Array.Empty<string>()).Distinct().ToList();

    private static string Short(string s) => s.Length > 40 ? s[..40] + "..." : s;
}
