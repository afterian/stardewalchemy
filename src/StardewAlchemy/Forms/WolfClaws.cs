using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewAlchemy.Forms;

/// <summary>
/// The werewolf's claws as tools (docs/wolf-levels.md, "Claws as tools"): a swipe or pounce cuts weeds and grass like a
/// sword, chops trees, stumps, logs and twigs like an axe, and breaks stones, ore, gem nodes, boulders, the Mines' big
/// rocks and barrels like a pickaxe. Each target goes through the game's own tool code with a hidden axe or pickaxe
/// whose upgrade level comes from the wolf level, so drops, Foraging and Mining XP, professions, stats and quests work
/// as with the real tools. Things the game keeps a player from breaking by accident stay safe: tapped trees, Town
/// trees, fruit trees, saplings, giant crops, bushes and anything the player placed.
/// </summary>
internal static class WolfClaws
{
    private static IModHelper helper = null!;
    private static MeleeWeapon? claws;
    private static ClawAxe? axe;
    private static ClawPickaxe? pickaxe;
    private static double tooWeakShownAt = double.MinValue;

    /// <summary>For play tests: the wolf level the last too-hard target asked for (0 = none yet).</summary>
    public static int LastNeededLevel { get; set; }

    public static void Init(IModHelper modHelper) => helper = modHelper;

    /// <summary>The claws' tool strength now (0 basic to 4 iridium).</summary>
    public static int ToolLevel(int wolfLevel) => WolfLevel.ClawToolLevel(wolfLevel);

    /// <summary>
    /// Starts one hit (a swipe hit or a pounce landing). A big stump or rock under several tiles of the same hit is hit
    /// once, as with a tool swing (the game keys that on the tool's swing ticker).
    /// </summary>
    public static void NewHit(Farmer who, int wolfLevel)
    {
        claws ??= new MeleeWeapon("0");
        axe ??= new ClawAxe();
        pickaxe ??= new ClawPickaxe();
        int tool = ToolLevel(wolfLevel);
        axe.upgradeLevel.Value = tool;
        pickaxe.upgradeLevel.Value = tool;
        foreach (Tool t in new Tool[] { claws, axe, pickaxe })
        {
            t.lastUser = who;
            t.swingTicker++;
        }
    }

    /// <summary>Breaks what a claw can on a tile. True if it touched something (the hit costs energy).</summary>
    public static bool BreakAt(GameLocation location, Vector2 tile, Farmer who, int wolfLevel)
    {
        if (claws == null || axe == null || pickaxe == null)
            NewHit(who, wolfLevel);
        int tool = ToolLevel(wolfLevel);
        bool any = false;
        int x = (int)tile.X, y = (int)tile.Y;

        if (location.terrainFeatures.TryGetValue(tile, out var feature))
        {
            if (feature is Grass)
            {
                any = true;
                if (feature.performToolAction(claws, 0, tile))
                    location.terrainFeatures.Remove(tile);
            }
            else if (feature is Tree tree && tree.growthStage.Value >= ClawTargets.TreeGrownStage && !tree.tapped.Value)
            {
                any = true;
                if (tree.performToolAction(axe, 0, tile))
                    location.terrainFeatures.Remove(tile);
            }
        }

        if (location.objects.TryGetValue(tile, out var obj))
        {
            if (obj.IsWeeds())
            {
                any = true;
                if (obj.performToolAction(claws))
                {
                    obj.performRemoveAction();
                    location.objects.Remove(tile);
                }
            }
            else if (obj.IsTwig())
            {
                any = true;
                if (obj.performToolAction(axe))
                {
                    obj.performRemoveAction();
                    location.objects.Remove(tile);
                }
            }
            else if (obj is BreakableContainer)
            {
                any = true;
                obj.performToolAction(claws); // removes itself and drops its loot when broken
            }
            else if (obj.IsBreakableStone())
            {
                any = true;
                pickaxe!.DoFunction(location, x * 64 + 32, y * 64 + 32, 0, who);
            }
            else if (obj.Name.Contains("Boulder"))
            {
                if (tool < ClawTargets.MineBoulderLevel)
                    TooWeak(location, tile, ClawTargets.MineBoulderLevel);
                else
                {
                    any = true;
                    pickaxe!.DoFunction(location, x * 64 + 32, y * 64 + 32, 0, who);
                }
            }
        }

        for (int i = location.resourceClumps.Count - 1; i >= 0; i--)
        {
            var clump = location.resourceClumps[i];
            if (clump == null || clump is GiantCrop || !clump.getBoundingBox().Contains(x * 64, y * 64))
                continue;
            var need = clump.IsGreenRainBush() ? (ClawTool.Axe, 0) : ClawTargets.Clump(clump.parentSheetIndex.Value);
            if (need is not { } n)
                continue;
            var (kind, level) = n;
            if (tool < level)
            {
                TooWeak(location, tile, level);
                continue;
            }
            any = true;
            if (clump.performToolAction(kind == ClawTool.Axe ? axe : pickaxe, 1, clump.Tile))
                location.resourceClumps.RemoveAt(i);
        }

        if (any)
            Rumble.rumble(0.1f, 60);
        return any;
    }

    /// <summary>A stump, log or rock the claws can't break yet: a clank and, now and then, the wolf level it needs.</summary>
    private static void TooWeak(GameLocation location, Vector2 tile, int toolLevel)
    {
        int needed = WolfLevel.LevelForClawTool(toolLevel);
        LastNeededLevel = needed;
        location.playSound("clank", tile);
        double now = WolfActor.Now;
        if (now - tooWeakShownAt < ClawTargets.TooWeakMessageMs)
            return;
        tooWeakShownAt = now;
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox(helper.Translation.Get("wolf.claws-too-weak", new { level = needed })));
    }

    /// <summary>The claws' axe: never costs energy itself (the swipe pays).</summary>
    private sealed class ClawAxe : Axe
    {
        public ClawAxe() => isEfficient.Value = true;
    }

    /// <summary>The claws' pickaxe: never costs energy itself, and doesn't hit monsters (the swipe already did).</summary>
    private sealed class ClawPickaxe : Pickaxe
    {
        public ClawPickaxe() => isEfficient.Value = true;

        public override bool isHeavyHitter() => false;
    }
}
