namespace StardewAlchemy.Core.Forms;

/// <summary>
/// One of the art team's werewolf sheets (artwork/exports/*.png, art list batch 1): its cell, the point that sits on the
/// player's feet, and how it is laid out. Rows are facings down, right, up, left unless <see cref="Facings"/> is 1
/// (down only), in which case rows are separate animations (fidget A, B, C).
/// </summary>
public sealed record WerewolfSheetInfo(string File, int CellWidth, int CellHeight, int OriginX, int OriginY, int Columns, int Rows, int Facings)
{
    public int Width => CellWidth * Columns;
    public int Height => CellHeight * Rows;

    /// <summary>The asset name the game loads this sheet under.</summary>
    public string Asset => "Mods/" + BuildInfo.UniqueId + "/" + Path.GetFileNameWithoutExtension(File);

    /// <summary>The sheet row for a game facing (0 up, 1 right, 2 down, 3 left); <paramref name="row"/> for down-only sheets.</summary>
    public int RowFor(int facing, int row = 0) => Facings == 1 ? row : WerewolfSheet.RowFor(facing);
}

/// <summary>A frame of a clip: which column, for how long.</summary>
public readonly record struct ClipFrame(int Column, int Ms);

/// <summary>
/// An animation the code plays from a sheet: frames in order, looping or played once (a once clip holds its last frame).
/// <paramref name="Row"/> is for down-only sheets with several animations (fidgets).
/// </summary>
public sealed record WerewolfClip(string Name, WerewolfSheetInfo Sheet, ClipFrame[] Frames, bool Loops, int Row = 0)
{
    public int DurationMs => Frames.Sum(f => f.Ms);

    /// <summary>Which frame (index into <see cref="Frames"/>) shows <paramref name="ms"/> after the clip started.</summary>
    public int FrameIndexAt(double ms)
    {
        int total = DurationMs;
        if (total <= 0)
            return Frames.Length - 1;
        double t = Math.Max(0, ms);
        if (Loops)
            t %= total;
        else if (t >= total)
            return Frames.Length - 1;
        for (int i = 0; i < Frames.Length; i++)
        {
            if (t < Frames[i].Ms)
                return i;
            t -= Frames[i].Ms;
        }
        return Frames.Length - 1;
    }

    public int ColumnAt(double ms) => Frames[FrameIndexAt(ms)].Column;

    /// <summary>True once a clip that plays once has run to its end (loops never finish).</summary>
    public bool IsDone(double ms) => !Loops && ms >= DurationMs;

    /// <summary>The source rectangle in the sheet for a facing at a time.</summary>
    public (int X, int Y, int Width, int Height) Source(int facing, double ms) =>
        (ColumnAt(ms) * Sheet.CellWidth, Sheet.RowFor(facing, Row) * Sheet.CellHeight, Sheet.CellWidth, Sheet.CellHeight);

    /// <summary>The (sheet row, column) shown, for looking up the frame map's sockets.</summary>
    public (int Row, int Col) Cell(int facing, double ms) => (Sheet.RowFor(facing, Row), ColumnAt(ms));
}

/// <summary>
/// Every werewolf sheet and clip, from the art list (rows 1-6, 10, 59-77) and werewolf-design.md's speeds. The art team's
/// frame map (werewolf-frame-layout.json) states the same cells and speeds; a test checks they agree.
/// </summary>
public static class WerewolfSets
{
    private static WerewolfSheetInfo Body(string file, int columns, int rows = 4, int facings = 4) => new(file, 32, 32, 16, 31, columns, rows, facings);
    private static WerewolfSheetInfo Wide(string file, int columns, int cellHeight) => new(file, 48, cellHeight, 24, cellHeight - 1, columns, 4, 4);

