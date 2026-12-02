using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Forms;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewAlchemy.Forms;

/// <summary>
/// The werewolf's abilities (docs/werewolf-design.md) for the local player: claw swipe and pounce on the use tool button,
/// dig and sniff on the action button, howl on its own key, lope, night eyes, and villagers who jump when a werewolf comes
/// close. Hits go through the game's own code (damageMonster, the objects' and grass's tool actions), so drops, skills and
/// quests work as with a sword.
/// </summary>
internal sealed class WerewolfAbilities
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly ModConfig config;

    private SButton? toolButton;
    private double toolDownAt;
    private SButton? actionButton;
    private double actionDownAt = -1;

    private double swipeStart = -1;
    private int swipeHitsDone;

    private double leapStart = -1;
    private Vector2 leapFrom, leapDir;
    private float leapMoved;
    private bool leapLanded;

    private double digStart = -1;
    private Vector2 digTile;

    private double pounceReadyAt, howlReadyAt, regenAt;
    private bool moonfang;
    private readonly Dictionary<string, double> villagerReactedAt = new();
    private int ticks;

    public const string NightEyesLightId = "afterian.StardewAlchemy_NightEyes";

    /// <summary>For play tests: what the last sniff marked and the last swipe and pounce did.</summary>
    public List<Vector2> LastSniffed { get; } = new();
    public int SwipeHits { get; private set; }
    public bool LastSwipeHitMonster { get; private set; }
    public Vector2 LastLeapFrom { get; private set; }
    public Vector2 LastLeapTo { get; private set; }
    public double LastHowlAt { get; private set; } = -1;

    public static WerewolfAbilities Instance { get; private set; } = null!;

    public WerewolfAbilities(IModHelper helper, IMonitor monitor, ModConfig config)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.config = config;
        Instance = this;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Input.ButtonReleased += OnButtonReleased;
        helper.Events.GameLoop.UpdateTicked += (_, _) => OnUpdateTicked();
    }

    private static Farmer Player => Game1.player;
    private static double Now => WolfActor.Now;
    private static WolfActor Actor => WolfActors.For(Player);
    private static int Level => WolfLevels.Of(Player);

    /// <summary>For play tests: whether the last pounce was a Moonfang, and the health the last kills healed.</summary>
    public bool LastPounceMoonfang { get; private set; }
    public int KillHealed { get; private set; }

    /// <summary>The player can act: a werewolf, free to move, not mid-change or mid-ability.</summary>
    private static bool CanAct => Context.IsWorldReady && Werewolf.IsWerewolf(Player) && Context.IsPlayerFree && !Werewolf.Changing && !Player.isRidingHorse();

    // ---- Input (also reached by Mod Master's IPlayTest.Press through AddInputHandler) ----

    internal void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Werewolf.IsWerewolf(Player))
            return;
        if (config.HowlKey.Keybinds.Any(k => k.Buttons.Length == 1 && k.Buttons[0] == e.Button) && CanAct)
        {
            helper.Input.Suppress(e.Button);
            Howl();
            return;
        }
        if (e.Button.IsUseToolButton() && Context.IsPlayerFree && !OverOnScreenMenu(e))
        {
            helper.Input.Suppress(e.Button);
            if (CanAct && !Actor.Busy)
            {
                toolButton = e.Button;
                toolDownAt = Now;
            }
            return;
        }
        if (e.Button.IsActionButton() && CanAct)
        {
            if (Actor.Busy)
            {
                helper.Input.Suppress(e.Button);
                return;
            }
            if (DigSpotNear(e.Cursor.GrabTile) is { } spot)
            {
                helper.Input.Suppress(e.Button);
                Dig(spot);
                return;
            }
            actionButton = e.Button;
            actionDownAt = Now;
        }
    }

    internal void OnButtonReleased(object? sender, ButtonReleasedEventArgs e)
    {
        if (toolButton == e.Button)
        {
            toolButton = null;
            if (Actor.Action == WerewolfActions.PounceCharge)
                Leap(moonfang: WolfLevel.Has(Level, WolfLevel.Moonfang) && Now - toolDownAt >= WolfLevel.MoonfangHoldMs);
            else if (CanAct && !Actor.Busy)
                Swipe();
        }
        if (actionButton == e.Button)
        {
            actionButton = null;
            actionDownAt = -1;
        }
    }

    private static bool OverOnScreenMenu(ButtonPressedEventArgs e)
    {
        if (!e.Button.ToString().StartsWith("Mouse"))
            return false;
        var at = e.Cursor.GetScaledScreenPixels();
        return Game1.onScreenMenus.Any(m => m.isWithinBounds((int)at.X, (int)at.Y));
    }

    // ---- Each tick ----

    private void OnUpdateTicked()
    {
        if (!Context.IsWorldReady)
            return;
        Werewolf.Tick();
        WolfActors.UpdateAll();
        var who = Player;
        if (!Werewolf.IsWerewolf(who))
        {
            Clear();
            Game1.currentLightSources?.Remove(NightEyesLightId);
            return;
        }
        ticks++;
        double now = Now;

        if (toolButton != null && Actor.Action != WerewolfActions.PounceCharge && now - toolDownAt >= WerewolfRules.PounceHoldMs && CanAct && !Actor.Busy
            && now >= pounceReadyAt && who.Stamina >= WerewolfRules.PounceEnergy)
            StartCharge();
        if (Actor.Action == WerewolfActions.PounceCharge)
        {
            who.freezePause = 100;
            if (Game1.activeClickableMenu != null || Game1.eventUp)
                Actor.Start(who, null);
        }

        if (actionButton != null && actionDownAt >= 0 && now - actionDownAt >= WerewolfRules.SniffHoldMs)
        {
            actionDownAt = -1;
            if (CanAct && !Actor.Busy && Game1.activeClickableMenu == null)
                Sniff();
        }

        if (swipeStart >= 0)
            TickSwipe(now);
        if (leapStart >= 0)
            TickLeap(now);
        if (digStart >= 0 && now - digStart >= WerewolfSets.Dig.DurationMs)
            FinishDig();

        Werewolf.SetLoping(who, FormAnimator.IsLoping(Actor.Pose(who)));
        Regen(who, now);
        NightEyesLight(who);
        if (ticks % 10 == 0)
            VillagersNotice(who);
        if (!Actor.Busy && now - Actor.StillSince >= WerewolfRules.FidgetAfterMs && Context.IsPlayerFree)
        {
            Actor.Start(who, WerewolfActions.Fidget(Game1.random.Next(3)));
            Actor.StillSince = now;
        }
    }

    private void Clear()
    {
        toolButton = null;
        actionButton = null;
        actionDownAt = swipeStart = leapStart = digStart = -1;
        Werewolf.SetLoping(Player, false);
    }

    // ---- Claw swipe ----

    /// <summary>Two quick claw hits on the tile in front (hits land on frames 3 and 7).</summary>
    public bool Swipe()
    {
        if (!CanAct || Actor.Busy)
            return false;
        var who = Player;
        Actor.Start(who, WerewolfActions.Swipe);
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Swipe"));
        who.freezePause = WerewolfSets.Swipe.DurationMs;
        who.currentLocation.playSound("daggerswipe");
        swipeStart = Now;
        swipeHitsDone = 0;
        return true;
    }

    private void TickSwipe(double now)
    {
        var times = WerewolfSets.SwipeHitTimes().ToArray();
        while (swipeHitsDone < times.Length && now - swipeStart >= times[swipeHitsDone])
        {
            swipeHitsDone++;
            // Underground (the Mines and the Volcano) the claws hit harder: twice at wolf level 0, 1.25x at level 10.
            bool underground = WerewolfRenderer.IsUnderground(Player);
            if (underground)
                Player.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Wolfman"));
            Hit(Front(Player), WolfLevel.SwipeDamage(Level, underground), slash: true);
        }
        if (swipeHitsDone >= times.Length)
            swipeStart = -1;
    }

    private static Vector2 Front(Farmer who) => Utility.getTranslatedVector2(who.Tile, who.FacingDirection, 1);

    /// <summary>
    /// One hit on a tile (or the square <paramref name="radius"/> tiles around it): monsters (free), then weeds, grass,
    /// twigs and small stones (energy). Rings and buffs boost the claws the way they boost a sword (attack, crit chance and
    /// power); the crit itself comes from the wolf's level. Blood Frenzy heals for each kill. A swipe's two hits don't
    /// make the monster invincible (both land, 240 ms apart); the pounce's overlapping tiles do (one hit a pounce).
    /// </summary>
    private void Hit(Vector2 tile, (int Min, int Max) damage, bool slash, int radius = 0)
    {
        var who = Player;
        var location = who.currentLocation;
        int size = 96 + radius * 128;
        var area = new Rectangle(((int)tile.X - radius) * 64 - 16, ((int)tile.Y - radius) * 64 - 16, size, size);
        var (critChance, critPower) = WolfLevel.Crit(Level);
        float attack = 1f + who.buffs.AttackMultiplier;
        uint killsBefore = Game1.stats.MonstersKilled;
        bool monster = location.damageMonster(area, (int)(damage.Min * attack), (int)(damage.Max * attack), false, 1f, 0,
            critChance * (1f + who.buffs.CriticalChanceMultiplier), critPower * (1f + who.buffs.CriticalPowerMultiplier), triggerMonsterInvincibleTimer: !slash, who);
        int kills = (int)(Game1.stats.MonstersKilled - killsBefore);
        if (kills > 0 && WolfLevel.KillHeal(Level) is > 0 and int heal && who.health < who.maxHealth)
        {
            int healed = Math.Min(who.maxHealth - who.health, heal * kills);
            who.health += healed;
            KillHealed += healed;
            location.debris.Add(new Debris(healed, who.getStandingPosition(), Color.Lime, 1f, who));
        }
        bool thing = false;
        for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
                thing |= BreakAt(location, tile + new Vector2(dx, dy), who);
        if (thing && !monster)
            who.Stamina -= WerewolfRules.SwipeEnergyOnObjects;
        SwipeHits++;
        LastSwipeHitMonster |= monster;
        if (slash)
        {
            var fx = WerewolfEffect.SwipeSlash;
            var at = tile * 64f + new Vector2(32, 32) - new Vector2(fx.CellWidth, fx.CellHeight) * 2f;
            var row = WerewolfSheet.RowFor(who.FacingDirection);
            Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(fx.Asset, new Rectangle(0, row * fx.CellHeight, fx.CellWidth, fx.CellHeight),
                fx.FrameMs, fx.Frames, 0, at, false, false, WerewolfRenderer.Layer(who) + 0.002f, 0f, Color.White, 4f, 0f, 0f, 0f));
        }
    }

    private static MeleeWeapon? claws;
    private static Axe? axe;

    /// <summary>Breaks what a claw can on a tile, the way a sword (weeds, grass) or axe (twigs) would; stones crack a little each hit.</summary>
    internal static bool BreakAt(GameLocation location, Vector2 tile, Farmer who)
    {
        claws ??= new MeleeWeapon("0");
        claws.lastUser = who;
        axe ??= new Axe();
        axe.lastUser = who;
        bool any = false;
        if (location.terrainFeatures.TryGetValue(tile, out var feature) && feature is Grass)
        {
            any = true;
            if (feature.performToolAction(claws, 0, tile))
                location.terrainFeatures.Remove(tile);
        }
        if (location.objects.TryGetValue(tile, out var obj))
        {
            if (obj.IsWeeds())
            {
                any = true;
                if (obj.performToolAction(claws))
                {
                    obj.performRemoveAction();
                    location.objects.Remove(tile);
                }
            }
            else if (obj.IsTwig())
            {
                any = true;
                if (obj.performToolAction(axe))
                {
                    obj.performRemoveAction();
                    location.objects.Remove(tile);
                }
            }
            else if (obj.IsBreakableStone())
            {
                any = true;
                obj.MinutesUntilReady -= 1;
                obj.shakeTimer = 200;
                location.playSound("hammer", tile);
                if (obj.MinutesUntilReady <= 0)
                {
                    Game1.createRadialDebris(location, 14, (int)tile.X, (int)tile.Y, Game1.random.Next(2, 5), resource: false);
                    location.OnStoneDestroyed(obj.ItemId, (int)tile.X, (int)tile.Y, who);
                    obj.performRemoveAction();
                    location.objects.Remove(tile);
                    location.playSound("stoneCrack", tile);
                    Game1.stats.RocksCrushed++;
                }
            }
        }
        return any;
    }

    // ---- Pounce ----

    private void StartCharge()
    {
        Actor.Start(Player, WerewolfActions.PounceCharge);
        Player.currentLocation.playSound("breathin");
    }

    /// <summary>For play tests: charge and leap in one go (as if the button were held, then let go).</summary>
    public bool Pounce(bool moonfang = false)
    {
        if (!CanAct || Actor.Busy || Now < pounceReadyAt || Player.Stamina < WerewolfRules.PounceEnergy)
            return false;
        StartCharge();
        Leap(moonfang && WolfLevel.Has(Level, WolfLevel.Moonfang));
        return true;
    }

    private void Leap(bool moonfang)
    {
        this.moonfang = moonfang;
        LastPounceMoonfang = moonfang;
        var who = Player;
        Actor.Start(who, WerewolfActions.PounceLeap);
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Pounce"));
        who.Stamina -= WerewolfRules.PounceEnergy;
        who.freezePause = WerewolfSets.PounceLeap.DurationMs;
        who.currentLocation.playSound("dwop");
        leapStart = Now;
        leapFrom = who.Position;
        leapDir = Utility.getTranslatedVector2(Vector2.Zero, who.FacingDirection, 1);
        leapMoved = 0;
        leapLanded = false;
        LastLeapFrom = who.Tile;
        pounceReadyAt = Now + WerewolfSets.PounceLeap.DurationMs + WolfLevel.PounceCooldownMs(Level);
    }

    private void TickLeap(double now)
    {
        var who = Player;
        var location = who.currentLocation;
        float target = (float)Math.Min(1, (now - leapStart) / WerewolfSets.LeapMs) * WerewolfRules.PounceTiles * 64;
        while (!leapLanded && leapMoved < target)
        {
            float step = Math.Min(4, target - leapMoved);
            var next = leapFrom + leapDir * (leapMoved + step);
            var box = who.GetBoundingBox();
            box.Offset((int)(next.X - who.Position.X), (int)(next.Y - who.Position.Y));
            var center = new Point(box.Center.X / 64, box.Center.Y / 64);
            if (location.isCollidingPosition(box, Game1.viewport, true, 0, false, who) || location.isWaterTile(center.X, center.Y))
            {
                Land();
                break;
            }
            leapMoved += step;
            who.Position = next;
        }
        if (!leapLanded && now - leapStart >= WerewolfSets.LeapMs)
            Land();
        if (now - leapStart >= WerewolfSets.PounceLeap.DurationMs)
            leapStart = -1;
    }

    private void Land()
    {
        if (leapLanded)
            return;
        leapLanded = true;
        var who = Player;
        var location = who.currentLocation;
        LastLeapTo = who.Tile;
        location.playSound("thudStep");
        bool underground = WerewolfRenderer.IsUnderground(who);
        var fx = WerewolfEffect.PounceLand;
        if (moonfang)
        {
            // Moonfang (wolf level 10): a shockwave over the 5x5 tiles around the landing, and what's left is stunned.
            who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Moonfang"));
            Hit(who.Tile, WolfLevel.MoonfangDamage(Level, underground), slash: false, radius: WolfLevel.MoonfangRadiusTiles);
            foreach (var m in location.characters.OfType<Monster>())
                if (Vector2.Distance(m.Tile, who.Tile) <= WolfLevel.MoonfangRadiusTiles + 0.5f)
                    m.stunTime.Value = Math.Max(m.stunTime.Value, WolfLevel.MoonfangStunMs);
            location.playSound("thunder_small");
            Game1.screenGlowOnce(new Color(120, 160, 255), false, 0.005f, 0.3f);
            var ring = WerewolfEffect.HowlRing;
            float scale = (WolfLevel.MoonfangRadiusTiles * 2 + 1) * 64f / ring.CellWidth;
            var feet = WerewolfRenderer.FeetInWorld(who);
            Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(ring.Asset, new Rectangle(0, 0, ring.CellWidth, ring.CellHeight), ring.FrameMs, ring.Frames, 0,
                feet - new Vector2(ring.CellWidth, ring.CellHeight) * scale / 2f, false, false, 0.0001f, 0f, new Color(190, 210, 255), scale, 0f, 0f, 0f));
        }
        else if (WolfLevel.PounceRadiusTiles(Level) is > 0 and int radius)
            Hit(who.Tile, WolfLevel.PounceDamage(Level, underground), slash: false, radius: radius);
        else
        {
            Hit(who.Tile, WolfLevel.PounceDamage(Level, underground), slash: false);
            Hit(Front(who), WolfLevel.PounceDamage(Level, underground), slash: false);
        }
        moonfang = false;
        var at = WerewolfRenderer.FeetInWorld(who) - new Vector2(fx.CellWidth * 2f, fx.CellHeight * 4f - 8);
        Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(fx.Asset, new Rectangle(0, 0, fx.CellWidth, fx.CellHeight),
            fx.FrameMs, fx.Frames, 0, at, false, false, WerewolfRenderer.Layer(who) - 0.0005f, 0f, Color.White, 4f, 0f, 0f, 0f));
    }

    // ---- Dig ----

    /// <summary>An artifact or seed spot the player can dig: at the cursor if it's next to the player, else in front.</summary>
    private static Vector2? DigSpotNear(Vector2 cursorTile)
    {
        var who = Player;
        foreach (var tile in new[] { cursorTile, who.GetGrabTile() })
            if (Math.Abs(tile.X - who.Tile.X) <= 1 && Math.Abs(tile.Y - who.Tile.Y) <= 1 && IsDigSpot(who.currentLocation, tile))
                return tile;
        return null;
    }

    internal static bool IsDigSpot(GameLocation location, Vector2 tile) =>
        location.objects.TryGetValue(tile, out var obj) && (obj.QualifiedItemId == "(O)590" || obj.QualifiedItemId == "(O)SeedSpot");

    /// <summary>Digs up an artifact or seed spot with the paws (no hoe), as the hoe would.</summary>
    public bool Dig(Vector2 tile)
    {
        var who = Player;
        if (!CanAct || Actor.Busy || !IsDigSpot(who.currentLocation, tile))
            return false;
        who.faceGeneralDirection(tile * 64f + new Vector2(32, 32), 0, false, false);
        Actor.Start(who, WerewolfActions.Dig);
        who.freezePause = WerewolfSets.Dig.DurationMs;
        digStart = Now;
        digTile = tile;
        var fx = WerewolfEffect.DigDirt;
        Game1.Multiplayer.broadcastSprites(who.currentLocation, new TemporaryAnimatedSprite(fx.Asset, new Rectangle(0, 0, fx.CellWidth, fx.CellHeight),
            fx.FrameMs, fx.Frames, 1, tile * 64f, false, false, tile.Y * 64 / 10000f + 0.0001f, 0f, Color.White, 4f, 0f, 0f, 0f));
        who.currentLocation.playSound("dirtyHit");
        return true;
    }

    private static Hoe? hoe;

    private void FinishDig()
    {
        digStart = -1;
        var who = Player;
        var location = who.currentLocation;
        if (!location.objects.TryGetValue(digTile, out var obj) || !IsDigSpot(location, digTile))
            return;
        hoe ??= new Hoe();
        hoe.lastUser = who;
        who.Stamina -= WerewolfRules.DigEnergy;
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Dig"));
        obj.performToolAction(hoe);
    }

    // ---- Sniff ----

    /// <summary>Marks buried and hidden things within 8 tiles for 10 seconds: artifact and seed spots, and forage.</summary>
    public int Sniff()
    {
        var who = Player;
        if (!CanAct || Actor.Busy)
            return -1;
        Actor.Start(who, WerewolfActions.Sniff);
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Sniff"));
        who.freezePause = WerewolfActions.SniffMs;
        who.currentLocation.playSound("breathin");
        LastSniffed.Clear();
        var location = who.currentLocation;
        var fx = WerewolfEffect.SniffMarker;
        foreach (var (tile, obj) in location.objects.Pairs)
        {
            if (Vector2.Distance(tile, who.Tile) > WolfLevel.SniffRadiusTiles(Level))
                continue;
            if (!(IsDigSpot(location, tile) || obj.IsSpawnedObject))
                continue;
            LastSniffed.Add(tile);
            location.temporarySprites.Add(new TemporaryAnimatedSprite(fx.Asset, new Rectangle(0, 0, fx.CellWidth, fx.CellHeight), fx.FrameMs, fx.Frames,
                WerewolfRules.SniffMarkMs / fx.DurationMs, tile * 64f + new Vector2(0, -72), false, false, 1f, 0f, Color.White, 4f, 0f, 0f, 0f));
        }
        monitor.Log($"Sniff found {LastSniffed.Count} things.", LogLevel.Trace);
        return LastSniffed.Count;
    }

    // ---- Howl ----

    /// <summary>Stuns monsters within 5 tiles for 2 seconds; villagers nearby jump. 10 second cooldown.</summary>
    public bool Howl()
    {
        var who = Player;
        if (!CanAct || Actor.Busy)
            return false;
        if (Now < howlReadyAt)
        {
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(helper.Translation.Get("wolf.howl-wait")));
            return false;
        }
        var howl = WolfLevel.Howl(Level);
        howlReadyAt = Now + howl.CooldownMs;
        LastHowlAt = Now;
        Actor.Start(who, WerewolfActions.Howl);
        who.mailReceived.Add(Core.Witchcraft.Grimoire.Used("Howl"));
        who.freezePause = WerewolfSets.Howl.DurationMs;
        var location = who.currentLocation;
        DelayedAction.playSoundAfterDelay("dog_bark", 360, location);
        float radius = howl.RadiusTiles * 64f;
        var feet = WerewolfRenderer.FeetInWorld(who);
        foreach (var c in location.characters.ToList())
        {
            if (Vector2.Distance(c.StandingPixel.ToVector2(), feet) > radius)
                continue;
            if (c is Monster m)
            {
                m.stunTime.Value = howl.StunMs;
                m.Halt();
            }
            else if (c is NPC npc && npc.IsVillager)
                React(npc, force: true);
        }
        var fx = WerewolfEffect.HowlRing;
        float scale = radius * 2 / fx.CellWidth;
        Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(fx.Asset, new Rectangle(0, 0, fx.CellWidth, fx.CellHeight), fx.FrameMs, fx.Frames, 0,
            feet - new Vector2(fx.CellWidth, fx.CellHeight) * scale / 2f, false, false, 0.0001f, 0f, Color.White, scale, 0f, 0f, 0f));
        return true;
    }

    // ---- Moon Blood ----

    /// <summary>Moon Blood (wolf level 5): one health back every two seconds while a wolf.</summary>
    private void Regen(Farmer who, double now)
    {
        int every = WolfLevel.RegenEveryMs(Level);
        if (every <= 0 || who.health >= who.maxHealth || who.health <= 0)
        {
            regenAt = now + every;
            return;
        }
        if (now < regenAt)
            return;
        regenAt = now + every;
        who.health = Math.Min(who.maxHealth, who.health + 1);
    }

    // ---- Night eyes ----

    private static void NightEyesLight(Farmer who)
    {
        if (Game1.currentLightSources == null)
            return;
        if (!WerewolfRenderer.NightEyesOn(who) || who.currentLocation != Game1.currentLocation)
        {
            Game1.currentLightSources.Remove(NightEyesLightId);
            return;
        }
        var at = WerewolfRenderer.FeetInWorld(who) + new Vector2(0, -48);
        if (Game1.currentLightSources.TryGetValue(NightEyesLightId, out var light))
            light.position.Value = at;
        else
            Game1.currentLightSources.Add(NightEyesLightId, new LightSource(NightEyesLightId, LightSource.lantern, at, 2f, new Color(0, 40, 120), LightSource.LightContext.None, who.UniqueMultiplayerID));
    }

    // ---- Villagers ----

    private void VillagersNotice(Farmer who)
    {
        if (Game1.eventUp || who.currentLocation == null)
            return;
        var feet = WerewolfRenderer.FeetInWorld(who);
        foreach (var npc in who.currentLocation.characters)
            if (npc.IsVillager && Vector2.Distance(npc.StandingPixel.ToVector2(), feet) <= WerewolfRules.VillagerReactDistance)
                React(npc, force: false);
    }

    /// <summary>A surprised villager: "!" and a little jump. Nothing else changes (no friendship, no talk).</summary>
    public bool React(NPC npc, bool force)
    {
        double now = Now;
        if (!force && villagerReactedAt.TryGetValue(npc.Name, out double at) && now - at < WerewolfRules.VillagerReactCooldownMs)
            return false;
        villagerReactedAt[npc.Name] = now;
        npc.doEmote(16);
        npc.jump();
        npc.faceGeneralDirection(Player.getStandingPosition(), 0, false, false);
        return true;
    }
}
