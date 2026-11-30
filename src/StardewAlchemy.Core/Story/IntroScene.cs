namespace StardewAlchemy.Core.Story;

/// <summary>
/// The bus stop cutscene, as a game event script. Tiles are the bus stop map's: you arrive from the farm at (11, 23),
/// the path runs right along rows 22-25 to the town exit at x = 44, and the bus shelter sits above the path at x 20-30.
/// </summary>
public static class IntroScene
{
    public const string Location = "BusStop";

    /// <summary>The cutscene actor's name and its sprite asset (under Characters/).</summary>
    public const string Actor = "Werewolf";
    public const string ActorSprite = BuildInfo.UniqueId + "_Werewolf";

    /// <summary>Frames in the actor sheet (artwork/exports/werewolf-actor.png): rows of 4 walk frames down, right, up, left,
    /// then the pose row.</summary>
    public const int HunchedA = 16, HunchedB = 17, Startled = 18, CrouchLeft = 19;

    public const int FarmerStartX = 11, FarmerStopX = 20, Row = 23, WolfX = 29, ExitX = 45;

    /// <summary>The script. <paramref name="thought"/> is what the farmer thinks at the end (no slashes or double quotes).</summary>
    public static string Script(string thought)
    {
        if (thought.Contains('/') || thought.Contains('"'))
            throw new ArgumentException("Event text can't contain / or \".", nameof(thought));
        var c = new List<string>
        {
            "none",
            $"{FarmerStopX + 2} {Row - 2}",
            $"farmer {FarmerStartX} {Row} 1",
            "skippable",
            $"addTemporaryActor {ActorSprite} 32 32 {WolfX} {Row} 1 false Character {Actor}",
            $"animate {Actor} false true 280 {HunchedA} {HunchedB}",
            $"move farmer {FarmerStopX - FarmerStartX} 0 1",
            "pause 700",
            "emote farmer 8",
            "pause 900",
            $"stopAnimation {Actor}",
            $"showFrame {Actor} {Startled}",
            "playSound dog_bark",
            $"emote {Actor} 16",
            "pause 1100",
            $"faceDirection {Actor} 1",
            $"speed {Actor} 8",
            $"move {Actor} {ExitX - WolfX} 0 1",
            "pause 600",
            "emote farmer 16",
            "pause 400",
            $"message \"{thought}\"",
            $"end position {FarmerStopX} {Row}",
        };
        return string.Join("/", c);
    }
}
