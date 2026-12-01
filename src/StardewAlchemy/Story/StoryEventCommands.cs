using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Story;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Story;

/// <summary>
/// The mod's own event commands (<see cref="Ev"/>): full-screen cards, pose frames from the art team's pose sheets,
/// fog and vignette overlays, and episode title cards. Everything they show is cleared when the event ends.
/// </summary>
internal static class StoryEventCommands
{
    private static IMonitor monitor = null!;

    private static Texture2D? card;
    private static int cardFrame;
    private static double cardStart, cardUntil;

    private static string overlayKind = "";
    private static Texture2D? overlay;
    private static int overlayFrame;
    private static float overlayAlpha;

    private static readonly Dictionary<Character, AnimatedSprite> unposed = new();

    private static double Now => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;

    public static void Register(IModHelper helper, IMonitor modMonitor)
    {
        monitor = modMonitor;
        Event.RegisterCommand(Ev.Card, CardCommand);
        Event.RegisterCommand(Ev.Pose, PoseCommand);
        Event.RegisterCommand(Ev.Unpose, UnposeCommand);
        Event.RegisterCommand(Ev.Overlay, OverlayCommand);
        Event.RegisterCommand(Ev.OverlayOff, (e, _, _) => { overlay = null; e.CurrentCommand++; });
        Event.RegisterCommand(Ev.Title, TitleCommand);
        Event.RegisterCommand(Ev.WitchTip, (e, _, _) =>
        {
            e.CurrentCommand++;
            if (Game1.player.mailReceived.Contains(Core.Story.HollowIds.WitchTip))
                Game1.drawObjectDialogue(HollowStory.T("story.e5-victory.witch"));
        });
        helper.Events.Display.Rendered += (_, e) => Draw(e.SpriteBatch);
        helper.Events.GameLoop.UpdateTicked += (_, _) =>
        {
            if (outsideEvent && card != null && Now > cardUntil)
            {
                card = null;
                outsideEvent = false;
            }
            if (!Game1.eventUp && !outsideEvent && (overlay != null || card != null || unposed.Count > 0))
                ClearAll();
        };
    }

    private static Texture2D Load(string name) => Game1.content.Load<Texture2D>(name.Replace('\\', '/'));

    private static void CardCommand(Event e, string[] args, EventContext context)
    {
        if (card == null || cardUntil < cardStart)
        {
            if (!ArgUtility.TryGet(args, 1, out string sheet, out string error, false) || !ArgUtility.TryGetInt(args, 2, out cardFrame, out error)
                || !ArgUtility.TryGetInt(args, 3, out int ms, out error))
            {
                context.LogErrorAndSkip(error);
                return;
            }
            card = Load(sheet);
            cardStart = Now;
            cardUntil = Now + ms;
            return;
        }
        if (Now >= cardUntil)
        {
            card = null;
            cardUntil = 0;
            cardStart = 1;
            e.CurrentCommand++;
        }
    }

    private static void PoseCommand(Event e, string[] args, EventContext context)
    {
        if (!ArgUtility.TryGet(args, 1, out string name, out string error, false) || !ArgUtility.TryGet(args, 2, out string sheet, out error, false)
            || !ArgUtility.TryGetInt(args, 3, out int frame, out error) || !ArgUtility.TryGetOptionalInt(args, 4, out int row, out error)
            || !ArgUtility.TryGetOptionalInt(args, 5, out int w, out error, 16) || !ArgUtility.TryGetOptionalInt(args, 6, out int h, out error, 32))
        {
            context.LogErrorAndSkip(error);
            return;
        }
        Character? actor = name == "farmer" ? e.farmer : e.getActorByName(name);
        if (actor == null)
        {
            context.LogErrorAndSkip("no actor named " + name);
            return;
        }
        if (!unposed.ContainsKey(actor))
            unposed[actor] = actor.Sprite;
        var tex = Load(sheet);
        int perRow = Math.Max(1, tex.Width / w);
        actor.Sprite = new AnimatedSprite(sheet.Replace('\\', '/'), row * perRow + frame, w, h);
        actor.Sprite.StopAnimation();
        e.CurrentCommand++;
    }

    private static void UnposeCommand(Event e, string[] args, EventContext context)
    {
        string name = args.Length > 1 ? args[1] : "";
        Character? actor = name == "farmer" ? e.farmer : e.getActorByName(name);
        if (actor != null && unposed.Remove(actor, out var sprite))
            actor.Sprite = sprite;
        e.CurrentCommand++;
    }

    private static void OverlayCommand(Event e, string[] args, EventContext context)
    {
        if (!ArgUtility.TryGet(args, 1, out overlayKind, out string error, false) || !ArgUtility.TryGet(args, 2, out string sheet, out error, false)
            || !ArgUtility.TryGetInt(args, 3, out overlayFrame, out error) || !ArgUtility.TryGetFloat(args, 4, out overlayAlpha, out error))
        {
            context.LogErrorAndSkip(error);
            return;
        }
        overlay = Load(sheet);
        e.CurrentCommand++;
    }

    private static void TitleCommand(Event e, string[] args, EventContext context)
    {
        int episode = args.Length > 1 && int.TryParse(args[1], out int n) ? n : 1;
        TitleCard.Show(HollowStory.T("story.episode." + episode), episode);
        e.CurrentCommand++;
    }

    /// <summary>A card outside an event (after reading the last diary page): shown over the screen, then gone.</summary>
    public static void ShowCardNow(string file, int frame, int ms)
    {
        card = Load(Ev.Sheet(file));
        cardFrame = frame;
        cardStart = Now;
        cardUntil = Now + ms;
        outsideEvent = true;
    }

    private static bool outsideEvent;

    private static void ClearAll()
    {
        card = null;
        overlay = null;
        foreach (var (actor, sprite) in unposed)
            actor.Sprite = sprite;
        unposed.Clear();
    }

    private static void Draw(SpriteBatch b)
    {
        if (!Game1.eventUp && !outsideEvent)
            return;
        var screen = new Rectangle(0, 0, Game1.graphics.GraphicsDevice.Viewport.Width, Game1.graphics.GraphicsDevice.Viewport.Height);
        if (overlay != null)
        {
            if (overlayKind == "fog")
            {
                int frames = Math.Max(1, overlay.Width / 128);
                int f = (int)(Now / 400 % frames);
                int tileW = 128 * 8, tileH = 64 * 8;
                int shift = (int)(Now / 30 % tileW);
                for (int x = -shift; x < screen.Width; x += tileW)
                    b.Draw(overlay, new Rectangle(x, screen.Height - tileH, tileW, tileH), new Rectangle(f * 128, 0, 128, 64), Color.White * overlayAlpha);
            }
            else
                b.Draw(overlay, screen, new Rectangle(overlayFrame * 320, 0, 320, 180), Color.White * overlayAlpha);
        }
        if (card != null)
        {
            double t = Now - cardStart, left = cardUntil - Now;
            float alpha = (float)Math.Clamp(Math.Min(t / 300, left / 300), 0, 1);
            b.Draw(Game1.staminaRect, screen, Color.Black * alpha);
            float scale = Math.Min(screen.Width / 320f, screen.Height / 180f);
            var size = new Vector2(320, 180) * scale;
            b.Draw(card, new Rectangle((int)((screen.Width - size.X) / 2), (int)((screen.Height - size.Y) / 2), (int)size.X, (int)size.Y),
                new Rectangle(cardFrame * 320, 0, 320, 180), Color.White * alpha);
        }
    }
}
