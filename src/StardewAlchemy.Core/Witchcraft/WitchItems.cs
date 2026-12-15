namespace StardewAlchemy.Core.Witchcraft;

/// <summary>
/// Every item the witchcraft adds, with the art list row and the sheet frame its picture comes from. Ids are
/// <c>afterian.StardewAlchemy_&lt;Name&gt;</c>; qualified with "(O)" or "(F)". <paramref name="StandIn"/>, when 0 or more, is the
/// base game's object sprite (Maps/springobjects) shown until the art team's sheet exists.
/// </summary>
public sealed record WitchItem(string Name, string Sheet, int Frame, int Price, string Kind, int Row, int StandIn = -1)
{
    public string Id => Ids.Of(Name);
    public string QualifiedId => (Kind == WitchItems.Furniture ? "(F)" : "(O)") + Id;
}

public static class Ids
{
    public const string Prefix = BuildInfo.UniqueId + "_";
    public static string Of(string name) => Prefix + name;
    public static string Object(string name) => "(O)" + Of(name);
    public static string Furniture(string name) => "(F)" + Of(name);

    /// <summary>The asset name for a sheet in artwork/exports ("Mods/afterian.StardewAlchemy/witchs-cauldron").</summary>
    public static string Texture(string sheet) => "Mods/" + BuildInfo.UniqueId + "/" + sheet;

    /// <summary>A per-player flag kept in mailReceived (never shown as mail).</summary>
    public static string Flag(string name) => Prefix + "F_" + name;
}

public static class WitchItems
{
    public const string Ingredient = "ingredient", Brew = "brew", Seed = "seed", Furniture = "furniture", Tool = "tool", Story = "story";

    public static readonly WitchItem EmptyVial = new("EmptyVial", "empty-vial", 0, 20, Ingredient, 35);
    public static readonly WitchItem Wolfsbane = new("Wolfsbane", "wolfsbane", 0, 60, Ingredient, 38);
    public static readonly WitchItem MandrakeRoot = new("MandrakeRoot", "mandrake-root", 0, 80, Ingredient, 39);
    public static readonly WitchItem Moonpetal = new("Moonpetal", "moonpetal", 0, 70, Ingredient, 40);
    public static readonly WitchItem WolfFur = new("WolfFur", "wolf-fur", 0, 40, Ingredient, 41);

    /// <summary>The seed packets (art team, 2026-11-30: artwork/review/seed-packets).</summary>
    public static readonly WitchItem WolfsbaneSeeds = new("WolfsbaneSeeds", "wolfsbane-seeds", 0, 30, Seed, 38);
    public static readonly WitchItem MandrakeSeeds = new("MandrakeSeeds", "mandrake-seeds", 0, 40, Seed, 39);
    public static readonly WitchItem MoonpetalSeeds = new("MoonpetalSeeds", "moonpetal-seeds", 0, 35, Seed, 40);

    public static readonly WitchItem WerewolfDraught = new("WerewolfDraught", "werewolf-draught", 0, 400, Brew, 36);
    public static readonly WitchItem WolfsbaneDraught = new("WolfsbaneDraught", "wolfsbane-brew", 0, 150, Brew, 37);
    public static readonly WitchItem OwlsEye = new("OwlsEye", "brews-buffs", 0, 180, Brew, 43);
    public static readonly WitchItem LuckyClover = new("LuckyClover", "brews-buffs", 1, 250, Brew, 43);
    public static readonly WitchItem FeatherStep = new("FeatherStep", "brews-buffs", 2, 180, Brew, 43);
    public static readonly WitchItem IronSkin = new("IronSkin", "brews-buffs", 3, 220, Brew, 43);
    public static readonly WitchItem MagnetTonic = new("MagnetTonic", "brews-buffs", 4, 160, Brew, 43);
    public static readonly WitchItem SleepySyrup = new("SleepySyrup", "brews-buffs", 5, 120, Brew, 43);

