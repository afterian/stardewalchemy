using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace StardewAlchemy.Witchcraft;

/// <summary>
/// Pranks (design plan phase 5, art list rows 45-49): use a prank brew on a villager (the action button while holding
/// it) or on another player. Harmless: no friendship change, nothing breaks, and players can turn pranks on themselves
/// off (config <c>PranksOnMe</c>). Sleepy Syrup works as a prank too. Ultra Smelling and the Super Fart Bomb last until the
/// target goes to bed (user, 2026-12-15): stink wisps rising off them, or big fart clouds from behind every few seconds.
/// </summary>
internal static class Pranks
{
    private static IModHelper helper = null!;
    private static IMonitor monitor = null!;
    private static ModConfig config = null!;

    public const string NoPranksKey = Core.BuildInfo.UniqueId + "/NoPranks";
    public const string HatKey = Core.BuildInfo.UniqueId + "/SwappedHat";
    private const string MessageType = "Prank";

    /// <summary>A running prank: who, what, until when (game ms), and when its next puff or squeak shows.</summary>
    private sealed class Running
    {
        public Character Target = null!;
        public GameLocation Location = null!;
        public string Kind = "";
        public int Potency;
        public double Until, Next, NextReaction;
    }

    private static readonly List<Running> running = new();

    /// <summary>Villagers wearing a swapped hat until morning (this machine's view).</summary>
    private static readonly Dictionary<string, Hat> villagerHats = new();

    public static IReadOnlyCollection<string> Active => running.Select(r => r.Target.Name + ":" + r.Kind).ToList();

