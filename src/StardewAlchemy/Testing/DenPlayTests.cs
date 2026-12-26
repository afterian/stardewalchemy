using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Story;
using StardewAlchemy.Story;
using StardewValley;
using Ids = StardewAlchemy.Core.Story.HollowIds;

namespace StardewAlchemy.Testing;

/// <summary>
/// The den as a player meets it on a Steam Deck (user, 2026-12-26): the way in from the forest, the confrontation, the
/// camera and the boss's health in the fight, step by step with a picture of each.
/// </summary>
internal static class DenPlayTests
{
    private static Farmer Who => Game1.player;

    /// <summary>Where the camera should be for the farmer's place: on the farmer, held at the map's edges, centred on a map smaller than the screen.</summary>
    private static Point CameraFor(Farmer who)
    {
        var map = who.currentLocation.Map.Layers[0];
        int w = map.LayerWidth * 64, h = map.LayerHeight * 64;
        var at = who.getStandingPosition();
        int Axis(float mid, int view, int size) => size <= view ? (size - view) / 2 : Math.Clamp((int)mid - view / 2, 0, size - view);
        return new Point(Axis(at.X, Game1.viewport.Width, w), Axis(at.Y, Game1.viewport.Height, h));
    }

    private static string Camera() =>
        $"view {Game1.viewport.X},{Game1.viewport.Y} {Game1.viewport.Width}x{Game1.viewport.Height}, wanted {CameraFor(Who)}, farmer {Who.TilePoint}, frozen {Game1.viewportFreeze}, "
        + $"zoom {Game1.options.zoomLevel}, hud {Game1.displayHUD}, target {Game1.viewportTarget}, follow {Who.currentLocation.forceViewportPlayerFollow}, clamp {Game1.viewportClampArea}";

    /// <summary>A Steam Deck's view on any screen: zoomed so 1280 pixels of world and of UI fill the width.</summary>
    private static void DeckView(bool on, ref (float Zoom, float Ui) before)
    {
        if (on)
        {
            before = (Game1.options.desiredBaseZoomLevel, Game1.options.desiredUIScale);
            float scale = Game1.graphics.GraphicsDevice.PresentationParameters.BackBufferWidth / 1280f;
            Game1.options.desiredBaseZoomLevel = Game1.options.desiredUIScale = scale;
        }
        else
            (Game1.options.desiredBaseZoomLevel, Game1.options.desiredUIScale) = before;
        Game1.game1.refreshWindowSettings();
    }

    private static bool CameraRight()
    {
        var want = CameraFor(Who);
        return Math.Abs(Game1.viewport.X - want.X) <= 40 && Math.Abs(Game1.viewport.Y - want.Y) <= 40;
    }

