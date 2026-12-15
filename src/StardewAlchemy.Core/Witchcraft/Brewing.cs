namespace StardewAlchemy.Core.Witchcraft;

/// <summary>What fills the pot first.</summary>
public enum BrewBase { None, Water, Milk }

/// <summary>What a brew does when used.</summary>
public enum BrewKind { Transform, Cure, Buff, Debuff, Prank }

/// <summary>
/// A cauldron recipe: a base, one main ingredient, the cauldron power it needs, how long it brews (game minutes),
/// how many bottles it makes, and the colour the brew is tinted (the art team's grayscale brew surface).
/// </summary>
public sealed record BrewRecipe(string Name, WitchItem Output, BrewBase Base, string[] Mains, int Power, int Minutes, int Doses,
    (byte R, byte G, byte B) Color, BrewKind Kind)
{
    /// <summary>Known from the start of the witchcraft (the cauldron) unless the story teaches it.</summary>
    public string LearnFlag => Ids.Flag("Recipe_" + Name);
    public bool Accepts(BrewBase b) => Base == BrewBase.None || Base == b;
}

/// <summary>An add-in: makes a brew more potent (stronger and longer: the bottle's quality star) or fill one more bottle.</summary>
public sealed record AddIn(string ItemId, string Name, int Potency, int ExtraDoses);

/// <summary>What comes out of a finished brew. Potency 0-2 is the bottles' quality: normal, silver, gold.</summary>
public readonly record struct BrewResult(BrewRecipe Recipe, int Potency, int Doses)
{
    /// <summary>The game's quality number for a potency (0 normal, 1 silver, 2 gold).</summary>
    public int Quality => Potency;
}

public static class Brewing
{
    public const string Milk = "(O)184", LargeMilk = "(O)186", GoatMilk = "(O)436", LargeGoatMilk = "(O)438";
    public static readonly string[] MilkIds = { Milk, LargeMilk, GoatMilk, LargeGoatMilk };

    /// <summary>
    /// The first brew (user, 2026-12-01: "really early, like water plus one of the fur pieces"): water and any fur, from
    /// the story's first strange fur and the tuft by Marnie's coop to wolf fur, with no cauldron power needed.
    /// </summary>
    public static readonly BrewRecipe WerewolfDraught = new("WerewolfDraught", WitchItems.WerewolfDraught, BrewBase.Water,
        new[] { WitchItems.WolfFur.QualifiedId, Ids.Object("HollowWolfFur"), Ids.Object("StrangeFur"), Ids.Object("GreyFurTuft") }, 0, 120, 2, (150, 160, 190), BrewKind.Transform);
    public static readonly BrewRecipe WolfsbaneDraught = new("WolfsbaneDraught", WitchItems.WolfsbaneDraught, BrewBase.Water,
        new[] { WitchItems.Wolfsbane.QualifiedId }, 2, 120, 2, (110, 70, 160), BrewKind.Cure);

    public static readonly BrewRecipe OwlsEye = new("OwlsEye", WitchItems.OwlsEye, BrewBase.Water, new[] { WitchItems.Moonpetal.QualifiedId }, 4, 120, 2, (230, 200, 90), BrewKind.Buff);
    public static readonly BrewRecipe LuckyClover = new("LuckyClover", WitchItems.LuckyClover, BrewBase.Water, new[] { "(O)446" }, 10, 180, 2, (90, 200, 100), BrewKind.Buff);
    public static readonly BrewRecipe FeatherStep = new("FeatherStep", WitchItems.FeatherStep, BrewBase.Water, new[] { "(O)444" }, 4, 120, 2, (160, 220, 240), BrewKind.Buff);
    public static readonly BrewRecipe IronSkin = new("IronSkin", WitchItems.IronSkin, BrewBase.Milk, new[] { "(O)335" }, 8, 180, 2, (150, 150, 160), BrewKind.Buff);
    public static readonly BrewRecipe MagnetTonic = new("MagnetTonic", WitchItems.MagnetTonic, BrewBase.Water, new[] { "(O)380" }, 6, 120, 2, (200, 80, 80), BrewKind.Buff);
    public static readonly BrewRecipe SleepySyrup = new("SleepySyrup", WitchItems.SleepySyrup, BrewBase.Milk, new[] { WitchItems.MandrakeRoot.QualifiedId }, 4, 120, 3, (190, 150, 220), BrewKind.Debuff);

