using StardewAlchemy.Core.Story;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;

namespace StardewAlchemy.Story;

/// <summary>Prologue (docs/story/01): P.0 the strange fur starts the story; P.1 and P.2 are in StoryService.</summary>
internal static class Prologue
{
    public static void Register()
    {
        S.Clues.Add(new S.Clue(Ids.FoundFur, Episode1Scenes.StakeoutLocation, Episode1Scenes.FurX, Episode1Scenes.FurY,
            who => !S.Has(who, Ids.FoundFur), PickUpFur));

        // A hint from Linus if nobody has found the fur after a week of play (once).
        S.Talks.Add(new S.Talk("Linus", (who, _) => !S.Has(who, Ids.FoundFur) && !S.Has(who, Ids.LinusFurHint) && who.stats.DaysPlayed >= 7,
            (who, npc) =>
            {
                S.Set(who, Ids.LinusFurHint);
                Conversation.With().Say(npc, S.T("story.p0.linus")).Run();
            }));
    }

    public static void PickUpFur(Farmer who)
    {
        S.Set(who, Ids.FoundFur);
        S.SetMoon(who, new HollowMoon(S.Today));
        who.currentLocation.playSound("wind");
        foreach (var bush in who.currentLocation.largeTerrainFeatures.OfType<StardewValley.TerrainFeatures.Bush>())
            if (Microsoft.Xna.Framework.Vector2.Distance(bush.Tile, who.Tile) <= 6)
                bush.shake(bush.Tile, true);
        Game1.MusicDuckTimer = 4000;
        DelayedAction.playSoundAfterDelay("dog_bark", 1500, who.currentLocation, null, -600);
        Conversation.With()
            .Do(() => S.GiveItem(who, "(O)" + Ids.StrangeFur))
            .Think(S.T("story.p0.1"))
            .Think(S.T("story.p0.2"))
            .Run();
    }

    public static void DayEnding(Farmer who)
    {
    }
}

/// <summary>Episode 1: Something in the Dark (docs/story/01, scenes 1.1-1.5).</summary>
internal static class Episode1
{
    private static readonly Func<string, string> Line = k => S.T(k);

