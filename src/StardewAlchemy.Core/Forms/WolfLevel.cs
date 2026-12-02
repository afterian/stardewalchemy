namespace StardewAlchemy.Core.Forms;

/// <summary>A wolf level's unlock (docs/wolf-levels.md). Text is i18n <c>wolflevel.perk.&lt;Id&gt;.name/.text</c>.</summary>
public sealed record WolfPerk(int Level, string Id);

/// <summary>
/// The werewolf's own level, 0-10 (docs/wolf-levels.md): wolf XP comes from the player's combat and farming XP, each level
/// raises the claws' damage and unlocks one perk, and at level 10 the claws hit like the best weapons. Every number for
/// the wolf levels lives here, with a test that pins it.
/// </summary>
public static class WolfLevel
{
    public const int Max = 10;

    /// <summary>Total wolf XP needed for each level (index = level).</summary>
    public static readonly int[] XpFor = { 0, 100, 300, 650, 1150, 1850, 2800, 4000, 5500, 7400, 10000 };

    /// <summary>Claw swipe damage per hit (each swipe hits twice) above ground, by level.</summary>
    public static readonly (int Min, int Max)[] Swipe =
    {
        (5, 8), (8, 12), (11, 16), (15, 21), (19, 26), (24, 32), (30, 39), (36, 47), (43, 56), (51, 66), (60, 80),
    };

    /// <summary>
    /// Underground (the Mines, Skull Cavern and the Volcano): twice the surface damage at level 0, fading to 1.25x at
    /// level 10, so a level 10 wolf hits like the Infinity Blade (80-100) there and the Galaxy Sword (60-80) above.
    /// </summary>
    public static readonly (int Min, int Max)[] SwipeUnderground =
    {
        (10, 16), (15, 23), (20, 30), (26, 36), (32, 44), (39, 52), (46, 60), (52, 68), (59, 77), (66, 86), (75, 100),
    };

    public static readonly WolfPerk ThickFur = new(1, "thickfur");
    public static readonly WolfPerk KeenNose = new(2, "keennose");
    public static readonly WolfPerk FleetPaws = new(3, "fleetpaws");
    public static readonly WolfPerk SavagePounce = new(4, "savagepounce");
    public static readonly WolfPerk MoonBlood = new(5, "moonblood");
    public static readonly WolfPerk DreadHowl = new(6, "dreadhowl");
    public static readonly WolfPerk RendingClaws = new(7, "rendingclaws");
    public static readonly WolfPerk BloodFrenzy = new(8, "bloodfrenzy");
    public static readonly WolfPerk AlphaLope = new(9, "alphalope");
    public static readonly WolfPerk Moonfang = new(10, "moonfang");

    public static readonly WolfPerk[] Perks = { ThickFur, KeenNose, FleetPaws, SavagePounce, MoonBlood, DreadHowl, RendingClaws, BloodFrenzy, AlphaLope, Moonfang };

    public static bool Has(int level, WolfPerk perk) => level >= perk.Level;

    public static WolfPerk? PerkAt(int level) => Perks.FirstOrDefault(p => p.Level == level);

    // ---- Levels from XP ----

    public static int LevelFor(int xp)
    {
        int level = 0;
        while (level < Max && xp >= XpFor[level + 1])
            level++;
        return level;
    }

    /// <summary>How far into the current level (XP into it, XP the level spans); at max level both are 0.</summary>
    public static (int Into, int Span) Progress(int xp)
    {
        int level = LevelFor(xp);
        if (level >= Max)
            return (0, 0);
        return (xp - XpFor[level], XpFor[level + 1] - XpFor[level]);
    }

    // ---- Where wolf XP comes from ----

    /// <summary>Combat XP earned as a wolf counts in full, as a human half; farming XP a quarter, at most this much a day.</summary>
    public const int FarmingDailyCap = 75;

    /// <summary>
    /// Wolf XP from new combat and farming XP. <paramref name="farmingToday"/> is the wolf XP farming already gave today;
    /// returns the wolf XP gained and the new farming total for today. Fractions carry in <paramref name="remainder"/>
    /// (in quarter points) so small gains are never lost.
    /// </summary>
    public static (int Gained, int FarmingToday) Gain(int combatXp, bool asWolf, int farmingXp, int farmingToday, ref int remainder)
    {
        // Work in quarter points: wolf combat 4 per XP, human combat 2, farming 1.
        int quarters = remainder + Math.Max(0, combatXp) * (asWolf ? 4 : 2);
        int farmQuarters = Math.Max(0, farmingXp);
        int farmRoom = Math.Max(0, FarmingDailyCap - farmingToday) * 4;
        farmQuarters = Math.Min(farmQuarters, farmRoom);
        int farmBefore = farmingToday * 4;
        quarters += farmQuarters;
        int gained = quarters / 4;
        remainder = quarters % 4;
        int farmGained = (farmBefore + farmQuarters) / 4;
        return (gained, Math.Min(FarmingDailyCap, farmGained));
    }

    /// <summary>The level an existing save starts at, and what the wolf gets on its first change: from the farmer's XP, at most level 5.</summary>
    public const int SeedCapLevel = 5;

    public static int SeedXp(int combatXp, int farmingXp) => Math.Min(XpFor[SeedCapLevel], Math.Max(0, combatXp) / 2 + Math.Max(0, farmingXp) / 4);

    // ---- What each level does ----

    public static (int Min, int Max) SwipeDamage(int level, bool underground)
    {
        int l = Math.Clamp(level, 0, Max);
        return underground ? SwipeUnderground[l] : Swipe[l];
    }

    /// <summary>Pounce: half again the swipe's (one hit on each tile it lands on).</summary>
    public static (int Min, int Max) PounceDamage(int level, bool underground)
    {
        var (min, max) = SwipeDamage(level, underground);
        return (min * 3 / 2, max * 3 / 2);
    }

