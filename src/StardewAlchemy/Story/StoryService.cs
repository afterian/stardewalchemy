using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewAlchemy.Story;

/// <summary>
/// Runs the werewolf story's built steps: the bus stop cutscene the first time you walk from the farm to the bus stop,
/// and Abigail's letter the next morning. Progress is the game's own flags (events seen, mail received), kept per player.
/// </summary>
internal sealed class StoryService
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private bool startIntroNextTick;

    public StoryService(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
        helper.Events.Player.Warped += OnWarped;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.DayEnding += OnDayEnding;
        helper.ConsoleCommands.Add("alchemy_story", "Story test tools: 'status', 'play' (the bus stop scene now), 'reset' (forget the story so far).", OnCommand);
    }

    public static bool IsDone(Farmer who, StoryStep step) => step.Kind switch
    {
        StepKind.Event => who.eventsSeen.Contains(step.Key),
        StepKind.Letter => who.mailReceived.Contains(step.Key),
        _ => false,
    };

    public static bool IntroSeen(Farmer who) => who.eventsSeen.Contains(Stories.IntroEventId);

    /// <summary>The intro may start: first time after the strange fur (scene P.0), on foot from the farm, not on a festival day or during another event.</summary>
    public static bool CanStartIntro(Farmer who) =>
        !IntroSeen(who) && who.mailReceived.Contains(Core.Story.HollowIds.FoundFur) && !Game1.eventUp && Game1.CurrentEvent == null && !Utility.isFestivalDay() && Game1.timeOfDay < 2400;

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (e.IsLocalPlayer && e.NewLocation?.Name == IntroScene.Location && e.OldLocation is Farm && CanStartIntro(e.Player))
            startIntroNextTick = true;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!startIntroNextTick || !Context.IsWorldReady)
            return;
        startIntroNextTick = false;
        if (Game1.currentLocation?.Name == IntroScene.Location && CanStartIntro(Game1.player))
            StartIntro();
    }

    /// <summary>Starts the bus stop cutscene in the bus stop (the player must be there).</summary>
    public void StartIntro()
    {
        var script = IntroScene.Script(helper.Translation.Get("story.intro.thought"));
        Game1.currentLocation.startEvent(new Event(script, null, Stories.IntroEventId));
        monitor.Log("Story: the bus stop werewolf scene started.", LogLevel.Debug);
    }

    /// <summary>Abigail writes the morning after you saw the werewolf (sent here, so it still comes if the scene was skipped).</summary>
    private void OnDayEnding(object? sender, DayEndingEventArgs e) => QueueLetter(Game1.player);

    public static bool QueueLetter(Farmer who)
    {
        string id = Stories.AbigailLetterId;
        if (!IntroSeen(who) || who.mailReceived.Contains(id) || who.mailForTomorrow.Contains(id) || who.mailbox.Contains(id))
            return false;
        who.mailForTomorrow.Add(id);
        return true;
    }

    /// <summary>Forgets the story so it can be played again.</summary>
    public static void Reset(Farmer who)
    {
        HollowStory.Reset(who);
        who.modData.Remove(Core.BuildInfo.UniqueId + "/AbigailLetterRead");
        who.eventsSeen.Remove(Stories.IntroEventId);
        foreach (var id in new[] { Stories.AbigailLetterId })
        {
            who.mailReceived.Remove(id);
            who.mailForTomorrow.Remove(id);
            while (who.mailbox.Remove(id)) { }
        }
    }

    private void OnCommand(string name, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            monitor.Log("Load a save first.", LogLevel.Warn);
            return;
        }
        var who = Game1.player;
        switch (args.FirstOrDefault() ?? "status")
        {
            case "reset":
                Reset(who);
                monitor.Log("Story reset: walk from the farm to the bus stop to see the scene again.", LogLevel.Info);
                break;
            case "play":
                if (Game1.currentLocation?.Name != IntroScene.Location)
                    Game1.warpFarmer(IntroScene.Location, IntroScene.FarmerStartX, IntroScene.Row, 1);
                DelayedAction.functionAfterDelay(StartIntro, 500);
                break;
            default:
                var story = Stories.Werewolf;
                var current = story.Current(s => IsDone(who, s));
                monitor.Log($"{story.Title}: {story.DoneCount(s => IsDone(who, s))} of {story.Steps.Count} steps done. Next: {current?.Title ?? "finished"}.", LogLevel.Info);
                foreach (var s in story.Steps)
                    monitor.Log($"  [{(IsDone(who, s) ? "x" : " ")}] {s.Title}{(s.Kind == StepKind.NotBuilt ? " (not built yet)" : "")}", LogLevel.Info);
                break;
        }
    }
}
