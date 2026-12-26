using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Mods;
using StardewValley.Monsters;
using StardewValley.Projectiles;
using W = StardewAlchemy.Core.Story.HollowWolf;

namespace StardewAlchemy.Story;

/// <summary>
/// The Hollow Wolf fight (docs/story/05, scene 5.5), built inside Alchemy on Stardew Baddies' world-boss rules but with
/// none of its code: a tagged vanilla monster that our controller moves and draws (so saves and co-op stay safe),
/// telegraphed attacks with marked zones, moonlight shafts (half damage in the dark), three acts, poise and silver
/// shot, two breakable parts, shadow-wolf adds, a lure, and Abigail fighting beside you.
/// </summary>
internal static class HollowWolfFight
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;
    private static ModConfig config = null!;

    public const string TagKey = Core.BuildInfo.UniqueId + "/Boss";
    private const string AddTag = "add";

    public enum Phase { Off, Idle, Windup, Hold, Strike, Recover, Pant, Stunned, Sniff, ActChange, Defeated }

    // ---- State (this machine runs the fight: single player, or the host) ----
    public static bool Active { get; private set; }
    public static Monster? Boss { get; private set; }
    public static int Health, MaxHealth, Poise = W.Poise, Act = 1, ManeHealth = W.ManeHealth, ClawHealth = W.ClawHealth;
    public static Phase Now { get; private set; } = Phase.Off;
    public static BossAttack? Attack { get; private set; }
    private static double phaseStart, phaseMs, staggerUntil, flashUntil;
    private static List<(int X, int Y)> zone = new();
    private static (int X, int Y) target;
    private static Vector2 strikeFrom, strikeTo;
    private static int attacksThisAct, facing = 2;
    private static bool lastLeapDone, struck;
    private static int shownMax, darkHits;
    private static readonly HashSet<int> lureUsed = new();
    public static bool ManeBroken => ManeHealth <= 0;
    public static bool ClawsBroken => ClawHealth <= 0;

    // Abigail
    private static Vector2 abigail;
    private static int abigailFacing = 0;
    private static double nextShot, shoutUntil;
    private static string shout = "";

    /// <summary>For tests: what hit the player (attack id and damage).</summary>
    public static readonly List<(string Attack, int Damage)> Hits = new();

    /// <summary>Called when the boss's health reaches 0, or when the player goes down.</summary>
    public static Action? OnVictory, OnDefeat;

    private static double Ms => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;
    private static BossDifficulty Difficulty => config.BossDifficulty;

    public static void Init(IModHelper modHelper, IMonitor modMonitor, ModConfig modConfig, Harmony harmony)
    {
        helper = modHelper;
        monitor = modMonitor;
        config = modConfig;
        harmony.Patch(AccessTools.Method(typeof(Monster), nameof(Monster.update), new[] { typeof(GameTime), typeof(GameLocation) }),
            prefix: new HarmonyMethod(typeof(HollowWolfFight), nameof(Before_MonsterUpdate)));
        harmony.Patch(AccessTools.Method(typeof(Monster), nameof(Monster.draw), new[] { typeof(SpriteBatch) }),
            prefix: new HarmonyMethod(typeof(HollowWolfFight), nameof(Before_MonsterDraw)));
        harmony.Patch(AccessTools.Method(typeof(Monster), nameof(Monster.takeDamage), new[] { typeof(int), typeof(int), typeof(int), typeof(bool), typeof(double), typeof(Farmer) }),
            prefix: new HarmonyMethod(typeof(HollowWolfFight), nameof(Before_TakeDamage)));
        harmony.Patch(AccessTools.Method(typeof(StardewValley.Tools.Slingshot), "canThisBeAttached", new[] { typeof(StardewValley.Object), typeof(int) }),
            postfix: new HarmonyMethod(typeof(HollowWolfFight), nameof(After_SlingshotCanAttach)));
        harmony.Patch(AccessTools.Method(typeof(BasicProjectile), nameof(BasicProjectile.behaviorOnCollisionWithMonster)),
            prefix: new HarmonyMethod(typeof(HollowWolfFight), nameof(Before_ProjectileHit)));
        harmony.Patch(BoxMethod(), postfix: new HarmonyMethod(typeof(HollowWolfFight), nameof(After_BoundingBox)));
        helper.Events.GameLoop.UpdateTicked += (_, _) => Tick();
        helper.Events.Display.RenderedStep += OnRenderedStep;
        helper.Events.Display.RenderedHud += (_, e) => DrawBar(e.SpriteBatch);
        helper.Events.Display.RenderedWorld += (_, e) => DrawShout(e.SpriteBatch);
    }

    private static System.Reflection.MethodInfo BoxMethod()
    {
        for (var type = typeof(Monster); type != null; type = type.BaseType)
            if (AccessTools.DeclaredMethod(type, nameof(Character.GetBoundingBox), Type.EmptyTypes) is { } found)
                return found;
        throw new MissingMethodException("Character.GetBoundingBox");
    }

    /// <summary>
    /// The wolf is drawn four tiles wide, but its stand-in monster is one tile, so most blows that landed on the picture
    /// missed. Its box covers the body now, around the same middle (its tile must not change).
    /// </summary>
    private static void After_BoundingBox(Character __instance, ref Rectangle __result)
    {
        if (Boss != null && ReferenceEquals(__instance, Boss))
            __result = new Rectangle((int)__instance.Position.X + 32 - BoxWidth / 2, (int)__instance.Position.Y + 32 - BoxHeight / 2, BoxWidth, BoxHeight);
    }

    public const int BoxWidth = 160, BoxHeight = 128;

    /// <summary>
    /// The monster itself carries the fight's real health, so anything that shows it (Mod Master's health labels, other
    /// mods) is right; it used to say 999999 all fight. It stays at 1 or more, so the game never kills it before our ending.
    /// If something else changes its maximum (Mod Master's health dial), the fight follows.
    /// </summary>
    private static void SyncHealth()
    {
        if (Boss == null)
            return;
        if (Boss.MaxHealth != shownMax)
        {
            Health = Math.Max(1, (int)((long)Health * Boss.MaxHealth / Math.Max(1, MaxHealth)));
            MaxHealth = shownMax = Boss.MaxHealth;
        }
        int shown = Math.Max(1, Health);
        if (Boss.Health != shown)
            Boss.Health = shown;
    }

    public static bool IsBoss(Character? c) => c is Monster m && m.modData.TryGetValue(TagKey, out string? v) && v == W.BossId;
    public static bool IsAdd(Character? c) => c is Monster m && m.modData.TryGetValue(TagKey, out string? v) && v == AddTag;

    // ---- Start and end ----

    public static void Start(GameLocation den)
    {
        Stop(den);
        int players = Math.Max(1, Game1.getOnlineFarmers().Count());
        MaxHealth = Health = W.Health(Game1.player.CombatLevel, players);
        Poise = W.Poise;
        Act = 1;
        ManeHealth = W.ManeHealth;
        ClawHealth = W.ClawHealth;
        lastLeapDone = false;
        attacksThisAct = 0;
        lureUsed.Clear();
        Hits.Clear();
        var boss = new Monster("Shadow Brute", new Vector2(W.BossSpawn.X, W.BossSpawn.Y) * 64f)
        {
            DamageToFarmer = 0,
            Health = MaxHealth,
            MaxHealth = MaxHealth,
        };
        boss.modData[TagKey] = W.BossId;
        boss.focusedOnFarmers = true;
        shownMax = MaxHealth;
        darkHits = 0;
        den.characters.Add(boss);
        Boss = boss;
        abigail = new Vector2(W.FarmerSpawn.X + 2, W.FarmerSpawn.Y - 3) * 64f;
        nextShot = Ms + 2000;
        Active = true;
        Enter(Phase.Idle, 2000);
        Shout(HollowStory.T("story.e5-fight.light"));
        monitor.Log($"Hollow Wolf fight started: {MaxHealth} health, {Difficulty}.", LogLevel.Debug);
    }

    public static void Stop(GameLocation? den)
    {
        Active = false;
        Now = Phase.Off;
        zone.Clear();
        if (den != null)
            den.characters.RemoveWhere(c => IsBoss(c) || IsAdd(c));
        Boss = null;
    }

    private static void Enter(Phase phase, double ms)
    {
        Now = phase;
        phaseStart = Ms;
        phaseMs = ms;
        struck = false;
        PublishState();
    }

    /// <summary>
    /// The boss's state in the shared boss-fight keys (Stardew Baddies' convention), so Mod Master's fight bots and combat
    /// tools can read when it's open: Idle, Attacking (beat Windup, Hold, Strike or Recovery), Staggered or Defeated.
    /// </summary>
    private static void PublishState()
    {
        if (Boss == null)
            return;
        const string baddies = "afterian.StardewBaddies";
        string state = Now switch
        {
            Phase.Idle or Phase.Sniff => "Idle",
            Phase.Stunned => "Staggered",
            Phase.Defeated or Phase.Off => "Defeated",
            _ => "Attacking",
        };
        string beat = Now switch
        {
            Phase.Windup or Phase.ActChange => "Windup",
            Phase.Hold => "Hold",
            Phase.Strike => "Strike",
            Phase.Recover or Phase.Pant => "Recovery",
            _ => "",
        };
        Boss.modData[baddies + "/State"] = state;
        Boss.modData[baddies + "/Beat"] = beat.Length == 0 ? "" : $"{beat},{Math.Max(0, (int)(phaseMs - Elapsed))}";
        Boss.modData[baddies + "/Attack"] = state == "Attacking" && Attack != null ? Attack.Id : "";
    }

    private static double Elapsed => Ms - phaseStart;
    private static bool PhaseDone => Elapsed >= phaseMs;

    public static (int X, int Y) BossTile => Boss == null ? (0, 0) : (Boss.TilePoint.X, Boss.TilePoint.Y);
    public static bool BossInLight => W.InMoonlight(Act, BossTile.X, BossTile.Y);
    public static bool Staggered => Ms < staggerUntil;

    /// <summary>The tiles that will be hit, for Mod Master's fight bots (the "danger" callback).</summary>
    public static IEnumerable<Point> DangerTiles() =>
        (Now is Phase.Hold or Phase.Strike ? zone.Select(t => new Point(t.X, t.Y)) : Enumerable.Empty<Point>())
        .Concat(AddZones().Select(t => new Point(t.X, t.Y)));

    // ---- The controller ----

    private static void Tick()
    {
        if (!Active || Boss == null || !Context.IsWorldReady)
            return;
        var who = Game1.player;
        var den = Boss.currentLocation;
        if (den == null || who.currentLocation != den)
            return;
        if (Game1.eventUp || Game1.activeClickableMenu != null)
        {
            phaseStart += Game1.currentGameTime.ElapsedGameTime.TotalMilliseconds; // the fight waits for menus and scenes
            return;
        }
        // Moody but readable (the user, 2026-12-01): a deep blue night where the farmer, the zones and the wolf's shape
        // always show; the moonlight still reads as clearly brighter. 230 230 180 was near black.
        Game1.ambientLight = DenAmbient;
        // The clock stands still in the den, so a long fight never ends in passing out at 2 AM.
        if (Context.IsMainPlayer)
            Game1.gameTimeInterval = 0;
        SyncHealth();
        KeepLights(den);
        KeepOnMap(den, who);
        TickAbigail(who);
        TickAdds(den, who);
        CheckLure(den);

        int act = W.ActFor(Health / (float)MaxHealth);
        if (act > Act && Now is Phase.Idle or Phase.Recover or Phase.Pant)
        {
            Act = act;
            attacksThisAct = 0;
            Enter(Phase.ActChange, 3000);
            den.playSound("dog_bark");
            if (Act == 2)
            {
                SpawnAdds(den, BossTile, 2);
                Shout(HollowStory.T("story.e5-fight.act2"));
            }
            else
                Shout(HollowStory.T("story.e5-fight.act3"));
            return;
        }

        PublishState();
        switch (Now)
        {
            case Phase.ActChange:
            case Phase.Pant:
            case Phase.Stunned:
            case Phase.Sniff:
            case Phase.Recover:
                if (PhaseDone)
                    Enter(Phase.Idle, Act == 2 ? 700 : 1100);
                break;
            case Phase.Idle:
                FaceToward(who.Tile);
                Prowl(who);
                if (PhaseDone && !Staggered)
                    Choose(who);
                break;
            case Phase.Windup:
                FaceToward(who.Tile);
                if (PhaseDone)
                {
                    target = (who.TilePoint.X, who.TilePoint.Y);
                    zone = W.Zone(Attack!, BossTile.X, BossTile.Y, target.X, target.Y).Where(t => HollowDen.Walkable(t.X, t.Y) || Attack!.Shape == ZoneShape.LastLeap).ToList();
                    Enter(Phase.Hold, W.HoldMs(Attack!, Difficulty, !BossInLight));
                    if (Attack == W.Lunge || Attack == W.Leap || Attack == W.LastLeap || Attack == W.HowlCone)
                        Callout(Attack!);
                }
                break;
            case Phase.Hold:
                if (PhaseDone)
                    BeginStrike();
                break;
            case Phase.Strike:
                TickStrike(who);
                break;
        }
    }

    /// <summary>Between attacks it stalks toward you, so it's never a statue across the den.</summary>
    private static void Prowl(Farmer who)
    {
        prowling = false;
        var to = who.Position - Boss!.Position;
        if (to.Length() < 64 * 2.5f || Staggered)
            return;
        to.Normalize();
        var next = Boss.Position + to * (Act == 2 ? 3f : 2.2f);
        if (!HollowDen.Walkable((int)((next.X + 32) / 64), (int)((next.Y + 32) / 64)))
            return;
        Boss.Position = next;
        prowling = true;
    }

    private static bool prowling;

    private static void Choose(Farmer who)
    {
        float frac = Health / (float)MaxHealth;
        BossAttack pick;
        if (Act == 3 && !lastLeapDone && frac <= W.LastLeapAt)
        {
            pick = W.LastLeap;
            lastLeapDone = true;
        }
        else if (Act == 3 && attacksThisAct > 0 && attacksThisAct % 2 == 0 && Now != Phase.Pant)
        {
            attacksThisAct++;
            Enter(Phase.Pant, W.PantMs);
            return;
        }
        else
        {
            var moves = W.Moves(Act).ToList();
            float dist = Vector2.Distance(who.Tile, new Vector2(BossTile.X, BossTile.Y));
            // Close: swipe or leap; far: lunge, leap or howl.
            var near = moves.Where(m => dist <= 3 ? m.Shape is ZoneShape.HalfCircle or ZoneShape.Circle or ZoneShape.Cone : m.Shape != ZoneShape.HalfCircle).ToList();
            pick = (near.Count > 0 ? near : moves)[Game1.random.Next(Math.Max(1, (near.Count > 0 ? near : moves).Count))];
        }
        Attack = pick;
        attacksThisAct++;
        int windup = pick.WindupMs * (Act == 2 && pick != W.LastLeap ? 3 : 4) / 4; // Enraged: faster windups, same holds
        Enter(Phase.Windup, windup);
        if (pick == W.Lunge)
            Boss!.currentLocation.playSound("dog_bark");
    }

    private static void BeginStrike()
    {
        var a = Attack!;
        strikeFrom = Boss!.Position;
        strikeTo = a.Shape switch
        {
            ZoneShape.Line => (zone.Count > 0 ? new Vector2(zone.OrderBy(t => -Vector2.Distance(new Vector2(t.X, t.Y), new Vector2(BossTile.X, BossTile.Y))).First().X, zone.OrderBy(t => -Vector2.Distance(new Vector2(t.X, t.Y), new Vector2(BossTile.X, BossTile.Y))).First().Y) : new Vector2(BossTile.X, BossTile.Y)) * 64f,
            ZoneShape.Circle => new Vector2(target.X, target.Y) * 64f,
            ZoneShape.LastLeap => new Vector2(W.PoolCenter.X, W.PoolCenter.Y) * 64f,
            _ => Boss.Position,
        };
        Enter(Phase.Strike, a.StrikeMs);
    }

    private static void TickStrike(Farmer who)
    {
        var a = Attack!;
        float t = (float)Math.Clamp(Elapsed / Math.Max(1, phaseMs), 0, 1);
        if (strikeTo != strikeFrom)
            Boss!.Position = Vector2.Lerp(strikeFrom, strikeTo, t);
        if (!struck && t >= 0.5f)
        {
            struck = true;
            var me = (who.TilePoint.X, who.TilePoint.Y);
            if (zone.Contains(me))
            {
                int dmg = (int)(a.Damage * W.DamageScale(Difficulty) * (a == W.Swipe && ClawsBroken ? W.BrokenClawSwipe : 1f));
                Hurt(who, a.Id, dmg);
                if (a.Push > 0)
                {
                    var away = who.Position - Boss!.Position;
                    if (away != Vector2.Zero)
                        away.Normalize();
                    who.Position += away * a.Push * 32;
                }
            }
            if (a == W.HowlCone && !ManeBroken)
                SpawnAdds(Boss!.currentLocation, BossTile, W.AddsPerHowl);
            Boss!.currentLocation.playSound(a == W.HowlCone ? "dog_bark" : "clubSmash");
        }
        if (PhaseDone)
        {
            zone.Clear();
            int recovery = a == W.Lunge && ClawsBroken ? W.BrokenClawLungeRecovery : a.RecoveryMs;
            Enter(a == W.LastLeap ? Phase.Stunned : Phase.Recover, a == W.LastLeap ? W.LastLeapStunMs : recovery);
            if (a == W.LastLeap)
                Shout(HollowStory.T("story.e5-fight.open"));
        }
    }

    private static void Hurt(Farmer who, string attack, int damage)
    {
        Hits.Add((attack, damage));
        monitor.Log($"Hollow Wolf: {attack} hit {who.Name} for {damage} at {who.TilePoint} (boss {BossTile}, zone {string.Join(' ', zone.Select(z => z.X + "," + z.Y))}, held {W.HoldMs(Attack ?? W.Bite, Difficulty, !BossInLight)} ms).", LogLevel.Trace);
        if (who.health - damage <= 0)
        {
            who.health = 1;
            Defeat();
            return;
        }
        who.takeDamage(damage, false, null);
    }

    private static void Defeat()
    {
        var den = Boss?.currentLocation;
        Stop(den);
        OnDefeat?.Invoke();
    }

    private static void FaceToward(Vector2 tile)
    {
        var d = tile - new Vector2(BossTile.X, BossTile.Y);
        facing = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X > 0 ? 1 : 3) : (d.Y > 0 ? 2 : 0);
    }

    // ---- Damage to the boss ----

    /// <summary>Hits on the boss go through our rules (moonlight, stagger, parts).</summary>
    private static bool Before_TakeDamage(Monster __instance, int damage, Farmer who, ref int __result)
    {
        try
        {
            if (IsAdd(__instance))
            {
                // Shadow wolves fade in moonlight: double damage there.
                if (W.InMoonlight(Act, __instance.TilePoint.X, __instance.TilePoint.Y) && __instance.currentLocation?.Name == W.DenLocation)
                    __instance.Health -= damage;
                return true;
            }
            if (!IsBoss(__instance) || !Active)
                return true;
            __result = Damage(damage, fromPlayer: true);
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Hollow Wolf damage failed: " + ex, LogLevel.Error);
            return true;
        }
    }

    /// <summary>Applies damage to the boss (or a part, when exposed); returns what it took.</summary>
    public static int Damage(int raw, bool fromPlayer)
    {
        if (!Active || Boss == null || Now == Phase.Defeated)
            return 0;
        float dmg = raw * (BossInLight ? 1f : W.DarkDamage) * (Staggered ? W.StaggerDamage : 1f);
        int dealt = Math.Max(1, (int)dmg);
        // Exposed parts: the mane during the howl, the claws while it recovers from a lunge or a swipe.
        if (Attack == W.HowlCone && Now is Phase.Hold or Phase.Strike && !ManeBroken)
            ManeHealth -= dealt;
        else if (Now == Phase.Recover && (Attack == W.Lunge || Attack == W.Swipe) && !ClawsBroken)
            ClawHealth -= dealt;
        Health -= dealt;
        SyncHealth();
        if (fromPlayer && Now != Phase.Defeated)
        {
            // Blow after blow in the dark: Abigail says what's wrong.
            darkHits = BossInLight ? 0 : darkHits + 1;
            if (darkHits >= 4 && Ms > shoutUntil)
            {
                darkHits = 0;
                Shout(HollowStory.T("story.e5-fight.light"));
            }
        }
        monitor.Log($"Hollow Wolf: took {dealt} (raw {raw}, {(BossInLight ? "in the moonlight" : "in the dark")}, {Now}); {Health}/{MaxHealth} left.", LogLevel.Trace);
        if (BossInLight)
            flashUntil = Ms + 120;
        else
            Boss.currentLocation.temporarySprites.Add(new TemporaryAnimatedSprite(Core.Witchcraft.Ids.Texture("shadow-puff"), new Rectangle(0, 0, 16, 16), 80f, 5, 0,
                Boss.Position + new Vector2(0, -32), false, false, 1f, 0f, Color.White, 4f, 0f, 0f, 0f));
        Boss.currentLocation.playSound(BossInLight ? "clubhit" : "hitEnemy");
        if (Health <= 0)
        {
            Health = 0;
            Now = Phase.Defeated;
            zone.Clear();
            Boss.currentLocation.characters.RemoveWhere(IsAdd);
            OnVictory?.Invoke();
        }
        return dealt;
    }

    public static void AddPoise(int amount)
    {
        Poise -= amount;
        if (Poise > 0)
            return;
        Poise = W.Poise;
        staggerUntil = Ms + W.StaggerMs;
        Enter(Phase.Stunned, W.StaggerMs);
        zone.Clear();
        Shout(HollowStory.T(Game1.random.NextDouble() < 0.5 ? "story.e5-fight.now" : "story.e5-fight.open"));
    }

    /// <summary>The slingshot only takes the base game's own ammo (a fixed list of ids, plus eggs, fruit and vegetables): let the silver shot in.</summary>
    private static void After_SlingshotCanAttach(StardewValley.Object o, ref bool __result)
    {
        if (o?.QualifiedItemId == "(O)" + HollowIds.SilverShot)
            __result = true;
    }

    private static bool Before_ProjectileHit(BasicProjectile __instance, NPC n)
    {
        if (IsBoss(n) && __instance.itemId.Value == "(O)" + HollowIds.SilverShot)
            AddPoise(W.SilverPoise);
        return true;
    }

    // ---- Adds: shadow wolves ----

    public static void SpawnAdds(GameLocation location, (int X, int Y) near, int count)
    {
        int alive = location.characters.Count(IsAdd);
        for (int i = 0; i < count && alive < W.MaxAdds; i++, alive++)
        {
            var tile = new Vector2(near.X + (i % 2 == 0 ? -2 : 2), near.Y + 1);
            var add = new Monster("Shadow Guy", tile * 64f) { DamageToFarmer = 0, Health = W.AddHealth, MaxHealth = W.AddHealth };
            add.modData[TagKey] = AddTag;
            location.characters.Add(add);
            location.temporarySprites.Add(new TemporaryAnimatedSprite(Core.Witchcraft.Ids.Texture("shadow-wolf"), new Rectangle(0, 256, 32, 32), 120f, 4, 0,
                tile * 64f - new Vector2(0, 32), false, false, 1f, 0f, Color.White, 4f, 0f, 0f, 0f) { pingPong = false });
            location.playSound("shadowpeep");
        }
    }

    private sealed class AddState
    {
        public double BiteAt = -1;
        public (int X, int Y) BiteTile;
        public double NextBite;
    }

    private static readonly Dictionary<Monster, AddState> addStates = new();

    private static void TickAdds(GameLocation location, Farmer who)
    {
        foreach (var add in location.characters.OfType<Monster>().Where(IsAdd).ToList())
        {
            if (!addStates.TryGetValue(add, out var s))
                addStates[add] = s = new AddState { NextBite = Ms + 1500 };
            double now = Ms;
            if (s.BiteAt > 0)
            {
                if (now >= s.BiteAt)
                {
                    if (who.TilePoint.X == s.BiteTile.X && who.TilePoint.Y == s.BiteTile.Y)
                        Hurt(who, "bite", (int)(W.Bite.Damage * W.DamageScale(Difficulty)));
                    s.BiteAt = -1;
                    s.NextBite = now + W.Bite.RecoveryMs + 1500;
                }
                continue;
            }
            var to = who.Position - add.Position;
            if (to.Length() > 80)
            {
                to.Normalize();
                add.Position += to * 2.5f;
                add.FacingDirection = Math.Abs(to.X) > Math.Abs(to.Y) ? (to.X > 0 ? 1 : 3) : (to.Y > 0 ? 2 : 0);
            }
            else if (now >= s.NextBite)
            {
                s.BiteTile = (who.TilePoint.X, who.TilePoint.Y);
                s.BiteAt = now + W.Bite.WindupMs + W.HoldMs(W.Bite, Difficulty, false);
            }
        }
        foreach (var gone in addStates.Keys.Where(m => !location.characters.Contains(m)).ToList())
            addStates.Remove(gone);
    }

    /// <summary>Every running add bite's tile, for the bots and drawing.</summary>
    private static IEnumerable<(int X, int Y)> AddZones() => addStates.Values.Where(s => s.BiteAt > 0).Select(s => s.BiteTile);

    /// <summary>Adds can also run outside the den (the chase, scene 5.2): call this each tick there.</summary>
    public static void TickAddsOutside(GameLocation location, Farmer who) => TickAdds(location, who);

    // ---- The lure ----

    private static void CheckLure(GameLocation den)
    {
        if (lureUsed.Contains(Act) || Now != Phase.Idle)
            return;
        var lure = den.debris.FirstOrDefault(d => d.item is StardewValley.Object o && (o.QualifiedItemId == "(O)" + HollowIds.AbigailsLure || o.Category == StardewValley.Object.FishCategory));
        if (lure == null)
            return;
        lureUsed.Add(Act);
        var at = lure.Chunks.FirstOrDefault()?.position.Value ?? Boss!.Position;
        Boss!.Position = at + new Vector2(0, -32);
        Enter(Phase.Sniff, W.LureSniffMs);
        facing = 0;
    }

    // ---- Abigail ----

    private static void TickAbigail(Farmer who)
    {
        // Keep 3-5 tiles from the player, out of marked zones.
        var tile = new Vector2((int)(abigail.X / 64), (int)(abigail.Y / 64));
        var want = who.Position + new Vector2(who.FacingDirection == 1 ? -192 : 192, 96);
        if (zone.Contains(((int)tile.X, (int)tile.Y)) || Vector2.Distance(abigail, want) > 64 * 2)
        {
            var step = want - abigail;
            if (step.Length() > 1)
            {
                step.Normalize();
                var next = abigail + step * 4;
                if (HollowDen.Walkable((int)(next.X / 64), (int)(next.Y / 64)))
                    abigail = next;
            }
        }
        if (Boss != null)
        {
            var d = Boss.Position - abigail;
            abigailFacing = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X > 0 ? 1 : 3) : (d.Y > 0 ? 2 : 0);
        }
        if (Ms >= nextShot && Now != Phase.ActChange && Now != Phase.Defeated)
        {
            nextShot = Ms + W.AbigailShotMs;
            Damage(W.AbigailPebbleDamage, fromPlayer: false);
            AddPoise(W.PebblePoise);
            who.currentLocation.playSound("slingshot");
        }
    }

    /// <summary>The den's open edges (the art team's layout has no wall on some border tiles): keep the player on the map.</summary>
    private static void KeepOnMap(GameLocation den, Farmer who)
    {
        var layer = den.Map?.Layers[0];
        if (layer == null)
            return;
        // Only when the feet are actually off the map, so every edge tile stays usable.
        var tile = who.TilePoint;
        if (tile.X >= 0 && tile.Y >= 0 && tile.X < layer.LayerWidth && tile.Y < layer.LayerHeight)
            return;
        var pos = who.Position;
        who.Position = new Vector2(Math.Clamp(pos.X, 0f, (layer.LayerWidth - 1) * 64f), Math.Clamp(pos.Y, 0f, (layer.LayerHeight - 1) * 64f));
    }

    private static void Shout(string text)
    {
        shout = text;
        shoutUntil = Ms + 1800;
    }

    private static void Callout(BossAttack a)
    {
        string key = a == W.Lunge ? "lunge" : a == W.Leap ? "leap" : a == W.HowlCone ? "howl" : "lastleap";
        int n = a == W.LastLeap ? 1 : Game1.random.Next(1, 3);
        Shout(HollowStory.T($"story.e5-fight.{key}.{n}"));
    }

    // ---- Drawing ----

    /// <summary>The den's darkness during the fight (subtracted from white: this leaves a dim moonlit blue).</summary>
    public static readonly Color DenAmbient = new(90, 85, 40);

    private static void KeepLights(GameLocation den)
    {
        if (Game1.currentLightSources == null)
            return;
        // A soft glow on the farmer and on the wolf, so neither is ever lost in the dark.
        Glow(Core.BuildInfo.UniqueId + "_FarmerGlow", Game1.player.getStandingPosition(), 2.2f);
        if (Boss != null)
            Glow(Core.BuildInfo.UniqueId + "_WolfGlow", Boss.getStandingPosition() + new Vector2(0, -48), 2.6f);
        // The marked zone glows while it holds, so a telegraph never hides in the dark.
        if (zone.Count > 0 && Now is Phase.Hold or Phase.Strike)
        {
            var mid = new Vector2((float)zone.Average(t => t.X) * 64 + 32, (float)zone.Average(t => t.Y) * 64 + 32);
            float r = Math.Max(1.5f, (float)Math.Sqrt(zone.Count) * 0.9f);
            Glow(Core.BuildInfo.UniqueId + "_ZoneGlow", mid, r);
        }
        else
            Game1.currentLightSources.Remove(Core.BuildInfo.UniqueId + "_ZoneGlow");
        var centers = Act >= 3 ? new[] { W.PoolCenter } : Act == 1 ? W.Act1Shafts : W.Act2Shafts;
        for (int i = 0; i < 5; i++)
        {
            string id = Core.BuildInfo.UniqueId + "_Shaft" + i;
            if (i >= centers.Length)
            {
                Game1.currentLightSources.Remove(id);
                continue;
            }
            var at = new Vector2(centers[i].X * 64 + 32, centers[i].Y * 64 + 32);
            float radius = Act >= 3 ? 5f : 2.2f;
            if (Game1.currentLightSources.TryGetValue(id, out var l))
            {
                l.position.Value = at;
                l.radius.Value = radius;
            }
            else
                Game1.currentLightSources.Add(id, new LightSource(id, LightSource.lantern, at, radius, new Color(40, 20, 0), LightSource.LightContext.None));
        }
    }

    private static void Glow(string id, Vector2 at, float radius)
    {
        if (Game1.currentLightSources.TryGetValue(id, out var l))
        {
            l.position.Value = at;
            l.radius.Value = radius;
        }
        else
            Game1.currentLightSources.Add(id, new LightSource(id, LightSource.lantern, at, radius, new Color(90, 70, 20), LightSource.LightContext.None));
    }

    private static void OnRenderedStep(object? sender, RenderedStepEventArgs e)
    {
        if (e.Step == RenderSteps.World_Sorted)
            DrawAbigail(e.SpriteBatch);
        if (e.Step != RenderSteps.World_Background || Game1.currentLocation?.Name != W.DenLocation || Boss == null)
            return;
        var b = e.SpriteBatch;
        double ms = Ms;
        // Moonlight shafts (row 94) or the act 3 pool (row 153).
        if (Act >= 3)
        {
            var pool = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("moon-pool"));
            var center = Game1.GlobalToLocal(Game1.viewport, new Vector2(W.PoolCenter.X * 64 + 32, W.PoolCenter.Y * 64 + 32));
            b.Draw(pool, new Rectangle((int)center.X - W.PoolWidth * 32, (int)center.Y - W.PoolHeight * 32, W.PoolWidth * 64, W.PoolHeight * 64),
                new Rectangle((int)(ms / 150 % 4) * 64, 0, 64, 64), Color.White * 0.8f);
        }
        else
        {
            var shaft = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("moon-shaft"));
            foreach (var s in Act == 1 ? W.Act1Shafts : W.Act2Shafts)
            {
                var pos = Game1.GlobalToLocal(Game1.viewport, new Vector2((s.X - 1) * 64, (s.Y - 1) * 64));
                b.Draw(shaft, new Rectangle((int)pos.X, (int)pos.Y, 192, 192), new Rectangle((int)(ms / 125 % 4) * 48, 0, 48, 48), Color.White * 0.85f);
            }
        }
        // Telegraphs (row 93), pulsing faster as the hold ends.
        if (Now is Phase.Hold or Phase.Strike && zone.Count > 0 || AddZones().Any())
        {
            var zones = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("telegraph-zones"));
            float left = (float)Math.Clamp(1 - Elapsed / Math.Max(1, phaseMs), 0, 1);
            float pulse = 0.45f + 0.35f * (float)Math.Abs(Math.Sin(ms / (80 + 220 * left)));
            int frame = Attack?.Shape switch { ZoneShape.Line => 0, ZoneShape.HalfCircle => 2, ZoneShape.Cone => 3, _ => 1 };
            // A plain tint under the art's thin lines, so the whole marked shape reads at a glance.
            foreach (var t in (Now is Phase.Hold or Phase.Strike ? zone : new List<(int X, int Y)>()).Concat(AddZones()))
            {
                var tile = Game1.GlobalToLocal(Game1.viewport, new Vector2(t.X, t.Y) * 64f);
                b.Draw(Game1.staminaRect, new Rectangle((int)tile.X, (int)tile.Y, 64, 64), new Color(120, 165, 255) * (pulse * 0.45f));
            }
            foreach (var t in Now is Phase.Hold or Phase.Strike ? zone : new List<(int X, int Y)>())
                b.Draw(zones, Game1.GlobalToLocal(Game1.viewport, new Vector2(t.X, t.Y) * 64f), new Rectangle(frame * 16, 0, 16, 16), new Color(190, 215, 255) * pulse, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0f);
            foreach (var t in AddZones())
                b.Draw(zones, Game1.GlobalToLocal(Game1.viewport, new Vector2(t.X, t.Y) * 64f), new Rectangle(16, 0, 16, 16), new Color(190, 215, 255) * 0.6f, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// Our controller moves the boss and its adds, so the game's own update is skipped; but the hit timer it runs still has
    /// to count down, or the first blow leaves the boss invincible for the rest of the fight.
    /// </summary>
    private static bool Before_MonsterUpdate(Monster __instance, GameTime time)
    {
        if (!(IsBoss(__instance) || IsAdd(__instance)))
            return true;
        if (__instance.invincibleCountdown > 0)
            __instance.invincibleCountdown = Math.Max(0, __instance.invincibleCountdown - time.ElapsedGameTime.Milliseconds);
        return false;
    }

    private static bool Before_MonsterDraw(Monster __instance, SpriteBatch b)
    {
        try
        {
            if (IsAdd(__instance))
            {
                var tex = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("shadow-wolf"));
                int row = Core.Forms.WerewolfSheet.RowFor(__instance.FacingDirection);
                bool biting = addStates.TryGetValue(__instance, out var s) && s.BiteAt > 0;
                int col = biting ? (int)(Ms / 130 % 3) : (int)(Ms / 120 % 4);
                int y = biting ? 128 + row * 32 : row * 32;
                b.Draw(tex, Game1.GlobalToLocal(Game1.viewport, __instance.Position + new Vector2(32, 64)), new Rectangle(col * 32, y, 32, 32), Color.White, 0f,
                    new Vector2(16, 31), 4f, SpriteEffects.None, __instance.StandingPixel.Y / 10000f);
                return false;
            }
            if (!IsBoss(__instance))
                return true;
            DrawBoss(b, __instance);
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't draw the Hollow Wolf: " + ex, LogLevel.Error);
            return true;
        }
    }

    private static readonly Dictionary<Texture2D, Texture2D> eyeSheets = new();

    /// <summary>
    /// Only the eyes of a wolf sheet, with a faint glow around them, to light up in the dark: they sit in the head in every
    /// pose, and aren't there when it faces away.
    /// </summary>
    private static Texture2D EyesOf(Texture2D sheet)
    {
        if (eyeSheets.TryGetValue(sheet, out var known) && !known.IsDisposed)
            return known;
        int w = sheet.Width, h = sheet.Height;
        var from = new Color[w * h];
        sheet.GetData(from);
        bool Eye(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && from[y * w + x] is { A: > 200, R: > 200, G: > 170, B: < 150 };
        var to = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                to[y * w + x] = Eye(x, y) ? new Color(255, 226, 96)
                    : Eye(x - 1, y) || Eye(x + 1, y) || Eye(x, y - 1) || Eye(x, y + 1) ? new Color(255, 170, 40) * 0.5f : Color.Transparent;
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, w, h);
        tex.SetData(to);
        return eyeSheets[sheet] = tex;
    }

    private static void DrawBoss(SpriteBatch b, Monster boss)
    {
        var feet = Game1.GlobalToLocal(Game1.viewport, boss.Position + new Vector2(32, 64));
        float layer = boss.StandingPixel.Y / 10000f;
        bool dark = !BossInLight && Now != Phase.Defeated;
        int row = Core.Forms.WerewolfSheet.RowFor(facing);
        Texture2D sheet;
        int col;
        double t = Elapsed;
        if (Now is Phase.Stunned or Phase.Pant or Phase.Sniff || Staggered || Now == Phase.Defeated)
        {
            sheet = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("hollow-wolf-states"));
            col = Now == Phase.Defeated ? 6 + Math.Min(2, (int)(t / 300)) : Staggered ? (int)(t / 200 % 2) : Now == Phase.Pant ? 2 + (int)(t / 300 % 2) : 4 + (int)(t / 300 % 2);
            row = 0;
        }
        else if (Attack != null && Now is Phase.Windup or Phase.Hold or Phase.Strike or Phase.Recover)
        {
            sheet = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("hollow-wolf-attacks"));
            var (start, wind, strike, rec) = Attack.Id switch
            {
                "lunge" => (0, 2, 3, 2),
                "swipe" => (7, 2, 2, 1),
                "leap" => (12, 2, 2, 2),
                "howl" => (18, 2, 1, 1),
                _ => (22, 3, 1, 2),
            };
            col = Now switch
            {
                Phase.Windup or Phase.Hold => start + Math.Min(wind - 1, (int)(t / 250)),
                Phase.Strike => start + wind + Math.Min(strike - 1, (int)(t / Math.Max(1, phaseMs) * strike)),
                _ => start + wind + strike + Math.Min(rec - 1, (int)(t / 400)),
            };
        }
        else
        {
            sheet = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("hollow-wolf"));
            col = Now == Phase.Idle && prowling ? 1 + (int)(Ms / 140 % 4) : 0;
        }
        if (dark)
        {
            // Outside the moonlight: a dark shape with glowing eyes (row 89), so you can always see where it is and what
            // it's doing, but only the moonlight shows it properly.
            b.Draw(sheet, feet, new Rectangle(col * 64, row * 64, 64, 64), new Color(80, 88, 130), 0f, new Vector2(32, 63), 4f, SpriteEffects.None, layer);
            b.Draw(EyesOf(sheet), feet, new Rectangle(col * 64, row * 64, 64, 64), Color.White, 0f, new Vector2(32, 63), 4f, SpriteEffects.None, layer + 0.0001f);
            return;
        }
        var tint = Ms < flashUntil ? Color.White * 2f : Color.White;
        b.Draw(sheet, feet, new Rectangle(col * 64, row * 64, 64, 64), tint, 0f, new Vector2(32, 63), 4f, SpriteEffects.None, layer);
        // Broken parts (row 91): the mane and claws show their state.
        var parts = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("hollow-wolf-parts"));
        if (ManeBroken)
            b.Draw(parts, feet + new Vector2(0, -170), new Rectangle(32, 0, 32, 32), Color.White, 0f, new Vector2(16, 16), 4f, SpriteEffects.None, layer + 0.0001f);
        if (ClawsBroken)
            b.Draw(parts, feet + new Vector2(0, -40), new Rectangle(96, 0, 32, 32), Color.White, 0f, new Vector2(16, 16), 4f, SpriteEffects.None, layer + 0.0001f);
        if (Staggered)
            b.Draw(Game1.mouseCursors, feet + new Vector2(-24, -230), new Rectangle(118 + (int)(Ms / 100 % 4) * 7, 1, 7, 7), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, layer + 0.0002f);
    }

    private static void DrawAbigail(SpriteBatch b)
    {
        if (!Active || Game1.currentLocation?.Name != W.DenLocation || Game1.eventUp)
            return;
        var tex = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("abigail-slingshot"));
        int row = Core.Forms.WerewolfSheet.RowFor(abigailFacing);
        bool shooting = nextShot - Ms > W.AbigailShotMs - 400;
        int col = shooting ? 2 + (int)((W.AbigailShotMs - (nextShot - Ms)) / 140 % 3) : (int)(Ms / 300 % 2);
        var pos = Game1.GlobalToLocal(Game1.viewport, abigail);
        b.Draw(tex, pos, new Rectangle(col * 16, row * 32, 16, 32), Color.White, 0f, new Vector2(8, 31), 4f, SpriteEffects.None, abigail.Y / 10000f);
    }

    /// <summary>Abigail's shout, over everything and always whole on the screen.</summary>
    private static void DrawShout(SpriteBatch b)
    {
        if (!Active || Game1.currentLocation?.Name != W.DenLocation || Game1.eventUp)
            return;
        var pos = Game1.GlobalToLocal(Game1.viewport, abigail);
        if (Ms < shoutUntil && shout.Length > 0)
        {
            var size = Game1.smallFont.MeasureString(shout);
            var at = pos + new Vector2(-size.X / 2, -200);
            at.X = Math.Clamp(at.X, 24, Math.Max(24, Game1.viewport.Width - size.X - 24));
            at.Y = Math.Clamp(at.Y, 24, Math.Max(24, Game1.viewport.Height - size.Y - 24));
            CauldronMenuNineSlice(b, new Rectangle((int)at.X - 16, (int)at.Y - 12, (int)size.X + 32, (int)size.Y + 24));
            b.DrawString(Game1.smallFont, shout, at, Game1.textColor);
        }
    }

    private static void CauldronMenuNineSlice(SpriteBatch b, Rectangle r) =>
        Witchcraft.CauldronMenu.NineSlice(b, Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("shout-bubble")), r, 8, 2f);

    private static void DrawBar(SpriteBatch b)
    {
        if (!Active || Game1.currentLocation?.Name != W.DenLocation || Game1.eventUp)
            return;
        var bar = Game1.content.Load<Texture2D>(Core.Witchcraft.Ids.Texture("boss-bar"));
        const float scale = 4f;
        // The game's item bar jumps to the top while the farmer is low on the screen: take its place at the bottom then,
        // so the wolf above you is never behind both.
        bool under = Game1.onScreenMenus.OfType<StardewValley.Menus.Toolbar>().FirstOrDefault() is { } items && Game1.displayHUD && items.yPositionOnScreen < Game1.uiViewport.Height / 2;
        var at = new Vector2((int)(Game1.uiViewport.Width - 160 * scale) / 2, under ? Game1.uiViewport.Height - 112 : 16);
        BarArea = new Rectangle((int)at.X, (int)at.Y, (int)(160 * scale), (int)(16 * scale));
        b.Draw(bar, at, new Rectangle(0, 0, 160, 16), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        // The fill (128 x 8 at 16, 20 in the sheet) goes in the frame's window, over its black.
        int fill = Health <= 0 ? 0 : Math.Max(1, (int)(128 * Math.Clamp(Health / (float)MaxHealth, 0, 1)));
        b.Draw(bar, at + new Vector2(16, 4) * scale, new Rectangle(16, 20, fill, 8), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        int mood = Act - 1;
        b.Draw(bar, at + new Vector2(-14 * scale, 2 * scale), new Rectangle(mood * 12, 32, 12, 12), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        string name = $"{HollowStory.T("story.e5-fight.name")}   {Health} / {MaxHealth}";
        var size = Game1.smallFont.MeasureString(name);
        var text = new Vector2((int)(Game1.uiViewport.Width / 2 - size.X / 2), at.Y + 16 * scale + 2);
        b.DrawString(Game1.smallFont, name, text + new Vector2(2, 2), Color.Black);
        b.DrawString(Game1.smallFont, name, text, Color.White);
    }

    /// <summary>Where the health bar was last drawn (UI pixels), for the play tests.</summary>
    internal static Rectangle BarArea { get; private set; }
}
