using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.Quests;
using Ids = StardewAlchemy.Core.Story.HollowIds;
using SObject = StardewValley.Object;

namespace StardewAlchemy.Story;

/// <summary>
/// The Hollow Moon story (docs/story), built a scene at a time: per-player clue sparkles, cutscenes that start when
/// their trigger is met, villager talks that replace the first chat while a step is open, letters, quests and the
/// player's own Hollow Moon. Progress is the game's own per-player flags (mail received, events seen).
/// </summary>
internal static class HollowStory
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;

    public static string T(string key, object? tokens = null) => helper.Translation.Get(key, tokens);

    /// <summary>A world clue: a sparkle only this player sees, picked up with the action button.</summary>
    public sealed record Clue(string Id, string Location, int X, int Y, Func<Farmer, bool> Shows, Action<Farmer> PickUp)
    {
        /// <summary>A picture to draw instead of the sparkle (sheet, x, y, w, h, frames), such as a paw print.</summary>
        public (string Sheet, int X, int Y, int W, int H, int Frames)? Sprite { get; init; }

        /// <summary>The sparkle too, over the picture, so a small thing on the ground stands out.</summary>
        public bool Sparkle { get; init; }
    }

    public static readonly List<Clue> Clues = new();

    /// <summary>Cutscenes with code triggers: when the player may see it, how to start it, and what it gives at its end.</summary>
    public sealed record Scene(string EventId, string Location, Func<Farmer, bool> CanStart, Func<string> Script, Action<Farmer> OnEnd, string? TitleKey = null);

    public static readonly List<Scene> Scenes = new();

    /// <summary>A talk that replaces a villager's chat while it applies.</summary>
    public sealed record Talk(string Npc, Func<Farmer, NPC, bool> Applies, Action<Farmer, NPC> Run);

    public static readonly List<Talk> Talks = new();

    /// <summary>
    /// A shopkeeper's story talk reached across their counter: the tile action <paramref name="Action"/> (such as
    /// "Blacksmith") runs the keeper's talk instead of the shop while <paramref name="Wants"/> holds and they stand there.
    /// </summary>
    public sealed record CounterTalk(string Npc, string Action, Func<Farmer, bool> Wants);

    public static readonly List<CounterTalk> CounterTalks = new();

    /// <summary>Basic quests: id to the i18n key under story.quest (title, text, objective).</summary>
    public static readonly Dictionary<string, string> QuestKeys = new()
    {
        [Ids.QuestStakeout] = "stakeout",
    };

    /// <summary>Quest objectives that follow the player's progress (the game rereads them from Data/Quests).</summary>
    public static readonly Dictionary<string, Func<Farmer?, string>> QuestObjectives = new();

    /// <summary>Letters: id to its i18n key.</summary>
    public static readonly Dictionary<string, string> LetterKeys = new()
    {
        [Ids.StakeoutRainLetter] = "story.e1-rain-letter",
        [Ids.WizardLetter] = "story.e2-letter",
    };

    /// <summary>Things that happen once per tick while a condition holds (letters read, quests added), set by episodes.</summary>
    public static readonly List<Action<Farmer>> Watchers = new();

    public static void Init(IModHelper modHelper, IMonitor modMonitor, Harmony harmony)
    {
        helper = modHelper;
        monitor = modMonitor;
        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.checkAction)),
            prefix: new HarmonyMethod(typeof(HollowStory), nameof(Before_NpcCheckAction)) { priority = Priority.HigherThanNormal });
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Display.RenderedWorld += OnRenderedWorld;
        helper.Events.Display.RenderedHud += (_, e) =>
        {
            TitleCard.Draw(e.SpriteBatch);
            MoonIcon.Draw(e.SpriteBatch);
        };
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) checkScenesNextTick = true; };
        helper.Events.GameLoop.TimeChanged += (_, _) => checkScenesNextTick = true;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.DayEnding += (_, _) => DayEnding(Game1.player);
        helper.Events.GameLoop.DayStarted += (_, _) => { if (StoryAllowed(Game1.player)) Episode1.DayStarted(Game1.player); };
        helper.Events.GameLoop.DayStarted += (_, _) => DayStarted(Game1.player);
        Witchcraft.GrimoireBook.MoonNights = who => Moon(who) is { } m ? m.NightsToFull(Today) : 0;
        StoryEventCommands.Register(helper, monitor);
        Prologue.Register();
        Episode1.Register();
        Episode2.Register(harmony);
        Episode3.Register(helper);
        Episode4.Register();
        Episode5.Register(helper, monitor, harmony);
        Episode6.Register(helper);
    }

    // ---- Flags ----

    public static int Today => (int)Game1.Date.TotalDays;

    public static bool Has(Farmer who, string id) => who.mailReceived.Contains(id) || who.eventsSeen.Contains(id);

    public static void Set(Farmer who, string id) => who.mailReceived.Add(id);

    public static HollowMoon? Moon(Farmer who) => HollowMoon.Decode(who.modData.TryGetValue(Ids.MoonKey, out string? s) ? s : null);

    public static void SetMoon(Farmer who, HollowMoon moon) => who.modData[Ids.MoonKey] = moon.Encode();

    public static bool StoryAllowed(Farmer who) => !Game1.eventUp && Game1.CurrentEvent == null && !Game1.isFestival() && !Utility.isFestivalDay()
        && !Forms.Werewolf.IsWerewolf(who) && Game1.activeClickableMenu == null && !who.isRidingHorse();

    /// <summary>The last episode this build plays (config StoryEpisodes).</summary>
    public static int LastEpisode => Math.Clamp(ModEntry.Config?.StoryEpisodes ?? 6, 1, 6);

    /// <summary>
    /// The release gate (config StoryEpisodes): false for a scene, letter, quest or clue from a later episode. The first
    /// time the story reaches the gate, a note says the next episode comes in a later update.
    /// </summary>
    public static bool Released(Farmer who, string id)
    {
        int last = LastEpisode;
        if (Ids.Released(id, last))
            return true;
        string noted = Ids.P + "F_Gate" + last;
        if (who.IsLocalPlayer && !who.mailReceived.Contains(noted))
        {
            who.mailReceived.Add(noted);
            Game1.addHUDMessage(new HUDMessage(T("story.gate", new { episode = last + 1 })));
            GiveEarlyCauldron(who);
            monitor.Log($"Story: stopped at the release gate (episodes 1-{last}) before {id}.", LogLevel.Info);
        }
        return false;
    }

    /// <summary>
    /// The Wizard's old cauldron and the Grimoire, with a few witch seeds, once (user, 2026-12-01: the cauldron comes
    /// after the stakeout, so the Werewolf Draught is an early brew). The cure, the Wolfsbane Draught, waits for Episode 4.
    /// </summary>
    public static void GiveEarlyCauldron(Farmer who)
    {
        if (Witchcraft.Witchcraft.HasCauldron(who))
            return;
        Witchcraft.Witchcraft.Unlock(who, giveCauldron: true, teachCure: false);
        // Krobus sells the witch seeds, but early farms can't reach him yet: a few of each to start.
        foreach (var seed in new[] { Core.Witchcraft.WitchItems.WolfsbaneSeeds, Core.Witchcraft.WitchItems.MandrakeSeeds, Core.Witchcraft.WitchItems.MoonpetalSeeds })
            who.addItemByMenuIfNecessary(ItemRegistry.Create(seed.QualifiedId, 5));
        Game1.addHUDMessage(new HUDMessage(T("story.gate-cauldron")));
    }

    public static void SendTomorrow(Farmer who, string letterId)
    {
        if (!Released(who, letterId))
            return;
        if (!who.mailReceived.Contains(letterId) && !who.mailForTomorrow.Contains(letterId) && !who.mailbox.Contains(letterId))
            who.mailForTomorrow.Add(letterId);
    }

    public static void AddQuest(Farmer who, string id)
    {
        if (!who.hasQuest(id) && Released(who, id))
            who.addQuest(id);
    }

    /// <summary>Quest objectives follow the player's progress: the game reads them from Data/Quests, so it's reloaded when they change.</summary>
    public static void RefreshQuests() => helper.GameContent.InvalidateCache("Data/Quests");

    public static void CompleteQuest(Farmer who, string id)
    {
        if (who.questLog.FirstOrDefault(q => q.id.Value == id) is { } q)
        {
            q.questComplete();
            who.removeQuest(id);
        }
    }

    public static void GiveItem(Farmer who, string qualifiedId)
    {
        if (!who.Items.ContainsId(qualifiedId))
            who.holdUpItemThenMessage(ItemRegistry.Create(qualifiedId), true);
        if (!who.Items.ContainsId(qualifiedId))
            who.addItemByMenuIfNecessary(ItemRegistry.Create(qualifiedId));
    }

    // ---- Content: story items, quests, letters ----

    private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, ObjectData>().Data;
                foreach (var (id, name, frame) in StoryItems.Clues)
                    data[id] = StoryObject(name, "clue-items", frame);
                data[Ids.AbigailsNotebook] = StoryObject("AbigailsNotebook", "grimoire", 0);
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Quests"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                data[Ids.QuestWitnesses] = Quest("witnesses", Episode1.WitnessObjective(Context.IsWorldReady ? Game1.player : null));
                var who = Context.IsWorldReady ? Game1.player : null;
                foreach (var (id, key) in QuestKeys)
                    data[id] = Quest(key, QuestObjectives.TryGetValue(id, out var objective) ? objective(who) : T($"story.quest.{key}.objective"));
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/mail"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                foreach (var (id, key) in LetterKeys)
                    data[id] = T(key);
            });
    }

    private static ObjectData StoryObject(string name, string sheet, int frame) => new()
    {
        Name = "Alchemy " + name,
        DisplayName = T($"item.{name}.name"),
        Description = T($"item.{name}.text"),
        Type = "Quest",
        Category = 0,
        Price = 0,
        Edibility = -300,
        Texture = Core.Witchcraft.Ids.Texture(sheet),
        SpriteIndex = frame,
        CanBeTrashed = false,
        CanBeGivenAsGift = false,
        ExcludeFromShippingCollection = true,
    };

    private static string Quest(string key, string objective) =>
        $"Basic/{T($"story.quest.{key}.title")}/{T($"story.quest.{key}.text")}/{objective}/null/-1/0/-1/false";

    // ---- Clue sparkles ----

    private static void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.eventUp)
            return;
        var who = Game1.player;
        Episode2.DrawCamp(e.SpriteBatch);
        string here = Game1.currentLocation?.Name ?? "";
        double ms = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
        foreach (var clue in Clues)
        {
            if (clue.Location != here || !clue.Shows(who) || !Released(who, clue.Id))
                continue;
            var tile = new Vector2(clue.X, clue.Y);
            bool near = Vector2.Distance(who.Tile, tile) <= 3;
            int frame = (int)(ms / (near ? 80 : 160) % 6);
            var pos = Game1.GlobalToLocal(Game1.viewport, tile * 64f);
            if (clue.Sprite is { } sp)
            {
                float pulse = 0.75f + 0.25f * (float)Math.Sin(ms / (near ? 150 : 400));
                e.SpriteBatch.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture(sp.Sheet)), pos, new Rectangle(sp.X, sp.Y, sp.W, sp.H),
                    new Color(190, 220, 255) * pulse, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
                if (!clue.Sparkle)
                    continue;
            }
            e.SpriteBatch.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("clue-sparkle")), pos, new Rectangle(frame * 16, 0, 16, 16),
                Game1.isDarkOut(Game1.currentLocation) ? new Color(160, 200, 255) : Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
        }
    }

    internal static void OnButtonPressedForTests(object? sender, ButtonPressedEventArgs e) => OnButtonPressed(sender, e);

    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton())
            return;
        var who = Game1.player;
        if (ClueNear(who, e.Cursor.GrabTile) is { } clue)
        {
            helper.Input.Suppress(e.Button);
            clue.PickUp(who);
            return;
        }
        if (CounterTalkAt(who, e.Cursor.GrabTile) is var (talk, npc))
        {
            helper.Input.Suppress(e.Button);
            monitor.Log($"Story: {npc.Name}'s story talk across the counter.", LogLevel.Debug);
            npc.faceTowardFarmerForPeriod(4000, 3, false, who);
            talk.Run(who, npc);
        }
    }

    /// <summary>The story talk of a keeper behind the counter the player is using (cursor or facing tile), if one wants to run.</summary>
    public static (Talk talk, NPC npc)? CounterTalkAt(Farmer who, Vector2 cursor)
    {
        var here = who.currentLocation;
        if (here == null || CounterTalks.Count == 0 || !StoryAllowed(who))
            return null;
        foreach (var counter in CounterTalks)
        {
            if (!counter.Wants(who) || here.getCharacterFromName(counter.Npc) is not { } npc)
                continue;
            var tiles = new List<Vector2> { cursor, who.GetGrabTile() };
            // Clicking the keeper themselves across the counter: the counter is the tile between.
            if ((cursor == npc.Tile || cursor == npc.Tile - new Vector2(0, 1)) && Vector2.Distance(who.Tile, npc.Tile) <= 2.5f)
                tiles.Add(who.Tile + new Vector2(Math.Sign(npc.Tile.X - who.Tile.X), Math.Sign(npc.Tile.Y - who.Tile.Y)));
            foreach (var tile in tiles)
            {
                if (Vector2.Distance(who.Tile, tile) > 1.5f || Vector2.Distance(npc.Tile, tile) > 2.5f)
                    continue;
                string? action = here.doesTileHaveProperty((int)tile.X, (int)tile.Y, "Action", "Buildings");
                if (action == null || !action.Split(' ').Contains(counter.Action))
                    continue;
                if (Talks.FirstOrDefault(t => t.Npc == counter.Npc && t.Applies(who, npc)) is { } talk)
                    return (talk, npc);
            }
        }
        return null;
    }

    /// <summary>The clue at a tile next to the player (or under the cursor, if it's next to the player).</summary>
    public static Clue? ClueNear(Farmer who, Vector2 cursor)
    {
        string here = who.currentLocation?.Name ?? "";
        foreach (var clue in Clues)
        {
            if (clue.Location != here || !clue.Shows(who) || !Released(who, clue.Id))
                continue;
            var tile = new Vector2(clue.X, clue.Y);
            if (Vector2.Distance(who.Tile, tile) <= 1.5f && (cursor == tile || who.GetGrabTile() == tile || who.Tile == tile || Vector2.Distance(who.Tile, tile) <= 1.01f))
                return clue;
        }
        return null;
    }

    // ---- Scenes ----

    private static bool checkScenesNextTick;
    private static Scene? running;

    private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;
        var who = Game1.player;
        // A scene that just ended (played or skipped) gives its rewards.
        if (running != null && !Game1.eventUp && Game1.CurrentEvent == null)
        {
            var done = running;
            running = null;
            if (who.eventsSeen.Contains(done.EventId))
                Finish(who, done);
        }
        if (e.IsMultipleOf(30))
            foreach (var watch in Watchers)
                watch(who);
        if (!checkScenesNextTick || !e.IsMultipleOf(15))
            return;
        checkScenesNextTick = false;
        TryStartScene(who);
    }

    public static bool TryStartScene(Farmer who)
    {
        if (!StoryAllowed(who) || Game1.isWarping || Game1.fadeToBlackAlpha > 0.1f)
            return false;
        foreach (var scene in Scenes)
        {
            if (who.eventsSeen.Contains(scene.EventId) || Game1.currentLocation?.Name != scene.Location || !scene.CanStart(who) || !Released(who, scene.EventId))
                continue;
            Start(scene);
            return true;
        }
        return false;
    }

    public static void Start(Scene scene)
    {
        running = scene;
        if (scene.TitleKey != null)
            TitleCard.Show(T(scene.TitleKey), scene.TitleKey.Last() - '0');
        Game1.currentLocation.startEvent(new Event(scene.Script(), null, scene.EventId));
        monitor.Log($"Story: scene {scene.EventId} started.", LogLevel.Debug);
    }

    /// <summary>After a scene's rewards (played or skipped): the player and the scene's event id.</summary>
    public static event Action<Farmer, string>? SceneFinished;

    public static void Finish(Farmer who, Scene scene)
    {
        string rewarded = scene.EventId + "_Done";
        if (who.mailReceived.Contains(rewarded))
            return;
        who.mailReceived.Add(rewarded);
        scene.OnEnd(who);
        SceneFinished?.Invoke(who, scene.EventId);
        monitor.Log($"Story: scene {scene.EventId} finished.", LogLevel.Debug);
    }

    // ---- Talks ----

    private static bool Before_NpcCheckAction(NPC __instance, Farmer who, ref bool __result)
    {
        try
        {
            if (!who.IsLocalPlayer || Game1.eventUp || !__instance.IsVillager || Forms.Werewolf.IsWerewolf(who) || Witchcraft.Pranks.IsPrank(who.ActiveObject))
                return true;
            monitor.Log($"Story: {__instance.Name} checked for story talks ({Talks.Count(t => t.Npc == __instance.Name)} for them).", LogLevel.Trace);
            foreach (var talk in Talks)
                if (talk.Npc == __instance.Name && talk.Applies(who, __instance))
                {
                    __instance.faceTowardFarmerForPeriod(4000, 3, false, who);
                    talk.Run(who, __instance);
                    __result = true;
                    return false;
                }
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Story talk failed: " + ex, LogLevel.Error);
        }
        return true;
    }

    // ---- Days ----

    private static void DayEnding(Farmer who)
    {
        Prologue.DayEnding(who);
        Episode1.DayEnding(who);
        Episode2.DayEnding(who);
        Episode4.DayEnding(who);
        Episode5.DayEnding(who);
    }

    private static void DayStarted(Farmer who) => checkScenesNextTick = true;

    // ---- Reset and status ----

    public static void Reset(Farmer who)
    {
        foreach (string id in Ids.AllProgress)
        {
            who.eventsSeen.Remove(id);
            who.mailReceived.Remove(id);
            who.mailReceived.Remove(id + "_Done");
            who.mailForTomorrow.Remove(id);
            while (who.mailbox.Remove(id)) { }
        }
        foreach (string q in Ids.AllQuests)
            who.removeQuest(q);
        foreach (string item in Ids.AllItems)
            who.Items.ReduceId("(O)" + item, 999);
        foreach (string key in new[] { "/WardenDay", "/SilverDay", "/BrewDay", "/PromiseDay", "/VictoryDay", "/AbigailChatDay" })
            who.modData.Remove(Core.BuildInfo.UniqueId + key);
        RefreshQuests();
        who.modData.Remove(Ids.MoonKey);
        who.modData.Remove(Ids.StakeoutNightKey);
    }

    public static void Talked(Farmer who, NPC npc) => who.talkToFriend(npc);
}

