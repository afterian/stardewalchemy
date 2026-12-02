namespace StardewAlchemy.Testing;

/// <summary>
/// The one member of Mod Master's test API (version 5) that adds a play-test button to its settings menu. Kept apart
/// from the copy of IModMasterTestApi, so an older Mod Master (no AddTool) still runs Alchemy's play tests.
/// </summary>
public interface IModMasterToolsApi
{
    int ApiVersion { get; }

    void AddTool(string label, string tooltip, Action run);
}