    public static readonly BrewRecipe ToadJar = new("ToadJar", WitchItems.ToadJar, BrewBase.Water, new[] { "(O)153" }, 3, 60, 2, (90, 150, 60), BrewKind.Prank);
    public static readonly BrewRecipe SqueakyPowder = new("SqueakyPowder", WitchItems.SqueakyPowder, BrewBase.None, new[] { "(O)767" }, 5, 60, 2, (240, 170, 200), BrewKind.Prank);
    public static readonly BrewRecipe SneezingSnuff = new("SneezingSnuff", WitchItems.SneezingSnuff, BrewBase.None, new[] { "(O)22" }, 5, 60, 2, (220, 210, 120), BrewKind.Prank);
    public static readonly BrewRecipe HatSwapCharm = new("HatSwapCharm", WitchItems.HatSwapCharm, BrewBase.Water, new[] { "(O)428" }, 12, 180, 1, (120, 180, 230), BrewKind.Prank);

    /// <summary>The all-day pranks: water and Trash for the stink, water and a Green Bean for the farts.</summary>
    public static readonly BrewRecipe UltraSmelling = new("UltraSmelling", WitchItems.UltraSmelling, BrewBase.Water, new[] { "(O)168" }, 5, 90, 2, (130, 150, 60), BrewKind.Prank);
    public static readonly BrewRecipe SuperFartBomb = new("SuperFartBomb", WitchItems.SuperFartBomb, BrewBase.Water, new[] { "(O)188" }, 6, 90, 2, (150, 130, 70), BrewKind.Prank);

    /// <summary>The small forms' tonics: a sardine for the cat, corn for the crow, seaweed for the toad.</summary>
    public static readonly BrewRecipe CatTonic = new("CatTonic", WitchItems.CatTonic, BrewBase.Milk, new[] { "(O)131" }, 4, 120, 2, (70, 60, 90), BrewKind.Transform);
    public static readonly BrewRecipe CrowTonic = new("CrowTonic", WitchItems.CrowTonic, BrewBase.Water, new[] { "(O)270" }, 4, 120, 2, (50, 60, 90), BrewKind.Transform);
    public static readonly BrewRecipe ToadTonic = new("ToadTonic", WitchItems.ToadTonic, BrewBase.Water, new[] { "(O)152" }, 4, 120, 2, (110, 150, 60), BrewKind.Transform);

    /// <summary>The tonic for each small form.</summary>
    public static readonly (BrewRecipe Recipe, Forms.SmallForm Form)[] FormTonics =
        { (CatTonic, Forms.SmallForm.Cat), (CrowTonic, Forms.SmallForm.Crow), (ToadTonic, Forms.SmallForm.Toad) };

    public static Forms.SmallForm? FormFor(WitchItem item) => FormTonics.FirstOrDefault(t => t.Recipe.Output == item).Form;

    public static readonly BrewRecipe[] All =
    {
        WerewolfDraught, WolfsbaneDraught, OwlsEye, LuckyClover, FeatherStep, IronSkin, MagnetTonic, SleepySyrup,
        ToadJar, SqueakyPowder, SneezingSnuff, HatSwapCharm, CatTonic, CrowTonic, ToadTonic, UltraSmelling, SuperFartBomb,
    };

    public static readonly AddIn[] AddIns =
    {
        new(WitchItems.Moonpetal.QualifiedId, "Moonpetal", Potency: 1, ExtraDoses: 0),
        new("(O)340", "Honey", Potency: 1, ExtraDoses: 0),
        new(WitchItems.MandrakeRoot.QualifiedId, "MandrakeRoot", Potency: 1, ExtraDoses: 0),
        new("(O)92", "Sap", Potency: 0, ExtraDoses: 1),
    };

    public const int MaxAddIns = 2;

    /// <summary>A more potent brew needs this much more power for each step.</summary>
    public const int PowerPerPotency = 4;

    public const int MaxPotency = 2;

    public static BrewBase BaseOf(string? qualifiedId) => qualifiedId != null && MilkIds.Contains(qualifiedId) ? BrewBase.Milk : BrewBase.None;

    public static BrewRecipe? ForMain(string? qualifiedMainId) => qualifiedMainId == null ? null : All.FirstOrDefault(r => r.Mains.Contains(qualifiedMainId));

    public static AddIn? AddInFor(string? qualifiedId) => qualifiedId == null ? null : AddIns.FirstOrDefault(a => a.ItemId == qualifiedId);

    public static bool IsIngredient(string? qualifiedId) => ForMain(qualifiedId) != null || AddInFor(qualifiedId) != null;