    public static void Init(IModHelper modHelper, IMonitor modMonitor, ModConfig modConfig, Harmony harmony)
    {
        helper = modHelper;
        monitor = modMonitor;
        config = modConfig;
        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.checkAction)),
            prefix: new HarmonyMethod(typeof(Pranks), nameof(Before_NpcCheckAction)) { priority = Priority.High });
        harmony.Patch(AccessTools.Method(typeof(NPC), nameof(NPC.draw), new[] { typeof(SpriteBatch), typeof(float) }),
            postfix: new HarmonyMethod(typeof(Pranks), nameof(After_NpcDraw)));
        helper.Events.GameLoop.UpdateTicked += (_, _) => Tick();
        helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            // Everyone wakes up fresh: the all-day pranks end with the night.
            running.Clear();
            GiveHatsBack();
        };
        helper.Events.GameLoop.SaveLoaded += (_, _) => ShareOptOut();
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
    }

    private static string T(string key, object? tokens = null) => helper.Translation.Get(key, tokens);

    public static bool IsPrank(Item? item) => item != null && Brewing.All.Any(r => r.Output.QualifiedId == item.QualifiedItemId && (r.Kind == BrewKind.Prank || r == Brewing.SleepySyrup));

    public static void ShareOptOut()
    {
        if (!Context.IsWorldReady)
            return;
        if (config.PranksOnMe)
            Game1.player.modData.Remove(NoPranksKey);
        else
            Game1.player.modData[NoPranksKey] = "1";
    }

    private static bool Before_NpcCheckAction(NPC __instance, Farmer who, ref bool __result)
    {
        try
        {
            if (!who.IsLocalPlayer || !IsPrank(who.ActiveObject) || !__instance.IsVillager || Game1.eventUp || Game1.isFestival())
                return true;
            var item = who.ActiveObject!;
            if (!OnVillager(__instance, item.ItemId, item.Quality, who))
                return true;
            who.reduceActiveItemByOne();
            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Prank failed: " + ex, LogLevel.Error);
            return true;
        }
    }

    /// <summary>Plays a prank on a villager. False if it can't (a hat swap with no hat on).</summary>
    public static bool OnVillager(NPC npc, string itemId, int potency, Farmer by)
    {
        string kind = WitchItems.ById(itemId)?.Name ?? "";
        if (kind == WitchItems.HatSwapCharm.Name)
        {
            if (by.hat.Value is not Hat hat)
            {
                Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("prank.no-hat")));
                return false;
            }
            villagerHats[npc.Name] = (Hat)hat.getOne();
            by.modData[HatKey] = npc.Name + "|" + hat.QualifiedItemId;
            by.hat.Value = null;
        }
        Start(npc, kind, potency);
        npc.doEmote(kind == WitchItems.SleepySyrup.Name ? 24 : 16);
        npc.jump();
        return true;
    }

    /// <summary>Starts the effect on anyone (villager or player): the sprites and sounds over them.</summary>
    public static void Start(Character target, string kind, int potency)
    {
        double now = WitchNow;
        var location = target.currentLocation ?? Game1.currentLocation;
        switch (kind)
        {
            case "ToadJar":
                ToadShower(location, target);
                break;
            case "SqueakyPowder":
            case "SneezingSnuff":
            case "UltraSmelling":
            case "SuperFartBomb":
                running.RemoveAll(r => r.Target == target && r.Kind == kind);
                running.Add(new Running
                {
                    Target = target, Location = location, Kind = kind, Potency = potency, Next = now, NextReaction = now + 1500,
                    Until = BrewEffects.PrankLastsAllDay(kind) ? double.MaxValue : now + BrewEffects.PrankMinutes(potency) * 700,
                });
                break;
            case "SleepySyrup":
                if (target is Farmer f && BrewEffects.For("SleepySyrup", potency) is { } e)
                    Witchcraft.ApplyBuff(f, e, potency);
                break;
        }
        // The fart bomb's first blast is its own sound (the first fart, from Tick).
        if (kind != "SuperFartBomb")
            Play(location, kind switch { "ToadJar" => "croak", "SqueakyPowder" => "toyPiano", "SneezingSnuff" => "cough", "HatSwapCharm" => "wand", "UltraSmelling" => "slosh", _ => "yoba" }, "dwop");
    }

    private static double WitchNow => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;

    private static void Play(GameLocation? location, string cue, string? fallback, int? pitch = null)
    {
        string? name = Game1.soundBank != null && Game1.soundBank.Exists(cue) ? cue : fallback;
        if (name != null)
            location?.playSound(name, pitch: pitch);
    }

    /// <summary>Whether the art team's sheet is in the mod's sprites yet (else the prank shows a tinted stand-in).</summary>
    private static readonly Dictionary<string, bool> hasArt = new();

    private static bool HasArt(string sheet)
    {
        if (!hasArt.TryGetValue(sheet, out bool has))
            hasArt[sheet] = has = File.Exists(Path.Combine(helper.DirectoryPath, "assets", "sprites", sheet + ".png"));
        return has;
    }

    /// <summary>The little rain cloud over someone's head, then toads that drop around them and hop away.</summary>
    private static void ToadShower(GameLocation location, Character target)
    {
        var head = target.getStandingPosition() + new Vector2(-96, -200);
        var sprites = new List<TemporaryAnimatedSprite>
        {
            new(Ids.Texture("toad-cloud"), new Rectangle(0, 0, 48, 32), 140f, 4, 3, head, false, false, 1f, 0f, Color.White, 4f, 0f, 0f, 0f),
        };
        for (int i = 0; i < 6; i++)
        {
            var at = target.getStandingPosition() + new Vector2(Game1.random.Next(-80, 60), -150 - Game1.random.Next(40));
            sprites.Add(new TemporaryAnimatedSprite(Ids.Texture("toad"), new Rectangle(0, 0, 16, 16), 110f, 6, 1, at, false, Game1.random.NextDouble() < 0.5,
                (target.StandingPixel.Y + 8) / 10000f, 0f, Color.White, 4f, 0f, 0f, 0f)
            {
                delayBeforeAnimationStart = 600 + i * 120,
                motion = new Vector2(Game1.random.Next(-2, 3), 2.5f),
                acceleration = new Vector2(0, -0.02f),
            });
        }
        Game1.Multiplayer.broadcastSprites(location, sprites.ToArray());
    }

    private static void Tick()
    {
        // Cutscenes show everyone as they are (story scenes must never inherit a prank).
        if (!Context.IsWorldReady || Game1.eventUp)
            return;
        double now = WitchNow;
        for (int i = running.Count - 1; i >= 0; i--)
        {
            var r = running[i];
            var at = r.Target.currentLocation ?? r.Location;
            if (now >= r.Until || at == null)
            {
                running.RemoveAt(i);
                continue;
            }
            if (now < r.Next || at != Game1.currentLocation)
                continue;
            if (r.Kind == "SuperFartBomb")
            {
                Fart(r, at, now);
                continue;
            }
            if (r.Kind == "UltraSmelling")
            {
                Stink(r, at, now);
                continue;
            }
            r.Next = now + (r.Kind == "SneezingSnuff" ? 3500 : 2500) + Game1.random.Next(1500);
            var head = r.Target.getStandingPosition() + new Vector2(-32, -170);
            bool sneeze = r.Kind == "SneezingSnuff";
            at.temporarySprites.Add(new TemporaryAnimatedSprite(Ids.Texture(sneeze ? "sneeze-puff" : "squeak-notes"), new Rectangle(0, 0, 16, 16),
                sneeze ? 110f : 160f, 4, 0, head + (sneeze ? new Vector2(r.Target.FacingDirection == 3 ? -40 : 40, 50) : Vector2.Zero), false, false, 1f, 0f, Color.White, 4f, 0f, 0f, 0f)
            {
                motion = sneeze ? Vector2.Zero : new Vector2(0, -0.8f),
            });
            if (sneeze)
            {
                if (r.Target is NPC shaker) shaker.shake(300); else r.Target.jump(3f);
                Play(at, "cough", "dwop");
            }
            else if (Game1.random.NextDouble() < 0.5)
                Play(at, "toyPiano", "dwop");
        }
    }

    /// <summary>
    /// One fart: a big cloud out of the target's backside (behind them, whichever way they face) that drifts away, swells and
    /// fades, with a couple of small puffs after it, a low squelch, a little hop, and villagers close by not amused.
    /// </summary>
    private static void Fart(Running r, GameLocation at, double now)
    {
        var (min, max) = BrewEffects.FartGapMs(r.Potency);
        r.Next = now + Game1.random.Next(min, max);
        var target = r.Target;
        float scale = BrewEffects.FartCloudScale(r.Potency);
        // Behind is opposite the facing: facing down the cloud billows out behind the body, facing up it comes at the camera.
        (Vector2 offset, Vector2 drift, bool front) = target.FacingDirection switch
        {
            0 => (new Vector2(0, -36), new Vector2(0, 0.9f), true),
            1 => (new Vector2(-30, -44), new Vector2(-1.4f, -0.15f), false),
            3 => (new Vector2(30, -44), new Vector2(1.4f, -0.15f), false),
            _ => (new Vector2(0, -52), new Vector2(0, -0.5f), false),
        };
        var butt = target.getStandingPosition() + offset;
        float depth = (target.StandingPixel.Y + (front ? 6 : -6)) / 10000f;
        bool art = HasArt("fart-cloud");
        // Stand-in until row 185 exists: the cauldron smoke tinted a murky green-brown.
        string sheet = art ? "fart-cloud" : "smoke-puff";
        int frames = art ? 6 : 8;
        var tint = art ? Color.White : new Color(150, 160, 70);
        for (int i = 0; i < 3; i++)
        {
            float s = i == 0 ? scale : scale * 0.45f;
            var jitter = i == 0 ? Vector2.Zero : new Vector2(Game1.random.Next(-12, 13), Game1.random.Next(-10, 11));
            at.temporarySprites.Add(new TemporaryAnimatedSprite(Ids.Texture(sheet), new Rectangle(0, 0, 32, 32), 1600f / frames, frames, 0,
                butt + jitter - new Vector2(16 * s, 16 * s), false, Game1.random.NextDouble() < 0.5, depth, 0.01f, tint, s, 0.012f, 0f, 0f)
            {
                delayBeforeAnimationStart = i * 140,
                motion = drift * (i == 0 ? 1f : 1.5f),
            });
        }
        if (target is NPC npc) npc.shake(200);
        target.jump(3f);
        Play(at, "slimeHit", "dwop", Game1.random.Next(300, 900));
        ReactNearby(r, at, now);
    }

    /// <summary>
    /// The stink: a few green wisps rising off the target in each burst, living about three seconds so a thick haze hangs
    /// around them all day, and now and then a buzz of flies.
    /// </summary>
    private static void Stink(Running r, GameLocation at, double now)
    {
        r.Next = now + BrewEffects.StinkGapMs(r.Potency) + Game1.random.Next(300);
        var target = r.Target;
        bool art = HasArt("stink-lines");
        int count = BrewEffects.StinkWispsPerBurst(r.Potency);
        for (int i = 0; i < count; i++)
        {
            // Stand-in until row 184 exists: green sneeze puffs mixed with small green smoke clouds.
            bool smoke = !art && i % 2 == 1;
            string sheet = art ? "stink-lines" : smoke ? "smoke-puff" : "sneeze-puff";
            int size = smoke ? 32 : 16, frames = smoke ? 8 : 4;
            float scale = smoke ? 2.5f : 5f;
            var tint = art ? Color.White : smoke ? new Color(120, 170, 50) : new Color(150, 220, 60);
            // Anywhere around the body, feet to head, either side, so it hangs around them like a haze.
            var centre = target.getStandingPosition() + new Vector2(Game1.random.Next(-48, 49), -8 - Game1.random.Next(112));
            var at0 = centre - new Vector2(scale * size / 2f, scale * size / 2f);
            at.temporarySprites.Add(new TemporaryAnimatedSprite(Ids.Texture(sheet), new Rectangle(0, 0, size, size), 3000f / (frames * 2), frames, 1, at0, false,
                Game1.random.NextDouble() < 0.5, (target.StandingPixel.Y + 8) / 10000f, 0.003f, tint, scale, 0f, 0f, 0f)
            {
                alpha = art ? 1f : 0.55f,
                delayBeforeAnimationStart = i * 120,
                motion = new Vector2((float)(Game1.random.NextDouble() - 0.5) * 0.5f, -0.45f),
            });
        }
        if (Game1.random.NextDouble() < 0.04)
            Play(at, "flybuzzing", null);
        ReactNearby(r, at, now);
    }

    /// <summary>Villagers within three tiles of a stinky or farting target pull a face (not too often).</summary>
    private static void ReactNearby(Running r, GameLocation at, double now)
    {
        if (now < r.NextReaction)
            return;
        r.NextReaction = now + 4000 + Game1.random.Next(3000);
        var near = at.characters.Where(c => c != r.Target && c.IsVillager && Vector2.Distance(c.Tile, r.Target.Tile) <= 3f).ToList();
        if (near.Count > 0)
            near[Game1.random.Next(near.Count)].doEmote(Game1.random.NextDouble() < 0.5 ? 12 : 36);
    }

    /// <summary>A villager wearing a swapped hat: drawn on their head.</summary>
    private static void After_NpcDraw(NPC __instance, SpriteBatch b, float alpha)
    {
        try
        {
            // Cutscenes show villagers as they are (story scenes must never inherit a prank).
            if (villagerHats.Count == 0 || Game1.eventUp || !villagerHats.TryGetValue(__instance.Name, out var hat))
                return;
            var local = __instance.getLocalPosition(Game1.viewport) + new Vector2(32, -4 + __instance.yJumpOffset);
            hat.draw(b, local - new Vector2(40, 40), 1.333f, alpha, (__instance.StandingPixel.Y + 2) / 10000f, __instance.FacingDirection);
        }
        catch (Exception ex)
        {
            monitor.LogOnce("Couldn't draw a swapped hat: " + ex.Message, LogLevel.Warn);
        }
    }

    /// <summary>Ends every running prank on this machine (play tests clean up with this).</summary>
    public static void StopAll() => running.Clear();

    /// <summary>Takes every swapped hat off the villagers (play tests clean up with this).</summary>
    public static void ClearVillagerHats() => villagerHats.Clear();

    /// <summary>The morning after a hat swap, everyone gets their own hat back.</summary>
    private static void GiveHatsBack()
    {
        villagerHats.Clear();
        var who = Game1.player;
        if (!who.modData.TryGetValue(HatKey, out string? swapped))
            return;
        who.modData.Remove(HatKey);
        string id = swapped[(swapped.IndexOf('|') + 1)..];
        if (ItemRegistry.Create(id) is Hat hat)
        {
            if (who.hat.Value == null)
                who.hat.Value = hat;
            else
                who.mailForTomorrow.Add(id);
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("prank.hat-back")));
        }
    }

    // ---- On other players ----

    private sealed class PrankMessage
    {
        public string Kind { get; set; } = "";
        public int Potency { get; set; }
        public long From { get; set; }
        public string? Hat { get; set; }
    }

    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton() || !IsPrank(Game1.player.ActiveObject))
            return;
        var who = Game1.player;
        var target = who.currentLocation.farmers.FirstOrDefault(f => f != who && (f.Tile == e.Cursor.GrabTile || f.Tile == who.GetGrabTile()));
        if (target == null)
            return;
        helper.Input.Suppress(e.Button);
        if (target.modData.ContainsKey(NoPranksKey))
        {
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("prank.opted-out", new { name = target.Name })));
            return;
        }
        var item = who.ActiveObject!;
        string kind = WitchItems.ById(item.ItemId)?.Name ?? "";
        string? myHat = null;
        if (kind == WitchItems.HatSwapCharm.Name)
        {
            myHat = (who.hat.Value as Hat)?.QualifiedItemId ?? "";
            who.hat.Value = null;
        }
        helper.Multiplayer.SendMessage(new PrankMessage { Kind = kind, Potency = item.Quality, From = who.UniqueMultiplayerID, Hat = myHat },
            MessageType, new[] { helper.ModRegistry.ModID }, new[] { target.UniqueMultiplayerID });
        Start(target, kind, item.Quality);
        who.reduceActiveItemByOne();
    }

    private static void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != helper.ModRegistry.ModID)
            return;
        var who = Game1.player;
        if (e.Type == MessageType)
        {
            if (!config.PranksOnMe)
                return;
            var m = e.ReadAs<PrankMessage>();
            Start(who, m.Kind, m.Potency);
            if (m.Kind == WitchItems.HatSwapCharm.Name)
            {
                string mine = (who.hat.Value as Hat)?.QualifiedItemId ?? "";
                who.hat.Value = string.IsNullOrEmpty(m.Hat) ? null : ItemRegistry.Create(m.Hat) as Hat;
                helper.Multiplayer.SendMessage(new PrankMessage { Kind = "HatBack", Hat = mine, From = who.UniqueMultiplayerID }, MessageType + "Hat",
                    new[] { helper.ModRegistry.ModID }, new[] { m.From });
            }
            Game1.addHUDMessage(HUDMessage.ForCornerTextbox(T("prank.got-you", new { name = Game1.GetPlayer(m.From)?.Name ?? "?" })));
        }
        else if (e.Type == MessageType + "Hat")
        {
            var m = e.ReadAs<PrankMessage>();
            who.hat.Value = string.IsNullOrEmpty(m.Hat) ? null : ItemRegistry.Create(m.Hat) as Hat;
        }
    }
}