    /// <summary>The whole way: falls, last mark, waterfall scene, walking in, the confrontation, the camera and the blows.</summary>
    public static IEnumerable<object?> WayIn(IPlayTest t)
    {
        t.KeepProgress();
        StoryPlayTests.ToEpisode5(trailDone: false);
        (float, float) before = default;
        DeckView(true, ref before);
        try
        {
            foreach (var s in t.SetClock(1000))
                yield return s;
            for (int n = 1; n < Episode5Scenes.Trail.Length; n++)
                Who.mailReceived.Add(Ids.TrailMark(n));
            var last = Episode5Scenes.Trail[^1];
            foreach (var s in StoryPlayTests.Visit(t, "Forest", last.X + 1, last.Y + 1, 0))
                yield return s;
            yield return t.WaitTicks(30);
            t.Check("the view is a Steam Deck's", Math.Abs(Game1.viewport.Width - 1280) <= 2 && Math.Abs(Game1.uiViewport.Width - 1280) <= 2, Camera());
            yield return t.Screenshot("1 the falls and the last mark, the way in still shut");
            t.Check("the last mark can be looked at", t.Action(new Vector2(last.X, last.Y)));
            for (int i = 0; i < 60 && !Game1.eventUp; i++)
            {
                if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                    box.receiveLeftClick(0, 0);
                yield return t.WaitTicks(10);
            }
            t.Check("the waterfall scene plays", Game1.eventUp);
            yield return t.WaitTicks(110);
            yield return t.Screenshot("2 the waterfall scene");
            foreach (var s in t.PlayEvent())
                yield return s;
            yield return t.WaitTicks(60);
            t.Check("the den is open", HollowDen.Open(Who));

            // The spot itself: open ground in front, solid cliff behind, and the paw prints end at its foot.
            var forest = Game1.currentLocation;
            foreach (int x in new[] { HollowDen.EnterX - 1, HollowDen.EnterX })
                t.Check($"you can stand in front of it at {x},{HollowDen.EnterY}", !forest.isCollidingPosition(new Rectangle(x * 64 + 8, HollowDen.EnterY * 64 + 32, 48, 28), Game1.viewport, true, 0, false, Who));
            for (int x = HollowDen.CrackX; x <= HollowDen.CrackX + 1; x++)
                for (int y = HollowDen.CrackY - 2; y <= HollowDen.CrackY; y++)
                    t.Check($"cliff at {x},{y}", !forest.isTilePassable(new xTile.Dimensions.Location(x, y), Game1.viewport));
            var end = AbigailsTrail.Legs(forest)[^1][0][^1];
            t.Check("the paw prints end at the way in", Math.Abs(end.X - HollowDen.EnterX) + Math.Abs(end.Y - HollowDen.EnterY) <= 2, $"{end}");
            foreach (var s in StoryPlayTests.Visit(t, "Forest", HollowDen.EnterX + 1, HollowDen.EnterY + 2, 0))
                yield return s;
            yield return t.WaitTicks(30);
            yield return t.Screenshot("3 the way in, open");

            t.Hold("(W)4");
            foreach (var s in StoryPlayTests.Visit(t, "Forest", HollowDen.EnterX, HollowDen.EnterY, 0))
                yield return s;
            t.Check("standing there doesn't pull you in", !Game1.isWarping && Game1.currentLocation == forest);
            for (int i = 0; i < 90 && Game1.currentLocation == forest && !Game1.isWarping; i++)
            {
                Who.Position = new Vector2(HollowDen.EnterX * 64, HollowDen.EnterY * 64 + 4);
                Who.FacingDirection = 0;
                Who.movementDirections.Clear();
                Who.movementDirections.Add(0);
                yield return t.WaitTicks(1);
            }
            Who.movementDirections.Clear();
            yield return t.WaitUntil(() => Game1.currentLocation?.Name == HollowWolf.DenLocation, "walking up goes in", 300);
            yield return t.WaitUntil(() => Game1.eventUp, "the confrontation", 600);
            int shot = 0;
            for (int i = 0; i < 500 && !HollowWolfFight.Active; i++)
            {
                if (i is 6 or 70 or 85 or 100 or 118 or 140)
                    yield return t.Screenshot($"4 the confrontation {++shot}");
                if (i % 14 == 10 && Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box)
                    box.receiveLeftClick(0, 0);
                yield return t.WaitTicks(10);
            }
            t.Check("the fight starts after the scene", HollowWolfFight.Active);
            yield return t.WaitTicks(40);
            t.Check("the camera is on the farmer as the fight starts", CameraRight(), Camera());
            yield return t.Screenshot("5 the fight starts");
            yield return t.WaitTicks(60);
            yield return t.Screenshot("5 the fight, two seconds in");
            foreach (var (x, y) in new[] { (9, 13), (4, 5), (15, 5), (4, 12), (15, 12) })
            {
                Who.Position = new Vector2(x, y) * 64f;
                yield return t.WaitTicks(75);
                Who.health = Who.maxHealth;
                t.Check($"the camera follows to {x},{y}", CameraRight(), Camera());
                if ((x, y) == (4, 5))
                    yield return t.Screenshot("5 the fight, far corner");
            }
        }
        finally
        {
            HollowWolfFight.Stop(Game1.getLocationFromName(HollowWolf.DenLocation));
            DeckView(false, ref before);
        }
        foreach (var s in t.GoHome())
            yield return s;
    }