    public static void Register()
    {
        // 1.1 Abigail's room: in Pierre's shop 9 AM-9 PM, from the day her letter is read (the scene brings her to her room,
        // so her own schedule can't keep a player waiting).
        // (It used to wait until the day after, and talking to her elsewhere did nothing: a play tester was stuck.)
        S.Scenes.Add(new S.Scene(Ids.AbigailRoom, Episode1Scenes.RoomLocation,
            who => S.Has(who, Ids.AbigailLetter) && S.Today >= LetterReadDay(who) && Game1.timeOfDay is >= 900 and < 2100,
            () => Episode1Scenes.AbigailRoom(Line),
            who =>
            {
                S.GiveItem(who, "(O)" + Ids.AbigailsNotebook);
                S.AddQuest(who, Ids.QuestWitnesses);
            },
            TitleKey: "story.episode.1"));

        // Talking to Abigail anywhere before 1.1: she says where and when to find her.
        S.Talks.Add(new S.Talk("Abigail", (who, _) => S.Has(who, Ids.AbigailLetter) && !S.Has(who, Ids.AbigailRoom), (who, npc) =>
            Conversation.With().Say(npc, S.T(Game1.timeOfDay >= 2100 ? "story.e1-wait.late" : "story.e1-wait.1")).Run()));

        // 1.2 The witnesses.
        S.Talks.Add(new S.Talk("Marnie", (who, _) => who.hasQuest(Ids.QuestWitnesses) && !S.Has(who, Ids.TalkedMarnie), (who, npc) =>
            Conversation.With()
                .Say(npc, S.T("story.e1-marnie.1")).Say(npc, S.T("story.e1-marnie.2")).Say(npc, S.T("story.e1-marnie.3"))
                .Say(npc, S.T("story.e1-marnie.4")).Say(npc, S.T("story.e1-marnie.5"))
                .Do(() => Witness(who, Ids.TalkedMarnie, npc)).Run()));
        S.Talks.Add(new S.Talk("Linus", (who, _) => who.hasQuest(Ids.QuestWitnesses) && !S.Has(who, Ids.TalkedLinus), (who, npc) =>
            Conversation.With()
                .Say(npc, S.T("story.e1-linus.1")).Say(npc, S.T("story.e1-linus.2")).Say(npc, S.T("story.e1-linus.3"))
                .Say(npc, S.T("story.e1-linus.4")).Say(npc, S.T("story.e1-linus.5"))
                .Do(() => Witness(who, Ids.TalkedLinus, npc)).Run()));
        S.Talks.Add(new S.Talk("Shane", (who, npc) => who.hasQuest(Ids.QuestWitnesses) && !S.Has(who, Ids.TalkedShane)
                && npc.currentLocation?.Name == "Saloon" && Game1.timeOfDay >= 1700, (who, npc) =>
            Conversation.With()
                .Say(npc, S.T("story.e1-shane.1"))
                .Choose("", new[] { S.T("story.e1-shane.q1"), S.T("story.e1-shane.q2") }, (pick, then) =>
                {
                    if (pick == 0)
                    {
                        who.changeFriendship(15, npc);
                        then.Say(npc, S.T("story.e1-shane.a1")).Say(npc, S.T("story.e1-shane.2")).Say(npc, S.T("story.e1-shane.3"))
                            .Say(npc, S.T("story.e1-shane.4")).Say(npc, S.T("story.e1-shane.5"));
                    }
                    else
                    {
                        who.changeFriendship(-10, npc);
                        then.Say(npc, S.T("story.e1-shane.a2")).Say(npc, S.T("story.e1-shane.grudge"));
                    }
                    then.Do(() => Witness(who, Ids.TalkedShane, npc));
                }).Run()));

        // 1.3 The first clue, on the fence by Marnie's coop.
        S.Clues.Add(new S.Clue(Ids.FurTuft, Episode1Scenes.StakeoutLocation, Episode1Scenes.CoopX, Episode1Scenes.CoopY,
            who => S.Has(who, Ids.TalkedMarnie) && !S.Has(who, Ids.FurTuft), who =>
            {
                S.Set(who, Ids.FurTuft);
                S.RefreshQuests();
                who.currentLocation.playSound("discoverMineral");
                Conversation.With().Do(() => S.GiveItem(who, "(O)" + Ids.GreyFurTuft))
                    .Think(S.T("story.e1-tuft.1")).Think(S.T("story.e1-tuft.2")).Run();
            }));

        // Back to Abigail with the witnesses but not the tuft: she says what's missing (a play tester was stuck here).
        S.Talks.Add(new S.Talk("Abigail", (who, _) => S.Has(who, Ids.Witnesses) && !S.Has(who, Ids.FurTuft) && !S.Has(who, Ids.PlanMade), (who, npc) =>
            Conversation.With().Say(npc, S.T("story.e1-need-tuft")).Run()));

        // 1.4 Abigail makes a plan.
        S.Talks.Add(new S.Talk("Abigail", (who, _) => S.Has(who, Ids.Witnesses) && S.Has(who, Ids.FurTuft) && !S.Has(who, Ids.PlanMade), (who, npc) =>
        {
            bool late = Game1.timeOfDay >= 2200;
            Conversation.With()
                .Say(npc, S.T("story.e1-plan.1")).Emote(npc, 40).Emote(npc, 36)
                .Say(npc, S.T("story.e1-plan.2")).Say(npc, S.T("story.e1-plan.3")).Say(npc, S.T("story.e1-plan.4"))
                .Say(npc, S.T(late ? "story.e1-plan.5late" : "story.e1-plan.5"))
                .Do(() =>
                {
                    S.Set(who, Ids.PlanMade);
                    who.modData[Ids.StakeoutNightKey] = (S.Today + (late ? 1 : 0)).ToString();
                    S.CompleteQuest(who, Ids.QuestWitnesses);
                    S.AddQuest(who, Ids.QuestStakeout);
                })
                .Run();
        }));

        // Talking to Abigail before the stakeout: she reminds you when and where (it waits for any dry night).
        S.Talks.Add(new S.Talk("Abigail", (who, _) => S.Has(who, Ids.PlanMade) && !S.Has(who, Ids.Stakeout), (who, npc) =>
            Conversation.With().Say(npc, S.T("story.e1-stakeout-reminder")).Run()));

        // 1.5 The stakeout: near the coop, 10 PM to midnight, from the night set, not in rain.
        S.Scenes.Add(new S.Scene(Ids.Stakeout, Episode1Scenes.StakeoutLocation,
            who => S.Has(who, Ids.PlanMade) && S.Today >= StakeoutNight(who) && Game1.timeOfDay is >= 2200 and < 2400 && !Game1.IsRainingHere(who.currentLocation)
                   && Microsoft.Xna.Framework.Vector2.Distance(who.Tile, new Microsoft.Xna.Framework.Vector2(Episode1Scenes.CoopX, Episode1Scenes.CoopY)) <= 8,
            () => Episode1Scenes.Stakeout(Line),
            who =>
            {
                S.CompleteQuest(who, Ids.QuestStakeout);
                S.SendTomorrow(who, Ids.WizardLetter);
            }));

        // The next day, Marnie has lost another hen.
        S.Talks.Add(new S.Talk("Marnie", (who, _) => S.Has(who, Ids.Stakeout) && !S.Has(who, Ids.MarnieAfterStakeout), (who, npc) =>
        {
            S.Set(who, Ids.MarnieAfterStakeout);
            Conversation.With().Say(npc, S.T("story.e1-marnie-after")).Run();
        }));
    }