    /// <summary>Moonfang's shockwave: twice the pounce, over the 5x5 tiles around the landing.</summary>
    public static (int Min, int Max) MoonfangDamage(int level, bool underground)
    {
        var (min, max) = PounceDamage(level, underground);
        return (min * 2, max * 2);
    }

    /// <summary>Hold the pounce this long (from the press) for Moonfang.</summary>
    public const int MoonfangHoldMs = 1000;
    public const int MoonfangRadiusTiles = 2;
    public const int MoonfangStunMs = 1000;

    public static int Defense(int level) => Has(level, ThickFur) ? 1 : 0;

    /// <summary>Extra speed on top of the werewolf's own +2.</summary>
    public static int SpeedBonus(int level) => Has(level, FleetPaws) ? 1 : 0;

    public static int SniffRadiusTiles(int level) => Has(level, KeenNose) ? 12 : WerewolfRules.SniffRadiusTiles;

    public static int PounceCooldownMs(int level) => Has(level, SavagePounce) ? 2000 : WerewolfRules.PounceCooldownMs;

    /// <summary>Tiles around the landing that the pounce hits: 0 = the landing tile and the one in front, 1 = all nine around.</summary>
    public static int PounceRadiusTiles(int level) => Has(level, SavagePounce) ? 1 : 0;

    /// <summary>Moon Blood: one health back this often (0 = none).</summary>
    public static int RegenEveryMs(int level) => Has(level, MoonBlood) ? 2000 : 0;

    public static (int RadiusTiles, int StunMs, int CooldownMs) Howl(int level) =>
        Has(level, DreadHowl) ? (8, 3000, 7000) : (WerewolfRules.HowlRadiusTiles, WerewolfRules.HowlStunMs, WerewolfRules.HowlCooldownMs);

    public static (float Chance, float Power) Crit(int level) => Has(level, RendingClaws) ? (0.08f, 3f) : (0.02f, 2f);

    public static int KillHeal(int level) => Has(level, BloodFrenzy) ? 5 : 0;

    public static int LopeAfterMs(int level) => Has(level, AlphaLope) ? WerewolfRules.LopeAfterMs / 2 : WerewolfRules.LopeAfterMs;

    public static int LopeSpeedBonus(int level) => Has(level, AlphaLope) ? 3 : WerewolfRules.LopeSpeedBonus;

    // ---- Claws as tools ----

    /// <summary>
    /// The claws chop and mine like an axe and pickaxe of this upgrade level (0 basic, 1 copper, 2 steel, 3 gold,
    /// 4 iridium), by wolf level: large stumps from level 2, large logs and boulders from 4, meteorites from 7, and
    /// iridium strength at 10. Each swipe is two hits, so the claws work about twice as fast as one swing of that tool.
    /// </summary>
    public static readonly int[] ClawTool = { 0, 0, 1, 1, 2, 2, 2, 3, 3, 3, 4 };

    public static int ClawToolLevel(int level) => ClawTool[Math.Clamp(level, 0, Max)];

    /// <summary>The first wolf level whose claws are as strong as a tool of this upgrade level.</summary>
    public static int LevelForClawTool(int toolLevel)
    {
        for (int l = 0; l <= Max; l++)
            if (ClawTool[l] >= toolLevel)
                return l;
        return Max + 1;
    }

    // ---- Saved state ----

    /// <summary>Kept on the player (shared in co-op): wolf XP, the XP last seen, today's farming wolf XP and its day.</summary>
    public const string ModDataKey = BuildInfo.UniqueId + "/WolfLevel";
}

/// <summary>The wolf level state saved on a player: "xp,lastCombat,lastFarming,farmingToday,day,remainder".</summary>
public sealed record WolfXpState(int Xp, int LastCombat, int LastFarming, int FarmingToday, int Day, int Remainder)
{
    public int Level => WolfLevel.LevelFor(Xp);

    public string Encode() => $"{Xp},{LastCombat},{LastFarming},{FarmingToday},{Day},{Remainder}";

    public static WolfXpState? Decode(string? stored)
    {
        if (string.IsNullOrEmpty(stored))
            return null;
        var parts = stored.Split(',');
        if (parts.Length < 6)
            return null;
        var n = new int[6];
        for (int i = 0; i < 6; i++)
            if (!int.TryParse(parts[i], out n[i]))
                return null;
        return new WolfXpState(Math.Max(0, n[0]), n[1], n[2], n[3], n[4], Math.Clamp(n[5], 0, 3));
    }

    /// <summary>A new wolf: seeded from the farmer's XP so far.</summary>
    public static WolfXpState Start(int combatXp, int farmingXp, int day) => new(WolfLevel.SeedXp(combatXp, farmingXp), combatXp, farmingXp, 0, day, 0);

    /// <summary>Catches up with the farmer's XP now; <paramref name="asWolf"/> says whether new combat XP was earned as a wolf.</summary>
    public WolfXpState Update(int combatXp, int farmingXp, bool asWolf, int day)
    {
        int combat = combatXp - LastCombat, farming = farmingXp - LastFarming;
        int today = day == Day ? FarmingToday : 0;
        if (combat <= 0 && farming <= 0)
            return day == Day && combatXp == LastCombat && farmingXp == LastFarming ? this : this with { LastCombat = combatXp, LastFarming = farmingXp, FarmingToday = today, Day = day };
        int rem = Remainder;
        var (gained, farmToday) = WolfLevel.Gain(combat, asWolf, farming, today, ref rem);
        return new WolfXpState(Math.Min(int.MaxValue / 2, Xp + gained), combatXp, farmingXp, farmToday, day, rem);
    }
}
