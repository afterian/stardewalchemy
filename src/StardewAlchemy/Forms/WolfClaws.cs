using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewAlchemy.Forms;

/// <summary>
/// The werewolf's claws as basic tools (docs/wolf-levels.md, "Claws as tools"): a swipe or pounce cuts weeds and grass
/// like a sword, chops grown trees, their stumps and twigs like a copper axe, and breaks plain stones and copper nodes
/// like a copper pickaxe (and the Mines' barrels, as a sword would), at every wolf level (<see cref="ClawTargets"/>). Each target goes through the game's own tool
/// code with a hidden axe or pickaxe, so drops, Foraging and Mining XP, professions and stats work as with the tools.
/// Harder things (ore past copper, gem and other special nodes, boulders, large stumps, logs) clank and stay. Things a
/// fight shouldn't wreck stay safe too: tapped trees, Town trees, fruit trees, saplings, giant crops, bushes and anything
/// the player placed.
/// </summary>
internal static class WolfClaws
{
    private static IModHelper helper = null!;
    private static MeleeWeapon? claws;
    private static ClawAxe? axe;
    private static ClawPickaxe? pickaxe;
    private static double tooHardShownAt = double.MinValue;

    /// <summary>For play tests: how many times the claws met something too hard.</summary>
    public static int TooHardCount { get; private set; }

    public static void Init(IModHelper modHelper) => helper = modHelper;

    /// <summary>Starts one hit (a swipe hit or a pounce landing).</summary>
    public static void NewHit(Farmer who)
    {
        claws ??= new MeleeWeapon("0");
        axe ??= new ClawAxe();
        pickaxe ??= new ClawPickaxe();
        foreach (Tool t in new Tool[] { claws, axe, pickaxe })
        {
            t.lastUser = who;
            t.swingTicker++;
        }
    }

    /// <summary>Breaks what a claw can on a tile. True if it touched something (the hit costs energy).</summary>
    public static bool BreakAt(GameLocation location, Vector2 tile, Farmer who)
    {
        if (claws == null || axe == null || pickaxe == null)
            NewHit(who);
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
                obj.performToolAction(claws); // a sword breaks the Mines' barrels and crates too; removes itself and drops its loot
            }
            else if (obj.IsBreakableStone())
            {
                if (ClawTargets.BreaksStone(obj.ItemId))
                {
                    any = true;
                    pickaxe!.DoFunction(location, x * 64 + 32, y * 64 + 32, 0, who);
                }
                else
                    TooHard(location, tile);
            }
            else if (obj.Name.Contains("Boulder"))
                TooHard(location, tile);
        }

        foreach (var clump in location.resourceClumps)
            if (clump != null && clump is not GiantCrop && clump.getBoundingBox().Contains(x * 64, y * 64))
                TooHard(location, tile);

        if (any)
            Rumble.rumble(0.1f, 60);
        return any;
    }

    /// <summary>Something the claws can't break: a clank and, now and then, a word that it needs a real tool.</summary>
    private static void TooHard(GameLocation location, Vector2 tile)
    {
        TooHardCount++;
        location.playSound("clank", tile);
        double now = WolfActor.Now;
        if (now - tooHardShownAt < ClawTargets.TooHardMessageMs)
            return;
        tooHardShownAt = now;
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox(helper.Translation.Get("wolf.claws-too-hard")));
    }

    /// <summary>The claws' axe: copper strength, never costs energy itself (the swipe pays).</summary>
    private sealed class ClawAxe : Axe
    {
        public ClawAxe()
        {
            isEfficient.Value = true;
            upgradeLevel.Value = ClawTargets.ToolLevel;
        }
    }

    /// <summary>The claws' pickaxe: copper strength, no energy of its own, and it doesn't hit monsters (the swipe already did).</summary>
    private sealed class ClawPickaxe : Pickaxe
    {
        public ClawPickaxe()
        {
            isEfficient.Value = true;
            upgradeLevel.Value = ClawTargets.ToolLevel;
        }

        public override bool isHeavyHitter() => false;
    }
}
