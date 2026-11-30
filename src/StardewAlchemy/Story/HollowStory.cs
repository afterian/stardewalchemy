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
    public sealed record Clue(string Id, string Location, int X, int Y, Func<Farmer, bool> Shows, Action<Farmer> PickUp);

    public static readonly List<Clue> Clues = new();

    /// <summary>Cutscenes with code triggers: when the player may see it, how to start it, and what it gives at its end.</summary>
    public sealed record Scene(string EventId, string Location, Func<Farmer, bool> CanStart, Func<string> Script, Action<Farmer> OnEnd, string? TitleKey = null);

    public static readonly List<Scene> Scenes = new();

    /// <summary>A talk that replaces a villager's chat while it applies.</summary>
    public sealed record Talk(string Npc, Func<Farmer, NPC, bool> Applies, Action<Farmer, NPC> Run);

    public static readonly List<Talk> Talks = new();

    public static void Init(IModHelper modHelper, IMonitor modMonitor, Harmony harmony)
    {
        helper = modHelper;
        monitor = modMonitor;
        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.checkAction)),
            prefix: new HarmonyMethod(typeof(HollowStory), nameof(Before_NpcCheckAction)) { priority = Priority.HigherThanNormal });
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Display.RenderedWorld += OnRenderedWorld;
        helper.Events.Display.RenderedHud += (_, e) => TitleCard.Draw(e.SpriteBatch);
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) checkScenesNextTick = true; };
        helper.Events.GameLoop.TimeChanged += (_, _) => checkScenesNextTick = true;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.DayEnding += (_, _) => DayEnding(Game1.player);
        helper.Events.GameLoop.DayStarted += (_, _) => DayStarted(Game1.player);
        Witchcraft.GrimoireBook.MoonNights = who => Moon(who) is { } m ? m.NightsToFull(Today) : 0;
        Prologue.Register();
        Episode1.Register();
    }

    // ---- Flags ----

    public static int Today => (int)Game1.Date.TotalDays;

    public static bool Has(Farmer who, string id) => who.mailReceived.Contains(id) || who.eventsSeen.Contains(id);

    public static void Set(Farmer who, string id) => who.mailReceived.Add(id);

    public static HollowMoon? Moon(Farmer who) => HollowMoon.Decode(who.modData.TryGetValue(Ids.MoonKey, out string? s) ? s : null);

    public static void SetMoon(Farmer who, HollowMoon moon) => who.modData[Ids.MoonKey] = moon.Encode();

    public static bool StoryAllowed(Farmer who) => !Game1.eventUp && Game1.CurrentEvent == null && !Game1.isFestival() && !Utility.isFestivalDay()
        && !Forms.Werewolf.IsWerewolf(who) && Game1.activeClickableMenu == null && !who.isRidingHorse();

    public static void SendTomorrow(Farmer who, string letterId)
    {
        if (!who.mailReceived.Contains(letterId) && !who.mailForTomorrow.Contains(letterId) && !who.mailbox.Contains(letterId))
            who.mailForTomorrow.Add(letterId);
    }

    public static void AddQuest(Farmer who, string id)
    {
        if (!who.hasQuest(id))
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
                data[Ids.QuestStakeout] = Quest("stakeout", T("story.quest.stakeout.objective"));
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/mail"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, string>().Data;
                data[Ids.StakeoutRainLetter] = T("story.e1-rain-letter");
                data[Ids.WizardLetter] = T("story.e2-letter");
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
        string here = Game1.currentLocation?.Name ?? "";
        double ms = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
        foreach (var clue in Clues)
        {
            if (clue.Location != here || !clue.Shows(who))
                continue;
            var tile = new Vector2(clue.X, clue.Y);
            bool near = Vector2.Distance(who.Tile, tile) <= 3;
            int frame = (int)(ms / (near ? 80 : 160) % 6);
            var pos = Game1.GlobalToLocal(Game1.viewport, tile * 64f);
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
        }
    }

    /// <summary>The clue at a tile next to the player (or under the cursor, if it's next to the player).</summary>
    public static Clue? ClueNear(Farmer who, Vector2 cursor)
    {
        string here = who.currentLocation?.Name ?? "";
        foreach (var clue in Clues)
        {
            if (clue.Location != here || !clue.Shows(who))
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
            if (who.eventsSeen.Contains(scene.EventId) || Game1.currentLocation?.Name != scene.Location || !scene.CanStart(who))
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
            TitleCard.Show(T(scene.TitleKey));
        Game1.currentLocation.startEvent(new Event(scene.Script(), null, scene.EventId));
        monitor.Log($"Story: scene {scene.EventId} started.", LogLevel.Debug);
    }

    public static void Finish(Farmer who, Scene scene)
    {
        string rewarded = scene.EventId + "_Done";
        if (who.mailReceived.Contains(rewarded))
            return;
        who.mailReceived.Add(rewarded);
        scene.OnEnd(who);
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

    public static void Show(string title)
    {
        text = title;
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
        b.Draw(Game1.staminaRect, new Rectangle((int)at.X - 40, (int)at.Y - 20, (int)size.X + 80, (int)size.Y + 40), Color.Black * 0.6f * alpha);
        b.DrawString(Game1.dialogueFont, text, at, Color.White * alpha);
    }
}
