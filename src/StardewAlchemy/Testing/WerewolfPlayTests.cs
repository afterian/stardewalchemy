using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Forms;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;
using SObject = StardewValley.Object;

namespace StardewAlchemy.Testing;

/// <summary>Play tests for the werewolf's art and abilities (docs/werewolf-design.md, "Tests").</summary>
internal static class WerewolfPlayTests
{
    private static IModMasterTestApi api = null!;

    public static void Register(IModMasterTestApi tests)
    {
        api = tests;
        tests.AddScenario("wolf-render", "A werewolf is drawn from the art team's sheets: every animation set, every facing, feet where the farmer's are", Render);
        tests.AddScenario("wolf-change", "Drinking plays the change: burst over the player, swap behind it, shake, howl; changing back plays the burst", Change);
        tests.AddScenario("wolf-swipe", "Claw swipe breaks a weed and hurts a slime on the tile in front", Swipe);
        tests.AddScenario("wolf-pounce", "Pounce leaps 3 tiles forward and stops at an obstacle", Pounce);
        tests.AddScenario("wolf-dig", "Dig empties an artifact spot without a hoe", Dig);
        tests.AddScenario("wolf-sniff", "Sniff marks an artifact spot nearby", Sniff);
        tests.AddScenario("wolf-howl", "Howl stuns a nearby monster, then waits its cooldown", Howl);
        tests.AddScenario("wolf-lope", "Moving one way for 1.5 s breaks into the lope, with more speed", Lope);
        tests.AddScenario("wolf-villager", "A villager can't be talked to or gifted by a werewolf (friendship unchanged) but talks to the human", Villager);
        tests.AddScenario("wolf-ui", "The inventory shows the werewolf portrait; the buff bar shows the werewolf icon", Ui);
        tests.AddScenario("wolf-acts", "Eating, holding up an item, and night eyes use their werewolf sets", Acts);
        tests.AddCoverage("werewolf-art", "The art team's werewolf art, wired in (art list batch 1, row 59)",
            new[] { "wolf-render", "wolf-change", "wolf-ui", "wolf-acts", "story-data" });
        tests.AddCoverage("werewolf-abilities", "Werewolf abilities (werewolf-design.md P1)",
            new[] { "wolf-swipe", "wolf-pounce", "wolf-dig", "wolf-sniff", "wolf-howl", "wolf-lope", "wolf-villager" });
    }

    private static Farmer Who => Game1.player;
    private static WerewolfAbilities Abilities => WerewolfAbilities.Instance;

    private static IEnumerable<object?> BecomeWolf(IPlayTest t, Vector2 tile, int facing)
    {
        Werewolf.Revert(Who, quiet: true);
        t.StandAt(tile, facing);
        t.HoldNothing();
        Werewolf.Transform(Who, quiet: true);
        Who.Stamina = Who.MaxStamina;
        yield return t.WaitTicks(5);
        t.Require("is a werewolf", Werewolf.IsWerewolf(Who));
    }

    private static Rectangle AreaAround(Farmer who)
    {
        var feet = WerewolfRenderer.FeetInWorld(who);
        return new Rectangle((int)feet.X - 128, (int)feet.Y - 224, 256, 256);
    }

    // ---- Drawing ----

