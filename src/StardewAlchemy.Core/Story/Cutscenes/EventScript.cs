namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>One command of an event script: its name and arguments, split the way the game splits them (on spaces,
/// keeping "quoted text" as one argument without its quotes).</summary>
public sealed record EventCommand(int Index, string Text, string Name, IReadOnlyList<string> Args)
{
    public string Arg(int i, string fallback = "") => i < Args.Count ? Args[i] : fallback;

    public int IntArg(int i, int fallback = 0) => int.TryParse(Arg(i), out int v) ? v : fallback;

    public bool BoolArg(int i) => Arg(i).Equals("true", StringComparison.OrdinalIgnoreCase);
}

/// <summary>An actor's starting place from the script's third part ("farmer 11 23 1 Abigail 4 5 2").</summary>
public sealed record ActorStart(string Name, int X, int Y, int Facing);

/// <summary>
/// A game event script read without the game: part 0 is the music, part 1 the camera tile, part 2 the actors' starting
/// places, and every part after that one command. <see cref="EventCommand.Index"/> is the part's index in the whole
/// script, the same number the game's command errors, Mod Master's story log and <c>mm_cutscene &lt;file&gt; &lt;from&gt;</c> use.
/// </summary>
public sealed class EventScript
{
    private EventScript(string music, int viewX, int viewY, IReadOnlyList<ActorStart> actors, IReadOnlyList<EventCommand> commands, IReadOnlyList<string> problems)
    {
        Music = music;
        ViewportX = viewX;
        ViewportY = viewY;
        Actors = actors;
        Commands = commands;
        Problems = problems;
    }

    public string Music { get; }

    public int ViewportX { get; }

    public int ViewportY { get; }

    public IReadOnlyList<ActorStart> Actors { get; }

    public IReadOnlyList<EventCommand> Commands { get; }

    /// <summary>Things wrong with the header (the commands are checked by <see cref="CutsceneSim"/>).</summary>
    public IReadOnlyList<string> Problems { get; }

    public static EventScript Parse(string script)
    {
        var problems = new List<string>();
        string[] parts = (script ?? "").Split('/');
        if (parts.Length < 4)
            problems.Add($"a script needs music/camera/actors and at least one command, but this has {parts.Length} part(s)");
        string music = parts.Length > 0 ? parts[0].Trim() : "";

        int vx = 0, vy = 0;
        var view = parts.Length > 1 ? Split(parts[1]) : new List<string>();
        if (view.Count >= 2 && int.TryParse(view[0], out vx) && int.TryParse(view[1], out vy)) { }
        else if (!(view.Count >= 1 && view[0] == "follow"))
            problems.Add($"part 1 (the camera) should be \"x y\" or \"follow\", not \"{(parts.Length > 1 ? parts[1] : "")}\"");

        var actors = new List<ActorStart>();
        var a = parts.Length > 2 ? Split(parts[2]) : new List<string>();
        if (a.Count % 4 != 0)
            problems.Add($"part 2 (the actors) should be groups of name x y facing, but has {a.Count} values");
        for (int i = 0; i + 3 < a.Count; i += 4)
        {
            if (int.TryParse(a[i + 1], out int x) && int.TryParse(a[i + 2], out int y) && int.TryParse(a[i + 3], out int f))
                actors.Add(new ActorStart(a[i], x, y, f));
            else
                problems.Add($"actor \"{a[i]}\" has a bad position \"{a[i + 1]} {a[i + 2]} {a[i + 3]}\"");
        }
        if (!actors.Any(x => x.Name == "farmer"))
            problems.Add("the actors part doesn't place the farmer");

        var commands = new List<EventCommand>();
        for (int i = 3; i < parts.Length; i++)
        {
            string text = parts[i].Trim();
            if (text.Length == 0)
            {
                problems.Add($"command {i} is empty (two slashes in a row?)");
                continue;
            }
            var args = Split(text);
            commands.Add(new EventCommand(i, text, args[0], args.Skip(1).ToList()));
        }
        return new EventScript(music, vx, vy, actors, commands, problems);
    }

    /// <summary>Splits on spaces, keeping "quoted text" together (without the quotes), as the game's argument splitter does.</summary>
    public static List<string> Split(string text)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        bool quoted = false, any = false;
        foreach (char c in text)
        {
            if (c == '"')
            {
                quoted = !quoted;
                any = true;
                continue;
            }
            if (c == ' ' && !quoted)
            {
                if (current.Length > 0 || any)
                    result.Add(current.ToString());
                current.Clear();
                any = false;
                continue;
            }
            current.Append(c);
        }
        if (current.Length > 0 || any)
            result.Add(current.ToString());
        return result;
    }
}
