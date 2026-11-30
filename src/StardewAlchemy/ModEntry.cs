using HarmonyLib;
using StardewAlchemy.Content;
using StardewAlchemy.Core;
using StardewAlchemy.Forms;
using StardewAlchemy.Patches;
using StardewAlchemy.Story;
using StardewAlchemy.Testing;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewAlchemy;

/// <summary>Mod entry point: loads the config, adds content and patches, and registers events and console commands.</summary>
public sealed class ModEntry : Mod
{
    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.ConsoleCommands.Add("alchemy", "Shows the Stardew Alchemy version and status.", (_, _) => LogStatus());
        if (!config.Enabled)
            return;

        Werewolf.Init(helper, Monitor);
        WerewolfArt.Init(helper, Monitor);
        _ = new WerewolfAbilities(helper, Monitor, config);
        _ = new AlchemyContent(helper);
        _ = new StoryService(helper, Monitor);
        FormPatches.Apply(new Harmony(ModManifest.UniqueID), helper, Monitor);

        helper.Events.GameLoop.DayEnding += (_, _) => Werewolf.Revert(Game1.player, quiet: true);
        helper.Events.GameLoop.DayStarted += (_, _) => Werewolf.Revert(Game1.player, quiet: true);
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) =>
        {
            if (Context.IsWorldReady)
                Werewolf.KeepBuff(Game1.player);
        };

        helper.ConsoleCommands.Add("alchemy_wolf", "Turns you into a werewolf for the rest of the day.", (_, _) => IfReady(() => Werewolf.Transform(Game1.player, animate: true)));
        helper.ConsoleCommands.Add("alchemy_human", "Turns you back into a human.", (_, _) => IfReady(() => Werewolf.Revert(Game1.player, animate: true)));
        helper.ConsoleCommands.Add("alchemy_potion", "Puts a Moonlit Draught (the werewolf test potion) in your backpack.", (_, _) => IfReady(() =>
            Game1.player.addItemByMenuIfNecessary(ItemRegistry.Create(BuildInfo.MoonlitDraughtQualifiedId))));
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