/// <summary>An episode's title, shown over the screen for a few seconds (art list row 104 will back it).</summary>
internal static class TitleCard
{
    private static string text = "";
    private static double until;
    private static int episode;

    public static void Show(string title, int episodeNumber = 0)
    {
        text = title;
        episode = episodeNumber;
        until = Game1.currentGameTime.TotalGameTime.TotalMilliseconds + 3500;
    }

    public static void Draw(SpriteBatch b)
    {
        double now = Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;
        if (text.Length == 0 || now > until)
            return;
        float alpha = (float)Math.Min(1, Math.Min((until - now) / 600, (now - (until - 3500)) / 600));
        var size = Game1.dialogueFont.MeasureString(text);
        var at = new Vector2((Game1.uiViewport.Width - size.X) / 2, Game1.uiViewport.Height * 0.18f);
        if (episode is >= 1 and <= 6)
        {
            // The art team's card backing (art list row 104), 160 x 48, behind the name.
            float scale = Math.Max(4f, (size.X + 80) / 160f);
            var card = new Rectangle((int)(Game1.uiViewport.Width / 2 - 80 * scale), (int)(at.Y + size.Y / 2 - 24 * scale), (int)(160 * scale), (int)(48 * scale));
            b.Draw(Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("episode-cards")), card, new Rectangle((episode - 1) * 160, 0, 160, 48), Color.White * alpha);
        }
        else
            b.Draw(Game1.staminaRect, new Rectangle((int)at.X - 40, (int)at.Y - 20, (int)size.X + 80, (int)size.Y + 40), Color.Black * 0.6f * alpha);
        Utility.drawTextWithShadow(b, text, Game1.dialogueFont, at, Color.White * alpha);
    }
}