    public static readonly WerewolfSheetInfo Base = Body(WerewolfSheet.FileName, 5);
    public static readonly WerewolfSheetInfo IdleSheet = Body("werewolf-idle.png", 4);
    public static readonly WerewolfSheetInfo HowlSheet = Body("werewolf-howl.png", 6);
    public static readonly WerewolfSheetInfo SniffSheet = Body("werewolf-sniff.png", 4);
    public static readonly WerewolfSheetInfo HurtSheet = Body("werewolf-hurt.png", 2);
    public static readonly WerewolfSheetInfo FaintSheet = Body("werewolf-faint.png", 3, 1, 1);
    public static readonly WerewolfSheetInfo LopeSheet = Wide("werewolf-lope.png", 6, 32);
    public static readonly WerewolfSheetInfo SwipeSheet = Wide("werewolf-swipe.png", 8, 48);
    public static readonly WerewolfSheetInfo PounceSheet = Wide("werewolf-pounce.png", 7, 48);
    public static readonly WerewolfSheetInfo DigSheet = Body("werewolf-dig.png", 6);
    public static readonly WerewolfSheetInfo EatSheet = Body("werewolf-eat.png", 6, 1, 1);
    public static readonly WerewolfSheetInfo HoldUpSheet = Body("werewolf-hold-up.png", 2, 1, 1);
    public static readonly WerewolfSheetInfo SitSheet = Body("werewolf-sit.png", 1);
    public static readonly WerewolfSheetInfo SleepSheet = Body("werewolf-sleep.png", 2, 1, 1);
    public static readonly WerewolfSheetInfo SwimSheet = Body("werewolf-swim.png", 4);
    public static readonly WerewolfSheetInfo FidgetSheet = Body("werewolf-fidget.png", 6, 3, 1);
    public static readonly WerewolfSheetInfo ShakeSheet = Body("werewolf-shake.png", 5, 1, 1);

    /// <summary>The cutscene actor (row 59): 4 walk frames x 4 facings, then a pose row. Used by the game's event code.</summary>
    public static readonly WerewolfSheetInfo Actor = new("werewolf-actor.png", 32, 32, 16, 31, 4, 5, 4);

    /// <summary>The inventory picture (row 10).</summary>
    public static readonly WerewolfSheetInfo Portrait = new("werewolf-portrait.png", 16, 32, 8, 31, 1, 1, 1);

    public static readonly WerewolfSheetInfo[] BodySheets =
    {
        Base, IdleSheet, HowlSheet, SniffSheet, HurtSheet, FaintSheet, LopeSheet, SwipeSheet, PounceSheet, DigSheet, EatSheet,
        HoldUpSheet, SitSheet, SleepSheet, SwimSheet, FidgetSheet, ShakeSheet, Actor, Portrait,
    };

    private static ClipFrame[] Run(int from, int count, int ms) => Enumerable.Range(from, count).Select(c => new ClipFrame(c, ms)).ToArray();

    public static readonly WerewolfClip Walk = new("walk", Base, Run(1, 4, WerewolfSheet.WalkFrameMs), Loops: true);
    public static readonly WerewolfClip Stand = new("stand", Base, Run(0, 1, 1000), Loops: true);
    public static readonly WerewolfClip Idle = new("idle", IdleSheet, Run(0, 4, 250), Loops: true);
    /// <summary>Howl: 120 ms a frame, holding frame 4 for 600 ms.</summary>
    public static readonly WerewolfClip Howl = new("howl", HowlSheet, new[] { new ClipFrame(0, 120), new(1, 120), new(2, 120), new(3, 600), new(4, 120), new(5, 120) }, Loops: false);
    public static readonly WerewolfClip Sniff = new("sniff", SniffSheet, Run(0, 4, 160), Loops: true);
    public static readonly WerewolfClip Hurt = new("hurt", HurtSheet, Run(0, 2, 100), Loops: false);
    public static readonly WerewolfClip Faint = new("faint", FaintSheet, Run(0, 3, 150), Loops: false);
    public static readonly WerewolfClip Lope = new("lope", LopeSheet, Run(0, 6, 90), Loops: true);
    /// <summary>Claw swipe: two hits, landing on frames 3 and 7 (columns 2 and 6).</summary>
    public static readonly WerewolfClip Swipe = new("swipe", SwipeSheet, Run(0, 8, 60), Loops: false);
    /// <summary>Pounce charge: frames 1-2, holding frame 2 for as long as the button is held.</summary>
    public static readonly WerewolfClip PounceCharge = new("pounce-charge", PounceSheet, Run(0, 2, 80), Loops: false);
    /// <summary>Pounce leap (frames 3-5, the code moves the player) and landing (frames 6-7).</summary>
    public static readonly WerewolfClip PounceLeap = new("pounce-leap", PounceSheet, Run(2, 5, 80), Loops: false);
    /// <summary>Dig: 6 frames, played twice.</summary>
    public static readonly WerewolfClip Dig = new("dig", DigSheet, Run(0, 6, 80).Concat(Run(0, 6, 80)).ToArray(), Loops: false);
    public static readonly WerewolfClip Eat = new("eat", EatSheet, Run(0, 6, 100), Loops: false);
    public static readonly WerewolfClip HoldUp = new("hold-up", HoldUpSheet, new[] { new ClipFrame(0, 150), new(1, 150) }, Loops: false);
    public static readonly WerewolfClip Sit = new("sit", SitSheet, Run(0, 1, 1000), Loops: true);
    public static readonly WerewolfClip Sleep = new("sleep", SleepSheet, Run(0, 2, 600), Loops: true);
    public static readonly WerewolfClip Swim = new("swim", SwimSheet, Run(0, 4, 150), Loops: true);
    public static readonly WerewolfClip Shake = new("shake", ShakeSheet, Run(0, 5, 80), Loops: false);
    public static readonly WerewolfClip FidgetA = new("fidget-a", FidgetSheet, Run(0, 6, 120), Loops: false, Row: 0);
    public static readonly WerewolfClip FidgetB = new("fidget-b", FidgetSheet, Run(0, 5, 120), Loops: false, Row: 1);
    public static readonly WerewolfClip FidgetC = new("fidget-c", FidgetSheet, Run(0, 4, 120), Loops: false, Row: 2);

