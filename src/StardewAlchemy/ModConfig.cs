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

    /// <summary>Whether other players can play pranks on you (toads, sneezes, hat swaps). Villagers don't mind.</summary>
    public bool PranksOnMe { get; set; } = true;

    /// <summary>The Hollow Wolf fight: Relaxed (the default: longer warnings, softer hits), Normal or Souls.</summary>
    public Core.Story.BossDifficulty BossDifficulty { get; set; } = Core.Story.BossDifficulty.Relaxed;

    /// <summary>The release gate: how far The Hollow Moon goes (1-6). Later episodes wait, with a "to be continued" note.</summary>
    // Testing builds stop after Episode 1 (the Wizard sends the cauldron and Grimoire there, so brewing and planting open).
    public int StoryEpisodes { get; set; } = 1;
}
