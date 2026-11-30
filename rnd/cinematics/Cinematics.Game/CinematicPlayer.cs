using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Cinematics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;
using Blend = StardewAlchemy.Core.Cinematics.Blend;

namespace StardewAlchemy.Cinematics;

/// <summary>
/// Plays a <see cref="Cinematic"/> in the game: inside an event through the event command
/// <c>afterian.StardewAlchemy_Cinematic &lt;id&gt;</c> (the event waits on that command until the cinematic ends, so the
/// event keeps owning actors, dialogue, questions, skipping and its "seen" flag), or on its own with
/// <c>alchemy_cine &lt;id&gt;</c> in the SMAPI console.
///
/// Drawing happens after the world and before menus, so the game's dialogue boxes and question menus sit on top of
/// cinematic panels. Everything is local to the screen that plays it (split-screen safe): nothing is sent to other
/// players and nothing in the shared world changes.
///
/// Hook-up when promoted: one line in ModEntry.Entry, <c>CinematicPlayer.Register(helper, Monitor);</c>.
/// </summary>
public static class CinematicPlayer
{
    public const string Command = "afterian.StardewAlchemy_Cinematic";
    private const string SheetPrefix = "Mods/afterian.StardewAlchemy/";

    private sealed class Run
    {
        public Cinematic Cine { get; init; } = null!;
        public Event? Event { get; init; }
        public int EventCommand { get; init; }
        public float Time;
        public float LastCueTime = -1f;
        public bool Done;
        public CineFrame? Frame;
    }

    private static readonly PerScreen<Run?> Active = new();
    private static readonly Dictionary<string, Texture2D> Textures = new();
    private static IMonitor monitor = null!;
    private static Func<string, string, string> translate = (_, english) => english;

    public static bool Playing => Active.Value is { Done: false };

    public static void Register(IModHelper helper, IMonitor log)
    {
        monitor = log;
        translate = (key, english) => helper.Translation.Get(key).Default(english).ToString();
        Event.RegisterCommand(Command, OnEventCommand);
        helper.Events.GameLoop.UpdateTicked += (_, _) => Advance();
        helper.Events.Display.RenderedWorld += (_, e) => Draw(e.SpriteBatch);
        helper.Events.Input.ButtonPressed += (_, e) =>
        {
            // Standalone runs (console) stop on Escape; inside an event, the event's own skip button ends it.
            if (Active.Value is { Event: null } run && e.Button == SButton.Escape)
                run.Done = true;
        };
        helper.ConsoleCommands.Add("alchemy_cine", "Plays a prototype cinematic: alchemy_cine <id> (no id lists them).", (_, args) =>
        {
            if (args.Length == 0)
            {
                monitor.Log(string.Join(", ", HollowCinematics.All().Select(c => c.Id)), LogLevel.Info);
                return;
            }
            var cine = HollowCinematics.Get(args[0], translate);
            if (cine == null || !Context.IsWorldReady)
            {
                monitor.Log(cine == null ? $"No cinematic '{args[0]}'." : "Load a save first.", LogLevel.Warn);
                return;
            }
            Active.Value = new Run { Cine = cine };
        });
    }

    /// <summary>
    /// The event calls this every tick while the command is current. The first call starts the cinematic; once it
    /// has ended, the event moves on to its next command.
    /// </summary>
    private static void OnEventCommand(Event @event, string[] args, EventContext context)
    {
        var run = Active.Value;
        if (run == null || run.Event != @event || run.EventCommand != @event.CurrentCommand)
        {
            var cine = args.Length > 1 ? HollowCinematics.Get(args[1], translate) : null;
            if (cine == null)
            {
                monitor.Log($"Event {@event.id}: no cinematic '{(args.Length > 1 ? args[1] : "")}', skipping it.", LogLevel.Warn);
                @event.CurrentCommand++;
                return;
            }
            Active.Value = new Run { Cine = cine, Event = @event, EventCommand = @event.CurrentCommand };
            return;
        }
        if (run.Done)
        {
            Active.Value = null;
            @event.CurrentCommand++;
        }
    }

