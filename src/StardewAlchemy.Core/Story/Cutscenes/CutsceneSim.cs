using System.Text.RegularExpressions;

namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>Where an actor is at a moment of the scene. Positions are in tiles (fractions while walking).</summary>
public sealed record ActorKey(int Tick, double X, double Y, int Facing, int Frame, IReadOnlyList<int>? Anim, int AnimMs, bool Visible, string Pose = "");

/// <summary>A temporary sprite (temporaryAnimatedSprite): its sheet, where it starts (tiles) and how far it moves a
/// tick (tiles), from Tick to EndTick.</summary>
public sealed record SpriteKey(int Tick, int EndTick, string Sheet, double X, double Y, double Dx, double Dy, int Command);

/// <summary>Something that happens in the scene: a line, an emote, a sound, a fade, a flag set... from Tick to EndTick.</summary>
public sealed record Beat(int Tick, int EndTick, string Kind, string Actor, string Text, int Command);

/// <summary>Where the camera centres, in tiles.</summary>
public sealed record CameraKey(int Tick, double X, double Y);

/// <summary>A problem the simulation found. Severity: error (the scene is wrong), warning (probably wrong), note (not previewed).</summary>
public sealed record SimIssue(string Severity, int Command, string Text)
{
    public override string ToString() => $"{Severity} at command {Command}: {Text}";
}

/// <summary>The simulated scene: every actor's path, the beats, the camera and the problems found.</summary>
public sealed class SimResult
{
    public EventScript Script { get; init; } = null!;
    public MapGrid? Map { get; init; }
    public IReadOnlyDictionary<string, IReadOnlyList<ActorKey>> Actors { get; init; } = null!;
    public IReadOnlyList<Beat> Beats { get; init; } = null!;
    public IReadOnlyList<CameraKey> Camera { get; init; } = null!;
    public IReadOnlyList<SpriteKey> Sprites { get; init; } = Array.Empty<SpriteKey>();
    public IReadOnlyList<SimIssue> Issues { get; init; } = null!;

    /// <summary>The scene's length in ticks (60 a second), reading each line at a comfortable pace.</summary>
    public int LengthTicks { get; init; }

    /// <summary>The tick each command started at (by command index).</summary>
    public IReadOnlyDictionary<int, int> CommandTicks { get; init; } = null!;

    public bool Skippable { get; init; }

    public IEnumerable<SimIssue> Errors => Issues.Where(i => i.Severity == "error");

    public double Seconds => LengthTicks / 60.0;
}

/// <summary>
/// Plays an event script without the game, closely enough to preview and check it: who walks where and when, what is
/// said, emotes, sounds, fades and the flags and items the scene hands out. Timing is approximate (walking speed,
/// emote and reading times are the constants below, matched to the game's); the in-game recording (Mod Master's
/// RecordEvent) is the exact check.
/// </summary>
public static class CutsceneSim
{
    /// <summary>Default walking speed in events, pixels a tick (the game's Character.speed default).</summary>
    public const int DefaultSpeed = 2;
    public const int TilePixels = 64;
    public const int EmoteTicks = 45;
    public const int JumpTicks = 30;
    public const int FadeTicks = 60;