    /// <summary>The boss's health in the fight: real swings on the drawn body take it down, in the bar, on the monster and to the end; then each act is photographed, and losing.</summary>
    public static IEnumerable<object?> Health(IPlayTest t)
    {
        t.KeepProgress();
        StoryPlayTests.ToEpisode5(trailDone: true);
        Who.eventsSeen.Add(Ids.Confront);
        t.Hold("(W)4");
        (float, float) before = default;
        DeckView(true, ref before);
        var victory = HollowWolfFight.OnVictory;
        bool won = false;
        HollowWolfFight.OnVictory = () => won = true;
        try
        {
            HollowDen.Enter(Who);
            yield return t.WaitUntil(() => HollowWolfFight.Active, "the fight starts", 900);
            var boss = HollowWolfFight.Boss!;
            t.Check("the monster shows the fight's own health", boss.Health == HollowWolfFight.Health && boss.MaxHealth == HollowWolfFight.MaxHealth && boss.MaxHealth < 20000, $"{boss.Health}/{boss.MaxHealth}");

            // Blows from every side, at the edge of the drawn body.
            int landed = 0, tries = 0;
            foreach (var (dx, dy, face) in new[] { (0, 110, 0), (-120, 0, 1), (120, 0, 3), (0, -90, 2), (0, 110, 0), (-120, 0, 1) })
            {
                boss.Position = new Vector2(9, 8) * 64f;
                Who.health = Who.maxHealth;
                Who.Position = boss.Position + new Vector2(dx, dy);
                Who.FacingDirection = face;
                yield return t.WaitTicks(30);
                boss.Position = new Vector2(9, 8) * 64f;
                Who.Position = boss.Position + new Vector2(dx, dy);
                Who.FacingDirection = face;
                int was = HollowWolfFight.Health;
                Who.BeginUsingTool();
                yield return t.WaitTicks(25);
                tries++;
                if (was - HollowWolfFight.Health >= 20)
                    landed++;
                t.Log($"swing facing {face}: {was} to {HollowWolfFight.Health}; label {boss.Health}/{boss.MaxHealth}");
                t.Check("the monster's health went down with it", boss.Health == Math.Max(1, HollowWolfFight.Health), $"{boss.Health} vs {HollowWolfFight.Health}");
                yield return t.WaitTicks(20);
            }
            t.Check("swings at the wolf land", landed == tries, $"{landed} of {tries}");

            foreach (var (frac, name) in new[] { (0.8f, "act 1"), (0.5f, "act 2"), (0.2f, "act 3") })
            {
                HollowWolfFight.Health = (int)(HollowWolfFight.MaxHealth * frac);
                int act = HollowWolf.ActFor(frac);
                Who.Position = new Vector2(9, 12) * 64f;
                for (int i = 0; i < 900 && (HollowWolfFight.Act != act || HollowWolfFight.Now != HollowWolfFight.Phase.Hold); i++)
                {
                    Who.health = Who.maxHealth;
                    yield return t.WaitTicks(1);
                }
                t.Check($"{name} is reached", HollowWolfFight.Act == act, $"act {HollowWolfFight.Act}");
                yield return t.WaitTicks(10);
                yield return t.Capture("bar " + name, t.UiArea(HollowWolfFight.BarArea));
                // The bar's middle line: coloured as far as the health goes, black after it.
                var bar = t.Captured("bar " + name)!;
                int lit = 0, n = 0;
                for (int i = 18; i < 142; i++, n++)
                {
                    var c = bar.GetPixel(i * bar.Width / 160, bar.Height * 8 / 16);
                    if (Math.Max(c.R, c.B) > 60)
                        lit++;
                }
                float want = HollowWolfFight.Health / (float)HollowWolfFight.MaxHealth;
                t.Check($"{name}: the bar shows the health left", Math.Abs(lit / (float)n - want) < 0.08f, $"{lit}/{n} lit, health {want:0.00}");
                yield return t.Screenshot($"6 {name}, an attack coming");
            }

            HollowWolfFight.Health = 5;
            boss.Position = new Vector2(9, 8) * 64f;
            for (int i = 0; i < 20 && !won; i++)
            {
                Who.health = Who.maxHealth;
                Who.Position = boss.Position + new Vector2(0, 110);
                Who.FacingDirection = 0;
                Who.BeginUsingTool();
                yield return t.WaitTicks(40);
            }
            t.Check("the last blow wins the fight", won, $"{HollowWolfFight.Health} left");
            yield return t.WaitTicks(60);
            yield return t.Screenshot("7 the wolf goes down");
            HollowWolfFight.Stop(Game1.currentLocation);

            // Mod Master's health dial changes the monster's maximum: the fight follows it.
            HollowWolfFight.Start(Game1.currentLocation);
            int full = HollowWolfFight.MaxHealth;
            HollowWolfFight.Boss!.MaxHealth = full / 2;
            yield return t.WaitTicks(5);
            t.Check("a health dial works on the wolf", HollowWolfFight.MaxHealth == full / 2 && HollowWolfFight.Health <= full / 2, $"{HollowWolfFight.Health}/{HollowWolfFight.MaxHealth}");

            t.Step("lose: you wake outside, in front of the way in");
            HollowWolfFight.OnDefeat!.Invoke();
            yield return t.WaitUntil(() => Game1.currentLocation?.Name == "Forest" && Game1.activeClickableMenu != null, "Abigail by your side", 900);
            t.Check("on open ground in front of the den", Who.TilePoint == new Point(HollowDen.EnterX, HollowDen.EnterY), $"{Who.TilePoint}");
            yield return t.Screenshot("8 after losing");
            foreach (var s in StoryPlayTests.ClickThrough(t))
                yield return s;
        }
        finally
        {
            HollowWolfFight.OnVictory = victory;
            HollowWolfFight.Stop(Game1.getLocationFromName(HollowWolf.DenLocation));
            DeckView(false, ref before);
        }
        foreach (var s in t.GoHome())
            yield return s;
    }
}