    private static void Witness(Farmer who, string flag, NPC npc)
    {
        S.Set(who, flag);
        S.Talked(who, npc);
        Game1.playSound("newRecipe");
        if (WitnessCount(who) >= 3)
            S.Set(who, Ids.Witnesses);
        S.RefreshQuests();
    }

    public static int WitnessCount(Farmer who) => new[] { Ids.TalkedMarnie, Ids.TalkedLinus, Ids.TalkedShane }.Count(f => S.Has(who, f));

    /// <summary>The witnesses quest's objective for a player (the count so far, then "tell Abigail").</summary>
    public static string WitnessObjective(Farmer? who)
    {
        int done = who == null ? 0 : WitnessCount(who);
        if (done >= 3)
            return S.T(who != null && !S.Has(who, Ids.FurTuft) ? "story.quest.witnesses.tuft" : "story.quest.witnesses.done");
        return S.T("story.quest.witnesses.objective", new { done });
    }

    private const string LetterReadKey = Core.BuildInfo.UniqueId + "/AbigailLetterRead";

    /// <summary>The day the player first had Abigail's letter read (recorded the first time it's seen).</summary>
    public static int LetterReadDay(Farmer who)
    {
        if (who.modData.TryGetValue(LetterReadKey, out string? s) && int.TryParse(s, out int day))
            return day;
        if (!S.Has(who, Ids.AbigailLetter))
            return int.MaxValue;
        who.modData[LetterReadKey] = S.Today.ToString();
        return S.Today;
    }

    public static int StakeoutNight(Farmer who) =>
        who.modData.TryGetValue(Ids.StakeoutNightKey, out string? s) && int.TryParse(s, out int n) ? n : int.MaxValue;

    /// <summary>The morning after the stakeout: the Wizard's old cauldron is at the door (user, 2026-12-01).</summary>
    public static void DayStarted(Farmer who)
    {
        if (S.Has(who, Ids.Stakeout))
            S.GiveEarlyCauldron(who);
    }

    public static void DayEnding(Farmer who)
    {
        LetterReadDay(who);
        // Rain on the stakeout night: Abigail calls it off until tomorrow.
        if (S.Has(who, Ids.PlanMade) && !S.Has(who, Ids.Stakeout) && S.Today >= StakeoutNight(who) && Game1.isRaining)
        {
            who.modData[Ids.StakeoutNightKey] = (S.Today + 1).ToString();
            if (!S.Has(who, Ids.StakeoutRainLetter))
                S.SendTomorrow(who, Ids.StakeoutRainLetter);
        }
    }
}
