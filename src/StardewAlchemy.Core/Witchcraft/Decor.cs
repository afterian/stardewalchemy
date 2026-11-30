namespace StardewAlchemy.Core.Witchcraft;

/// <summary>Where a piece of furniture goes: the floor, a wall, or flat on the floor (a rug).</summary>
public enum Mount { Floor, Wall, Rug }

/// <summary>
/// A witch-room decoration (art list rows 23-34) or the cauldron (row 15): its sheet, cell size in pixels, frames and
/// the time each shows, its footprint in tiles, and its tier (the cauldron power it gives).
/// </summary>
public sealed record WitchFurniture(string Name, string Sheet, int Width, int Height, int Frames, int FrameMs, int Tier, Mount Mount,
    int FootprintWidth, int FootprintHeight, (string Item, int Count)[] Recipe)
{
    public string Id => Ids.Of(Name);
    public string QualifiedId => "(F)" + Id;
    public bool Animated => Frames > 1;

    /// <summary>The first frame in the sheet (the right-hand cobweb is frame 1 of the cobweb strip).</summary>
    public int FirstFrame { get; init; }

    /// <summary>Pieces of one kind count together for power (left and right cobwebs are one kind).</summary>
    public string Kind { get; init; } = Name;

    /// <summary>The frame to show at a time; pieces in the same room don't all flicker in step (<paramref name="seed"/>).</summary>
    public int FrameAt(double ms, int seed = 0) => FirstFrame + (Animated ? (int)((Math.Max(0, ms) + seed * 137) / FrameMs % Frames) : 0);
}

public static class WitchDecor
{
    private static (string, int)[] R(params (string, int)[] items) => items;

    // Tier 1: easy pieces from forage and basics.
    public static readonly WitchFurniture CandleCluster = new("CandleCluster", "candle-cluster", 16, 32, 4, 150, 1, Mount.Floor, 1, 1, R(("(O)388", 5), ("(O)330", 2)));
    public static readonly WitchFurniture HerbRack = new("HerbRack", "herb-rack", 32, 32, 1, 0, 1, Mount.Wall, 2, 2, R(("(O)388", 10), ("(O)771", 10)));
    public static readonly WitchFurniture CobwebCorner = new("CobwebCorner", "cobweb-corner", 16, 16, 1, 0, 1, Mount.Wall, 1, 1, R(("(O)771", 15)));
    public static readonly WitchFurniture CobwebCornerRight = new("CobwebCornerRight", "cobweb-corner", 16, 16, 1, 0, 1, Mount.Wall, 1, 1, R(("(O)771", 15))) { FirstFrame = 1, Kind = "CobwebCorner" };
    public static readonly WitchFurniture MortarPestle = new("MortarPestle", "mortar-pestle", 16, 32, 1, 0, 1, Mount.Floor, 1, 1, R(("(O)390", 15), ("(O)388", 5)));
    // Tier 2: needs a trip to the mines or the beach.
    public static readonly WitchFurniture SkullCandle = new("SkullCandle", "skull-candle", 16, 32, 4, 160, 2, Mount.Floor, 1, 1, R(("(O)881", 3), ("(O)766", 10)));
    public static readonly WitchFurniture PotionShelf = new("PotionShelf", "potion-shelf", 32, 32, 1, 0, 2, Mount.Wall, 2, 2, R(("(O)709", 5), ("(O)338", 3)));
    public static readonly WitchFurniture MandrakePot = new("MandrakePot", "mandrake-pot", 16, 32, 4, 220, 2, Mount.Floor, 1, 1, R(("(O)330", 10), (Ids.Object("MandrakeRoot"), 1)));
    public static readonly WitchFurniture BlackCatStatue = new("BlackCatStatue", "black-cat-statue", 16, 32, 1, 0, 2, Mount.Floor, 1, 1, R(("(O)390", 25), ("(O)382", 5)));
    // Tier 3: late pieces.
    public static readonly WitchFurniture CrystalBall = new("CrystalBall", "crystal-ball", 16, 32, 6, 180, 3, Mount.Floor, 1, 1, R(("(O)338", 5), ("(O)768", 5), ("(O)60", 1)));
    public static readonly WitchFurniture RuneRug = new("RuneRug", "rune-rug", 32, 32, 1, 0, 3, Mount.Rug, 2, 2, R(("(O)428", 5), ("(O)769", 5)));
    public static readonly WitchFurniture SpellbookLectern = new("SpellbookLectern", "spellbook-lectern", 16, 32, 4, 260, 3, Mount.Floor, 1, 1, R(("(O)709", 10), ("(O)72", 1), ("(O)768", 3)));
    public static readonly WitchFurniture MoonMirror = new("MoonMirror", "moon-mirror", 16, 32, 6, 200, 3, Mount.Wall, 1, 2, R(("(O)338", 10), ("(O)336", 2), (Ids.Object("Moonpetal"), 3)));

    /// <summary>The Witch's Cauldron: 32 x 32 on 2 x 1 tiles (row 15). Its frames are drawn by state, not by this list.</summary>
    public static readonly WitchFurniture Cauldron = new("WitchsCauldron", "witchs-cauldron", 32, 32, 1, 0, 0, Mount.Floor, 2, 1, R(("(O)335", 10), ("(O)390", 30), ("(O)382", 10)));

    public static readonly WitchFurniture[] Decorations =
    {
        CandleCluster, HerbRack, CobwebCorner, CobwebCornerRight, MortarPestle, SkullCandle, PotionShelf, MandrakePot, BlackCatStatue,
        CrystalBall, RuneRug, SpellbookLectern, MoonMirror,
    };

    public static readonly WitchFurniture[] All = Decorations.Append(Cauldron).ToArray();

    public static WitchFurniture? ById(string? id) => id == null ? null : All.FirstOrDefault(f => f.Id == id || f.QualifiedId == id);

    /// <summary>Decorations count for a cauldron within this many tiles (in the same room).</summary>
    public const int PowerRadius = 7;

    /// <summary>Each kind of piece counts at most this many times, so a room needs variety, not 40 candles.</summary>
    public const int MaxOfAKind = 2;

    /// <summary>The cauldron's power from the decorations near it: each counts its tier, up to two of a kind.</summary>
    public static int Power(IEnumerable<string> nearbyIds)
    {
        int power = 0;
        foreach (var group in nearbyIds.Select(ById).Where(f => f != null && f.Tier > 0).GroupBy(f => f!.Kind))
            power += group.First()!.Tier * Math.Min(MaxOfAKind, group.Count());
        return power;
    }

    /// <summary>The most power a room can give: two of every piece.</summary>
    public static int MaxPower => Decorations.GroupBy(d => d.Kind).Sum(g => g.First().Tier * MaxOfAKind);

    /// <summary>Which pieces the player can craft: tier 1 with the cauldron, tier 2 after 3 brews, tier 3 after 10.</summary>
    public static int TierUnlocked(int brewsMade) => brewsMade >= 10 ? 3 : brewsMade >= 3 ? 2 : 1;
}
