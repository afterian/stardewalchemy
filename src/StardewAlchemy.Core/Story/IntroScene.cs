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
            // Dusk for the reveal, even by day: take some blue out of the light (warm orange).
            "ambientLight 10 60 130",
            $"addTemporaryActor {ActorSprite} 32 32 {WolfX} {Row} 1 false Character {Actor}",
            $"animate {Actor} false true 280 {HunchedA} {HunchedB}",
            // Crows on the fence above the path lift off as the farmer comes (art list row 101).
            Ev.Sprite("birds-flock", 0, 0, 16, 16, 120, 6, 0, WolfX - 2, Row - 3, extra: new[] { "hold_last_frame", "motion", "1", "-2" }),
            Ev.Sprite("birds-flock", 0, 0, 16, 16, 140, 6, 0, WolfX - 1, Row - 3, flip: true, extra: new[] { "hold_last_frame", "motion", "2", "-2.5" }),
            $"move farmer {FarmerStopX - FarmerStartX} 0 1",
            "pause 700",
            "emote farmer 8",
            "pause 900",
            $"stopAnimation {Actor}",
            // Ears up (row 102), then it looks at you with glinting eyes (row 89).
            Ev.PoseAs(Actor, "werewolf-actor-extra", 0, 0, 32, 32),
            "pause 700",
            Ev.Unposed(Actor),
            $"showFrame {Actor} {Startled}",
            Ev.Sprite("hollow-wolf-eyes", 96, 0, 32, 16, 400, 1, 0, WolfX, Row - 2, extra: new[] { "hold_last_frame" }),
            "playSound dog_bark",
            $"emote {Actor} 16",
            "pause 1100",
            // It drops what it was gnawing (rows 102-103) and runs off on all fours, kicking up dust.
            Ev.PoseAs(Actor, "werewolf-actor-extra", 1, 0, 32, 32),
            Ev.Sprite("story-bone", 0, 0, 16, 16, 5000, 1, 0, WolfX, Row, sortTileY: Row - 0.5f),
            "pause 400",
            "playSound thudStep",
            $"warp {Actor} {ExitX - 1} {Row}",
            Ev.Sprite("werewolf-lope", 0, 32, 48, 32, 90, 6, 4, WolfX - 0.5f, Row - 1, extra: new[] { "motion", "8", "0" }),
            Ev.Sprite("pounce-land", 0, 0, 32, 16, 70, 5, 0, WolfX, Row, extra: new[] { "motion", "4", "0" }),
            "pause 1400",
            $"warp {Actor} -100 -100",
            "emote farmer 16",
            "pause 400",
            $"message \"{thought}\"",
            $"end position {FarmerStopX} {Row}",
        };
        return string.Join("/", c);
    }
}
