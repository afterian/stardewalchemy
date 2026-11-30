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
}
