using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;
using WitchIds = StardewAlchemy.Core.Witchcraft.Ids;

namespace StardewAlchemy.Forms;

/// <summary>
/// The small fun forms: a cat, a crow and a toad (art list row 56), one tonic each. They share the werewolf's form state
/// (so co-op players see them), last a few hours, and the tool button does the form's trick.
/// </summary>
internal static class SmallForms
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;

    /// <summary>When the form wears off (HHMM), kept on the player next to the form.</summary>
    public const string UntilKey = BuildInfo.UniqueId + "/FormUntil";

    /// <summary>The crow's shinies found today, kept on the player.</summary>
    public const string ShiniesKey = BuildInfo.UniqueId + "/Shinies";

    public const string BuffId = BuildInfo.UniqueId + "_SmallForm";

    private static double lastTrick = -99999;
    private static readonly HashSet<string> meowedToday = new();

    public static void Init(IModHelper modHelper, IMonitor modMonitor)
    {
        helper = modHelper;
        monitor = modMonitor;
        helper.Events.GameLoop.UpdateTicked += (_, _) => Tick();
        helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            meowedToday.Clear();
            Game1.player.modData.Remove(ShiniesKey);
        };
    }

    private static string T(string key, object? tokens = null) => helper.Translation.Get(key, tokens);

    /// <summary>The small form this player is in today, or null.</summary>
    public static SmallForm? Of(Farmer who) => SmallForm.ByName(Werewolf.FormOf(who));

    public static int Until(Farmer who) => who.modData.TryGetValue(UntilKey, out string? v) && int.TryParse(v, out int t) ? t : 2600;

    /// <summary>Changes the local player into a small form for the tonic's hours (any other form ends first).</summary>
    public static void Transform(Farmer who, SmallForm form, int potency)
    {
        if (Werewolf.FormOf(who).Length > 0)
            Werewolf.Revert(who, quiet: true);
        if (who.currentLocation != null)
            Werewolf.Burst(who);
        who.modData[FormState.ModDataKey] = new FormState(form.Name, Werewolf.Today).Encode();
        who.modData[UntilKey] = form.EndsAt(Game1.timeOfDay, potency).ToString();
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Form_" + form.Name));
        ApplyBuff(who, form);
        who.currentLocation?.playSound(form.Sound);
        Game1.addHUDMessage(new HUDMessage(T("form.changed." + form.Name)));
        monitor.Log($"{who.Name} turned into a {form.Name} until {Until(who)}.", LogLevel.Debug);
    }

    /// <summary>The form's speed as a buff (redone when the weather changes the toad's).</summary>
    public static void ApplyBuff(Farmer who, SmallForm form)
    {
        var effects = new BuffEffects();
        effects.Speed.Value = form.Speed(Game1.IsRainingHere(who.currentLocation));
        Texture2D? icon = null;
        try { icon = Game1.content.Load<Texture2D>(WitchIds.Texture(form.Sheet)); }
        catch (Exception ex) { monitor.LogOnce("Couldn't load a small form's sheet: " + ex.Message, LogLevel.Warn); }
        string name = T("form.buff." + form.Name);
        who.applyBuff(new Buff(BuffId, BuildInfo.ModName, name, Buff.ENDLESS, icon, icon == null ? -1 : 0, effects,
            displayName: name, description: T("form.buff.description", new { time = Game1.getTimeOfDayString(Until(who)) })));
    }

    /// <summary>Called from <see cref="Werewolf.Revert"/>: the small form's buff and timer go with the form.</summary>
    public static void Clear(Farmer who)
    {
        who.modData.Remove(UntilKey);
        if (who.IsLocalPlayer)
            who.buffs.Remove(BuffId);
    }

    private static int buffSpeed = int.MinValue;

    private static void Tick()
    {
        if (!Context.IsWorldReady)
            return;
        var who = Game1.player;
        if (Of(who) is not { } form)
        {
            buffSpeed = int.MinValue;
            return;
        }
        if (Game1.timeOfDay >= Until(who) && !Game1.eventUp && !Werewolf.SwapPending)
        {
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("form.wearing-off")));
            Werewolf.Revert(who, quiet: true, animate: true);
            return;
        }
        int speed = form.Speed(Game1.IsRainingHere(who.currentLocation));
        if (speed != buffSpeed || !who.buffs.IsApplied(BuffId))
        {
            buffSpeed = speed;
            ApplyBuff(who, form);
        }
    }

    // ---- The trick (tool button) ----

    /// <summary>The form's trick: the cat meows, the crow caws and flaps, the toad hops and croaks. False while it cools down.</summary>
    public static bool Trick(Farmer who)
    {
        if (Of(who) is not { } form || who.currentLocation is not { } location || Game1.eventUp || who.freezePause > 0)
            return false;
        double now = WolfActor.Now;
        if (now - lastTrick < SmallFormRules.TrickCooldownMs)
            return false;
        lastTrick = now;
        location.playSound(form.Sound);
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Trick_" + form.Name));
        if (form == SmallForm.Cat)
            Meow(who, location);
        else if (form == SmallForm.Crow)
            Caw(who, location);
        else
        {
            who.jump(SmallFormRules.ToadHop);
            DelayedAction.playSoundAfterDelay("dropItemInWater", 500, location);
        }
        return true;
    }

    private static void Meow(Farmer who, GameLocation location)
    {
        foreach (var npc in location.characters.Where(n => n.IsVillager && Vector2.Distance(n.Tile, who.Tile) <= SmallFormRules.MeowRadiusTiles).ToList())
        {
            npc.doEmote(Character.heartEmote);
            npc.faceTowardFarmerForPeriod(2000, 3, false, who);
            if (meowedToday.Add(npc.Name) && who.friendshipData.ContainsKey(npc.Name))
                who.changeFriendship(SmallFormRules.MeowFriendship, npc);
        }
    }

    private static void Caw(Farmer who, GameLocation location)
    {
        who.jump(SmallFormRules.CrowFlap);
        int found = who.modData.TryGetValue(ShiniesKey, out string? v) && int.TryParse(v, out int n) ? n : 0;
        if (found >= SmallFormRules.ShiniesPerDay || Game1.random.NextDouble() >= SmallFormRules.ShinyChance)
            return;
        who.modData[ShiniesKey] = (found + 1).ToString();
        var item = ItemRegistry.Create(SmallFormRules.Shinies[Game1.random.Next(SmallFormRules.Shinies.Length)]);
        Game1.createItemDebris(item, who.getStandingPosition(), who.FacingDirection, location);
        location.playSound("coin");
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("form.shiny")));
    }

    /// <summary>A villager meets a small animal: a reaction and a line, no talk or gifts.</summary>
    public static void React(NPC npc, Farmer who, SmallForm form)
    {
        npc.doEmote(form == SmallForm.Cat ? Character.heartEmote : form == SmallForm.Crow ? Character.angryEmote : Character.exclamationEmote);
        npc.faceTowardFarmerForPeriod(2000, 3, false, who);
        npc.showTextAboveHead(T("form.react." + form.Name));
    }

    // ---- Drawing ----

    public static bool ShouldDraw(Farmer who) => Of(who) != null && !Game1.eventUp && !who.isRidingHorse();

    public static void Draw(SpriteBatch b, Farmer who)
    {
        if (Of(who) is not { } form)
            return;
        var (x, y) = form.Source(who.FacingDirection, who.isMoving(), WolfActor.Now);
        var feet = WerewolfRenderer.FeetOnScreen(who);
        float layer = WerewolfRenderer.Layer(who);
        b.Draw(Game1.shadowTexture, Game1.GlobalToLocal(Game1.viewport, WerewolfRenderer.FeetInWorld(who)), Game1.shadowTexture.Bounds, Color.White * 0.6f, 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), 2.5f, SpriteEffects.None, layer - 0.0001f);
        b.Draw(Game1.content.Load<Texture2D>(WitchIds.Texture(form.Sheet)), feet, new Rectangle(x, y, SmallForm.Cell, SmallForm.Cell), Color.White, 0f,
            new Vector2(SmallForm.OriginX, SmallForm.OriginY), 4f, SpriteEffects.None, layer);
    }

    /// <summary>The inventory picture: the form standing, facing you.</summary>
    public static void DrawPortrait(SpriteBatch b, Farmer who, Vector2 position, float scale, Color color, float layer)
    {
        if (Of(who) is not { } form)
            return;
        b.Draw(Game1.content.Load<Texture2D>(WitchIds.Texture(form.Sheet)), position + new Vector2(0, 16) * scale, new Rectangle(0, 0, SmallForm.Cell, SmallForm.Cell), color, 0f,
            Vector2.Zero, 4f * scale, SpriteEffects.None, layer);
    }
}
