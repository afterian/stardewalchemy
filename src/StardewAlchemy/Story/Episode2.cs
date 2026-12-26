using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using S = StardewAlchemy.Story.HollowStory;
using Sc = StardewAlchemy.Core.Story.Episode2Scenes;

namespace StardewAlchemy.Story;

/// <summary>Episode 2: Tracks in the Forest (docs/story/02, scenes 2.1-2.6).</summary>
internal static class Episode2
{
    private static readonly Func<string, string> Line = k => S.T(k);

    public static void Register(Harmony harmony)
    {
        S.QuestKeys[Ids.QuestWizard] = "wizard";
        S.QuestKeys[Ids.QuestTracks] = "tracks";
        S.QuestKeys[Ids.QuestSuspect] = "suspect";
        S.QuestKeys[Ids.QuestLinus] = "linus";
        S.LetterKeys[Ids.SuspectLetter] = "story.e2-suspect-letter";

        // 2.1 Reading Abigail's second letter starts the quest to see the Wizard.
        S.Watchers.Add(who =>
        {
            if (S.Has(who, Ids.WizardLetter) && !S.Has(who, Ids.WizardLore) && !who.hasQuest(Ids.QuestWizard))
                S.AddQuest(who, Ids.QuestWizard);
            if (S.Has(who, Ids.SuspectLetter) && !S.Has(who, Ids.Lake) && !who.hasQuest(Ids.QuestSuspect))
                S.AddQuest(who, Ids.QuestSuspect);
            // 2.6's quest is Episode 3's: a save that met the release gate at the empty tent gets it once the gate opens.
            if (S.Has(who, Ids.EmptyTent) && !S.Has(who, Ids.LinusReturns) && !who.hasQuest(Ids.QuestLinus) && Ids.Released(Ids.QuestLinus, S.LastEpisode))
                S.AddQuest(who, Ids.QuestLinus);
        });

        // 2.2 The Wizard's lore: in his tower 6 AM-11 PM after the letter.
        S.Scenes.Add(new S.Scene(Ids.WizardLore, Sc.TowerLocation,
            who => S.Has(who, Ids.WizardLetter) && Game1.timeOfDay is >= 600 and < 2300,
            () => Sc.WizardLore(Line, Nights(Game1.player)),
            who =>
            {
                S.CompleteQuest(who, Ids.QuestWizard);
                S.AddQuest(who, Ids.QuestTracks);
            },
            TitleKey: "story.episode.2"));

        // 2.3 Tracks by moonlight: five prints in Cindersap after 8 PM, each lighting the next.
        for (int i = 0; i < Sc.Prints.Length; i++)
        {
            int n = i + 1;
            var (x, y) = Sc.Prints[i];
            S.Clues.Add(new S.Clue(Ids.Print(n), "Forest", x, y,
                who => who.hasQuest(Ids.QuestTracks) && Game1.timeOfDay >= 2000 && !S.Has(who, Ids.Print(n)) && (n == 1 || S.Has(who, Ids.Print(n - 1))),
                who => InspectPrint(who, n)) { Sprite = ("paw-prints", 16, 0, 16, 16, 1) });
        }

        // 2.5 The suspect at the lake: on the Mountain near the dock, 11 PM-1:30 AM, not in rain.
        S.Scenes.Add(new S.Scene(Ids.Lake, Sc.MountainLocation,
            who => who.hasQuest(Ids.QuestSuspect) && (Game1.timeOfDay >= 2300 || Game1.timeOfDay < 130) && !Game1.IsRainingHere(who.currentLocation)
                   && Vector2.Distance(who.Tile, new Vector2(Sc.HideX, Sc.HideY)) <= 12,
            () => Sc.Lake(Line),
            who => S.CompleteQuest(who, Ids.QuestSuspect)));

        // 2.6 Linus is gone: on the Mountain 6 AM-6 PM, any day after the lake.
        S.Scenes.Add(new S.Scene(Ids.EmptyTent, Sc.MountainLocation,
            who => S.Has(who, Ids.LinusMissing) && Game1.timeOfDay is >= 600 and < 1800,
            () => Sc.EmptyTent(Line),
            who => S.AddQuest(who, Ids.QuestLinus)));

        // The town talks while Linus is missing (once each).
        foreach (string npc in new[] { "Lewis", "Marnie", "Gus", "Pam" })
            S.Talks.Add(new S.Talk(npc, (who, _) => LinusHidden(who) && S.Has(who, Ids.EmptyTent) && !S.Has(who, Ids.TownTalk(npc)), (who, n) =>
            {
                S.Set(who, Ids.TownTalk(npc));
                S.Talked(who, n);
                Conversation.With().Say(n, S.T("story.e2-town." + npc)).Run();
            }));

        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.draw), new[] { typeof(SpriteBatch), typeof(float) }),
            prefix: new HarmonyMethod(typeof(Episode2), nameof(Before_NpcDraw)));
        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.checkAction)),
            prefix: new HarmonyMethod(typeof(Episode2), nameof(Before_NpcCheckAction)) { priority = Priority.First });
    }

    public static int Nights(Farmer who) => S.Moon(who) is { } m ? m.NightsToFull(S.Today) : 7;

    private static void InspectPrint(Farmer who, int n)
    {
        S.Set(who, Ids.Print(n));
        who.currentLocation.playSound("discoverMineral");
        who.currentLocation.playSound("thudStep");
        var talk = Conversation.With().Think(S.T("story.e2-print." + n));
        if (n == 5)
        {
            int x = Sc.PrintEyesX, y = Sc.PrintEyesY;
            talk.Do(() =>
            {
                var loc = who.currentLocation;
                loc.temporarySprites.Add(new TemporaryAnimatedSprite(Core.Witchcraft.Ids.Texture("hollow-wolf-eyes"), new Rectangle(0, 0, 32, 16), 300f, 4, 0,
                    new Vector2(x, y) * 64f, false, false, 1f, 0.003f, Color.White, 4f, 0f, 0f, 0f));
                loc.temporarySprites.Add(new TemporaryAnimatedSprite(Core.Witchcraft.Ids.Texture("birds-flock"), new Rectangle(0, 0, 16, 16), 120f, 6, 0,
                    new Vector2(x + 1, y - 1) * 64f, false, false, 1f, 0f, Color.White, 4f, 0f, 0f, 0f) { motion = new Vector2(2, -2) });
                DelayedAction.playSoundAfterDelay("dog_bark", 800, loc, null, -400);
                Game1.screenGlowOnce(Color.Black, false, 0.02f, 0.3f);
                who.doEmote(16);
            })
            .Think(S.T("story.e2-print.after"))
            .Do(() =>
            {
                S.Set(who, Ids.Tracks);
                S.CompleteQuest(who, Ids.QuestTracks);
                S.SendTomorrow(who, Ids.SuspectLetter);
            });
        }
        talk.Run();
    }

    // ---- Linus is gone, for this player only ----

    /// <summary>True while Linus is missing for this player (2.5 seen at a day end, until he comes back in 3.4).</summary>
    public static bool LinusHidden(Farmer who) => S.Has(who, Ids.LinusMissing) && !S.Has(who, Ids.LinusReturns);

    /// <summary>Villagers who are missing for this player: Linus, and Abigail while she's on her own trail (5.1-5.4).</summary>
    private static bool Hidden(string npc, Farmer who) => npc switch
    {
        "Linus" => LinusHidden(who),
        "Abigail" => Episode5.AbigailHidden(who),
        _ => false,
    };

    private static bool Before_NpcDraw(NPC __instance) => !(!Game1.eventUp && Context.IsWorldReady && Hidden(__instance.Name, Game1.player));

    private static bool Before_NpcCheckAction(NPC __instance, Farmer who, ref bool __result)
    {
        if (Game1.eventUp || !who.IsLocalPlayer || !Hidden(__instance.Name, who))
            return true;
        __result = false;
        return false;
    }

    /// <summary>The torn tent, cold fire, claw marks and snagged blanket, drawn for this player while Linus is missing.</summary>
    public static void DrawCamp(SpriteBatch b)
    {
        // In the empty-tent scene the script draws the same props itself.
        if (Game1.currentLocation?.Name != Sc.MountainLocation || !LinusHidden(Game1.player) || Game1.eventUp)
            return;
        void Put(string sheet, int w, int h, float x, float y, float layerY) =>
            b.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture(sheet)), Game1.GlobalToLocal(Game1.viewport, new Vector2(x, y) * 64f),
                new Rectangle(0, 0, w, h), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, layerY * 64 / 10000f);
        Put("linus-tent-torn", 48, 96, Sc.TornTentX, Sc.TornTentY, Sc.TornTentY + 5.9f);
        Put("campfire-cold", 16, 16, Sc.CampfireX, Sc.CampfireY, Sc.CampfireY + 0.6f);
        Put("claw-marks", 16, 32, Sc.ClawTreeX, Sc.ClawTreeY, Sc.ClawTreeY + 1.9f);
        Put("snagged-blanket", 16, 16, Sc.BlanketX, Sc.BlanketY, Sc.BlanketY + 0.9f);
    }

    public static void DayEnding(Farmer who)
    {
        // The night of the lake, Linus goes missing (for this player).
        if (S.Has(who, Ids.Lake) && !S.Has(who, Ids.LinusMissing))
            S.Set(who, Ids.LinusMissing);
    }
}