    /// <summary>Every event command the game itself knows (Stardew Valley 1.6, Event.DefaultCommands), lower case.</summary>
    public static readonly HashSet<string> GameCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "catQuestion", "ambientLight", "bgColor", "elliottBookTalk", "removeItem", "friendship", "setRunning", "extendSourceRect",
        "waitForOtherPlayers", "requestMovieEnd", "restoreStashedItem", "advancedMove", "stopRunning", "eyes", "addMailReceived",
        "addWorldState", "fade", "changeMapTile", "changeSprite", "waitForAllStationary", "proceedPosition", "changePortrait",
        "changeYSourceRectOffset", "changeName", "translateName", "replaceWithClone", "playFramesAhead", "showKissFrame",
        "addTemporaryActor", "changeToTemporaryMap", "positionOffset", "question", "quickQuestion", "drawOffset", "hideShadow",
        "animateHeight", "jump", "farmerEat", "spriteText", "ignoreCollisions", "screenFlash", "grandpaCandles",
        "grandpaEvaluation", "grandpaEvaluation2", "loadActors", "playerControl", "removeSprite", "viewport", "broadcastEvent",
        "addConversationTopic", "dump", "eventSeen", "questionAnswered", "gainSkill", "moveToSoup", "ignoreEventTileOffset",
        "move", "action", "speak", "beginSimultaneousCommand", "endSimultaneousCommand", "mineDeath", "hospitalDeath",
        "showItemsLost", "end", "locationSpecificCommand", "unskippable", "skippable", "setSkipActions", "emote", "stopMusic",
        "playPetSound", "playSound", "stopSound", "tossConcession", "pause", "precisePause", "resetVariable", "faceDirection",
        "warp", "warpFarmers", "speed", "stopAdvancedMoves", "doAction", "removeTile", "textAboveHead", "showFrame",
        "farmerAnimation", "ignoreMovementAnimation", "animate", "stopAnimation", "changeLocation", "halt", "message",
        "addCookingRecipe", "itemAboveHead", "addCraftingRecipe", "hostMail", "mail", "mailToday", "shake",
        "temporaryAnimatedSprite", "temporarySprite", "removeTemporarySprites", "null", "specificTemporarySprite", "playMusic",
        "makeInvisible", "addObject", "addBigProp", "addFloorProp", "addProp", "removeObject", "glow", "stopGlowing", "addQuest",
        "removeQuest", "addSpecialOrder", "removeSpecialOrder", "addItem", "awardFestivalPrize", "attachCharacterToTempSprite",
        "fork", "switchEvent", "globalFade", "globalFadeToClear", "cutscene", "waitForTempSprite", "cave", "updateMinigame",
        "startJittering", "money", "stopJittering", "addLantern", "rustyKey", "swimming", "stopSwimming", "tutorialMenu",
        "animalNaming", "splitSpeak",
    };

    /// <summary>Commands that hand out progress; shown as "flag" beats so a preview lists what the scene gives.</summary>
    private static readonly HashSet<string> ProgressCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "addMailReceived", "mail", "mailToday", "hostMail", "addItem", "removeItem", "addQuest", "removeQuest", "friendship",
        "addConversationTopic", "eventSeen", "questionAnswered", "money", "addCookingRecipe", "addCraftingRecipe",
        "addSpecialOrder", "removeSpecialOrder", "gainSkill", "addWorldState",
    };

    private sealed class Actor
    {
        public string Name = "";
        public double X, Y;
        public int Facing, Frame = -1, AnimMs, Speed = DefaultSpeed, BusyUntil;
        public List<int>? Anim;
        public bool Visible = true;
        public string Pose = "";
        public readonly List<ActorKey> Keys = new();

        public void Key(int tick) => Keys.Add(new ActorKey(tick, X, Y, Facing, Frame, Anim, AnimMs, Visible, Pose));
    }

    /// <summary>Plays the script. <paramref name="answers"/> picks choices as Mod Master's PlayEvent does ("2", "~fur", "*").
    /// <paramref name="extraCommands"/> are commands mods register (the game's own are always known).</summary>
    public static SimResult Run(string script, MapGrid? map = null, string answers = "", IEnumerable<string>? extraCommands = null)
    {
        var parsed = EventScript.Parse(script);
        var issues = parsed.Problems.Select(p => new SimIssue("error", 0, p)).ToList();
        var known = new HashSet<string>(GameCommands, StringComparer.OrdinalIgnoreCase);
        foreach (var c in extraCommands ?? Array.Empty<string>())
            known.Add(c);

        var actors = new Dictionary<string, Actor>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in parsed.Actors)
        {
            var actor = new Actor { Name = a.Name, X = a.X, Y = a.Y, Facing = a.Facing };
            actor.Key(0);
            actors[a.Name] = actor;
            if (map != null && !map.IsOnMap(a.X, a.Y))
                issues.Add(new SimIssue("warning", 2, $"{a.Name} starts off the map at ({a.X}, {a.Y})"));
        }
        var beats = new List<Beat>();
        var camera = new List<CameraKey> { new(0, parsed.ViewportX, parsed.ViewportY) };
        var sprites = new List<SpriteKey>();
        Beat? overlayOn = null;
        var commandTicks = new Dictionary<int, int>();
        var answerQueue = new Queue<string>(SplitAnswers(answers));
        bool skippable = false, ended = false;
        int t = 0;

        Actor? Find(EventCommand c, string name)
        {
            if (actors.TryGetValue(name, out var a))
                return a;
            issues.Add(new SimIssue("error", c.Index, $"\"{name}\" isn't in the scene yet (add it in the actors part or with addTemporaryActor first)"));
            return null;
        }

        void MoveSteps(EventCommand c, Actor a, int dx, int dy, int facing, bool wait)
        {
            int start = Math.Max(t, a.BusyUntil);
            int ticksPerTile = Math.Max(1, TilePixels / Math.Max(1, a.Speed));
            int now = start;
            a.Facing = dx > 0 ? 1 : dx < 0 ? 3 : dy > 0 ? 2 : dy < 0 ? 0 : a.Facing;
            a.Key(now);
            foreach (var (sx, sy, n) in new[] { (Math.Sign(dx), 0, Math.Abs(dx)), (0, Math.Sign(dy), Math.Abs(dy)) })
            {
                if (n == 0)
                    continue;
                a.Facing = sx > 0 ? 1 : sx < 0 ? 3 : sy > 0 ? 2 : 0;
                a.Key(now);
                for (int i = 0; i < n; i++)
                {
                    a.X += sx;
                    a.Y += sy;
                    now += ticksPerTile;
                    CheckTile(c, a);
                }
                a.Key(now);
            }
            a.Facing = facing;
            a.Key(now);
            a.BusyUntil = now;
            if (wait)
                t = now;
        }

        void CheckTile(EventCommand c, Actor a)
        {
            if (map == null)
                return;
            int x = (int)Math.Round(a.X), y = (int)Math.Round(a.Y);
            if (!map.IsOnMap(x, y))
            {
                if (!issues.Any(i => i.Command == c.Index && i.Text.StartsWith(a.Name + " walks off")))
                    issues.Add(new SimIssue("note", c.Index, $"{a.Name} walks off the map at ({x}, {y})"));
            }
            else if (!map.CanStand(x, y))
                issues.Add(new SimIssue("warning", c.Index, $"{a.Name} walks through a blocked tile ({x}, {y}): '{map.At(x, y)}' on the map"));
        }

        int Say(EventCommand c, string speaker, string text, string kind)
        {
            int start = t;
            foreach (string page in Pages(text))
            {
                int len = ReadTicks(page);
                beats.Add(new Beat(t, t + len, kind, speaker, page, c.Index));
                t += len;
            }
            return t - start;
        }

        var queue = new List<EventCommand>(parsed.Commands);
        for (int qi = 0; qi < queue.Count && !ended; qi++)
        {
            var c = queue[qi];
            commandTicks.TryAdd(c.Index, t);
            if (!known.Contains(c.Name))
            {
                issues.Add(new SimIssue("error", c.Index, $"unknown command \"{c.Name}\" (not a game command; a mod's own command must be listed as an extra command)"));
                continue;
            }
            // A mod's own command (afterian.StardewAlchemy_card...) is handled by the part after the mod id.
            string handler = GameCommands.Contains(c.Name) ? c.Name.ToLowerInvariant()
                : "mod:" + (c.Name.Contains('_') ? c.Name[(c.Name.LastIndexOf('_') + 1)..] : c.Name).ToLowerInvariant();
            switch (handler)
            {
                case "mod:card":
                {
                    int ms = c.IntArg(2, 1000);
                    beats.Add(new Beat(t, t + Ms(ms), "card", "", $"{SheetName(c.Arg(0))} #{c.Arg(1)}", c.Index));
                    t += Ms(ms);
                    break;
                }
                case "mod:pose":
                    if (Find(c, c.Arg(0)) is { } pa)
                    {
                        pa.Pose = $"{SheetName(c.Arg(1))} #{c.Arg(2)}";
                        pa.Key(t);
                    }
                    break;
                case "mod:unpose":
                    if (actors.TryGetValue(c.Arg(0), out var ua))
                    {
                        ua.Pose = "";
                        ua.Key(t);
                    }
                    break;
                case "mod:overlay":
                    if (overlayOn != null)
                        beats[beats.IndexOf(overlayOn)] = overlayOn with { EndTick = t };
                    overlayOn = new Beat(t, int.MaxValue, "overlay", "", $"{c.Arg(0)} {SheetName(c.Arg(1))} at {c.Arg(3)}", c.Index);
                    beats.Add(overlayOn);
                    break;
                case "mod:overlayoff":
                    if (overlayOn != null)
                        beats[beats.IndexOf(overlayOn)] = overlayOn with { EndTick = t };
                    overlayOn = null;
                    break;
                case "mod:title":
                    beats.Add(new Beat(t, t + Ms(3000), "title", "", "Episode " + c.Arg(0, "1"), c.Index));
                    break;
                case "temporaryanimatedsprite":
                {
                    // texture x y w h interval frames loops tileX tileY flicker flip sortTileY alphaFade scale scaleChange
                    // rotation rotationChange, then flags such as "motion dx dy" or "hold_last_frame".
                    int interval = c.IntArg(5, 100), frames = Math.Max(1, c.IntArg(6, 1)), loops = Math.Max(0, c.IntArg(7, 0));
                    double dx = 0, dy = 0;
                    int m = c.Args.ToList().FindIndex(a => a.Equals("motion", StringComparison.OrdinalIgnoreCase));
                    if (m >= 0 && m + 2 < c.Args.Count && double.TryParse(c.Arg(m + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dx)
                        && double.TryParse(c.Arg(m + 2), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dy)) { }
                    bool hold = c.Args.Any(a => a.Equals("hold_last_frame", StringComparison.OrdinalIgnoreCase));
                    int life = Ms(interval * frames * (loops + 1));
                    sprites.Add(new SpriteKey(t, hold ? int.MaxValue : t + life, SheetName(c.Arg(0)), c.IntArg(8), c.IntArg(9), dx / TilePixels, dy / TilePixels, c.Index));
                    break;
                }
                case "move":
                {
                    bool cont = c.Args.Count % 4 == 1 && c.BoolArg(c.Args.Count - 1);
                    if (c.Args.Count < 4 || (c.Args.Count % 4 != 0 && c.Args.Count % 4 != 1))
                    {
                        issues.Add(new SimIssue("error", c.Index, "move needs actor dx dy facing (in groups of four), then optionally true to carry on"));
                        break;
                    }
                    int groups = c.Args.Count / 4;
                    int endAll = t;
                    int before = t;
                    for (int g = 0; g < groups; g++)
                    {
                        var a = Find(c, c.Arg(g * 4));
                        if (a == null)
                            continue;
                        t = before;
                        MoveSteps(c, a, c.IntArg(g * 4 + 1), c.IntArg(g * 4 + 2), c.IntArg(g * 4 + 3), wait: false);
                        endAll = Math.Max(endAll, a.BusyUntil);
                    }
                    t = cont ? before : endAll;
                    break;
                }
                case "speed":
                    if (Find(c, c.Arg(0)) is { } sa)
                        sa.Speed = Math.Max(1, c.IntArg(1, DefaultSpeed));
                    break;
                case "facedirection":
                    if (Find(c, c.Arg(0)) is { } fa)
                    {
                        fa.Facing = c.IntArg(1);
                        fa.Key(Math.Max(t, fa.BusyUntil));
                    }
                    break;
                case "showframe":
                    if (Find(c, c.Arg(0)) is { } sf)
                    {
                        sf.Anim = null;
                        sf.Frame = c.IntArg(1);
                        sf.Key(t);
                    }
                    break;
                case "animate":
                    if (Find(c, c.Arg(0)) is { } an)
                    {
                        an.AnimMs = c.IntArg(3, 100);
                        an.Anim = c.Args.Skip(4).Select(s => int.TryParse(s, out int f) ? f : 0).ToList();
                        an.Frame = an.Anim.FirstOrDefault();
                        an.Key(t);
                    }
                    break;
                case "stopanimation":
                    if (Find(c, c.Arg(0)) is { } st)
                    {
                        st.Anim = null;
                        st.Frame = c.Args.Count > 1 ? c.IntArg(1) : -1;
                        st.Key(t);
                    }
                    break;
                case "emote":
                    if (Find(c, c.Arg(0)) is { } em)
                    {
                        beats.Add(new Beat(t, t + EmoteTicks, "emote", em.Name, EmoteName(c.IntArg(1)), c.Index));
                        if (!c.BoolArg(2))
                            t += EmoteTicks;
                    }
                    break;
                case "jump":
                    if (Find(c, c.Arg(0)) is { } j)
                        beats.Add(new Beat(t, t + JumpTicks, "jump", j.Name, "jumps", c.Index));
                    break;
                case "shake":
                    if (Find(c, c.Arg(0)) is { } sh)
                        beats.Add(new Beat(t, t + Ms(c.IntArg(1, 500)), "shake", sh.Name, "shakes", c.Index));
                    break;
                case "textabovehead":
                    if (Find(c, c.Arg(0)) is { } th)
                        beats.Add(new Beat(t, t + ReadTicks(c.Arg(1)), "above", th.Name, Clean(c.Arg(1)), c.Index));
                    break;
                case "speak":
                    if (Find(c, c.Arg(0)) != null)
                        Say(c, c.Arg(0), c.Arg(1), "speak");
                    break;
                case "message":
                    Say(c, "", c.Arg(0), "message");
                    break;
                case "splitspeak":
                    Say(c, c.Arg(0), c.Arg(1).Split('~').FirstOrDefault() ?? "", "speak");
                    break;
                case "pause":
                    t += Ms(c.IntArg(0));
                    break;
                case "precisepause":
                    t += Ms(c.IntArg(0));
                    break;
                case "waitforallstationary":
                    t = Math.Max(t, actors.Values.Select(a => a.BusyUntil).DefaultIfEmpty(t).Max());
                    break;
                case "playsound":
                    beats.Add(new Beat(t, t + 30, "sound", "", c.Arg(0), c.Index));
                    break;
                case "playmusic":
                    beats.Add(new Beat(t, t + 60, "music", "", c.Arg(0), c.Index));
                    break;
                case "stopmusic":
                    beats.Add(new Beat(t, t + 30, "music", "", "(music stops)", c.Index));
                    break;
                case "addtemporaryactor":
                {
                    string name = c.Args.Count > 8 ? c.Arg(8) : c.Arg(0);
                    if (int.TryParse(c.Arg(3), out int x) && int.TryParse(c.Arg(4), out int y))
                    {
                        var a = new Actor { Name = name, X = x, Y = y, Facing = c.IntArg(5, 2) };
                        a.Key(0);
                        a.Visible = true;
                        a.Keys[0] = a.Keys[0] with { Visible = false };
                        a.Key(t);
                        actors[name] = a;
                        if (map != null && !map.CanStand(x, y))
                            issues.Add(new SimIssue("warning", c.Index, $"{name} is added on a tile that isn't free ({x}, {y})"));
                    }
                    else
                        issues.Add(new SimIssue("error", c.Index, "addTemporaryActor needs sprite width height x y facing"));
                    break;
                }
                case "warp":
                    if (Find(c, c.Arg(0)) is { } w)
                    {
                        w.Key(t);
                        w.X = c.IntArg(1);
                        w.Y = c.IntArg(2);
                        // Warping far off the map (-100 -100) is how a scene takes an actor away.
                        if (w.X < -10 || w.Y < -10)
                        {
                            w.Visible = false;
                            beats.Add(new Beat(t, t, "note", w.Name, w.Name + " leaves (warped off the map)", c.Index));
                        }
                        w.Key(t);
                    }
                    break;
                case "positionoffset":
                    if (Find(c, c.Arg(0)) is { } po)
                    {
                        po.X += c.IntArg(1) / (double)TilePixels;
                        po.Y += c.IntArg(2) / (double)TilePixels;
                        po.Key(t);
                    }
                    break;
                case "makeinvisible":
                    if (actors.TryGetValue(c.Arg(0), out var mi))
                    {
                        mi.Visible = false;
                        mi.Key(t);
                    }
                    break;
                case "halt":
                    foreach (var a in actors.Values)
                        a.BusyUntil = Math.Min(a.BusyUntil, t);
                    break;
                case "viewport":
                    if (c.Arg(0) == "move")
                    {
                        var last = camera[^1];
                        int ms = Ms(c.IntArg(3, 1000));
                        camera.Add(new CameraKey(t, last.X, last.Y));
                        camera.Add(new CameraKey(t + ms, last.X + c.IntArg(1), last.Y + c.IntArg(2)));
                    }
                    else if (int.TryParse(c.Arg(0), out int vx) && int.TryParse(c.Arg(1), out int vy))
                    {
                        // "viewport -1000 -1000" is the game's way to look away (a blank screen), not a place.
                        if (vx < -100 || vy < -100)
                            beats.Add(new Beat(t, t, "note", "", "the camera looks away (blank screen)", c.Index));
                        else
                            camera.Add(new CameraKey(t, vx, vy));
                    }
                    break;
                case "fade":
                case "globalfade":
                case "globalfadetoclear":
                    beats.Add(new Beat(t, t + FadeTicks, "fade", "", c.Name.Equals("globalFadeToClear", StringComparison.OrdinalIgnoreCase) || c.Arg(0) == "unfade" ? "fade in" : "fade out", c.Index));
                    if (!c.Args.Any(a => a.Equals("true", StringComparison.OrdinalIgnoreCase)))
                        t += FadeTicks;
                    break;
                case "screenflash":
                    beats.Add(new Beat(t, t + 15, "flash", "", "screen flash", c.Index));
                    break;
                case "skippable":
                    skippable = true;
                    break;
                case "quickquestion":
                {
                    // The game reads the command's text with its quote-aware splitter first, which turns \" into " and
                    // \\ into \; then it splits the branches on (break) and each branch's commands on \.
                    string raw = Unescape(c.Text.Substring(c.Name.Length).Trim());
                    string[] branches = raw.Split("(break)");
                    string[] qa = branches[0].Split('#');
                    var choices = qa.Skip(1).ToList();
                    int pick = Pick(c, qa[0], choices, answerQueue, issues);
                    t += Say(c, "", qa[0], "question");
                    beats.Add(new Beat(t, t + 30, "answer", "farmer", pick >= 0 && pick < choices.Count ? choices[pick] : "?", c.Index));
                    t += 30;
                    if (pick >= 0 && pick + 1 < branches.Length)
                    {
                        var inserted = branches[pick + 1].Split('\\').Select(s => s.Trim()).Where(s => s.Length > 0)
                            .Select(s => { var a = EventScript.Split(s); return new EventCommand(c.Index, s, a[0], a.Skip(1).ToList()); });
                        queue.InsertRange(qi + 1, inserted);
                    }
                    break;
                }
                case "question":
                {
                    string[] qa = c.Arg(1).Split('#');
                    int pick = Pick(c, qa[0], qa.Skip(1).ToList(), answerQueue, issues);
                    t += Say(c, "", qa[0], "question");
                    beats.Add(new Beat(t, t + 30, "answer", "farmer", pick >= 0 && pick + 1 < qa.Length ? qa[pick + 1] : "?", c.Index));
                    t += 30;
                    issues.Add(new SimIssue("note", c.Index, "question forks aren't followed in the preview; the in-game test plays them"));
                    break;
                }
                case "end":
                    if (c.Arg(0) == "position" && actors.TryGetValue("farmer", out var fe))
                    {
                        fe.X = c.IntArg(1);
                        fe.Y = c.IntArg(2);
                    }
                    beats.Add(new Beat(t, t, "end", "", c.Text, c.Index));
                    ended = true;
                    break;
                case "changelocation":
                    beats.Add(new Beat(t, t, "note", "", "now in " + c.Arg(0), c.Index));
                    issues.Add(new SimIssue("note", c.Index, $"changeLocation {c.Arg(0)}: the preview keeps the first map"));
                    break;
                case var mod when mod.StartsWith("mod:"):
                    issues.Add(new SimIssue("note", c.Index, $"{c.Name} (the mod's own command) isn't drawn in the preview"));
                    break;
                default:
                    if (ProgressCommands.Contains(c.Name))
                        beats.Add(new Beat(t, t, "flag", "", c.Text, c.Index));
                    else
                        issues.Add(new SimIssue("note", c.Index, $"{c.Name} isn't drawn in the preview"));
                    break;
            }
        }

        if (!ended)
            issues.Add(new SimIssue("error", parsed.Commands.LastOrDefault()?.Index ?? 0, "the script never reaches an end command"));
        foreach (string left in answerQueue)
            issues.Add(new SimIssue("warning", 0, $"answer \"{left}\" was never used"));

        int length = Math.Max(t, actors.Values.Select(a => a.BusyUntil).DefaultIfEmpty(0).Max());
        length = Math.Max(length, beats.Select(b => b.EndTick).DefaultIfEmpty(0).Max());
        foreach (var a in actors.Values)
            a.Key(length);
        return new SimResult
        {
            Script = parsed,
            Map = map,
            Actors = actors.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<ActorKey>)kv.Value.Keys.OrderBy(k => k.Tick).ToList()),
            Beats = beats.OrderBy(b => b.Tick).ToList(),
            Camera = camera,
            Sprites = sprites.Select(sp => sp.EndTick == int.MaxValue ? sp with { EndTick = Math.Max(sp.Tick + 1, t) } : sp).ToList(),
            Issues = issues,
            LengthTicks = length,
            CommandTicks = commandTicks,
            Skippable = skippable,
        };
    }

    /// <summary>Ticks to type out and read one dialogue page: typing about a character a tick, then Mod Master's slow-run
    /// reading pause (40 ticks plus 1 a character, at most 240).</summary>
    public static int ReadTicks(string page)
    {
        int n = Clean(page).Length;
        return n + Math.Min(240, 40 + n);
    }

    /// <summary>Dialogue pages: "#$b#" splits a box.</summary>
    public static IEnumerable<string> Pages(string text) =>
        text.Split("#$b#").Select(Clean).Where(p => p.Length > 0);

    /// <summary>The text as a player reads it: portrait codes ($h, $s...) and the "#" between pages removed.</summary>
    public static string Clean(string text) => Regex.Replace(text ?? "", @"\$[a-z0-9]+\b|\$\d+", "", RegexOptions.IgnoreCase).Replace("#", " ").Trim();

    /// <summary>Backslash escapes as the game's argument splitter reads them: \" is ", \\ is \.</summary>
    public static string Unescape(string text)
    {
        var sb = new System.Text.StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 1 < text.Length && (text[i + 1] == '"' || text[i + 1] == '\\'))
                sb.Append(text[++i]);
            else
                sb.Append(text[i]);
        }
        return sb.ToString();
    }

    /// <summary>A sheet's short name from its asset path (Mods\afterian.StardewAlchemy\werewolf-lope is werewolf-lope).</summary>
    public static string SheetName(string asset) => asset.Replace((char)92, '/').Split('/').Last();

    public static int Ms(int ms) => (int)Math.Round(ms * 60 / 1000.0);

    /// <summary>The game's emote ids (Character.questionMarkEmote and friends).</summary>
    public static string EmoteName(int id) => id switch
    {
        4 => "...",
        8 => "?",
        12 => "angry",
        16 => "!",
        20 => "heart",
        24 => "sleep",
        28 => "sad",
        32 => "happy",
        36 => "x",
        40 => "pause",
        52 => "game",
        56 => "music",
        60 => "blush",
        _ => "emote " + id,
    };

    public static List<string> SplitAnswers(string answers) =>
        string.IsNullOrWhiteSpace(answers) ? new List<string>()
            : Regex.Split(answers, @"(?<!\\),").Select(a => a.Replace("\\,", ",").Trim()).Where(a => a.Length > 0).ToList();

    private static int Pick(EventCommand c, string question, List<string> choices, Queue<string> answers, List<SimIssue> issues)
    {
        if (answers.Count == 0)
        {
            issues.Add(new SimIssue("note", c.Index, $"no answer given for \"{Clean(question)}\": the preview picks the first"));
            return 0;
        }
        string a = answers.Dequeue();
        if (a == "*")
            return 0;
        if (int.TryParse(a, out int n) && n >= 1 && n <= choices.Count)
            return n - 1;
        if (a.StartsWith('~'))
        {
            int i = choices.FindIndex(ch => ch.Contains(a[1..], StringComparison.OrdinalIgnoreCase));
            if (i >= 0)
                return i;
        }
        issues.Add(new SimIssue("error", c.Index, $"answer \"{a}\" matches none of: {string.Join(" | ", choices)}"));
        return 0;
    }
}
