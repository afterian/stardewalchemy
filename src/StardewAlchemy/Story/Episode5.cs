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

    public static void Register(IModHelper modHelper, IMonitor modMonitor)
    {
        helper = modHelper;
        monitor = modMonitor;
        S.LetterKeys[Ids.CarolineLetter] = "story.e5-caroline-letter";
        S.QuestObjectives[Ids.QuestFullMoon] = who =>
            who != null && S.Has(who, Ids.AbigailGone) ? S.T("story.quest.fullmoon.gone")
            : who != null && S.Has(who, Ids.FullMoonRetry) ? S.T("story.quest.fullmoon.retry")
            : S.T("story.quest.fullmoon.objective", new { nights = who == null ? 2 : Episode2.Nights(who) });

        // 5.1 Abigail is gone: Pierre's shop, 8-11 PM on the full Hollow Moon night.
        S.Scenes.Add(new S.Scene(Ids.AbigailGone, Episode1Scenes.RoomLocation,
            who => who.hasQuest(Ids.QuestFullMoon) && FullNight(who) && (Game1.timeOfDay is >= 2000 and < 2300 || S.Has(who, Ids.CarolineLetter)),
            () => Sc.AbigailGone(Line),
            who =>
            {
                S.GiveItem(who, "(O)" + Ids.AbigailsNote);
                ReadNote(who);
                S.RefreshQuests();
            },
            TitleKey: "story.episode.5"));

        // 5.2 The chase: eight marks through Cindersap that night, each lighting the next.
        for (int i = 0; i < Sc.Trail.Length; i++)
        {
            int n = i + 1;
            var (x, y) = Sc.Trail[i];
            var mark = Sc.Marks[i];
            S.Clues.Add(new S.Clue(Ids.TrailMark(n), "Forest", x, y,
                who => S.Has(who, Ids.AbigailGone) && !S.Has(who, Ids.TrailMark(n)) && (n == 1 || S.Has(who, Ids.TrailMark(n - 1))) && !(n == 6 && addsSpawned),
                who => Inspect(who, n)) { Sprite = (mark.Sheet, mark.X, mark.Y, mark.W, mark.H, 1) });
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
            // Caroline writes at once if the player hasn't come by 11 PM.
            if (who.hasQuest(Ids.QuestFullMoon) && FullNight(who) && Game1.timeOfDay >= 2300 && !S.Has(who, Ids.AbigailGone) && !S.Has(who, Ids.CarolineLetter) && !who.mailbox.Contains(Ids.CarolineLetter))
                who.mailbox.Add(Ids.CarolineLetter);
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

    public static bool FullNight(Farmer who) => S.Moon(who)?.IsFullNight(S.Today, Game1.timeOfDay) ?? false;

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
                S.Start(new S.Scene(Ids.DenEntrance, "Forest", _ => true, () => Sc.DenEntrance(Line, HollowDen.CrackX + 1, HollowDen.CrackY + 1), w => { }));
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

    public static void DayEnding(Farmer who)
    {
        if (S.Moon(who) is not { } moon || !who.hasQuest(Ids.QuestFullMoon) || S.Has(who, Ids.Victory))
            return;
        // The full night ended without the story moving on: the moon comes back in 3 nights.
        if (moon.PhaseOn(S.Today) == MoonPhase.Full && !S.Has(who, Ids.DenEntrance))
        {
            S.SetMoon(who, moon with { FullDay = S.Today + 3 });
            if (S.Has(who, Ids.AbigailGone))
            {
                // Fainted or gave up on the trail: Abigail came home; the chase waits for the next full moon.
                who.eventsSeen.Remove(Ids.AbigailGone);
                who.mailReceived.Remove(Ids.AbigailGone + "_Done");
                for (int n = 1; n <= Sc.Trail.Length; n++)
                    who.mailReceived.Remove(Ids.TrailMark(n));
                S.Set(who, Ids.FullMoonRetry);
            }
            who.mailReceived.Remove(Ids.CarolineLetter);
            S.RefreshQuests();
        }
    }
}
