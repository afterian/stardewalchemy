using HarmonyLib;
using StardewAlchemy.Content;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Forms;
using StardewAlchemy.Patches;
using StardewAlchemy.Story;
using StardewAlchemy.Testing;
using StardewAlchemy.Witchcraft;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewAlchemy;

/// <summary>Mod entry point: loads the config, adds content and patches, and registers events and console commands.</summary>
public sealed class ModEntry : Mod
{
    private ModConfig config = new();

    /// <summary>The player's settings (play tests read the boss difficulty).</summary>
    internal static ModConfig Config { get; private set; } = new();

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        if (config.Upgrade())
            helper.WriteConfig(config);
        Config = config;
        // Mod Master's play tests cover the whole story: the release gate is open while they run (never saved).
        if (Environment.GetEnvironmentVariable("SMM_SELFTEST") == "1")
            config.StoryEpisodes = 6;
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.ConsoleCommands.Add("alchemy", "Shows the Stardew Alchemy version and status.", (_, _) => LogStatus());
        if (!config.Enabled)
            return;

        Werewolf.Init(helper, Monitor);
        WolfClaws.Init(helper);
        WolfLevels.Init(helper, Monitor);
        WerewolfArt.Init(helper, Monitor);
        _ = new WerewolfAbilities(helper, Monitor, config);
        _ = new AlchemyContent(helper);
        _ = new StoryService(helper, Monitor);
        var harmony = new Harmony(ModManifest.UniqueID);
        FormPatches.Apply(harmony, helper, Monitor);
        _ = new WitchContent(helper);
        CauldronMenu.Helper = helper;
        Witchcraft.Witchcraft.Init(helper, Monitor, harmony);
        Pranks.Init(helper, Monitor, config, harmony);
        GrimoireMenu.Helper = helper;
        GrimoireBook.Init(helper);
        HollowStory.Init(helper, Monitor, harmony);
        Bitten.Init(helper);
        HollowDen.Init(helper);
        HollowWolfFight.Init(helper, Monitor, config, harmony);
        DenPractice.Init(helper, Monitor);
        Cinematics.CinematicPlayer.Register(helper, Monitor);
        SmallForms.Init(helper, Monitor);

        helper.Events.GameLoop.DayEnding += (_, _) => Werewolf.Revert(Game1.player, quiet: true);
        helper.Events.GameLoop.DayStarted += (_, _) => Werewolf.Revert(Game1.player, quiet: true);
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) =>
        {
            if (Context.IsWorldReady)
                Werewolf.KeepBuff(Game1.player);
        };

        helper.ConsoleCommands.Add("alchemy_wolf", "Turns you into a werewolf for the rest of the day.", (_, _) => IfReady(() => Werewolf.Transform(Game1.player, animate: true)));
        helper.ConsoleCommands.Add("alchemy_form", "Turns you into a small form for a few hours: alchemy_form cat|crow|toad.", (_, args) => IfReady(() =>
        {
            if (SmallForm.ByName(args.FirstOrDefault()) is { } form)
                SmallForms.Transform(Game1.player, form, 0);
            else
                Monitor.Log("Pick a form: cat, crow or toad.", LogLevel.Info);
        }));
        helper.ConsoleCommands.Add("alchemy_human", "Turns you back into a human.", (_, _) => IfReady(() => Werewolf.Revert(Game1.player, animate: true)));
        helper.ConsoleCommands.Add("alchemy_potion", "Puts a Moonlit Draught (the werewolf test potion) in your backpack.", (_, _) => IfReady(() =>
            Game1.player.addItemByMenuIfNecessary(ItemRegistry.Create(BuildInfo.MoonlitDraughtQualifiedId))));
        helper.ConsoleCommands.Add("alchemy_grimoire", "Gives you the Grimoire (the story's guide book) and opens it.", (_, _) => IfReady(() =>
        {
            if (!Game1.player.Items.ContainsId(WitchItems.Grimoire.QualifiedId))
                Game1.player.addItemByMenuIfNecessary(ItemRegistry.Create(WitchItems.Grimoire.QualifiedId));
            GrimoireBook.Open();
        }));
        helper.ConsoleCommands.Add("alchemy_unlock", "Gives the Witch's Cauldron and its recipes (as the end of the story will). Add 'all' for every decoration, ingredient and brew too.", (_, args) => IfReady(() =>
        {
            Witchcraft.Witchcraft.Unlock(Game1.player, giveCauldron: true);
            if (args.Length > 0 && args[0] == "all")
            {
                var who = Game1.player;
                who.modData[Witchcraft.Witchcraft.BrewsMadeKey] = "10";
                Witchcraft.Witchcraft.LearnRecipes(who);
                foreach (var d in WitchDecor.Decorations)
                    who.addItemByMenuIfNecessary(ItemRegistry.Create(d.QualifiedId));
                foreach (var i in WitchItems.Objects.Where(i => i.Kind is WitchItems.Ingredient or WitchItems.Seed or WitchItems.Brew))
                    who.addItemByMenuIfNecessary(ItemRegistry.Create(i.QualifiedId, i.Kind == WitchItems.Brew ? 1 : 5));
            }
            Monitor.Log("Witchcraft unlocked.", LogLevel.Info);
        }));
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        Monitor.Log(Helper.Translation.Get("loaded", new { version = ModManifest.Version.ToString() }), LogLevel.Info);
        if (config.Enabled)
            PlayTests.Register(Helper, Monitor);
    }

    private void IfReady(Action action)
    {
        if (!Context.IsWorldReady)
            Monitor.Log("Load a save first.", LogLevel.Warn);
        else
            action();
    }

    private void LogStatus()
    {
        string form = Context.IsWorldReady && config.Enabled ? Werewolf.FormOf(Game1.player) : "";
        Monitor.Log($"{BuildInfo.ModName} {ModManifest.Version}: {(config.Enabled ? "enabled" : "disabled")}. Form today: {(form.Length == 0 ? "human" : form)}.", LogLevel.Info);
    }
}
