namespace StardewAlchemy.Core.Forms;

/// <summary>What a form changes. Every number for a form lives here, with a test that pins it.</summary>
public sealed record FormRules(int SpeedBonus, bool BlocksTools)
{
    /// <summary>Werewolf: faster on its feet; paws can't hold tools or weapons. Doors, chests and menus still work.</summary>
    public static readonly FormRules Werewolf = new(SpeedBonus: 2, BlocksTools: true);

    public static readonly FormRules Human = new(SpeedBonus: 0, BlocksTools: false);

    /// <summary>The small forms (cat, crow, toad): no tools either; speed is set by the form (and the weather).</summary>
    public static FormRules Small(SmallForm form) => new(SpeedBonus: form.SpeedBonus, BlocksTools: true);

    public static FormRules For(string form) => form == FormState.Werewolf ? Werewolf : SmallForm.ByName(form) is { } small ? Small(small) : Human;
}

/// <summary>The werewolf's abilities (docs/werewolf-design.md). First guesses, tuned after play tests.</summary>
public static class WerewolfRules
{
    /// <summary>Lope: after this long moving one way, the werewolf breaks into a run and gets <see cref="LopeSpeedBonus"/> more speed.</summary>
    public const int LopeAfterMs = 1500;
    public const int LopeSpeedBonus = 2;

    /// <summary>Claw swipe damage by Combat level (0-10): 5-5 at level 0 up to 10-15 at level 10.</summary>
    public static (int Min, int Max) SwipeDamage(int combatLevel)
    {
        int level = Math.Clamp(combatLevel, 0, 10);
        return (5 + level / 2, 5 + level);
    }

    /// <summary>Energy each swipe hit costs when it hits something that isn't a monster (monsters are free).</summary>
    public const int SwipeEnergyOnObjects = 2;

    /// <summary>A tool-button press held longer than this starts a pounce charge instead of a swipe.</summary>
    public const int PounceHoldMs = 250;
    public const int PounceEnergy = 6;
    public const int PounceCooldownMs = 3000;
    public const int PounceTiles = 3;

    /// <summary>Pounce damage: half again the swipe's.</summary>
    public static (int Min, int Max) PounceDamage(int combatLevel)
    {
        var (min, max) = SwipeDamage(combatLevel);
        return (min * 3 / 2, max * 3 / 2);
    }

    /// <summary>Sniff: hold the action button this long with nothing to talk to or open.</summary>
    public const int SniffHoldMs = 500;
    public const int SniffRadiusTiles = 8;
    public const int SniffMarkMs = 10_000;

    public const int DigEnergy = 3;

    public const int HowlRadiusTiles = 5;
    public const int HowlStunMs = 2000;
    public const int HowlCooldownMs = 10_000;

    /// <summary>Random fidgets after standing still this long (P2).</summary>
    public const int FidgetAfterMs = 8000;

    /// <summary>A villager reacts again only after this long.</summary>
    public const int VillagerReactCooldownMs = 8000;
    /// <summary>Villagers react when a werewolf comes this close (pixels; a tile is 64).</summary>
    public const int VillagerReactDistance = 96;

    /// <summary>How long a hurt flinch shows after losing health.</summary>
    public static int HurtMs => WerewolfSets.Hurt.DurationMs;

    /// <summary>Changing into a werewolf: the burst (the form swaps behind its frame 3), then shake, then howl.</summary>
    public static int ChangeInMs => WerewolfEffect.BurstSwapMs + WerewolfSets.Shake.DurationMs + WerewolfSets.Howl.DurationMs;

    /// <summary>Changing back: the burst only.</summary>
    public static int ChangeOutMs => WerewolfEffect.TransformBurst.DurationMs;

    /// <summary>Faint holds its last frame this long before the werewolf sleeps.</summary>
    public const int FaintThenSleepMs = 1500;
}
