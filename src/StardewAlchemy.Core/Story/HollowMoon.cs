namespace StardewAlchemy.Core.Story;

public enum MoonPhase { New, Waxing, Full, Waning }

/// <summary>
/// The Hollow Moon (docs/story/00-conventions.md): each player's own moon, counted from the day they picked up the
/// Strange Grey Fur, never from the calendar. A 14-day cycle: full 7 days after the start and every 14 days after;
/// waxing the 3 days before, waning the 3 days after, new the rest. The story can set the next full moon a fixed number
/// of nights ahead (scene 3.4: 7 nights), after which the cycle carries on from that night.
/// Days are the game's total days played (<c>Game1.Date.TotalDays</c>), so seasons and years don't matter.
/// </summary>
public readonly record struct HollowMoon(int StartDay, int? FullDay = null)
{
    public const int Cycle = 14, FirstFull = 7, Side = 3;

    /// <summary>The full-moon day the cycle is anchored on.</summary>
    public int Anchor => FullDay ?? StartDay + FirstFull;

    /// <summary>Days from the nearest full moon (negative before it).</summary>
    public int Offset(int day)
    {
        int d = ((day - Anchor) % Cycle + Cycle) % Cycle; // 0..13 after the last full
        return d > Cycle / 2 ? d - Cycle : d;
    }

    public MoonPhase PhaseOn(int day)
    {
        if (FullDay is int full && day < full && full - day > Side)
            return MoonPhase.New; // before a set countdown ends: the moon waits for it
        int o = Offset(day);
        return o == 0 ? MoonPhase.Full : o < 0 && o >= -Side ? MoonPhase.Waxing : o > 0 && o <= Side ? MoonPhase.Waning : MoonPhase.New;
    }

    /// <summary>Nights until the next full moon (0 on a full-moon day).</summary>
    public int NightsToFull(int day)
    {
        if (FullDay is int full && day <= full)
            return full - day;
        int d = ((Anchor - day) % Cycle + Cycle) % Cycle;
        return d;
    }

    /// <summary>The full moon is out on its day from 8 PM to 2 AM (clock 2000-2600), and up to 2 AM of the next day.</summary>
    public bool IsFullNight(int day, int time) =>
        (PhaseOn(day) == MoonPhase.Full && time >= 2000) || (PhaseOn(day - 1) == MoonPhase.Full && time < 600);

    public string Encode() => FullDay is int f ? $"{StartDay}|{f}" : StartDay.ToString();

    public static HollowMoon? Decode(string? s)
    {
        if (string.IsNullOrWhiteSpace(s))
            return null;
        var p = s.Split('|');
        if (!int.TryParse(p[0], out int start))
            return null;
        return p.Length > 1 && int.TryParse(p[1], out int full) ? new HollowMoon(start, full) : new HollowMoon(start);
    }
}
