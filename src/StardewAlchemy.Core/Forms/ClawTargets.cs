namespace StardewAlchemy.Core.Forms;

/// <summary>Which of the game's tools the werewolf's claws stand in for on a target.</summary>
public enum ClawTool
{
    Axe,
    Pickaxe,
}

/// <summary>
/// What the werewolf's claws can break besides monsters (docs/wolf-levels.md, "Claws as tools"), and the tool upgrade
/// level the game asks for. The claws act as that tool, so the game's own code drops the wood, stone, ore and gems and
/// gives the Foraging and Mining XP. The wolf level sets how strong the claws are (<see cref="WolfLevel.ClawToolLevel"/>).
/// </summary>
public static class ClawTargets
{
    /// <summary>
    /// A resource clump by its sprite index (the game's <c>ResourceClump.parentSheetIndex</c>): the tool and the upgrade
    /// level the game needs. Null for anything else (giant crops are left alone, so a fight on the farm can't fell one).
    /// </summary>
    public static (ClawTool Tool, int Level)? Clump(int index) => index switch
    {
        600 => (ClawTool.Axe, 1),       // large stump: copper axe
        602 => (ClawTool.Axe, 2),       // large log: steel axe
        672 => (ClawTool.Pickaxe, 2),   // boulder: steel pickaxe
        148 or 622 => (ClawTool.Pickaxe, 3), // meteorite: gold pickaxe
        752 or 754 or 756 or 758 => (ClawTool.Pickaxe, 0), // the Mines' big rocks
        _ => null,
    };

    /// <summary>A "Boulder" object in the Mines needs a steel pickaxe.</summary>
    public const int MineBoulderLevel = 2;

    /// <summary>A tree is chopped once it's grown (stage 5); saplings and seeds are left alone, as a sword would.</summary>
    public const int TreeGrownStage = 5;

    /// <summary>How long between two "your claws aren't strong enough" messages.</summary>
    public const int TooWeakMessageMs = 3000;
}
