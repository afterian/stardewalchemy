namespace StardewAlchemy.Core;

/// <summary>Names shared by the mod and its tests. Game-independent logic goes in this project.</summary>
public static class BuildInfo
{
    public const string ModName = "Stardew Alchemy";
    public const string UniqueId = "afterian.StardewAlchemy";

    /// <summary>The Phase 1 test potion: drink it to be a werewolf for the rest of the day.</summary>
    public const string MoonlitDraughtId = UniqueId + "_MoonlitDraught";
    public const string MoonlitDraughtQualifiedId = "(O)" + MoonlitDraughtId;

    /// <summary>The speed buff the werewolf form gives.</summary>
    public const string WerewolfBuffId = UniqueId + "_Werewolf";
}
