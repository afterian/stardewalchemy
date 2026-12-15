namespace StardewAlchemy.Core.Witchcraft;

/// <summary>What a drunk buff brew gives, by strength (1 plain, 2-3 with add-ins). Numbers are first guesses.</summary>
public sealed record BuffEffect(string Brew, int Speed, int Luck, int Defense, int MagneticRadius, bool NightVision, int BuffIconIndex)
{
    public string BuffId => Ids.Of("Buff_" + Brew);
}

public static class BrewEffects
{
    /// <summary>A plain brew lasts 4 game hours; each potency step adds half again.</summary>
    public const int BaseGameMinutes = 240;

    /// <summary>Buff duration in milliseconds of play (the game counts 700 ms for each game minute).</summary>
    public static int DurationMs(int potency) => BaseGameMinutes * (2 + Math.Clamp(potency, 0, 2)) / 2 * 700;

    /// <summary>The effect of a buff or debuff brew at a potency (0-2, the bottle's quality); null for brews that aren't buffs.</summary>
    public static BuffEffect? For(string brew, int potency)
    {
        int s = Math.Clamp(potency, 0, 2) + 1;
        return brew switch
        {
            "OwlsEye" => new BuffEffect(brew, 0, 0, 0, 0, true, 0),
            "LuckyClover" => new BuffEffect(brew, 0, s, 0, 0, false, 1),
            "FeatherStep" => new BuffEffect(brew, s, 0, 0, 0, false, 2),
            "IronSkin" => new BuffEffect(brew, 0, 0, 1 + 2 * s, 0, false, 3),
            "MagnetTonic" => new BuffEffect(brew, 0, 0, 0, 64 * (1 + s), false, 4),
            "SleepySyrup" => new BuffEffect(brew, -s - 1, 0, 0, 0, false, 5),
            _ => null,
        };
    }

    /// <summary>Owl's Eye's light radius (tiles) by potency.</summary>
    public static float NightVisionRadius(int potency) => 4f + Math.Clamp(potency, 0, 2);

    /// <summary>How long a prank lasts on a villager or player (game minutes), by potency.</summary>
    public static int PrankMinutes(int potency) => 60 * (1 + Math.Clamp(potency, 0, 2));

    /// <summary>Pranks that last until the target goes to bed, whatever the potency.</summary>
    public static bool PrankLastsAllDay(string kind) => kind is "UltraSmelling" or "SuperFartBomb";

    /// <summary>The gap between two farts (ms of play): shortest and longest. Stronger bombs fart more often.</summary>
    public static (int Min, int Max) FartGapMs(int potency)
    {
        int p = Math.Clamp(potency, 0, 2);
        return (4000 - 1000 * p, 7000 - 1500 * p);
    }

    /// <summary>A fart cloud's draw scale (the game draws at 4): every fart is big, gold ones are huge.</summary>
    public static float FartCloudScale(int potency) => 4f + Math.Clamp(potency, 0, 2);

    /// <summary>The gap between two stink wisps rising off someone (ms of play). Stronger brews reek thicker.</summary>
    public static int StinkGapMs(int potency) => 700 - 150 * Math.Clamp(potency, 0, 2);

    /// <summary>How many stink wisps rise in each burst: 2, or 3 from a gold bottle.</summary>
    public static int StinkWispsPerBurst(int potency) => 2 + Math.Clamp(potency, 0, 2) / 2;
}
