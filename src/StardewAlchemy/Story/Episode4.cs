using StardewAlchemy.Core.Story;
using StardewAlchemy.Core.Witchcraft;
using StardewValley;
using StardewValley.Tools;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;
using Sc = StardewAlchemy.Core.Story.Episode4Scenes;

namespace StardewAlchemy.Story;

/// <summary>Episode 4: Silver and Wolfsbane (docs/story/04, scenes 4.1-4.5).</summary>
internal static class Episode4
{
    private static readonly Func<string, string> Line = k => S.T(k);

    public static bool HasSilver(Farmer who) => S.Has(who, Ids.SilverShotFlag);
    public static bool HasDraught(Farmer who) => S.Has(who, Ids.DraughtGiven);
    public static bool LinusHelped(Farmer who) => S.Has(who, Ids.LinusDraught);
    public static bool Ready(Farmer who) => HasSilver(who) && HasDraught(who) && LinusHelped(who);

    public static void Register()
    {
        S.QuestKeys[Ids.QuestFullMoon] = "fullmoon";
        S.LetterKeys[Ids.WizardWolfsbaneLetter] = "story.e4-wizard-letter";
        S.LetterKeys[Ids.CharmLetter] = "story.e4-charm-letter";
        S.QuestObjectives[Ids.QuestCountdown] = who => S.T("story.quest.countdown.objective", new
        {
            silver = Mark(who != null && HasSilver(who)),
            draught = Mark(who != null && HasDraught(who)),
            linus = Mark(who != null && LinusHelped(who)),
            nights = who == null ? 7 : Episode2.Nights(who),
        });
        S.QuestObjectives[Ids.QuestFullMoon] = who => S.T("story.quest.fullmoon.objective", new { nights = who == null ? 2 : Episode2.Nights(who) });

        // 4.1 Silver from Clint: the order, then the next day's hand-over.
        S.Talks.Add(new S.Talk("Clint", (who, _) => who.hasQuest(Ids.QuestCountdown) && !HasSilver(who), (who, npc) =>
        {
            if (!S.Has(who, Ids.SilverOrdered))
            {
                bool first = !S.Has(who, Ids.ClintAsked);
                var talk = Conversation.With();
                if (first)
                {
                    S.Set(who, Ids.ClintAsked);
                    TitleCard.Show(S.T("story.episode.4"), 4);
                    talk.Say(npc, S.T("story.e4-clint.1")).Say(npc, S.T("story.e4-clint.2")).Say(npc, S.T("story.e4-clint.3"));
                }
                if (HasMaterials(who))
                    talk.Do(() =>
                    {
                        who.Items.ReduceId("(O)335", 2);
                        who.Items.ReduceId("(O)80", 3);
                        S.Set(who, Ids.SilverOrdered);
                        who.modData[SilverDayKey] = S.Today.ToString();
                    }).Say(npc, S.T("story.e4-clint.took"));
                else
                    talk.Say(npc, S.T("story.e4-clint.4"));
                talk.Run();
                return;
            }
            if (S.Today <= SilverDay(who))
            {
                Conversation.With().Say(npc, S.T("story.e4-clint.wait")).Run();
                return;
            }
            bool noSlingshot = !who.Items.Any(i => i is Slingshot);
            var hand = Conversation.With().Say(npc, S.T("story.e4-clint.done")).Do(() =>
            {
                who.addItemByMenuIfNecessary(ItemRegistry.Create("(O)" + Ids.SilverShot, 30));
                S.Set(who, Ids.SilverShotFlag);
                S.RefreshQuests();
            });
            if (noSlingshot)
                hand.Say(npc, S.T("story.e4-clint.slingshot")).Do(() => who.addItemByMenuIfNecessary(ItemRegistry.Create("(W)32")));
            hand.Run();
        }));
        // Clint spends the day behind his counter, out of talking reach: the counter (its "Blacksmith" action) reaches
        // the story talk when there is something to do there; otherwise it stays the shop.
        S.CounterTalks.Add(new S.CounterTalk("Clint", "Blacksmith", who => who.hasQuest(Ids.QuestCountdown) && !HasSilver(who)
            && (!S.Has(who, Ids.ClintAsked)
                || (!S.Has(who, Ids.SilverOrdered) && HasMaterials(who))
                || (S.Has(who, Ids.SilverOrdered) && S.Today > SilverDay(who)))));

        // 4.3 The Wizard brews (carrying 3 wolfsbane), then the next day the draught.
        S.Scenes.Add(new S.Scene(Ids.WizardBrews, Episode2Scenes.TowerLocation,
            who => who.hasQuest(Ids.QuestCountdown) && who.Items.CountId(WitchItems.Wolfsbane.QualifiedId) >= 3 && Game1.timeOfDay is >= 600 and < 2300,
            () => Sc.WizardBrews(Line),
            who =>
            {
                who.Items.ReduceId(WitchItems.Wolfsbane.QualifiedId, 3);
                who.modData[BrewDayKey] = S.Today.ToString();
                // Watching him brew it teaches the Wolfsbane Draught (the cure for the secret bite).
                who.mailReceived.Add(Brewing.WolfsbaneDraught.LearnFlag);
            }));
        S.Scenes.Add(new S.Scene(Ids.DraughtScene, Episode2Scenes.TowerLocation,
            who => S.Has(who, Ids.WizardBrews) && S.Today > BrewDay(who) && Game1.timeOfDay is >= 600 and < 2300,
            () => Sc.Draught(Line),
            who =>
            {
                who.addItemByMenuIfNecessary(ItemRegistry.Create(WitchItems.WolfsbaneDraught.QualifiedId));
                S.Set(who, Ids.DraughtGiven);
                S.RefreshQuests();
            }));

        // 4.4 Linus finds the den: talking to him with the draught plays the scene where he stands.
        S.Talks.Add(new S.Talk("Linus", (who, _) => Episode3.LinusChanging(who) && who.Items.ContainsId(WitchItems.WolfsbaneDraught.QualifiedId), (who, npc) =>
        {
            int x = npc.TilePoint.X, y = npc.TilePoint.Y;
            var scene = new S.Scene(Ids.LinusDraught, who.currentLocation.Name, _ => true, () => Sc.LinusDen(Line, x, y), w =>
            {
                w.Items.ReduceId(WitchItems.WolfsbaneDraught.QualifiedId, 1);
                S.RefreshQuests();
            });
            S.Start(scene);
        }));

        // 4.5 Abigail's promise: everything ready, in Town 6-10 PM, not raining, not on the full night.
        S.Scenes.Add(new S.Scene(Ids.Promise, Sc.TownLocation,
            who => Ready(who) && Game1.timeOfDay is >= 1800 and < 2200 && !Game1.IsRainingHere(who.currentLocation)
                   && !(S.Moon(who)?.IsFullNight(S.Today, Game1.timeOfDay) ?? false),
            () => Sc.Promise(Line),
            who =>
            {
                S.CompleteQuest(who, Ids.QuestCountdown);
                var moon = S.Moon(who) ?? new HollowMoon(S.Today);
                if (moon.NightsToFull(S.Today) < 2)
                    S.SetMoon(who, moon with { FullDay = S.Today + 2 });
                S.AddQuest(who, Ids.QuestFullMoon);
                S.RefreshQuests();
            }));
    }