    public static readonly WitchItem ToadJar = new("ToadJar", "prank-items", 0, 100, Brew, 45);
    public static readonly WitchItem SqueakyPowder = new("SqueakyPowder", "prank-items", 1, 100, Brew, 45);
    public static readonly WitchItem SneezingSnuff = new("SneezingSnuff", "prank-items", 2, 100, Brew, 45);
    public static readonly WitchItem HatSwapCharm = new("HatSwapCharm", "prank-items", 3, 150, Brew, 45);

    /// <summary>The all-day pranks (user, 2026-12-15; art row 183). Until the sheet exists they show the game's Trash and Cherry Bomb.</summary>
    public static readonly WitchItem UltraSmelling = new("UltraSmelling", "prank-items-2", 0, 120, Brew, 183, StandIn: 168);
    public static readonly WitchItem SuperFartBomb = new("SuperFartBomb", "prank-items-2", 1, 150, Brew, 183, StandIn: 286);

    /// <summary>The small-form tonics (row 56). No bottle art yet: each shows its animal (the form sheet's first frame).</summary>
    public static readonly WitchItem CatTonic = new("CatTonic", "form-cat", 0, 200, Brew, 56);
    public static readonly WitchItem CrowTonic = new("CrowTonic", "form-crow", 0, 200, Brew, 56);
    public static readonly WitchItem ToadTonic = new("ToadTonic", "form-toad", 0, 200, Brew, 56);

    public static readonly WitchItem Grimoire = new("Grimoire", "grimoire", 0, 0, Tool, 78);

    public static readonly WitchItem[] Objects =
    {
        EmptyVial, Wolfsbane, MandrakeRoot, Moonpetal, WolfFur, WolfsbaneSeeds, MandrakeSeeds, MoonpetalSeeds,
        WerewolfDraught, WolfsbaneDraught, OwlsEye, LuckyClover, FeatherStep, IronSkin, MagnetTonic, SleepySyrup,
        ToadJar, SqueakyPowder, SneezingSnuff, HatSwapCharm, Grimoire, CatTonic, CrowTonic, ToadTonic,
        UltraSmelling, SuperFartBomb,
    };

    public static WitchItem? ByName(string name) => Objects.FirstOrDefault(i => i.Name == name);
    public static WitchItem? ById(string? id) => id == null ? null : Objects.FirstOrDefault(i => i.Id == id || i.QualifiedId == id);
}

/// <summary>The three witch crops (art list row 42: one row each, seed to harvest-ready, 7 frames of 16 x 32).</summary>
public sealed record WitchCrop(WitchItem Seed, WitchItem Harvest, int SheetRow, int[] DaysInPhase)
{
    public int Days => DaysInPhase.Sum();
}

public static class WitchCrops
{
    public const string Sheet = "crops-witch";

    /// <summary>Wolfsbane grows in 6 days (story scene 3.5), any season.</summary>
    public static readonly WitchCrop Wolfsbane = new(WitchItems.WolfsbaneSeeds, WitchItems.Wolfsbane, 0, new[] { 1, 1, 1, 1, 2 });
    public static readonly WitchCrop Mandrake = new(WitchItems.MandrakeSeeds, WitchItems.MandrakeRoot, 1, new[] { 1, 2, 2, 2, 2 });
    public static readonly WitchCrop Moonpetal = new(WitchItems.MoonpetalSeeds, WitchItems.Moonpetal, 2, new[] { 1, 1, 2, 2, 2 });

    public static readonly WitchCrop[] All = { Wolfsbane, Mandrake, Moonpetal };

    /// <summary>
    /// The delivered sheet's frames (seed, germination, two-leaf, juvenile, precursor, mature, harvest-ready) placed in the
    /// game's crop layout (8 columns per crop: two seed looks, four growing phases, ready, and "regrowing after harvest").
    /// Index = the game's column, value = the delivered frame. Our crops don't regrow, so mature shows in column 7.
    /// </summary>
    public static readonly int[] GameColumnToFrame = { 0, 0, 1, 2, 3, 4, 6, 5 };
}
