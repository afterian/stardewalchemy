using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;
using Sc = StardewAlchemy.Core.Story.Episode3Scenes;

namespace StardewAlchemy.Story;

/// <summary>Episode 3: The Warden's Pages (docs/story/03, scenes 3.1-3.4).</summary>
internal static class Episode3
{
    private static IModHelper helper = null!;
    private static readonly Func<string, string> Line = k => S.T(k);
    private static bool wasChanging;

    public static void Register(IModHelper modHelper)
    {
        helper = modHelper;
        S.QuestKeys[Ids.QuestCountdown] = "countdown";
        S.QuestObjectives[Ids.QuestLinus] = who => who == null ? S.T("story.quest.linus.objective")
            : S.Has(who, Ids.WizardWarden) ? S.T("story.quest.linus.alive")
            : S.Has(who, Ids.Pages) ? S.T("story.quest.linus.pages") : S.T("story.quest.linus.objective");
        S.QuestObjectives[Ids.QuestCountdown] = who => S.T("story.quest.countdown.objective", new { nights = who == null ? 7 : Episode2.Nights(who) });

        // 3.1 Page I by the empty tent; II from Gus; III from Gunther (talks if they're in reach, else the walk-in scenes below).
        S.Clues.Add(new S.Clue(Ids.GotPage(1), Episode2Scenes.MountainLocation, Sc.Page1X, Sc.Page1Y,
            who => S.Has(who, Ids.EmptyTent) && !S.Has(who, Ids.GotPage(1)), who =>
            {
                S.Set(who, Ids.GotPage(1));
                who.currentLocation.playSound("discoverMineral");
                S.GiveItem(who, Ids.PageItem(1));
            }));
        S.Talks.Add(new S.Talk("Gus", (who, _) => who.hasQuest(Ids.QuestLinus) && S.Has(who, Ids.EmptyTent) && !S.Has(who, Ids.GotPage(2)), (who, npc) =>
            Conversation.With().Say(npc, S.T("story.e3-gus")).Do(() =>
            {
                S.Set(who, Ids.GotPage(2));
                S.GiveItem(who, Ids.PageItem(2));
            }).Run()));
        S.Talks.Add(new S.Talk("Gunther", (who, _) => who.hasQuest(Ids.QuestLinus) && S.Has(who, Ids.EmptyTent) && !S.Has(who, Ids.GotPage(3)), (who, npc) =>
            Conversation.With().Say(npc, S.T("story.e3-gunther")).Do(() =>
            {
                S.Set(who, Ids.GotPage(3));
                S.GiveItem(who, Ids.PageItem(3));
            }).Run()));
        // 3.1b-c Gunther and Gus stand behind their counters, out of reach, so they call you over as you walk in.
        // They check only the pages, so saves that got stuck here before (quest on, page missing) get them on their next visit.
        foreach (var (eventId, npc, location, page, home, script) in new (string, string, string, int, Point, Func<Func<string, string>, int, int, string>)[]
        {
            (Ids.GuntherPage, "Gunther", Sc.MuseumLocation, 3, new Point(Sc.GuntherX, Sc.GuntherY), Sc.GuntherPage),
            (Ids.GusPage, "Gus", Sc.SaloonLocation, 2, new Point(Sc.GusX, Sc.GusY), Sc.GusPage),
        })
            S.Scenes.Add(new S.Scene(eventId, location,
                who => S.Has(who, Ids.EmptyTent) && !S.Has(who, Ids.Pages) && !S.Has(who, Ids.GotPage(page))
                    && Game1.currentLocation?.getCharacterFromName(npc) != null,
                () =>
                {
                    var at = Game1.currentLocation?.getCharacterFromName(npc)?.TilePoint ?? home;
                    return script(Line, at.X, at.Y);
                },
                who =>
                {
                    S.Set(who, Ids.GotPage(page));
                    S.GiveItem(who, Ids.PageItem(page));
                    S.RefreshQuests();
                }));
        helper.Events.Input.ButtonPressed += OnButtonPressed;

        // 3.2 The Wizard and the warden: in the tower 6 AM-11 PM with all three pages read.
        S.Scenes.Add(new S.Scene(Ids.WizardWarden, Episode2Scenes.TowerLocation,
            who => S.Has(who, Ids.Pages) && Game1.timeOfDay is >= 600 and < 2300,
            () => Sc.WizardWarden(Line),
            who =>
            {
                who.addItemByMenuIfNecessary(ItemRegistry.Create(Core.Witchcraft.WitchItems.WolfsbaneSeeds.QualifiedId, 5));
                who.modData[WardenDayKey] = S.Today.ToString();
                S.RefreshQuests();
            },
            TitleKey: "story.episode.3"));

        // 3.4 Linus comes back: the morning after, on the Mountain 6 AM-2 PM. The countdown starts.
        S.Scenes.Add(new S.Scene(Ids.LinusReturns, Episode2Scenes.MountainLocation,
            who => S.Has(who, Ids.WizardWarden) && S.Today > WardenDay(who) && Game1.timeOfDay is >= 600 and < 1400,
            () => Sc.LinusReturns(Line),
            who =>
            {
                S.CompleteQuest(who, Ids.QuestLinus);
                var moon = S.Moon(who) ?? new HollowMoon(S.Today);
                S.SetMoon(who, moon with { FullDay = S.Today + 7 });
                S.AddQuest(who, Ids.QuestCountdown);
                S.RefreshQuests();
            }));

        foreach (string npc in new[] { "Lewis", "Marnie", "Robin" })
            S.Talks.Add(new S.Talk(npc, (who, _) => LinusChanging(who) && !S.Has(who, Ids.TownTalk3(npc)), (who, n) =>
            {
                S.Set(who, Ids.TownTalk3(npc));
                S.Talked(who, n);
                Conversation.With().Say(n, S.T("story.e3-town." + npc)).Run();
            }));

        // Linus while he's changing (for this player): the art team's changing sprite and portraits (row 99).
        helper.Events.Content.AssetRequested += OnAssetRequested;
        S.Watchers.Add(who =>
        {
            bool changing = LinusChanging(who);
            if (changing != wasChanging)
            {
                wasChanging = changing;
                helper.GameContent.InvalidateCache("Characters/Linus");
                helper.GameContent.InvalidateCache("Portraits/Linus");
            }
            if (who.hasQuest(Ids.QuestCountdown) && Game1.ticks % 600 == 0)
                S.RefreshQuests();
        });
    }