    public static readonly WerewolfClip[] Fidgets = { FidgetA, FidgetB, FidgetC };

    public static readonly WerewolfClip[] All =
    {
        Walk, Stand, Idle, Howl, Sniff, Hurt, Faint, Lope, Swipe, PounceCharge, PounceLeap, Dig, Eat, HoldUp, Sit, Sleep,
        Swim, Shake, FidgetA, FidgetB, FidgetC,
    };

    public static WerewolfClip? ByName(string name) => All.FirstOrDefault(c => c.Name == name);

    /// <summary>Swipe columns where a hit lands (frames 3 and 7, 1-based).</summary>
    public static readonly int[] SwipeHitColumns = { 2, 6 };

    /// <summary>Milliseconds into the swipe when each hit lands.</summary>
    public static IEnumerable<int> SwipeHitTimes() => SwipeHitColumns.Select(c => c * Swipe.Frames[0].Ms);

    /// <summary>Pounce leap frames (0-based into <see cref="PounceLeap"/>) during which the player moves: frames 3-5.</summary>
    public const int LeapFrames = 3;

    public static int LeapMs => LeapFrames * PounceLeap.Frames[0].Ms;
}

/// <summary>The art team's effect sheets (art list rows 7, 62, 64, 66, 67, 75, 76): one row of frames (swipe slash: one row per facing).</summary>
public sealed record WerewolfEffect(string File, int CellWidth, int CellHeight, int Frames, int FrameMs, int Rows = 1)
{
    public string Asset => "Mods/" + BuildInfo.UniqueId + "/" + Path.GetFileNameWithoutExtension(File);
    public int DurationMs => Frames * FrameMs;

    public static readonly WerewolfEffect TransformBurst = new("transform-burst.png", 48, 48, 8, 80);
    public static readonly WerewolfEffect SwipeSlash = new("swipe-slash.png", 32, 32, 4, 60, Rows: 4);
    public static readonly WerewolfEffect PounceLand = new("pounce-land.png", 32, 16, 5, 70);
    public static readonly WerewolfEffect DigDirt = new("dig-dirt.png", 16, 16, 6, 70);
    public static readonly WerewolfEffect SniffMarker = new("sniff-marker.png", 16, 16, 8, 100);
    public static readonly WerewolfEffect HowlRing = new("howl-effect.png", 48, 48, 6, 100);
    public static readonly WerewolfEffect NightEyes = new("night-eyes.png", 8, 8, 2, 400);

    public static readonly WerewolfEffect[] All = { TransformBurst, SwipeSlash, PounceLand, DigDirt, SniffMarker, HowlRing, NightEyes };

    /// <summary>The transform burst's cell point that sits on the player's feet (art handoff: "pinned at (24, 40)").</summary>
    public const int BurstOriginX = 24, BurstOriginY = 40;

    /// <summary>Burst frames 3-5 (0-based 2-4) hide the player: the form swaps behind frame 3.</summary>
    public static int BurstSwapMs => 2 * TransformBurst.FrameMs + TransformBurst.FrameMs / 2;
}

/// <summary>The small item pictures delivered with the werewolf art (rows 8, 9, 36, 41).</summary>
public static class WerewolfItems
{
    public const string BuffIcon = "buff-werewolf.png";
    public const string MoonlitDraught = "moonlit-draught.png";
    public const string WerewolfDraught = "werewolf-draught.png";
    public const string WolfFur = "wolf-fur.png";
    public static readonly string[] All = { BuffIcon, MoonlitDraught, WerewolfDraught, WolfFur };
}