/// <summary>The player's own Hollow Moon by the clock, once the Wizard has shown it (scene 2.2; art list row 98).</summary>
internal static class MoonIcon
{
    public static void Draw(SpriteBatch b)
    {
        var who = Game1.player;
        if (!Context.IsWorldReady || Game1.eventUp || !who.eventsSeen.Contains(Ids.WizardLore) || S.Moon(who) is not { } moon || Game1.dayTimeMoneyBox == null)
            return;
        int frame = moon.PhaseOn(S.Today) switch { MoonPhase.New => 0, MoonPhase.Waxing => 1, MoonPhase.Full => 2, _ => 3 };
        var box = Game1.dayTimeMoneyBox;
        var at = new Vector2(box.xPositionOnScreen - 56, box.yPositionOnScreen + 20);
        b.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("moon-phases")), at, new Rectangle(frame * 12, 0, 12, 12), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
        var mouse = new Point(Game1.getMouseX(), Game1.getMouseY());
        if (new Rectangle((int)at.X, (int)at.Y, 48, 48).Contains(mouse))
            IClickableMenuTooltip(b, S.T("story.moon.tooltip", new { nights = moon.NightsToFull(S.Today) }));
    }

    private static void IClickableMenuTooltip(SpriteBatch b, string text) => StardewValley.Menus.IClickableMenu.drawHoverText(b, text, Game1.smallFont);
}