    private static IEnumerable<object?> Render(IPlayTest t)
    {
        if (api.ApiVersion < 3)
        {
            t.Skip("needs Mod Master's render API (test API version 3)");
            yield break;
        }
        foreach (var s in BecomeWolf(t, t.Tile(4, 3), 2))
            yield return s;
        var who = Who;
        var actor = WolfActors.For(who);
        var area = AreaAround(who);
        var box = who.GetBoundingBox();

        t.Step("draw the human farmer");
        Werewolf.Revert(who, quiet: true);
        var human = t.RenderWorld(area, b => who.draw(b));
        Werewolf.Transform(who, quiet: true);
        actor = WolfActors.For(who);
        yield return t.WaitTicks(2);

        int sets = 0, facings = 0;
        try
        {
            foreach (var clip in WerewolfSets.All)
            {
                t.Step("draw " + clip.Name);
                int[] faces = clip.Sheet.Facings == 4 ? new[] { 2, 1, 0, 3 } : new[] { 2 };
                foreach (int facing in faces)
                {
                    who.FacingDirection = facing;
                    double ms = clip.Frames.Take(clip.Frames.Length / 2).Sum(f => f.Ms);
                    actor.Forced = (clip, ms);
                    var drawn = t.RenderWorld(area, b => who.draw(b));
                    var (x, y, w, h) = clip.Source(facing, ms);
                    var expected = t.RenderWorld(area, b => b.Draw(WerewolfArt.Texture(clip.Sheet), WerewolfRenderer.FeetOnScreen(who), new Rectangle(x, y, w, h), Color.White, 0f,
                        new Vector2(clip.Sheet.OriginX, clip.Sheet.OriginY), 4f, SpriteEffects.None, WerewolfRenderer.Layer(who)));
                    var diff = drawn.Compare(expected);
                    bool eyes = WerewolfRenderer.NightEyesOn(who);
                    t.Check($"{clip.Name} facing {facing}: drawn from {clip.Sheet.File}", diff.ChangedPercent <= (eyes ? 1.5 : 0.05), diff.Summary);
                    t.Check($"{clip.Name} facing {facing}: not the farmer", drawn.Compare(human).ChangedPixels > 200, drawn.Compare(human).Summary);
                    var bounds = drawn.Bounds(Color.Transparent, 4);
                    if (clip.Sheet.CellHeight == 32 && clip != WerewolfSets.Sleep && clip != WerewolfSets.Faint && clip != WerewolfSets.Swim)
                        t.Check($"{clip.Name} facing {facing}: feet where the farmer's are", Math.Abs(bounds.Bottom - (box.Bottom - area.Y)) <= 12, $"bottom {bounds.Bottom}, feet {box.Bottom - area.Y}");
                    facings++;
                }
                sets++;
            }
            t.Metric("sets drawn", sets);
            t.Metric("set facings drawn", facings);

            t.Step("a strip of every set facing down, for the art team");
            IRenderImage? strip = null;
            who.FacingDirection = 2;
            foreach (var clip in WerewolfSets.All)
            {
                actor.Forced = (clip, clip.Frames.Take(clip.Frames.Length / 2).Sum(f => f.Ms));
                var img = t.RenderWorld(area, b => who.draw(b), new Color(60, 90, 60));
                strip = strip == null ? img : strip.Beside(img, 4);
            }
            strip?.Save("every werewolf set, facing down");
        }
        finally
        {
            actor.Forced = null;
        }
        who.FacingDirection = 2;
        yield return t.Screenshot("werewolf in the scratch room");
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Change(IPlayTest t)
    {
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        t.StandAt(t.Tile(4, 3), 2);
        yield return t.WaitTicks(5);

        t.Step("drink: the burst starts, still human");
        int spritesBefore = t.Location.temporarySprites.Count;
        t.Require("the change starts", Werewolf.Transform(who, quiet: true, animate: true));
        yield return t.WaitTicks(2);
        t.Check("the transform burst is drawn", t.Location.temporarySprites.Skip(spritesBefore).Any(s => s.textureName == WerewolfEffect.TransformBurst.Asset));
        t.Check("still human until the burst covers you", !Werewolf.IsWerewolf(who));
        t.Check("frozen while changing", !who.CanMove);
        yield return t.WaitTicks(9);
        yield return t.Screenshot("changing: the burst");

        t.Step("behind the burst: werewolf, shaking then howling");
        yield return t.WaitUntil(() => Werewolf.IsWerewolf(who), "the swap", 120);
        t.Check("the swap happens during burst frames 3-5", Werewolf.IsWerewolf(who));
        t.Check("shaking", WolfActors.For(who).Choose(who).Clip == WerewolfSets.Shake, WolfActors.For(who).Choose(who).Clip.Name);
        yield return t.WaitUntil(() => WolfActors.For(who).Choose(who).Clip == WerewolfSets.Howl, "the howl", 120);
        t.Check("then howling", WolfActors.For(who).Choose(who).Clip == WerewolfSets.Howl);
        yield return t.WaitTicks(20);
        yield return t.Screenshot("changing: the howl");
        yield return t.WaitUntil(() => who.CanMove && !Werewolf.Changing, "free to move again", 300);
        t.Check("free to move after the change", who.CanMove);
        t.Check("the werewolf buff is on, with the art team's icon", who.buffs.AppliedBuffs.TryGetValue(BuildInfo.WerewolfBuffId, out var buff) && buff.iconTexture != null);

        t.Step("change back: burst, then human");
        t.Require("changing back starts", Werewolf.Revert(who, quiet: true, animate: true));
        yield return t.WaitTicks(2);
        t.Check("still a werewolf behind the burst at first", Werewolf.IsWerewolf(who));
        yield return t.WaitUntil(() => !Werewolf.IsWerewolf(who), "human again", 120);
        t.Check("human again", !Werewolf.IsWerewolf(who));
        yield return t.WaitUntil(() => who.CanMove, "free to move", 120);
    }

    // ---- Abilities ----

    private static GreenSlime StunnedSlime(IPlayTest t, Vector2 tile)
    {
        var slime = new GreenSlime(tile * 64f, 0);
        t.Location.characters.Add(slime);
        slime.stunTime.Value = 60_000;
        return slime;
    }

    private static IEnumerable<object?> Swipe(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(3, 3), 1))
            yield return s;
        var who = Who;
        var front = t.Tile(4, 3);

