using StardewAlchemy.Core.Story;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;
using Sc = StardewAlchemy.Core.Story.Episode6Scenes;

namespace StardewAlchemy.Story;

/// <summary>Episode 6: Fur and Moonlight (docs/story/06, scenes 6.1-6.6, and the optional Witch scene).</summary>
internal static class Episode6
{
    private static IModHelper helper = null!;
    private static readonly Func<string, string> Line = k => S.T(k);
    private const string VictoryDayKey = Core.BuildInfo.UniqueId + "/VictoryDay", ChatDayKey = Core.BuildInfo.UniqueId + "/AbigailChatDay";

    public static void Register(IModHelper modHelper)
    {
        helper = modHelper;
        S.QuestKeys[Ids.QuestFur] = "fur";
        S.LetterKeys[Ids.MarnieLetter] = "story.e6-marnie-letter";
        S.LetterKeys[Ids.WizardFurLetter] = "story.e6-wizard-letter";
        helper.Events.Content.AssetRequested += OnAssetRequested;

        // 6.1 Two letters: the title card on the first one read; the Wizard's starts the quest.
        S.Watchers.Add(who =>
        {
            if (!S.Has(who, Ids.Episode6Title) && (S.Has(who, Ids.MarnieLetter) || S.Has(who, Ids.WizardFurLetter)))
            {
                S.Set(who, Ids.Episode6Title);
                TitleCard.Show(S.T("story.episode.6"), 6);
            }
            if (S.Has(who, Ids.WizardFurLetter) && !S.Has(who, Ids.WizardLesson) && !who.hasQuest(Ids.QuestFur))
                S.AddQuest(who, Ids.QuestFur);
            if (S.Has(who, Ids.Victory) && !who.modData.ContainsKey(VictoryDayKey))
                who.modData[VictoryDayKey] = (S.Today - 1).ToString();
        });

        // 6.2 Linus is himself: the Mountain, 6 AM-6 PM, the day after the fight.
        S.Scenes.Add(new S.Scene(Ids.LinusFree, Episode2Scenes.MountainLocation,
            who => S.Has(who, Ids.Victory) && S.Today > VictoryDay(who) && Game1.timeOfDay is >= 600 and < 1800,
            () => Sc.LinusFree(Line),
            who => who.addItemByMenuIfNecessary(ItemRegistry.Create("(O)136"))));

        // 6.3 The Wizard's lesson: the tower, carrying the fur, after his letter.
        S.Scenes.Add(new S.Scene(Ids.WizardLesson, Episode2Scenes.TowerLocation,
            who => S.Has(who, Ids.WizardFurLetter) && who.Items.ContainsId("(O)" + Ids.HollowWolfFur) && Game1.timeOfDay is >= 600 and < 2300,
            () => Sc.WizardLesson(Line),
            who =>
            {
                Witchcraft.Witchcraft.Unlock(who, giveCauldron: !Witchcraft.Witchcraft.HasCauldron(who));
                S.CompleteQuest(who, Ids.QuestFur);
                DelayedAction.functionAfterDelay(() => Witchcraft.GrimoireBook.Open(Grimoire.Werewolf), 600);
            }));

        // 6.4 The town talks: the Saloon, 7-11 PM, after Linus is himself.
        S.Scenes.Add(new S.Scene(Ids.SaloonParty, Sc.SaloonLocation,
            who => S.Has(who, Ids.LinusFree) && Game1.timeOfDay is >= 1900 and < 2300,
            () => Sc.Saloon(Line),
            who =>
            {
                foreach (string name in new[] { "Gus", "Lewis", "Marnie", "Shane", "Pam", "Abigail", "Linus", "Sebastian", "Sam" })
                    if (Game1.getCharacterFromName(name) is { } npc)
                        who.changeFriendship(50, npc);
                who.addItemByMenuIfNecessary(ItemRegistry.Create("(O)206"));
            }));

        // 6.5 Abigail's notebook: her room, 9 AM-9 PM, after the lesson and the party (the scene brings her to her room,
        // as in 1.1, so her schedule can't keep a player waiting).
        S.Scenes.Add(new S.Scene(Ids.NotebookScene, Episode1Scenes.RoomLocation,
            who => S.Has(who, Ids.WizardLesson) && S.Has(who, Ids.SaloonParty) && Game1.timeOfDay is >= 900 and < 2100,
            () => Sc.Notebook(Line),
            who =>
            {
                who.Items.ReduceId("(O)" + Ids.AbigailsNotebook, 1);
                if (!who.Items.ContainsId(WitchItems.Grimoire.QualifiedId))
                    who.addItemByMenuIfNecessary(ItemRegistry.Create(WitchItems.Grimoire.QualifiedId));
                if (Game1.getCharacterFromName("Abigail") is { } abigail)
                    who.changeFriendship(250, abigail);
                S.Set(who, Ids.StoryComplete);
            }));

        // After the story: a story-aware chat from Abigail now and then (once a day at most).
        S.Talks.Add(new S.Talk("Abigail", (who, _) => S.Has(who, Ids.StoryComplete) && who.modData.GetValueOrDefault(ChatDayKey) != S.Today.ToString() && Game1.random.NextDouble() < 0.35,
            (who, npc) =>
            {
                who.modData[ChatDayKey] = S.Today.ToString();
                S.Talked(who, npc);
                Conversation.With().Say(npc, S.T("story.abigail-after." + Game1.random.Next(1, 3))).Run();
            }));

        // The optional Witch scene, for players who have met her the vanilla way, once the story reached 3.2.
        helper.Events.Player.Warped += (_, e) =>
        {
            var who = e.Player;
            if (!e.IsLocalPlayer || e.NewLocation?.Name != Sc.WitchHutLocation || !S.Has(who, Ids.WizardWarden) || S.Has(who, Ids.WitchScene))
                return;
            bool after = S.Has(who, Ids.Victory);
            DelayedAction.functionAfterDelay(() => S.Start(new S.Scene(Ids.WitchScene, Sc.WitchHutLocation, _ => true, () => Sc.Witch(Line, after), w =>
            {
                if (after)
                    S.Set(w, Ids.WitchMet);
                else
                {
                    S.Set(w, Ids.WitchTip);
                    w.addItemByMenuIfNecessary(ItemRegistry.Create(WitchItems.OwlsEye.QualifiedId));
                }
            })), 500);
        };
    }

