namespace StardewAlchemy.Core.Story;

/// <summary>An attack's shape on the ground.</summary>
public enum ZoneShape { Line, HalfCircle, Circle, Cone, LastLeap, Bite }

/// <summary>
/// One Hollow Wolf attack (docs/story/05, scene 5.5): its acts, zone, and the windup, hold, strike and recovery times.
/// Baddies' world-boss fairness rule: every attack winds up with its own pose, then shows its zone, then holds at least
/// 800 ms (1000 ms on Relaxed) before it hits.
/// </summary>
public sealed record BossAttack(string Id, int FirstAct, int LastAct, ZoneShape Shape, int Length, int Width,
    int WindupMs, int HoldMs, int StrikeMs, int RecoveryMs, int Damage, int Push = 0);

/// <summary>Difficulty: how much longer the holds are and how hard it hits.</summary>
public enum BossDifficulty { Relaxed, Normal, Souls }

/// <summary>The Hollow Wolf's numbers and rules, without the game (tested in Core).</summary>
public static class HollowWolf
{
    public const string BossId = BuildInfo.UniqueId + "_HollowWolf";
    public const string DenLocation = BuildInfo.UniqueId + "_HollowDen";
    public const int Width = 20, Height = 16;

    /// <summary>
    /// The way in from Cindersap: the crack is 2 x 3 tiles of the south-facing cliff west of the river (its bottom-left
    /// tile), behind falling water, with open grass in front of it. You stand on the Enter tile, or the one to its left.
    /// </summary>
    public const int CrackX = 9, CrackY = 63, EnterX = 10, EnterY = 64;

    public static readonly BossAttack Lunge = new("lunge", 1, 3, ZoneShape.Line, 7, 2, 700, 1000, 400, 1500, 20);
    public static readonly BossAttack Swipe = new("swipe", 1, 3, ZoneShape.HalfCircle, 2, 0, 500, 900, 300, 1000, 15);
    public static readonly BossAttack Leap = new("leap", 2, 3, ZoneShape.Circle, 2, 0, 600, 1100, 500, 2000, 25);
    public static readonly BossAttack HowlCone = new("howl", 2, 2, ZoneShape.Cone, 5, 0, 800, 1000, 600, 1200, 5, Push: 4);
    public static readonly BossAttack LastLeap = new("last-leap", 3, 3, ZoneShape.LastLeap, 5, 0, 1000, 2000, 600, 5000, 40);
    public static readonly BossAttack Bite = new("bite", 0, 0, ZoneShape.Bite, 1, 0, 400, 900, 200, 800, 8);

    public static readonly BossAttack[] Attacks = { Lunge, Swipe, Leap, HowlCone, LastLeap };

    /// <summary>The fairness minimum for a hold.</summary>
    public static int MinHoldMs(BossDifficulty d) => d == BossDifficulty.Relaxed ? 1000 : 800;

    /// <summary>The hold actually used: Relaxed is 1.5x; the dark (outside the moonlight) shows zones 300 ms later but never below the minimum.</summary>
    public static int HoldMs(BossAttack a, BossDifficulty d, bool inDark)
    {
        int hold = d == BossDifficulty.Relaxed ? a.HoldMs * 3 / 2 : a.HoldMs;
        if (inDark)
            hold -= 300;
        return Math.Max(MinHoldMs(d), hold);
    }

    public static float DamageScale(BossDifficulty d) => d switch { BossDifficulty.Relaxed => 0.7f, BossDifficulty.Souls => 1.5f, _ => 1f };

    /// <summary>Health: 1500 + 250 per Combat level, plus 60% for each extra player.</summary>
    public static int Health(int combatLevel, int players) => (int)((1500 + 250 * Math.Clamp(combatLevel, 0, 10)) * (1 + 0.6 * Math.Max(0, players - 1)));

    public const int Poise = 20, SilverPoise = 8, PebblePoise = 2, StaggerMs = 2500;
    public const float StaggerDamage = 1.5f, DarkDamage = 0.5f;
    public const int ManeHealth = 300, ClawHealth = 250;
    public const float BrokenClawSwipe = 0.6f;
    public const int BrokenClawLungeRecovery = 2500;
    public const int AddHealth = 30, MaxAdds = 4, AddsPerHowl = 2;
    public const int PantMs = 3000, LastLeapStunMs = 5000, LureSniffMs = 4000;
    public const int AbigailShotMs = 2000, AbigailPebbleDamage = 4;

    /// <summary>The act for a fraction of health left: 1 above 60%, 2 above 25%, 3 below.</summary>
    public static int ActFor(float healthFraction) => healthFraction > 0.6f ? 1 : healthFraction > 0.25f ? 2 : 3;

    /// <summary>Last Leap happens once, at 10% health.</summary>
    public const float LastLeapAt = 0.10f;

    // ---- The den's moonlight (art handoff: hollow-den-layout.json) ----

