using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Witchcraft;
using StardewAlchemy.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.Tools;
using SObject = StardewValley.Object;

namespace StardewAlchemy.Witchcraft;

/// <summary>
/// The Witch's Cauldron and the witch's room (docs/design-plan.md phase 3, art list rows 15-44): the cauldron as a
/// 2 x 1 piece of furniture whose pot is drawn by what's in it, decorations that animate and give it power, brewing in
/// game time, bottling into empty vials, and what each brew does when drunk.
/// </summary>
internal static class Witchcraft
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;

    /// <summary>Set when the player gets the cauldron (story episode 6, or <c>alchemy_unlock</c>): opens the recipes and Krobus's seeds.</summary>
    public static readonly string CauldronFlag = Ids.Flag("Cauldron");

    public const string BrewsMadeKey = Core.BuildInfo.UniqueId + "/BrewsMade";
    public const string NightVisionLightId = "afterian.StardewAlchemy_OwlsEye";

    public static void Init(IModHelper modHelper, IMonitor modMonitor, Harmony harmony)
    {
        helper = modHelper;
        monitor = modMonitor;
        harmony.Patch(AccessTools.Method(typeof(Furniture), nameof(Furniture.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
            prefix: new HarmonyMethod(typeof(Witchcraft), nameof(Before_FurnitureDraw)));
        harmony.Patch(AccessTools.Method(typeof(Furniture), nameof(Furniture.checkForAction)),
            prefix: new HarmonyMethod(typeof(Witchcraft), nameof(Before_FurnitureAction)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.doneEating)),
            prefix: new HarmonyMethod(typeof(Witchcraft), nameof(Before_DoneEating)));
        helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            LearnRecipes(Game1.player);
            GiveStarterVials(Game1.player);
        };
        helper.Events.GameLoop.SaveLoaded += (_, _) => LearnRecipes(Game1.player);
        helper.Events.GameLoop.TimeChanged += (_, _) => ShedFur();
        helper.Events.GameLoop.UpdateTicked += (_, _) => NightVision();
    }

    private static string T(string key, object? tokens = null) => helper.Translation.Get(key, tokens);

    /// <summary>Absolute game minutes now.</summary>
    public static int Now => CauldronState.GameMinutes((int)Game1.Date.TotalDays, Game1.timeOfDay);

    public static bool HasCauldron(Farmer who) => who.mailReceived.Contains(CauldronFlag);

    public static int BrewsMade(Farmer who) => who.modData.TryGetValue(BrewsMadeKey, out string? s) && int.TryParse(s, out int n) ? n : 0;

    /// <summary>Recipes are found by trying ingredients; the two story draughts must be taught first (the Werewolf
    /// Draught comes with the cauldron, the Wolfsbane Draught from watching the Wizard brew it in Episode 4).</summary>
    public static bool Knows(Farmer who, BrewRecipe recipe) =>
        (recipe != Brewing.WerewolfDraught && recipe != Brewing.WolfsbaneDraught) || who.mailReceived.Contains(recipe.LearnFlag);

    /// <summary>
    /// Gives the cauldron, teaches the Werewolf Draught and the first crafting recipes (after the stakeout, the end of
    /// the story, or a test). <paramref name="teachCure"/>: the Wolfsbane Draught too (the story teaches it in Episode 4,
    /// so the cure for the secret bite is something to find).
    /// </summary>
    public static void Unlock(Farmer who, bool giveCauldron, bool teachCure = true)
    {
        who.mailReceived.Add(CauldronFlag);
        who.mailReceived.Add(Brewing.WerewolfDraught.LearnFlag);
        if (teachCure)
            who.mailReceived.Add(Brewing.WolfsbaneDraught.LearnFlag);
        LearnRecipes(who);
        GrimoireBook.Refresh(who);
        if (giveCauldron)
            who.addItemByMenuIfNecessary(ItemRegistry.Create(WitchDecor.Cauldron.QualifiedId));
        if (giveCauldron && !who.Items.ContainsId(WitchItems.Grimoire.QualifiedId))
            who.addItemByMenuIfNecessary(ItemRegistry.Create(WitchItems.Grimoire.QualifiedId));
        if (giveCauldron)
            GiveStarterVials(who);
    }

    public static readonly string StarterVialsFlag = Ids.Flag("StarterVials");
    public const int StarterVials = 6;

    /// <summary>
    /// A few Empty Vials with the cauldron, once (play test 2026-12-02: the first Werewolf Draught comes long before
    /// most farms have Refined Quartz, so it could be brewed but not bottled). Saves that had the cauldron already get
    /// them the next morning.
    /// </summary>
    public static void GiveStarterVials(Farmer who)
    {
        if (!HasCauldron(who) || who.mailReceived.Contains(StarterVialsFlag))
            return;
        who.mailReceived.Add(StarterVialsFlag);
        who.addItemByMenuIfNecessary(ItemRegistry.Create(WitchItems.EmptyVial.QualifiedId, StarterVials));
    }

    /// <summary>Teaches the crafting recipes for the tiers the player has reached (tier 1 with the cauldron, 2 after 3 brews, 3 after 10).</summary>
    public static void LearnRecipes(Farmer who)
    {
        if (!HasCauldron(who))
            return;
        who.craftingRecipes.TryAdd(WitchItems.EmptyVial.Id, 0);
        who.craftingRecipes.TryAdd(WitchDecor.Cauldron.Id, 0);
        int tier = WitchDecor.TierUnlocked(BrewsMade(who));
        foreach (var d in WitchDecor.Decorations.Where(d => d.Tier <= tier))
            who.craftingRecipes.TryAdd(d.Id, 0);
    }

    // ---- The cauldron in the world ----

    public static bool IsCauldron(Furniture f) => f.ItemId == WitchDecor.Cauldron.Id;

    public static CauldronState StateOf(Furniture f) =>
        CauldronState.Decode(f.modData.TryGetValue(CauldronState.ModDataKey, out string? s) ? s : null);

    public static void SetState(Furniture f, CauldronState s)
    {
        if (s == CauldronState.Empty || s.Encode() == CauldronState.Empty.Encode())
            f.modData.Remove(CauldronState.ModDataKey);
        else
            f.modData[CauldronState.ModDataKey] = s.Encode();
    }

    /// <summary>The decorations that count for a cauldron: in the same room, within <see cref="WitchDecor.PowerRadius"/> tiles.</summary>
    public static List<Furniture> CountedDecor(GameLocation location, Furniture cauldron)
    {
        var center = cauldron.TileLocation + new Vector2(1, 0);
        return location.furniture.Where(f => f != cauldron && WitchDecor.ById(f.ItemId) is { Tier: > 0 }
            && Vector2.Distance(f.TileLocation, center) <= WitchDecor.PowerRadius).ToList();
    }

    public static int PowerOf(GameLocation location, Furniture cauldron) =>
        WitchDecor.Power(CountedDecor(location, cauldron).Select(f => f.ItemId));

    /// <summary>A watering can with water or a milk in hand fills the base; anything else opens the cauldron.</summary>
    private static bool Before_FurnitureAction(Furniture __instance, Farmer who, bool justCheckingForActivity, ref bool __result)
    {
        try
        {
            if (!IsCauldron(__instance))
                return true;
            __result = true;
            if (justCheckingForActivity)
                return false;
            var state = StateOf(__instance);
            if (state.PhaseAt(Now) is CauldronPhase.Empty or CauldronPhase.Filling && state.Base == BrewBase.None)
            {
                if (who.CurrentTool is WateringCan can && can.WaterLeft > 0)
                {
                    can.WaterLeft = Math.Max(0, can.WaterLeft - 4);
                    SetState(__instance, state.WithBase(BrewBase.Water));
                    who.currentLocation.playSound("slosh");
                    return false;
                }
                if (Brewing.BaseOf(who.ActiveObject?.QualifiedItemId) == BrewBase.Milk)
                {
                    who.reduceActiveItemByOne();
                    SetState(__instance, state.WithBase(BrewBase.Milk));
                    who.currentLocation.playSound("slosh");
                    return false;
                }
            }
            Game1.activeClickableMenu = new CauldronMenu(__instance, who.currentLocation);
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Cauldron action failed: " + ex, LogLevel.Error);
            return true;
        }
    }

    /// <summary>Starts a brew if the pot holds a known recipe and the room has the power. Returns the reason key if not ("").</summary>
    public static string StartBrew(Furniture cauldron, GameLocation location, Farmer who)
    {
        var state = StateOf(cauldron);
        string why = Brewing.WhyNot(state, PowerOf(location, cauldron), r => Knows(who, r));
        if (why != "")
            return why;
        var recipe = Brewing.ForMain(state.Main)!;
        SetState(cauldron, state.Start(recipe, Now));
        location.playSound("bubbles");
        return "";
    }

    /// <summary>Fills as many bottles as there are empty vials in the backpack; returns how many.</summary>
    public static int Bottle(Furniture cauldron, GameLocation location, Farmer who)
    {
        var state = StateOf(cauldron);
        if (state.PhaseAt(Now) != CauldronPhase.Ready || state.Recipe is not { } recipe)
            return 0;
        int bottled = 0;
        while (state.Doses > 0 && who.Items.ContainsId(WitchItems.EmptyVial.QualifiedId))
        {
            var brew = ItemRegistry.Create<SObject>(recipe.Output.QualifiedId);
            brew.Quality = state.Potency;
            if (!who.couldInventoryAcceptThisItem(brew))
                break;
            who.Items.ReduceId(WitchItems.EmptyVial.QualifiedId, 1);
            who.addItemToInventory(brew);
            state = state.Bottle();
            bottled++;
            if (state == CauldronState.Empty || state.Doses <= 0)
                break;
        }
        if (bottled > 0)
        {
            SetState(cauldron, state.Doses > 0 && state.Brewing != null ? state : CauldronState.Empty);
            who.modData[BrewsMadeKey] = (BrewsMade(who) + bottled).ToString();
            who.mailReceived.Add(Grimoire.Brewed(recipe));
            who.mailReceived.Add(Ids.Flag("FirstBrew"));
            GrimoireBook.Refresh(who);
            LearnRecipes(who);
            location.playSound("bubbles");
            var fx = new TemporaryAnimatedSprite(Ids.Texture("cauldron-bottle"), new Rectangle(0, 0, 32, 32), 120f, 6, 0, DrawPosition(cauldron),
                false, false, LayerOf(cauldron) + 0.0002f, 0f, Color.White, 4f, 0f, 0f, 0f);
            location.temporarySprites.Add(fx);
        }
        return bottled;
    }

    /// <summary>Tips the pot out (before it's bottled): the ingredients are lost.</summary>
    public static void EmptyPot(Furniture cauldron, GameLocation location)
    {
        SetState(cauldron, CauldronState.Empty);
        location.playSound("dropItemInWater");
    }

    // ---- Drawing ----

    private static float LayerOf(Furniture f) => (f.boundingBox.Value.Bottom - 8) / 10000f;

    /// <summary>The sprite's top-left in world pixels, as the game works it out (the sprite stands on its bounding box).</summary>
    public static Vector2 DrawPosition(Furniture f)
    {
        var box = f.boundingBox.Value;
        return new Vector2(box.X, box.Y - (f.sourceRect.Height * 4 - box.Height));
    }

    private static double Ms => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;

    /// <summary>Draws the cauldron (by state) and the animated decorations; other furniture draws as usual.</summary>
    private static bool Before_FurnitureDraw(Furniture __instance, SpriteBatch spriteBatch, float alpha)
    {
        try
        {
            if (!Furniture.isDrawingLocationFurniture || __instance.isTemporarilyInvisible || WitchDecor.ById(__instance.ItemId) is not { } piece)
                return true;
            var pos = Game1.GlobalToLocal(Game1.viewport, DrawPosition(__instance) + (__instance.shakeTimer > 0 ? new Vector2(Game1.random.Next(-1, 2), 0) : Vector2.Zero));
            float layer = piece.Mount == Mount.Rug ? 2E-09f + __instance.TileLocation.Y / 100000f
                : piece.Mount == Mount.Wall ? (__instance.boundingBox.Value.Bottom - 48) / 10000f : LayerOf(__instance);
            if (IsCauldron(__instance))
                DrawCauldron(spriteBatch, __instance, pos, layer, alpha);
            else
            {
                int frame = piece.FrameAt(Ms, (int)(__instance.TileLocation.X * 7 + __instance.TileLocation.Y * 13));
                spriteBatch.Draw(Game1.content.Load<Texture2D>(Ids.Texture(piece.Sheet)), pos, new Rectangle(frame * piece.Width, 0, piece.Width, piece.Height),
                    Color.White * alpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, layer);
                if (AuraOn(__instance))
                {
                    int af = (int)(Ms / 120 % 6);
                    var center = pos + new Vector2(piece.Width * 2, piece.Height * 2);
                    spriteBatch.Draw(Game1.content.Load<Texture2D>(Ids.Texture("power-aura")), center, new Rectangle(af * 16, 0, 16, 16),
                        new Color(255, 200, 110) * 0.5f * alpha, 0f, new Vector2(8, 8), 4f, SpriteEffects.None, layer + 0.0001f);
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't draw witch furniture: " + ex, LogLevel.Error);
            return true;
        }
    }

    /// <summary>Decorations glow faintly while a cauldron they power is brewing.</summary>
    private static readonly Dictionary<Furniture, double> auraUntil = new();
    private static bool AuraOn(Furniture f) => auraUntil.TryGetValue(f, out double until) && until > Ms;

    private static void DrawCauldron(SpriteBatch b, Furniture f, Vector2 pos, float layer, float alpha)
    {
        var state = StateOf(f);
        var phase = state.PhaseAt(Now);
        var pot = Game1.content.Load<Texture2D>(Ids.Texture("witchs-cauldron"));
        var (r, g, bl) = state.Tint;
        var tint = new Color(r, g, bl) * alpha;
        int potFrame, brewFrame = -1;
        switch (phase)
        {
            case CauldronPhase.Brewing:
                int i = (int)(Ms / 110 % 6);
                potFrame = 5 + i;
                brewFrame = i;
                var fire = Game1.content.Load<Texture2D>(Ids.Texture("cauldron-fire"));
                b.Draw(fire, pos + new Vector2(0, 64), new Rectangle((int)(Ms / 120 % 4) * 32, 0, 32, 16), Color.White * alpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, layer - 0.00001f);
                MarkAura(f);
                break;
            case CauldronPhase.Ready:
                potFrame = 11 + (int)(Ms / 160 % 4);
                brewFrame = 0;
                break;
            case CauldronPhase.Filling:
                potFrame = 1 + (int)(Ms / 200 % 4);
                brewFrame = state.Base == BrewBase.None ? -1 : 0;
                break;
            default:
                potFrame = 0;
                break;
        }
        b.Draw(pot, pos, new Rectangle(potFrame * 32, 0, 32, 32), Color.White * alpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, layer);
        if (brewFrame >= 0)
            b.Draw(Game1.content.Load<Texture2D>(Ids.Texture("cauldron-brew")), pos, new Rectangle(brewFrame * 32, 0, 32, 32), tint, 0f, Vector2.Zero, 4f, SpriteEffects.None, layer + 0.00001f);
    }

    private static void MarkAura(Furniture cauldron)
    {
        var location = cauldron.Location ?? Game1.currentLocation;
        if (location == null || Game1.ticks % 30 != 0)
            return;
        foreach (var d in CountedDecor(location, cauldron))
            auraUntil[d] = Ms + 1000;
    }

    // ---- Drinking ----

    private static void Before_DoneEating(Farmer __instance)
    {
        try
        {
            if (!__instance.IsLocalPlayer || __instance.itemToEat is not SObject drink || WitchItems.ById(drink.ItemId) is not { Kind: WitchItems.Brew } item)
                return;
            Drink(__instance, item, drink.Quality);
        }
        catch (Exception ex)
        {
            monitor.Log("Couldn't apply a brew: " + ex, LogLevel.Error);
        }
    }

    /// <summary>What a brew does when drunk. Potency is the bottle's quality (0-2).</summary>
    public static void Drink(Farmer who, WitchItem item, int potency)
    {
        if (item == WitchItems.WerewolfDraught)
        {
            Werewolf.Transform(who, animate: true);
            Story.Episode6.AfterDraught(who);
            Story.Bitten.AfterDraught(who);
            return;
        }
        if (Brewing.FormFor(item) is { } small)
        {
            Forms.SmallForms.Transform(who, small, potency);
            return;
        }
        if (item == WitchItems.WolfsbaneDraught)
        {
            bool reverted = Werewolf.Revert(who, animate: true);
            bool cured = Story.Bitten.Cure(who);
            if (!reverted && !cured)
                Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("brew.wolfsbane-nothing")));
            return;
        }
        if (BrewEffects.For(item.Name, potency) is { } effect)
            ApplyBuff(who, effect, potency);
    }

    public static void ApplyBuff(Farmer who, BuffEffect effect, int potency)
    {
        var effects = new BuffEffects();
        effects.Speed.Value = effect.Speed;
        effects.LuckLevel.Value = effect.Luck;
        effects.Defense.Value = effect.Defense;
        effects.MagneticRadius.Value = effect.MagneticRadius;
        who.applyBuff(new Buff(effect.BuffId, Core.BuildInfo.ModName, T($"item.{effect.Brew}.name"), BrewEffects.DurationMs(potency),
            Game1.content.Load<Texture2D>(Ids.Texture("buff-icons")), effect.BuffIconIndex, effects, isDebuff: effect.Speed < 0,
            displayName: T($"item.{effect.Brew}.name"), description: T($"item.{effect.Brew}.text")));
        if (effect.NightVision)
            who.modData[NightVisionKey] = potency.ToString();
    }

    private const string NightVisionKey = Core.BuildInfo.UniqueId + "/OwlsEye";

    /// <summary>Owl's Eye: a soft light around the player while the buff lasts.</summary>
    private static void NightVision()
    {
        if (!Context.IsWorldReady || Game1.currentLightSources == null)
            return;
        var who = Game1.player;
        bool on = who.buffs.IsApplied(Ids.Of("Buff_OwlsEye"));
        if (!on)
        {
            if (Game1.currentLightSources.Remove(NightVisionLightId))
                who.modData.Remove(NightVisionKey);
            return;
        }
        int potency = who.modData.TryGetValue(NightVisionKey, out string? p) && int.TryParse(p, out int x) ? x : 0;
        var at = who.getStandingPosition();
        if (Game1.currentLightSources.TryGetValue(NightVisionLightId, out var light))
            light.position.Value = at;
        else
            Game1.currentLightSources.Add(NightVisionLightId, new LightSource(NightVisionLightId, LightSource.lantern, at, BrewEffects.NightVisionRadius(potency), new Color(0, 30, 90), LightSource.LightContext.None, who.UniqueMultiplayerID));
    }

    // ---- Wolf fur ----

    /// <summary>Chance each 10 game minutes as a wolf to shed a tuft: about 4-5 a full wolf day, enough to keep brewing.</summary>
    public const double ShedChance = 0.04;

    /// <summary>A werewolf sheds a tuft of fur now and then (about once every few game hours), with a little shake.</summary>
    internal static bool ShedFur(bool force = false)
    {
        var who = Game1.player;
        if (!Context.IsWorldReady || !Werewolf.IsWerewolf(who) || who.currentLocation == null || Game1.eventUp || (!force && Game1.random.NextDouble() > ShedChance))
            return false;
        Game1.createItemDebris(ItemRegistry.Create(WitchItems.WolfFur.QualifiedId), who.getStandingPosition(), who.FacingDirection, who.currentLocation);
        who.currentLocation.playSound("leafrustle");
        return true;
    }
}