    private static void Advance()
    {
        var run = Active.Value;
        if (run == null || run.Done)
            return;
        // The event ended under us (skip button, warp): stop drawing.
        if (run.Event != null && Game1.CurrentEvent != run.Event)
        {
            Active.Value = null;
            return;
        }
        run.Time += (float)Game1.currentGameTime.ElapsedGameTime.TotalSeconds;
        float t = Math.Min(run.Time, run.Cine.Length);
        run.Frame = Evaluator.Frame(run.Cine, t, run.LastCueTime);
        run.LastCueTime = t;
        foreach (var cue in run.Frame.Cues)
            PlayCue(cue);
        if (run.Cine.WorldMode)
        {
            // World mode: the camera is the game's viewport (stage pixels are map pixels / 4).
            Game1.viewport.X = (int)(run.Frame.CameraX * 4 - Game1.viewport.Width / 2f);
            Game1.viewport.Y = (int)(run.Frame.CameraY * 4 - Game1.viewport.Height / 2f);
        }
        if (run.Time >= run.Cine.Length)
        {
            run.Done = true;
            if (run.Event == null)
                Active.Value = null;
        }
    }

    private static void PlayCue(Cue cue)
    {
        // Story sounds that aren't in the game yet are skipped (the sound list says which ones to add).
        if (!Game1.soundBank.Exists(cue.Name))
        {
            monitor.VerboseLog($"Cinematic cue {cue.Kind} {cue.Name} is not a game sound yet.");
            return;
        }
        if (cue.Kind == "music")
            Game1.changeMusicTrack(cue.Name);
        else
            Game1.playSound(cue.Name);
    }

    // ---------------------------------------------------------------- drawing

    private static void Draw(SpriteBatch b)
    {
        var run = Active.Value;
        if (run?.Frame is not { } frame)
            return;
        int vw = Game1.viewport.Width, vh = Game1.viewport.Height;
        // Fit the 320x180 canvas to the screen; on the Steam Deck (1280x800 at 100% zoom) that is exactly 4x.
        float s = MathF.Min(vw / (float)Cinematic.CanvasW, vh / (float)Cinematic.CanvasH);
        if (s >= 1)
            s = MathF.Floor(s * 4) / 4; // quarter steps keep the pixel art even
        var origin = new Vector2((vw - Cinematic.CanvasW * s) / 2, (vh - Cinematic.CanvasH * s) / 2);

        if (!run.Cine.WorldMode)
            b.Draw(Game1.staminaRect, new Rectangle(0, 0, vw, vh), Color.Black);

        var blend = Blend.Normal;
        foreach (var op in frame.Ops)
        {
            if (op.Blend != blend)
            {
                Restart(b, op.Blend);
                blend = op.Blend;
            }
            switch (op.Kind)
            {
                case "sprite":
                    DrawSprite(b, op, origin, s);
                    break;
                case "tiles":
                    if (run.Cine.TileMaps.FirstOrDefault(m => m.Id == op.Sheet) is { } map)
                        DrawTiles(b, map, op, origin, s, vw, vh);
                    break;
                // "box" is an actor the game draws itself (the event's farmer and villagers), so nothing here.
            }
        }
        if (blend != Blend.Normal)
            Restart(b, Blend.Normal);

        var full = new Rectangle(0, 0, vw, vh);
        if (frame.Flash > 0)
            b.Draw(Game1.staminaRect, full, Color.White * frame.Flash);
        // Letterbox bars, plus whatever the canvas doesn't cover on this screen's shape.
        int bar = (int)(origin.Y + frame.Letterbox * s);
        if (bar > 0)
        {
            b.Draw(Game1.staminaRect, new Rectangle(0, 0, vw, bar), Color.Black);
            b.Draw(Game1.staminaRect, new Rectangle(0, vh - bar, vw, bar), Color.Black);
        }
        foreach (var text in frame.Texts)
            DrawText(b, text, origin, s);
        if (frame.Fade > 0)
            b.Draw(Game1.staminaRect, full, Color.Black * Math.Min(1, frame.Fade));
    }

    private static void Restart(SpriteBatch b, Blend blend)
    {
        b.End();
        b.Begin(SpriteSortMode.Deferred, blend == Blend.Additive ? BlendState.Additive : BlendState.AlphaBlend, SamplerState.PointClamp);
    }

    private static Texture2D Sheet(string name)
    {
        if (!Textures.TryGetValue(name, out var tex))
            Textures[name] = tex = Game1.content.Load<Texture2D>(SheetPrefix + name);
        return tex;
    }

    private static Color Tint(uint rgb, float alpha) =>
        new Color((int)(rgb >> 16 & 0xFF), (int)(rgb >> 8 & 0xFF), (int)(rgb & 0xFF)) * Math.Clamp(alpha, 0, 1);