    public static readonly (int X, int Y)[] Act1Shafts = { (5, 5), (13, 5), (9, 8), (4, 9), (14, 9) };
    public static readonly (int X, int Y)[] Act2Shafts = { (4, 5), (14, 5), (9, 7), (6, 10), (12, 10) };
    public static readonly (int X, int Y) PoolCenter = (9, 8);
    public const int PoolWidth = 7, PoolHeight = 5;
    public static readonly (int X, int Y) SafeTile = (9, 8);
    public static readonly (int X, int Y) FarmerSpawn = (9, 15), AbigailSpawn = (10, 3), BossSpawn = (9, 8);

    /// <summary>True when a tile is in moonlight for an act: inside one of the 3 x 3 shafts, or the act 3 pool.</summary>
    public static bool InMoonlight(int act, int x, int y)
    {
        if (act >= 3)
            return Math.Abs(x - PoolCenter.X) <= PoolWidth / 2 && Math.Abs(y - PoolCenter.Y) <= PoolHeight / 2;
        var shafts = act == 1 ? Act1Shafts : Act2Shafts;
        return shafts.Any(s => Math.Abs(x - s.X) <= 1 && Math.Abs(y - s.Y) <= 1);
    }

    /// <summary>
    /// The tiles an attack hits, from the boss at (bx, by) aimed at (tx, ty). Lines and cones run toward the target;
    /// half circles open toward it; circles sit on the target (the leap) or the boss.
    /// </summary>
    public static List<(int X, int Y)> Zone(BossAttack a, int bx, int by, int tx, int ty)
    {
        var tiles = new HashSet<(int, int)>();
        double dx = tx - bx, dy = ty - by, len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 0.01)
        {
            dx = 0;
            dy = 1;
            len = 1;
        }
        dx /= len;
        dy /= len;
        switch (a.Shape)
        {
            case ZoneShape.Line:
                // Every tile the band covers, so a slanted charge is marked without gaps (up to 0.8.4 it had holes you could be hit beside).
                for (int x = -a.Length; x <= a.Length; x++)
                    for (int y = -a.Length; y <= a.Length; y++)
                    {
                        double along = x * dx + y * dy, across = -x * dy + y * dx;
                        if (along > 0.5 && along < a.Length + 0.5 && across > -0.5 && across < a.Width - 0.5)
                            tiles.Add((bx + x, by + y));
                    }
                break;
            case ZoneShape.HalfCircle:
                for (int x = -a.Length; x <= a.Length; x++)
                    for (int y = -a.Length; y <= a.Length; y++)
                        if ((x != 0 || y != 0) && x * x + y * y <= a.Length * a.Length + 1 && x * dx + y * dy >= 0)
                            tiles.Add((bx + x, by + y));
                break;
            case ZoneShape.Circle:
            case ZoneShape.Bite:
                int r = a.Shape == ZoneShape.Bite ? 0 : a.Length;
                for (int x = -r; x <= r; x++)
                    for (int y = -r; y <= r; y++)
                        if (x * x + y * y <= r * r + 1)
                            tiles.Add((tx + x, ty + y));
                break;
            case ZoneShape.Cone:
                for (int i = 1; i <= a.Length; i++)
                    for (int s = -i / 2 - 1; s <= i / 2 + 1; s++)
                        tiles.Add(((int)Math.Round(bx + dx * i - dy * s), (int)Math.Round(by + dy * i + dx * s)));
                break;
            case ZoneShape.LastLeap:
                for (int x = -a.Length; x <= a.Length; x++)
                    for (int y = -a.Length; y <= a.Length; y++)
                        if (x * x + y * y <= a.Length * a.Length + 1 && (PoolCenter.X + x, PoolCenter.Y + y) != SafeTile)
                            tiles.Add((PoolCenter.X + x, PoolCenter.Y + y));
                break;
        }
        return tiles.ToList();
    }

    /// <summary>The attacks it may pick in an act (the Last Leap is started by health, never picked).</summary>
    public static IEnumerable<BossAttack> Moves(int act) => Attacks.Where(a => a != LastLeap && act >= a.FirstAct && act <= a.LastAct);

    /// <summary>Fairness (Baddies' rule): a zone you can always walk out of in the hold, at the player's walking speed.</summary>
    public static bool CanEscape(BossAttack a, BossDifficulty d, float tilesPerSecond = 5f)
    {
        int worstTiles = a.Shape switch { ZoneShape.Line => (a.Width + 1) / 2 + 1, ZoneShape.Circle => a.Length + 1, ZoneShape.Cone => 3, ZoneShape.LastLeap => a.Length + 1, ZoneShape.HalfCircle => a.Length + 1, _ => 1 };
        double need = worstTiles / tilesPerSecond * 1000;
        return HoldMs(a, d, inDark: true) >= need && HoldMs(a, d, inDark: true) >= MinHoldMs(d);
    }
}
