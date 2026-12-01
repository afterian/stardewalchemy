using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;

namespace StardewAlchemy.Story;

/// <summary>
/// The secret bite (user, 2026-12-01). Drinking the Werewolf Draught before the Hollow Moon story ends marks the farmer
/// as bitten. Abigail never finds out: the player knows, she doesn't. Now and then the farmer catches themselves staring
/// at the moon or sniffing the ground, some story scenes end with a private thought, and the notebook keeps a secret
/// line at the bottom. A Wolfsbane Draught (the Wizard shows how in Episode 4) cures it.
/// </summary>
internal static class Bitten
{
    private const string MomentDayKey = Core.BuildInfo.UniqueId + "/BiteMomentDay";
    private const int Moons = 3, Sniffs = 3;

    /// <summary>The scenes that end with a private thought for a bitten farmer (story.bite.after.&lt;key&gt;).</summary>
    private static readonly Dictionary<string, string> AfterScene = new()
    {
        [Ids.Stakeout] = "stakeout",
        [Ids.WizardLore] = "wizard-lore",
        [Ids.Lake] = "lake",
        [Ids.LinusReturns] = "linus-returns",
        [Ids.WizardBrews] = "wizard-brews",
        [Ids.Promise] = "promise",
        [Ids.Victory] = "victory",
        [Ids.NotebookScene] = "notebook",
    };

    public static void Init(IModHelper helper)
    {
        helper.Events.GameLoop.TimeChanged += (_, _) => Moment(Game1.player);
        S.SceneFinished += (who, id) =>
        {
            if (Is(who) && AfterScene.TryGetValue(id, out string? key))
                DelayedAction.functionAfterDelay(() => Conversation.With().Think(S.T("story.bite.after." + key)).Run(), 600);
        };
    }

    public static bool Is(Farmer who) => who.mailReceived.Contains(Ids.Bitten) && !who.mailReceived.Contains(Ids.BiteCured);

    /// <summary>After a Werewolf Draught: before the story is over, it bites (once).</summary>
    public static void AfterDraught(Farmer who)
    {
        if (!who.IsLocalPlayer || S.Has(who, Ids.StoryComplete) || who.mailReceived.Contains(Ids.Bitten))
            return;
        who.mailReceived.Add(Ids.Bitten);
        DelayedAction.functionAfterDelay(() => Conversation.With().Think(S.T("story.bite.start.1")).Think(S.T("story.bite.start.2")).Run(), 3200);
    }

    /// <summary>After a Wolfsbane Draught: it cures the bite. True when there was one to cure.</summary>
    public static bool Cure(Farmer who)
    {
        if (!Is(who))
            return false;
        who.mailReceived.Add(Ids.BiteCured);
        Conversation.With().Think(S.T("story.bite.cured")).Run();
        return true;
    }

    /// <summary>Once a day at most: at night outdoors, the moon; in the day outdoors, now and then, the farmer's nose.</summary>
    private static void Moment(Farmer who)
    {
        if (!Is(who) || !Context.IsPlayerFree || Game1.eventUp || who.currentLocation?.IsOutdoors != true
            || who.modData.GetValueOrDefault(MomentDayKey) == S.Today.ToString() || Forms.Werewolf.FormOf(who).Length > 0)
            return;
        bool night = Game1.timeOfDay >= 2000;
        if (!night && (Game1.timeOfDay < 900 || Game1.random.NextDouble() > 0.06))
            return;
        if (night && Game1.random.NextDouble() > 0.25)
            return;
        who.modData[MomentDayKey] = S.Today.ToString();
        string key = night ? $"story.bite.moon.{Game1.random.Next(1, Moons + 1)}" : $"story.bite.sniff.{Game1.random.Next(1, Sniffs + 1)}";
        if (night)
            who.faceDirection(0);
        else
            who.doEmote(16);
        Conversation.With().Think(S.T(key)).Run();
    }
}
