namespace StardewAlchemy.Core.Story;

/// <summary>How the game remembers that a step is done: an event the player has seen, or a letter they have received.</summary>
public enum StepKind { Event, Letter, NotBuilt }

/// <summary>One step of a story: what the player sees (the clue) and the game flag that marks it done.</summary>
public sealed record StoryStep(string Id, string Title, StepKind Kind, string Key);

/// <summary>A story is an ordered list of steps; each one is unlocked by the one before.</summary>
public sealed record StoryLine(string Id, string Title, IReadOnlyList<StoryStep> Steps)
{
    /// <summary>The first step that isn't done, or null when the whole story is done. A step counts only once every step
    /// before it is done, so a flag set out of order (a letter sent by a console command) can't skip ahead.</summary>
    public StoryStep? Current(Func<StoryStep, bool> isDone) => Steps.FirstOrDefault(s => s.Kind == StepKind.NotBuilt || !isDone(s));

    /// <summary>How many steps are done, counted from the start.</summary>
    public int DoneCount(Func<StoryStep, bool> isDone) => Steps.TakeWhile(s => s.Kind != StepKind.NotBuilt && isDone(s)).Count();
}

/// <summary>The stories in the mod.</summary>
public static class Stories
{
    public const string IntroEventId = BuildInfo.UniqueId + "_Intro";
    public const string AbigailLetterId = BuildInfo.UniqueId + "_AbigailLetter";

    /// <summary>Phase 2 test story: a werewolf at the bus stop, then Abigail writes. Talking to her isn't built yet.</summary>
    public static readonly StoryLine Werewolf = new("werewolf", "The werewolf of Pelican Town", new[]
    {
        new StoryStep("bus-stop", "A werewolf at the bus stop", StepKind.Event, IntroEventId),
        new StoryStep("abigail-letter", "A letter from Abigail", StepKind.Letter, AbigailLetterId),
        new StoryStep("see-abigail", "Go and see Abigail", StepKind.NotBuilt, ""),
    });
}