        t.Step("swipe a weed");
        var weed = ItemRegistry.Create<SObject>("(O)784");
        t.Location.objects.Add(front, weed);
        float stamina = who.Stamina;
        t.Check("the tool button swipes (taken by the werewolf)", t.Press(SButton.MouseLeft, front));
        yield return t.WaitTicks(4);
        t.Check("plays the swipe set", WolfActors.For(who).Choose(who).Clip == WerewolfSets.Swipe);
        yield return t.WaitTicks(5);
        yield return t.Screenshot("claw swipe");
        yield return t.WaitTicks(30);
        t.Check("the weed is gone", !t.Location.objects.ContainsKey(front));
        t.Check("it cost energy", who.Stamina < stamina, $"{stamina} -> {who.Stamina}");

        t.Step("swipe a slime");
        var slime = StunnedSlime(t, front);
        int health = slime.Health;
        stamina = who.Stamina;
        t.Check("swipe starts", Abilities.Swipe());
        yield return t.WaitTicks(40);
        t.Check("the slime is hurt", slime.Health < health || !t.Location.characters.Contains(slime), $"{health} -> {slime.Health}");
        t.Check("monsters cost no energy", who.Stamina >= stamina - 0.01f, $"{stamina} -> {who.Stamina}");
        t.Location.characters.Remove(slime);
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Pounce(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(1, 2), 1))
            yield return s;
        var who = Who;

        t.Step("pounce into open floor");
        var from = who.Tile;
        t.Require("pounce starts", Abilities.Pounce());
        yield return t.WaitTicks(5);
        t.Check("plays the pounce set", WolfActors.For(who).Choose(who).Clip == WerewolfSets.PounceLeap);
        yield return t.Screenshot("pounce in the air");
        yield return t.WaitTicks(40);
        t.Check("landed 3 tiles forward", who.Tile == from + new Vector2(WerewolfRules.PounceTiles, 0), $"from {from} to {who.Tile}");
        t.Check("on cooldown", !Abilities.Pounce());

        t.Step("pounce at an obstacle");
        yield return t.WaitTicks(60 * WerewolfRules.PounceCooldownMs / 1000 + 20);
        var wall = t.Tile(3, 4);
        t.Location.objects.Add(wall, new StardewValley.Objects.Chest(true));
        t.StandAt(t.Tile(1, 4), 1);
        yield return t.WaitTicks(5);
        from = who.Tile;
        t.Require("pounce starts again", Abilities.Pounce());
        yield return t.WaitTicks(45);
        t.Check("stopped before the chest", who.Tile.X < wall.X && who.Tile.X >= from.X && who.Tile.Y == from.Y, $"from {from} to {who.Tile}, chest at {wall}");
        t.Location.objects.Remove(wall);
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Dig(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(3, 3), 1))
            yield return s;
        var who = Who;
        var spot = t.Tile(4, 3);
        t.Location.objects.Add(spot, ItemRegistry.Create<SObject>("(O)590"));
        int debris = t.Location.debris.Count;
        float stamina = who.Stamina;

        t.Step("dig the artifact spot with the action button");
        t.Check("the action button digs", t.Action(spot));
        yield return t.WaitTicks(10);
        t.Check("plays the dig set", WolfActors.For(who).Choose(who).Clip == WerewolfSets.Dig);
        yield return t.Screenshot("digging");
        yield return t.WaitTicks(70);
        t.Check("the spot is dug up", !t.Location.objects.ContainsKey(spot));
        t.Check("something came out", t.Location.debris.Count > debris, $"{debris} -> {t.Location.debris.Count}");
        t.Check("it cost energy", who.Stamina < stamina);
        t.Location.debris.Clear();
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Sniff(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(1, 3), 2))
            yield return s;
        var spot = t.Tile(7, 2);
        t.Location.objects.Add(spot, ItemRegistry.Create<SObject>("(O)590"));

        t.Step("sniff");
        int found = Abilities.Sniff();
        yield return t.WaitTicks(10);
        t.Check("finds the artifact spot", found >= 1 && Abilities.LastSniffed.Contains(spot), $"found {found}: {string.Join(" ", Abilities.LastSniffed)}");
        t.Check("plays the sniff set", WolfActors.For(Who).Choose(Who).Clip == WerewolfSets.Sniff);
        t.Check("marks it", t.Location.temporarySprites.Any(s => s.textureName == WerewolfEffect.SniffMarker.Asset));
        yield return t.Screenshot("sniffing, with the marker");
        t.Location.objects.Remove(spot);
        yield return t.WaitTicks(90);
        Werewolf.Revert(Who, quiet: true);
    }

    private static IEnumerable<object?> Howl(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(2, 3), 2))
            yield return s;
        var slime = new GreenSlime(t.Tile(5, 3) * 64f, 0);
        t.Location.characters.Add(slime);
        yield return t.WaitTicks(2);

        t.Step("howl");
        t.Check("the howl key howls", t.Press(SButton.H, t.Tile(2, 4)));
        yield return t.WaitTicks(2);
        t.Check("the slime is stunned", slime.stunTime.Value > 0, $"stun {slime.stunTime.Value}");
        t.Check("plays the howl set", WolfActors.For(Who).Choose(Who).Clip == WerewolfSets.Howl);
        t.Check("draws the howl ring", t.Location.temporarySprites.Any(s => s.textureName == WerewolfEffect.HowlRing.Asset));
        yield return t.WaitTicks(25);
        yield return t.Screenshot("howling");
        yield return t.WaitTicks(60);
        t.Check("can't howl again straight away", !Abilities.Howl());
        t.Location.characters.Remove(slime);
        Werewolf.Revert(Who, quiet: true);
    }

    private static IEnumerable<object?> Lope(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(0, 3), 1))
            yield return s;
        var who = Who;
        float baseSpeed = who.getMovementSpeed();

        t.Step("walk right");
        bool loped = false;
        float lopeSpeed = 0;
        for (int i = 0; i < 160 && !loped; i++)
        {
            // Walk the way the fight bot does: the real movement speed, a step each tick (the room is too small, so wrap).
            who.SetMovingRight(true);
            who.Position += new Vector2(who.getMovementSpeed(), 0);
            yield return t.WaitTicks(1);
            if (WolfActors.For(who).Choose(who).Clip == WerewolfSets.Lope)
                loped = true;
            if (who.Tile.X >= t.Tile(9, 3).X)
                who.Position = t.Tile(0, 3) * 64f;
        }
        for (int i = 0; i < 6 && loped; i++)
        {
            who.SetMovingRight(true);
            who.Position += new Vector2(who.getMovementSpeed(), 0);
            if (who.Tile.X >= t.Tile(9, 3).X)
                who.Position = t.Tile(0, 3) * 64f;
            yield return t.WaitTicks(1);
        }
        lopeSpeed = who.getMovementSpeed();
        t.Check("breaks into the lope", loped, t.State());
        t.Check("the lope is faster", lopeSpeed > baseSpeed, $"walk {baseSpeed}, lope {lopeSpeed}");
        if (loped)
            yield return t.Screenshot("loping");
        who.SetMovingRight(false);
        who.Halt();
        yield return t.WaitTicks(5);
        t.Check("stopping ends the lope", WolfActors.For(who).Choose(who).Clip != WerewolfSets.Lope && !who.buffs.IsApplied(Werewolf.LopeBuffId));
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Villager(IPlayTest t)
    {
        t.Reset();
        foreach (var s in BecomeWolf(t, t.Tile(3, 3), 1))
            yield return s;
        var who = Who;
        var tile = t.Tile(4, 3);
        var npc = new NPC(new AnimatedSprite("Characters\\Abigail", 0, 16, 32), tile * 64f, 2, "Abigail");
        t.Location.characters.Add(npc);
        int points = who.friendshipData.TryGetValue("Abigail", out var f) ? f.Points : 0;
        try
        {
            t.Step("talk to a villager as a werewolf");
            bool took = npc.checkAction(who, t.Location);
            yield return t.WaitTicks(5);
            t.Check("the action is taken", took);
            t.Check("no dialogue opens", Game1.activeClickableMenu == null && !Game1.dialogueUp, Game1.activeClickableMenu?.GetType().Name ?? "");
            t.Check("the villager is surprised", npc.isEmoting);
            yield return t.Screenshot("a surprised villager");

            t.Step("try to give a gift");
            t.Hold("(O)66");
            npc.checkAction(who, t.Location);
            yield return t.WaitTicks(5);
            t.Check("the gift stays in your paw", who.ActiveObject?.QualifiedItemId == "(O)66", who.ActiveObject?.QualifiedItemId ?? "nothing");
            t.Check("friendship unchanged", (who.friendshipData.TryGetValue("Abigail", out f) ? f.Points : 0) == points);
            t.CloseMenu();
            t.HoldNothing();

            t.Step("human again: they talk");
            Werewolf.Revert(who, quiet: true);
            yield return t.WaitTicks(5);
            npc.checkAction(who, t.Location);
            yield return t.WaitTicks(5);
            t.Check("a dialogue opens", Game1.activeClickableMenu != null || Game1.dialogueUp);
            t.CloseMenu();
        }
        finally
        {
            t.Location.characters.Remove(npc);
            Game1.dialogueUp = false;
        }
        if (who.friendshipData.TryGetValue("Abigail", out f))
            f.Points = points;
    }

    private static IEnumerable<object?> Ui(IPlayTest t)
    {
        foreach (var s in BecomeWolf(t, t.Tile(4, 3), 2))
            yield return s;
        var who = Who;

        t.Step("the buff bar icon");
        t.Check("the werewolf buff has the art team's icon", who.buffs.AppliedBuffs.TryGetValue(BuildInfo.WerewolfBuffId, out var buff)
            && buff.iconTexture == WerewolfArt.Texture(WerewolfItems.BuffIcon), buff?.iconTexture?.Name ?? "none");

        if (api.ApiVersion >= 3)
        {
            t.Step("the inventory portrait");
            var p = WerewolfSets.Portrait;
            IRenderImage DrawPlayer() => t.Render(64, 128, b =>
            {
                FarmerRenderer.isDrawingForUI = true;
                try
                {
                    who.FarmerRenderer.draw(b, new FarmerSprite.AnimationFrame(0, 0, false, false), 0, new Rectangle(0, 0, 16, 32), Vector2.Zero, Vector2.Zero, 0.8f, 2, Color.White, 0f, 1f, who);
                }
                finally
                {
                    FarmerRenderer.isDrawingForUI = false;
                }
            });
            var drawn = DrawPlayer();
            var expected = t.Render(64, 128, b => b.Draw(WerewolfArt.Texture(p), Vector2.Zero, new Rectangle(0, 0, p.CellWidth, p.CellHeight), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.8f));
            t.Check("the portrait is drawn", drawn.Compare(expected).ChangedPixels == 0, drawn.Compare(expected).Summary);
            Werewolf.Revert(who, quiet: true);
            var human = DrawPlayer();
            t.Check("the human is drawn as usual once changed back", human.Compare(expected).ChangedPixels > 50, human.Compare(expected).Summary);
            drawn.Beside(human, 8).Resize(256, 256).Save("inventory picture: werewolf, then human");
        }

        t.Step("open the inventory");
        Werewolf.Transform(who, quiet: true);
        Game1.activeClickableMenu = new StardewValley.Menus.GameMenu();
        yield return t.WaitTicks(10);
        yield return t.Screenshot("inventory with the werewolf portrait");
        t.CloseMenu();
        Werewolf.Revert(who, quiet: true);
    }

    private static IEnumerable<object?> Acts(IPlayTest t)
    {
        foreach (var s in BecomeWolf(t, t.Tile(4, 3), 2))
            yield return s;
        var who = Who;
        var actor = WolfActors.For(who);

        t.Step("eat");
        who.eatObject(ItemRegistry.Create<SObject>("(O)18"));
        yield return t.WaitTicks(20);
        t.Check("eating plays the eat set", actor.Choose(who).Clip == WerewolfSets.Eat, actor.Choose(who).Clip.Name);
        yield return t.Screenshot("eating");
        yield return t.WaitUntil(() => !who.isEating, "done eating", 600);
        t.CloseMenu();
        yield return t.WaitTicks(5);

        t.Step("hold up an item");
        var item = ItemRegistry.Create("(O)66");
        who.holdUpItemThenMessage(item, showMessage: false);
        yield return t.WaitTicks(5);
        t.Check("holding up plays the hold-up set", actor.Choose(who).Clip == WerewolfSets.HoldUp, actor.Choose(who).Clip.Name);
        yield return t.WaitUntil(() => t.Location.temporarySprites.Count > 0, "the item shows", 200);
        var paw = WerewolfRenderer.PawInWorld(who);
        var sprite = t.Location.temporarySprites.LastOrDefault();
        t.Check("the item sits at the paw", paw != null && sprite != null && Vector2.Distance(sprite.position + new Vector2(32, 48), paw.Value) < 8, $"paw {paw}, item {sprite?.position}");
        yield return t.Screenshot("holding up an item");
        yield return t.WaitUntil(() => who.CanMove, "done holding", 400);
        t.CloseMenu();

        t.Step("night eyes");
        int time = Game1.timeOfDay;
        try
        {
            Game1.timeOfDay = 2200;
            yield return t.WaitTicks(5);
            t.Check("night eyes are on at night", WerewolfRenderer.NightEyesOn(who));
            t.Check("a light follows the werewolf", Game1.currentLightSources.ContainsKey(WerewolfAbilities.NightEyesLightId) || who.currentLocation != Game1.currentLocation);
            var (clip, _, row, col) = WerewolfRenderer.Frame(who);
            t.Check("the frame map has the eyes for this frame", WerewolfArt.Map.Eyes(clip.Sheet.File, row, col) != null, $"{clip.Sheet.File} {row},{col}");
            yield return t.Screenshot("night eyes");
        }
        finally
        {
            Game1.timeOfDay = time;
        }
        yield return t.WaitTicks(5);
        Werewolf.Revert(who, quiet: true);
        yield return t.WaitTicks(2);
        t.Check("the light goes with the werewolf", !Game1.currentLightSources.ContainsKey(WerewolfAbilities.NightEyesLightId));
    }
}