    private static void DrawSprite(SpriteBatch b, DrawOp op, Vector2 origin, float s)
    {
        var src = new Rectangle(op.Sx, op.Sy, op.Sw, op.Sh);
        float scale = op.Scale * s;
        var effects = op.FlipX ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (op.Rotation == 0)
        {
            b.Draw(Sheet(op.Sheet), origin + new Vector2(op.Dx, op.Dy) * s, src, Tint(op.Color, op.Alpha), 0, Vector2.Zero, scale, effects, 0);
            return;
        }
        // Rotate about the layer's anchor: draw at the pivot with the pivot's place in the frame as the origin.
        var pivotInFrame = new Vector2(op.Px - op.Dx, op.Py - op.Dy) / op.Scale;
        b.Draw(Sheet(op.Sheet), origin + new Vector2(op.Px, op.Py) * s, src, Tint(op.Color, op.Alpha), op.Rotation, pivotInFrame, scale, effects, 0);
    }

    private static void DrawTiles(SpriteBatch b, TileMap map, DrawOp op, Vector2 origin, float s, int vw, int vh)
    {
        var tex = Sheet(map.Sheet);
        float size = map.Tile * op.Scale * s;
        var color = Tint(op.Color, op.Alpha);
        var topLeft = origin + new Vector2(op.Dx, op.Dy) * s;
        for (int y = 0; y < map.Height; y++)
        {
            float py = topLeft.Y + y * size;
            if (py > vh || py + size < 0)
                continue;
            for (int x = 0; x < map.Width; x++)
            {
                float px = topLeft.X + x * size;
                if (px > vw || px + size < 0)
                    continue;
                int n = map.Tiles[y * map.Width + x];
                var src = new Rectangle(n % map.Columns * map.Tile, n / map.Columns * map.Tile, map.Tile, map.Tile);
                // Round positions and grow by one pixel so tiles never show seams while the camera zooms.
                b.Draw(tex, new Rectangle((int)px, (int)py, (int)MathF.Ceiling(size) + 1, (int)MathF.Ceiling(size) + 1), src, color);
            }
        }
    }

    private static void DrawText(SpriteBatch b, TextOp text, Vector2 origin, float s)
    {
        var font = Game1.dialogueFont;
        switch (text.Style)
        {
            case "spirit":
            {
                // The spirit box (row 151) as a nine-slice, then the words letter by letter, each one shaking.
                int w = (int)(280 * s), h = (int)(40 * s);
                int left = (int)(origin.X + (text.X - 140) * s), top = (int)(origin.Y + text.Y * s);
                IClickableMenu.drawTextureBox(b, Sheet("spirit-textbox"), new Rectangle(0, 0, 48, 48), left, top, w, h, Color.White, s, drawShadow: false);
                float scale = 7 * s / font.LineSpacing * 1.4f;
                var pos = new Vector2(left + 12 * s, top + 9 * s);
                for (int i = 0; i < text.Shown.Length; i++)
                {
                    string ch = text.Shown[i].ToString();
                    float cw = font.MeasureString(ch).X * scale;
                    if (ch == " " && pos.X + cw * 6 > left + w - 12 * s)
                    {
                        pos = new Vector2(left + 12 * s, pos.Y + 10 * s);
                        continue;
                    }
                    var jitter = new Vector2(MathF.Sin(text.Age * 31 + i * 1.7f), MathF.Cos(text.Age * 27 + i * 2.3f)) * text.Shake * s;
                    b.DrawString(font, ch, pos + jitter + new Vector2(s / 2), new Color(70, 40, 160), 0, Vector2.Zero, scale, SpriteEffects.None, 0);
                    b.DrawString(font, ch, pos + jitter, new Color(216, 204, 255), 0, Vector2.Zero, scale, SpriteEffects.None, 0);
                    pos.X += cw;
                }
                break;
            }
            case "bossname":
            {
                float scale = 6 * s / font.LineSpacing * 1.4f;
                var size = font.MeasureString(text.Shown) * scale;
                var pos = origin + new Vector2(text.X, text.Y) * s - size / 2;
                Utility.drawTextWithShadow(b, text.Shown, font, pos, new Color(239, 230, 255), scale);
                break;
            }
            // "dialogue" lines are the event's own speak commands in the game; only the preview draws them.
        }
    }
}