    public static int VictoryDay(Farmer who) => who.modData.TryGetValue(VictoryDayKey, out string? s) && int.TryParse(s, out int d) ? d : int.MaxValue;

    /// <summary>6.6 The first Hollow Moon: drinking the Werewolf Draught outdoors on the farm on a full Hollow Moon night, after the story.</summary>
    public static void AfterDraught(Farmer who)
    {
        if (!S.Has(who, Ids.StoryComplete) || who.eventsSeen.Contains(Ids.Epilogue) || who.currentLocation is not Farm || !Episode5.FullNight(who))
            return;
        int x = who.TilePoint.X, y = who.TilePoint.Y;
        DelayedAction.functionAfterDelay(() =>
        {
            Forms.WerewolfAbilities.Instance?.Howl();
            DelayedAction.functionAfterDelay(() => S.Start(new S.Scene(Ids.Epilogue, "Farm", _ => true, () => Sc.Epilogue(Line, x, y), _ => { })), 1800);
        }, 2600);
    }

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo("Characters/" + Sc.WitchSprite))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/witch.png", AssetLoadPriority.Exclusive);
        else if (e.NameWithoutLocale.IsEquivalentTo("Portraits/" + Sc.WitchSprite) || e.NameWithoutLocale.IsEquivalentTo("Portraits/" + Sc.WitchActor))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/sprites/witch-portraits.png", AssetLoadPriority.Low);
    }
}
