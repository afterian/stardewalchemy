namespace StardewAlchemy.Core.Forms;

/// <summary>
/// The small fun forms (art list row 56): a cat, a crow and a toad, one tonic each. Light on purpose: you're small and
/// quick, can't use tools, and the tool button does the form's trick. Every number lives here, with a test that pins it.
/// </summary>
/// <param name="Name">The form's name, as stored in <see cref="FormState"/>.</param>
/// <param name="Sheet">The art team's sheet: 16x16 cells, stand + walk 1-4 across, rows down, right, up, left.</param>
/// <param name="SpeedBonus">Extra speed while in the form.</param>
/// <param name="Sound">The base-game sound for the trick (sound-list.md: base-game sounds for now).</param>
/// <param name="WalkFrameMs">How long each walk frame shows.</param>
/// <param name="Hours">How long one tonic lasts (game hours); each potency step adds <see cref="SmallForm.HoursPerPotency"/>.</param>
public sealed record SmallForm(string Name, string Sheet, int SpeedBonus, string Sound, int WalkFrameMs, int Hours)
{
    public const int Cell = 16, WalkFrames = 4;

    /// <summary>The feet on a cell: bottom middle.</summary>
    public const int OriginX = 8, OriginY = 16;

    public const int HoursPerPotency = 2;

    /// <summary>The cat: villagers nearby melt when it meows (a heart, and a little friendship once a day each).</summary>
    public static readonly SmallForm Cat = new("cat", "form-cat", SpeedBonus: 1, Sound: "cat", WalkFrameMs: 120, Hours: 4);

    /// <summary>The crow: the fastest; its caw sometimes turns up something shiny.</summary>
    public static readonly SmallForm Crow = new("crow", "form-crow", SpeedBonus: 2, Sound: "crow", WalkFrameMs: 90, Hours: 4);

    /// <summary>The toad: slow on land, quick in the rain; its trick is a big hop and a croak.</summary>
    public static readonly SmallForm Toad = new("toad", "form-toad", SpeedBonus: 0, Sound: "croak", WalkFrameMs: 140, Hours: 4);

    public static readonly SmallForm[] All = { Cat, Crow, Toad };

    public static SmallForm? ByName(string? name) => All.FirstOrDefault(f => f.Name == name);

    /// <summary>The sheet row for a game facing (0 up, 1 right, 2 down, 3 left); the sheet's rows are down, right, up, left.</summary>
    public static int Row(int facing) => facing switch { 0 => 2, 1 => 1, 3 => 3, _ => 0 };

    /// <summary>The sheet column: 0 standing, 1-4 walking.</summary>
    public int Column(bool moving, double ms) => moving ? 1 + (int)(Math.Max(0, ms) / WalkFrameMs) % WalkFrames : 0;

    /// <summary>The source cell's top-left on the sheet.</summary>
    public (int X, int Y) Source(int facing, bool moving, double ms) => (Column(moving, ms) * Cell, Row(facing) * Cell);

    /// <summary>When a tonic drunk at <paramref name="time"/> (HHMM) wears off: its hours later, never past 2 AM.</summary>
    public int EndsAt(int time, int potency)
    {
        int hours = Hours + HoursPerPotency * Math.Clamp(potency, 0, 2);
        return Math.Min(2600, time + hours * 100);
    }

    /// <summary>Speed in this form; the toad gets <see cref="SmallFormRules.ToadRainBonus"/> more in the rain.</summary>
    public int Speed(bool raining) => SpeedBonus + (this == Toad && raining ? SmallFormRules.ToadRainBonus : 0);
}

public static class SmallFormRules
{
    /// <summary>The trick can't be spammed: one every this long.</summary>
    public const int TrickCooldownMs = 700;

    /// <summary>Cat: villagers within this many tiles react to the meow.</summary>
    public const int MeowRadiusTiles = 3;

    /// <summary>Cat: friendship from each villager the first time they hear it each day.</summary>
    public const int MeowFriendship = 5;

    /// <summary>Crow: the chance a caw finds something shiny, at most <see cref="ShiniesPerDay"/> a day.</summary>
    public const double ShinyChance = 0.25;
    public const int ShiniesPerDay = 3;

    /// <summary>Crow: what turns up (quartz, earth crystal, frozen tear, fire quartz, a copper ore).</summary>
    public static readonly string[] Shinies = { "(O)80", "(O)86", "(O)84", "(O)82", "(O)378" };

    /// <summary>Toad: extra speed in the rain.</summary>
    public const int ToadRainBonus = 2;

    /// <summary>Toad: the hop's jump velocity (the game's default jump is 8).</summary>
    public const float ToadHop = 10f;

    /// <summary>Crow: a little flap.</summary>
    public const float CrowFlap = 5f;
}

/// <summary>
/// The Wolfman (art list rows 54-55): the werewolf form stands up in the Mines and the Volcano, a bigger fighter whose
/// claws hit harder there. Same form, same abilities; only the body and the swipe's damage change.
/// </summary>
public static class Wolfman
{
    public const string Sheet = "wolfman", AttackSheet = "wolfman-attack";
    public const int Width = 32, Height = 48, AttackWidth = 48, AttackHeight = 48;
    public const int OriginX = 16, OriginY = 48, AttackOriginX = 24, AttackOriginY = 48;
    public const int WalkFrameMs = 130, AttackFrames = 5;

    /// <summary>Swipe damage underground: twice the werewolf's.</summary>
    public const int DamageMultiplier = 2;

    public static (int Min, int Max) SwipeDamage(int combatLevel)
    {
        var (min, max) = WerewolfRules.SwipeDamage(combatLevel);
        return (min * DamageMultiplier, max * DamageMultiplier);
    }

    /// <summary>The walk sheet's cell (rows down, right, up, left like the small forms).</summary>
    public static (int X, int Y) Source(int facing, bool moving, double ms)
    {
        int col = moving ? 1 + (int)(Math.Max(0, ms) / WalkFrameMs) % 4 : 0;
        return (col * Width, SmallForm.Row(facing) * Height);
    }

    /// <summary>The claw swipe's cell, spread over the swipe's length: gather, windup, strike, follow-through, recover.</summary>
    public static (int X, int Y) AttackSource(int facing, double ms, int durationMs)
    {
        int frame = durationMs <= 0 ? 0 : Math.Clamp((int)(ms * AttackFrames / durationMs), 0, AttackFrames - 1);
        return (frame * AttackWidth, SmallForm.Row(facing) * AttackHeight);
    }
}