    private const string WardenDayKey = Core.BuildInfo.UniqueId + "/WardenDay";

    public static int WardenDay(Farmer who) => who.modData.TryGetValue(WardenDayKey, out string? s) && int.TryParse(s, out int d) ? d : int.MaxValue;

    /// <summary>Linus is back but changing, until the Wolfsbane Draught (scene 4.4).</summary>
    public static bool LinusChanging(Farmer who) => S.Has(who, Ids.LinusReturns) && !S.Has(who, Ids.LinusDraught);

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!Context.IsWorldReady || !LinusChanging(Game1.player))
            return;
        if (e.NameWithoutLocale.IsEquivalentTo("Characters/Linus"))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/linus-changing.png", AssetLoadPriority.High);
        else if (e.NameWithoutLocale.IsEquivalentTo("Portraits/Linus"))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/linus-changing-portraits.png", AssetLoadPriority.High);
    }

    /// <summary>Reading a page: the action button with a page in hand opens it on the story's letter paper.</summary>
    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton())
            return;
        var who = Game1.player;
        for (int n = 1; n <= 3; n++)
            if (who.ActiveObject?.QualifiedItemId == Ids.PageItem(n))
            {
                helper.Input.Suppress(e.Button);
                Read(who, n);
                return;
            }
    }

    public static void Read(Farmer who, int n)
    {
        S.Set(who, Ids.PageRead(n));
        var letter = new LetterViewerMenu(S.T("story.e3-page." + n).Replace("@", who.Name));
        Game1.activeClickableMenu = letter;
        if (Enumerable.Range(1, 3).All(i => S.Has(who, Ids.PageRead(i))) && !S.Has(who, Ids.Pages))
        {
            S.Set(who, Ids.Pages);
            S.RefreshQuests();
            letter.exitFunction = () =>
            {
                // The warden at the waterfall (docs/cinematics.md); the still card if the shot's art is missing.
                if (!StardewAlchemy.Cinematics.CinematicPlayer.Play("vision-warden"))
                    StoryEventCommands.ShowCardNow("vision-cards", 3, 2000);
            };
        }
    }
}
