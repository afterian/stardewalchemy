namespace StardewAlchemy.Core.Forms;

/// <summary>What a werewolf player is doing this frame, as the animator needs it. Times are milliseconds.</summary>
public readonly record struct WolfPose
{
    /// <summary>The ability playing (a <see cref="WerewolfActions"/> name), or null; and how long ago it started.</summary>
    public string? Action { get; init; }
    public double ActionMs { get; init; }

    /// <summary>Time since the player last lost health, or null.</summary>
    public double? SinceHurtMs { get; init; }

    /// <summary>Time since the player started passing out, or null.</summary>
    public double? FaintingMs { get; init; }

    public bool Eating { get; init; }
    public double EatingMs { get; init; }
    public bool HoldingUp { get; init; }
    public double HoldingUpMs { get; init; }
    public bool Sitting { get; init; }
    public bool InBed { get; init; }
    public bool Swimming { get; init; }
    public bool Moving { get; init; }

    /// <summary>How long the player has moved without stopping, turning or bumping into something.</summary>
    public double MovingOneWayMs { get; init; }

    /// <summary>When the lope starts for this wolf (its level's Alpha Lope halves it); null = the usual.</summary>
    public int? LopeAfterMs { get; init; }

    /// <summary>Time for looping sets (walk, idle, swim...): any steady clock.</summary>
    public double ClockMs { get; init; }
}

/// <summary>The abilities the code starts (werewolf-design.md); each plays a clip for a set time.</summary>
public static class WerewolfActions
{
    public const string ChangeIn = "change-in", PounceCharge = "pounce-charge", PounceLeap = "pounce-leap", Swipe = "swipe",
        Howl = "howl", Dig = "dig", Sniff = "sniff", FidgetA = "fidget-a", FidgetB = "fidget-b", FidgetC = "fidget-c";

    public static readonly string[] All = { ChangeIn, PounceCharge, PounceLeap, Swipe, Howl, Dig, Sniff, FidgetA, FidgetB, FidgetC };

    /// <summary>Sniffing plays two loops of the sniff set.</summary>
    public static int SniffMs => WerewolfSets.Sniff.DurationMs * 2;

    /// <summary>How long an action plays; null = until the code ends it (the pounce charge, held as long as the button is).</summary>
    public static int? DurationMs(string action) => action switch
    {
        ChangeIn => WerewolfSets.Shake.DurationMs + WerewolfSets.Howl.DurationMs,
        PounceCharge => null,
        PounceLeap => WerewolfSets.PounceLeap.DurationMs,
        Swipe => WerewolfSets.Swipe.DurationMs,
        Howl => WerewolfSets.Howl.DurationMs,
        Dig => WerewolfSets.Dig.DurationMs,
        Sniff => SniffMs,
        FidgetA => WerewolfSets.FidgetA.DurationMs,
        FidgetB => WerewolfSets.FidgetB.DurationMs,
        FidgetC => WerewolfSets.FidgetC.DurationMs,
        _ => 0,
    };

    public static bool IsKnown(string? action) => action != null && All.Contains(action);

    /// <summary>True when an action has played out (the charge never does by itself).</summary>
    public static bool IsOver(string action, double ms) => DurationMs(action) is int d && ms >= d;

    /// <summary>The fidget to play, picked from any number (a random roll).</summary>
    public static string Fidget(int roll) => new[] { FidgetA, FidgetB, FidgetC }[Math.Abs(roll % 3)];
}

/// <summary>
/// Picks the clip and the time into it for a werewolf, in werewolf-design.md's order: changing &gt; hurt &gt; faint &gt;
/// pounce &gt; swipe &gt; howl &gt; dig &gt; sniff &gt; eat &gt; hold up &gt; sit &gt; sleep &gt; swim &gt; lope &gt; walk &gt; idle
/// (&gt; fidget, which the code starts as an action after standing still).
/// </summary>
public static class FormAnimator
{
    public static (WerewolfClip Clip, double Ms) Choose(WolfPose p)
    {
        string? action = WerewolfActions.IsKnown(p.Action) && !WerewolfActions.IsOver(p.Action!, p.ActionMs) ? p.Action : null;

        if (action == WerewolfActions.ChangeIn)
            return p.ActionMs < WerewolfSets.Shake.DurationMs
                ? (WerewolfSets.Shake, p.ActionMs)
                : (WerewolfSets.Howl, p.ActionMs - WerewolfSets.Shake.DurationMs);
        if (p.SinceHurtMs is double hurt && hurt < WerewolfRules.HurtMs)
            return (WerewolfSets.Hurt, hurt);
        if (p.FaintingMs is double faint)
            return faint < WerewolfSets.Faint.DurationMs + WerewolfRules.FaintThenSleepMs
                ? (WerewolfSets.Faint, faint)
                : (WerewolfSets.Sleep, faint);
        if (action != null)
        {
            var clip = action switch
            {
                WerewolfActions.PounceCharge => WerewolfSets.PounceCharge,
                WerewolfActions.PounceLeap => WerewolfSets.PounceLeap,
                WerewolfActions.Swipe => WerewolfSets.Swipe,
                WerewolfActions.Howl => WerewolfSets.Howl,
                WerewolfActions.Dig => WerewolfSets.Dig,
                WerewolfActions.Sniff => WerewolfSets.Sniff,
                WerewolfActions.FidgetA => WerewolfSets.FidgetA,
                WerewolfActions.FidgetB => WerewolfSets.FidgetB,
                _ => WerewolfSets.FidgetC,
            };
            // A fidget gives way as soon as the player does anything else.
            bool fidget = clip.Sheet == WerewolfSets.FidgetSheet;
            if (!fidget || !(p.Moving || p.Eating || p.HoldingUp || p.Sitting || p.InBed || p.Swimming))
                return (clip, p.ActionMs);
        }
        if (p.Eating)
            return (WerewolfSets.Eat, p.EatingMs);
        if (p.HoldingUp)
            return (WerewolfSets.HoldUp, p.HoldingUpMs);
        if (p.Sitting)
            return (WerewolfSets.Sit, 0);
        if (p.InBed && !p.Moving)
            return (WerewolfSets.Sleep, p.ClockMs);
        if (p.Swimming)
            return (WerewolfSets.Swim, p.ClockMs);
        int lopeAfter = p.LopeAfterMs ?? WerewolfRules.LopeAfterMs;
        if (p.Moving && p.MovingOneWayMs >= lopeAfter)
            return (WerewolfSets.Lope, p.MovingOneWayMs - lopeAfter);
        if (p.Moving)
            return (WerewolfSets.Walk, p.ClockMs);
        return (WerewolfSets.Idle, p.ClockMs);
    }

    /// <summary>True when the lope speed applies.</summary>
    public static bool IsLoping(WolfPose p) => Choose(p).Clip == WerewolfSets.Lope;
}
