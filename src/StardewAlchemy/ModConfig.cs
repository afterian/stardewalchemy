using StardewModdingAPI.Utilities;

namespace StardewAlchemy;

/// <summary>Player settings, saved in the mod folder's config.json (kept across Deck updates).</summary>
public sealed class ModConfig
{
    /// <summary>Turns the whole mod on or off without uninstalling it.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Writes extra detail to the SMAPI console.</summary>
    public bool VerboseLogging { get; set; } = false;

    /// <summary>The werewolf's howl: H on a keyboard, clicking the left stick on a controller.</summary>
    public KeybindList HowlKey { get; set; } = KeybindList.Parse("H, LeftStick");

    /// <summary>Whether other players can play pranks on you (toads, sneezes, hat swaps, stink, farts). Villagers don't mind.</summary>
    public bool PranksOnMe { get; set; } = true;

    /// <summary>The Hollow Wolf fight: Relaxed (the default: longer warnings, softer hits), Normal or Souls.</summary>
    public Core.Story.BossDifficulty BossDifficulty { get; set; } = Core.Story.BossDifficulty.Relaxed;

    /// <summary>The release gate: how far The Hollow Moon goes (1-6). Later episodes wait, with a "to be continued" note.</summary>
    // Every episode is open (user, 2026-12-04). Set it lower to stop a test build early.
    public int StoryEpisodes { get; set; } = ReleasedEpisodes;

    /// <summary>How far the story goes in this build: a config file that stops earlier is moved on to it.</summary>
    public const int ReleasedEpisodes = 6;

    /// <summary>Which config layout this file was written with, so old defaults can be moved on (don't edit).</summary>
    public int ConfigVersion { get; set; }

    /// <summary>The current config layout.</summary>
    public const int CurrentVersion = 3;

    /// <summary>
    /// Moves an older config file on (config.json is kept across Deck updates, so a new default alone never reaches a
    /// player). Version 2: the story opens to Episode 2; the 0.7.0 file said 1. Version 3: every episode is open; the
    /// 0.7.0-0.7.2 files said 1 or 2.
    /// </summary>
    public bool Upgrade()
    {
        if (ConfigVersion >= CurrentVersion)
            return false;
        if (StoryEpisodes < ReleasedEpisodes)
            StoryEpisodes = ReleasedEpisodes;
        ConfigVersion = CurrentVersion;
        return true;
    }
}