    /// <summary>What Clint needs for the silver shot: 2 iron bars and 3 quartz.</summary>
    public static bool HasMaterials(Farmer who) => who.Items.CountId("(O)335") >= 2 && who.Items.CountId("(O)80") >= 3;

    private static string Mark(bool done) => S.T(done ? "story.done" : "story.todo");

    private const string SilverDayKey = Core.BuildInfo.UniqueId + "/SilverDay", BrewDayKey = Core.BuildInfo.UniqueId + "/BrewDay";
    private static int SilverDay(Farmer who) => who.modData.TryGetValue(SilverDayKey, out string? s) && int.TryParse(s, out int d) ? d : int.MaxValue;
    private static int BrewDay(Farmer who) => who.modData.TryGetValue(BrewDayKey, out string? s) && int.TryParse(s, out int d) ? d : int.MaxValue;

    public static void DayEnding(Farmer who)
    {
        if (!who.hasQuest(Ids.QuestCountdown) || S.Moon(who) is not { } moon)
            return;
        int nights = moon.NightsToFull(S.Today);
        // 4.2 safety: the Wizard sends grown wolfsbane when time is short.
        if (nights <= 6 && !S.Has(who, Ids.WizardBrews) && who.Items.CountId(WitchItems.Wolfsbane.QualifiedId) < 3)
            S.SendTomorrow(who, Ids.WizardWolfsbaneLetter);
        // The countdown runs out before the promise: the Wizard's sleeping charm holds Linus for one more moon (once, then it just holds).
        if (nights == 0 && !S.Has(who, Ids.Promise))
        {
            S.SetMoon(who, moon with { FullDay = S.Today + 7 });
            if (!S.Has(who, Ids.CharmLetter))
                S.SendTomorrow(who, Ids.CharmLetter);
        }
    }
}
