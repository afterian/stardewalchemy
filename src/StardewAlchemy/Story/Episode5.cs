using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;
using Sc = StardewAlchemy.Core.Story.Episode5Scenes;
using W = StardewAlchemy.Core.Story.HollowWolf;

namespace StardewAlchemy.Story;

/// <summary>Episode 5: The Hollow Moon (docs/story/05, scenes 5.1-5.6).</summary>
internal static class Episode5
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;
    private static readonly Func<string, string> Line = k => S.T(k);
    private static bool addsSpawned;

    public static void Register(IModHelper modHelper, IMonitor modMonitor, Harmony harmony)
    {
        helper = modHelper;
        monitor = modMonitor;
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.lockedDoorWarp)),
            prefix: new HarmonyMethod(typeof(Episode5), nameof(Before_LockedDoorWarp)));
        S.LetterKeys[Ids.CarolineLetter] = "story.e5-caroline-letter";
        S.QuestObjectives[Ids.QuestFullMoon] = who =>
            who != null && S.Has(who, Ids.AbigailGone) ? S.T("story.quest.fullmoon.gone")
            : S.T("story.quest.fullmoon.objective");

        // 5.1 Abigail is gone: Pierre's shop, at any time of day, from the day after the promise (user, 2026-12-25: no Hollow Moon needed; 2026-12-26: not only at night).
        S.Scenes.Add(new S.Scene(Ids.AbigailGone, Episode1Scenes.RoomLocation,
            AbigailWaits,
            () => Sc.AbigailGone(Line),
            who =>
            {
                S.GiveItem(who, "(O)" + Ids.AbigailsNote);
                ReadNote(who);
                S.RefreshQuests();
            },
            TitleKey: "story.episode.5"));

        // 5.2 The chase: eight marks through Cindersap, each lighting the next, with a paw print on every tile between them.
        // By day or night, for as many days as it takes (user, 2026-12-26).
        AbigailsTrail.Register(helper, monitor);
        helper.Events.GameLoop.DayStarted += (_, _) => DayStarted(Game1.player);
        for (int i = 0; i < Sc.Trail.Length; i++)
        {
            int n = i + 1;
            var (x, y) = Sc.Trail[i];
            var mark = Sc.Marks[i];
            S.Clues.Add(new S.Clue(Ids.TrailMark(n), "Forest", x, y,
                who => S.Has(who, Ids.AbigailGone) && !S.Has(who, Ids.TrailMark(n)) && (n == 1 || S.Has(who, Ids.TrailMark(n - 1))) && !(n == 6 && addsSpawned),
                who => Inspect(who, n)) { Sprite = (mark.Sheet, mark.X, mark.Y, mark.W, mark.H, 1), Sparkle = true });
        }
        S.Watchers.Add(who =>
        {
            // Mark 6: once the shadow wolves are beaten, the trail goes on.
            if (addsSpawned && who.currentLocation?.Name == "Forest" && !who.currentLocation.characters.Any(HollowWolfFight.IsAdd))
            {
                addsSpawned = false;
                S.Set(who, Ids.TrailMark(6));
                Conversation.With().Think(S.T("story.e5-mark.6")).Run();
            }
        });
        helper.Events.GameLoop.UpdateTicked += (_, e) =>
        {
            if (Context.IsWorldReady && addsSpawned && Game1.currentLocation?.Name == "Forest")
                HollowWolfFight.TickAddsOutside(Game1.currentLocation, Game1.player);
        };

        // 5.4 The Hollow Wolf: entering the den; then the fight. 5.6 when it's won.
        helper.Events.Player.Warped += OnWarped;
        HollowWolfFight.OnVictory = Victory;
        HollowWolfFight.OnDefeat = Lost;
        helper.Events.Input.ButtonPressed += (_, e) =>
        {
            if (Context.IsPlayerFree && e.Button.IsActionButton() && Game1.player.ActiveObject?.QualifiedItemId == "(O)" + Ids.AbigailsNote)
            {
                helper.Input.Suppress(e.Button);
                ReadNote(Game1.player);
            }
        };
    }

    /// <summary>After dark for the story: 8 PM to 2 AM, any night.</summary>
    public static bool Night => Game1.timeOfDay >= 2000;

    /// <summary>Scene 5.1 can play now: promised on an earlier day.</summary>
    public static bool AbigailWaits(Farmer who) => who.hasQuest(Ids.QuestFullMoon) && !S.Has(who, Ids.AbigailGone) && S.Today > Episode4.PromiseDay(who);

    /// <summary>Abigail is out on her own trail, for this player only: from her note until they find her in the den.</summary>
    public static bool AbigailHidden(Farmer who) => S.Has(who, Ids.AbigailGone) && !S.Has(who, Ids.Confront);

    /// <summary>Pierre's locks at closing time and all Wednesday: while scene 5.1 waits inside, the door is open for this player.</summary>
    private static bool Before_LockedDoorWarp(Point tile, string locationName)
    {
        try
        {
            if (locationName != Episode1Scenes.RoomLocation || !S.StoryAllowed(Game1.player) || !AbigailWaits(Game1.player) || !S.Released(Game1.player, Ids.AbigailGone))
                return true;
            Game1.player.completelyStopAnimatingOrDoingAction();
            Game1.playSound("doorClose");
            Game1.warpFarmer(locationName, tile.X, tile.Y, false);
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Opening Pierre's door for the story failed: " + ex, LogLevel.Error);
            return true;
        }
    }

    private static void ReadNote(Farmer who) => Game1.activeClickableMenu = new LetterViewerMenu(S.T("story.e5-note").Replace("@", who.Name));

    private static void Inspect(Farmer who, int n)
    {
        who.currentLocation.playSound("discoverMineral");
        if (n == 6)
        {
            addsSpawned = true;
            HollowWolfFight.SpawnAdds(who.currentLocation, (who.TilePoint.X, who.TilePoint.Y - 2), 2);
            who.currentLocation.playSound("shadowpeep");
            return;
        }
        S.Set(who, Ids.TrailMark(n));
        var talk = Conversation.With().Think(S.T("story.e5-mark." + n));
        if (n == 8)
            talk.Do(() =>
            {
                S.Set(who, Ids.Trail);
                // 5.3 Behind the falling water: a short scene, then the crack is open.
                S.Start(new S.Scene(Ids.DenEntrance, "Forest", _ => true, () => Sc.DenEntrance(Line, HollowDen.EnterX, HollowDen.EnterY), w => { }));
            });
        talk.Run();
    }

    private static void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (!e.IsLocalPlayer || e.NewLocation?.Name != W.DenLocation)
            return;
        var who = e.Player;
        if (DenPractice.Handles(e.NewLocation) || S.Has(who, Ids.Victory))
            return;
        if (!S.Has(who, Ids.Confront))
            DelayedAction.functionAfterDelay(() => S.Start(new S.Scene(Ids.Confront, W.DenLocation, _ => true, () => Sc.Confront(Line), w =>
            {
                w.addItemByMenuIfNecessary(ItemRegistry.Create("(O)" + Ids.AbigailsLure));
                S.Set(w, DenRedone);
                HollowWolfFight.Start(w.currentLocation);
            })), 400);
        else
            DelayedAction.functionAfterDelay(() => HollowWolfFight.Start(e.NewLocation), 600);
    }

    private static void Victory()
    {
        var who = Game1.player;
        DelayedAction.functionAfterDelay(() =>
        {
            HollowWolfFight.Stop(who.currentLocation);
            S.Start(new S.Scene(Ids.Victory, W.DenLocation, _ => true, () => Sc.Victory(Line), w =>
            {
                w.addItemByMenuIfNecessary(ItemRegistry.Create("(O)" + Ids.HollowWolfFur));
                S.CompleteQuest(w, Ids.QuestFullMoon);
                S.SendTomorrow(w, Ids.MarnieLetter);
                S.SendTomorrow(w, Ids.WizardFurLetter);
                // After the fight the moon carries on every 14 days from tonight.
                S.SetMoon(w, new HollowMoon(S.Today - HollowMoon.FirstFull));
            }));
        }, 1500);
    }

    /// <summary>Losing: you wake outside the waterfall with Abigail; the den stays open to try again.</summary>
    private static void Lost()
    {
        var who = Game1.player;
        Game1.globalFadeToBlack(() =>
        {
            Game1.warpFarmer("Forest", HollowDen.EnterX, HollowDen.EnterY, 2);
            who.health = Math.Max(who.health, who.maxHealth / 2);
            DelayedAction.functionAfterDelay(() =>
            {
                var abigail = Game1.getCharacterFromName("Abigail");
                if (abigail != null)
                    Conversation.With().Say(abigail, S.T("story.e5-lost.1")).Say(abigail, S.T("story.e5-lost.2")).Run();
            }, 1500);
        });
    }

    /// <summary>The trail keeps from day to day; only shadow wolves still out at mark 6 go, and rise again at the next look.</summary>
    public static void DayEnding(Farmer who)
    {
        if (addsSpawned)
            Game1.getLocationFromName("Forest")?.characters.RemoveWhere(HollowWolfFight.IsAdd);
        addsSpawned = false;
    }

    /// <summary>The confrontation was seen with the den as it is since 0.8.5.</summary>
    private static readonly string DenRedone = Ids.P + "F5_DenRedone";

    private static void DayStarted(Farmer who)
    {
        addsSpawned = false;
        // Up to 0.8.4 the den's camera sat in a corner, so the confrontation played mostly off screen: a save that met the
        // wolf there but hasn't beaten it sees the scene again on the way in.
        if (S.Has(who, Ids.Confront) && !S.Has(who, Ids.Victory) && !S.Has(who, DenRedone))
        {
            who.eventsSeen.Remove(Ids.Confront);
            who.mailReceived.Remove(Ids.Confront);
            who.mailReceived.Remove(Ids.Confront + "_Done");
        }
        // The day ended between the last mark and the waterfall scene: let the last mark be looked at again.
        if (S.Has(who, Ids.Trail) && !S.Has(who, Ids.DenEntrance))
        {
            who.mailReceived.Remove(Ids.Trail);
            who.mailReceived.Remove(Ids.TrailMark(8));
        }
        // Up to 0.8.3 a night's end took the trail away and sent the player back to Pierre's: give those saves the trail back.
        if (!S.Has(who, Ids.FullMoonRetry))
            return;
        who.mailReceived.Remove(Ids.FullMoonRetry);
        if (!who.hasQuest(Ids.QuestFullMoon) || S.Has(who, Ids.AbigailGone))
            return;
        who.eventsSeen.Add(Ids.AbigailGone);
        S.Set(who, Ids.AbigailGone + "_Done");
        S.RefreshQuests();
        monitor.Log("Story: Abigail's trail is open again after an earlier try.", LogLevel.Debug);
    }
}