    /// <summary>Why a brew can't start ("" = it can), as an i18n key under cauldron.why.</summary>
    public static string WhyNot(CauldronState s, int power, Func<BrewRecipe, bool> knows)
    {
        if (s.Base == BrewBase.None)
            return "no-base";
        var recipe = ForMain(s.Main);
        if (recipe == null)
            return s.Main == null ? "no-main" : "unknown-main";
        if (!knows(recipe))
            return "unknown-recipe";
        if (!recipe.Accepts(s.Base))
            return recipe.Base == BrewBase.Milk ? "needs-milk" : "needs-water";
        if (power < PowerNeeded(recipe, s.AddIns))
            return "low-power";
        return "";
    }

    public static int PowerNeeded(BrewRecipe recipe, IEnumerable<string> addIns) =>
        recipe.Power + Potency(addIns) * PowerPerPotency;

    public static int Potency(IEnumerable<string> addIns) => Math.Min(MaxPotency, addIns.Select(AddInFor).Sum(a => a?.Potency ?? 0));

    public static BrewResult Result(BrewRecipe recipe, IEnumerable<string> addIns)
    {
        var list = addIns.ToList();
        return new BrewResult(recipe, Potency(list), recipe.Doses + list.Select(AddInFor).Sum(x => x?.ExtraDoses ?? 0));
    }
}

/// <summary>The cauldron's phase.</summary>
public enum CauldronPhase { Empty, Filling, Brewing, Ready }

/// <summary>
/// What's in a cauldron, kept in the furniture's modData as one string so co-op players see the same pot.
/// Times are absolute game minutes (<see cref="GameMinutes"/>).
/// </summary>
public sealed record CauldronState(BrewBase Base, string? Main, IReadOnlyList<string> AddIns, string? Brewing, int DoneAt, int Doses, int Potency)
{
    public const string ModDataKey = BuildInfo.UniqueId + "/Cauldron";

    public static readonly CauldronState Empty = new(BrewBase.None, null, Array.Empty<string>(), null, 0, 0, 0);

    public CauldronPhase PhaseAt(int now) =>
        Brewing == null ? (Base == BrewBase.None && Main == null ? CauldronPhase.Empty : CauldronPhase.Filling)
        : now >= DoneAt ? CauldronPhase.Ready : CauldronPhase.Brewing;

    public BrewRecipe? Recipe => Brewing == null ? null : Witchcraft.Brewing.All.FirstOrDefault(r => r.Name == Brewing);

    /// <summary>The brew colour now: the recipe's while brewing, else the main ingredient's recipe, else water.</summary>
    public (byte R, byte G, byte B) Tint =>
        (Recipe ?? Witchcraft.Brewing.ForMain(Main))?.Color ?? (Base == BrewBase.Milk ? ((byte)235, (byte)230, (byte)215) : ((byte)80, (byte)120, (byte)170));

    public CauldronState WithBase(BrewBase b) => this with { Base = b };
    public CauldronState WithMain(string id) => this with { Main = id };
    public CauldronState WithAddIn(string id) => this with { AddIns = AddIns.Append(id).ToArray() };

    public CauldronState Start(BrewRecipe recipe, int now)
    {
        var r = Witchcraft.Brewing.Result(recipe, AddIns);
        return this with { Brewing = recipe.Name, DoneAt = now + recipe.Minutes, Doses = r.Doses, Potency = r.Potency };
    }

    /// <summary>One bottle taken: the pot empties with the last.</summary>
    public CauldronState Bottle() => Doses <= 1 ? Empty : this with { Doses = Doses - 1 };

    /// <summary>The minutes left, 0 when done.</summary>
    public int MinutesLeft(int now) => Math.Max(0, DoneAt - now);

    public string Encode() => string.Join("|", Base, Main ?? "", string.Join(",", AddIns), Brewing ?? "", DoneAt, Doses, Potency);

    public static CauldronState Decode(string? s)
    {
        if (string.IsNullOrEmpty(s))
            return Empty;
        var p = s.Split('|');
        if (p.Length < 7 || !Enum.TryParse(p[0], out BrewBase b))
            return Empty;
        int I(string v, int d) => int.TryParse(v, out int x) ? x : d;
        return new CauldronState(b, p[1].Length == 0 ? null : p[1], p[2].Length == 0 ? Array.Empty<string>() : p[2].Split(','),
            p[3].Length == 0 ? null : p[3], I(p[4], 0), I(p[5], 0), Math.Clamp(I(p[6], 0), 0, Witchcraft.Brewing.MaxPotency));
    }

    /// <summary>Game minutes since day 1, 6 AM counting: day * 1440 + minutes into the day (the clock's 2600 is 2 AM).</summary>
    public static int GameMinutes(int totalDays, int timeOfDay) => totalDays * 1440 + timeOfDay / 100 * 60 + timeOfDay % 100;
}
