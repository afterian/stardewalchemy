namespace StardewAlchemy.Core.Forms;

/// <summary>
/// What the werewolf's claws can break besides monsters (docs/wolf-levels.md, "Claws as tools"): basic things only
/// (user, 2026-12-02: "Just basic stuff and copper nodes. T1"). Plain stones, copper nodes, grown trees and their
/// stumps, twigs, weeds and grass, at copper-tool strength whatever the wolf level. No ore past copper, no gem, geode,
/// mystic or coal nodes, no boulders, large stumps or hardwood logs: those still need the real tools.
/// </summary>
public static class ClawTargets
{
    /// <summary>The claws chop and mine like a copper axe and pickaxe (tool upgrade level 1), at every wolf level.</summary>
    public const int ToolLevel = 1;

    /// <summary>Copper nodes (the Mines' and the Volcano's).</summary>
    public static readonly string[] CopperNodes = { "751", "849" };

    /// <summary>Breakable stones the claws leave alone: every ore past copper, gem, geode, mystic, coal and other special nodes.</summary>
    public static readonly HashSet<string> TooHardStones = new()
    {
        "290", "850",                    // iron
        "764", "VolcanoGoldNode",        // gold
        "765",                           // iridium
        "95",                            // radioactive
        "843", "844",                    // cinder shard
        "46",                            // mystic stone
        "2", "4", "6", "8", "10", "12", "14", "44", // gem nodes
        "75", "76", "77",                // geode nodes
        "816", "817", "818", "819",      // fossil, bone and clay nodes
        "25",                            // mussel stone
        "BasicCoalNode0", "BasicCoalNode1", "VolcanoCoalNode0", "VolcanoCoalNode1",
        "CalicoEggStone_0", "CalicoEggStone_1", "CalicoEggStone_2",
    };

    /// <summary>Whether the claws break a breakable stone (the game's "Stone" objects) with this item id.</summary>
    public static bool BreaksStone(string itemId) => !TooHardStones.Contains(itemId);

    /// <summary>A tree is chopped once it's grown (stage 5); saplings and seeds are left alone, as a sword would.</summary>
    public const int TreeGrownStage = 5;

    /// <summary>How long between two "your claws can't break that" messages.</summary>
    public const int TooHardMessageMs = 3000;
}
