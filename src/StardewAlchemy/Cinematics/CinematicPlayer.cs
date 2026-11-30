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
/// Shots are made for the Steam Deck: at most 1280x720 (<see cref="CinematicWindow"/>). On bigger screens a staged
/// shot plays in a framed window over the dimmed game. See docs/cinematics.md.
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
    private static IModHelper helper = null!;
    private static Func<string, string, string> translate = (_, english) => english;

    public static bool Playing => Active.Value is { Done: false };

    /// <summary>Seconds into the shot playing on this screen (0 when none).</summary>
    public static float Time => Active.Value?.Time ?? 0f;

    /// <summary>Plays a shot on its own (no event), as <c>alchemy_cine</c> does. False if it's unknown or its art is missing.</summary>
    public static bool Play(string id)
    {
        if (!Context.IsWorldReady || Load(id, "Cinematic") is not { } cine)
            return false;
        Active.Value = new Run { Cine = cine };
        return true;
    }

    /// <summary>Stops a shot played on its own.</summary>
    public static void Stop()
    {
        if (Active.Value is { Event: null })
            Active.Value = null;
        SyncHud();
    }

    public static void Register(IModHelper modHelper, IMonitor log)
    {
        helper = modHelper;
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
        helper.Events.GameLoop.GameLaunched += (_, _) => CinematicPlayTests.Register(helper);
        helper.ConsoleCommands.Add("alchemy_cine", "Plays a cinematic shot on its own: alchemy_cine <id> (no id lists them). Escape stops it.", (_, args) =>
        {
            if (args.Length == 0)
            {
                monitor.Log(string.Join(", ", HollowCinematics.All().Select(c => c.Id)), LogLevel.Info);
                return;
            }
            if (!Context.IsWorldReady)
            {
                monitor.Log("Load a save first.", LogLevel.Warn);
                return;
            }
            Play(args[0]);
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
            var cine = Load(args.Length > 1 ? args[1] : "", $"Event {@event.id}");
            if (cine == null)
            {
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

    private static readonly PerScreen<bool> HidHud = new();

    /// <summary>A shot played on its own hides the HUD (clock, toolbar) while it plays; events already hide it.</summary>
    private static void SyncHud()
    {
        bool hide = Active.Value is { Event: null, Done: false };
        if (hide && !HidHud.Value && Game1.displayHUD)
        {
            Game1.displayHUD = false;
            HidHud.Value = true;
        }
        else if (!hide && HidHud.Value)
        {
            Game1.displayHUD = true;
            HidHud.Value = false;
        }
    }

    private static void Advance()
    {
        SyncHud();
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
        SyncHud();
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

    /// <summary>Additive light for the game's premultiplied textures (BlendState.Additive would square the alpha and dim it).</summary>
    private static readonly BlendState AddLight = new()
    {
        ColorSourceBlend = Microsoft.Xna.Framework.Graphics.Blend.One,
        ColorDestinationBlend = Microsoft.Xna.Framework.Graphics.Blend.One,
        AlphaSourceBlend = Microsoft.Xna.Framework.Graphics.Blend.One,
        AlphaDestinationBlend = Microsoft.Xna.Framework.Graphics.Blend.One,
    };

    private static readonly RasterizerState Clip = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    private static void Draw(SpriteBatch b)
    {
        var run = Active.Value;
        if (run?.Frame is not { } frame)
            return;
        // The world batch draws in zoomed pixels; the window is sized in real screen pixels (CinematicWindow).
        float zoom = Math.Max(0.1f, Game1.options.zoomLevel);
        int vw = Game1.viewport.Width, vh = Game1.viewport.Height;
        var layout = CinematicWindow.Fit(vw * zoom, vh * zoom);
        float s = layout.Scale / zoom;
        var origin = new Vector2(layout.X / zoom, layout.Y / zoom);
        var window = new Rectangle((int)origin.X, (int)origin.Y, (int)MathF.Ceiling(layout.W / zoom), (int)MathF.Ceiling(layout.H / zoom));
        var full = new Rectangle(0, 0, vw, vh);
        bool staged = !run.Cine.WorldMode;

        if (staged)
        {
            if (layout.Windowed)
            {
                // Bigger than a Steam Deck: the game stays visible, dimmed, around a framed window.
                b.Draw(Game1.staminaRect, full, Color.Black * 0.75f);
                DrawWindowFrame(b, window, s);
            }
            else
                b.Draw(Game1.staminaRect, full, Color.Black);
        }

        // Everything in the shot is clipped to its window.
        var device = Game1.graphics.GraphicsDevice;
        var oldScissor = device.ScissorRectangle;
        if (staged)
            device.ScissorRectangle = Rectangle.Intersect(window, device.Viewport.Bounds);
        var blend = Blend.Normal;
        Begin(b, blend, staged);
        if (staged)
            b.Draw(Game1.staminaRect, window, Color.Black);
        foreach (var op in frame.Ops)
        {
            if (op.Blend != blend)
            {
                blend = op.Blend;
                Begin(b, blend, staged);
            }
            switch (op.Kind)
            {
                case "sprite":
                    DrawSprite(b, op, origin, s);
                    break;
                case "tiles":
                    if (run.Cine.TileMaps.FirstOrDefault(m => m.Id == op.Sheet) is { } map)
                        DrawTiles(b, map, op, origin, s, window);
                    break;
                // "box" is an actor the game draws itself (the event's farmer and villagers), so nothing here.
            }
        }
        if (blend != Blend.Normal)
            Begin(b, Blend.Normal, staged);

        var area = staged ? window : full;
        if (frame.Flash > 0)
            b.Draw(Game1.staminaRect, area, Color.White * frame.Flash);
        int bar = (int)(frame.Letterbox * s);
        if (bar > 0)
        {
            b.Draw(Game1.staminaRect, new Rectangle(area.X, area.Y, area.Width, bar), Color.Black);
            b.Draw(Game1.staminaRect, new Rectangle(area.X, area.Bottom - bar, area.Width, bar), Color.Black);
        }
        foreach (var text in frame.Texts)
            DrawText(b, text, origin, s);
        if (frame.Fade > 0)
            b.Draw(Game1.staminaRect, area, Color.Black * Math.Min(1, frame.Fade));

        // Back to the world batch as SMAPI gave it.
        b.End();
        device.ScissorRectangle = oldScissor;
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
    }

    private static void Begin(SpriteBatch b, Blend blend, bool clip)
    {
        b.End();
        b.Begin(SpriteSortMode.Deferred, blend == Blend.Additive ? AddLight : BlendState.AlphaBlend, SamplerState.PointClamp,
            rasterizerState: clip ? Clip : null);
    }

    /// <summary>
    /// The window's frame on screens bigger than a Steam Deck: the art team's <c>cinematic-window.png</c> (a 48x48
    /// nine-slice, see docs/cinematics.md) when it exists, otherwise a plain stand-in edge.
    /// </summary>
    private static void DrawWindowFrame(SpriteBatch b, Rectangle window, float s)
    {
        if (HasSheet("cinematic-window"))
        {
            int edge = (int)(8 * s);
            IClickableMenu.drawTextureBox(b, Sheet("cinematic-window"), new Rectangle(0, 0, 48, 48), window.X - edge, window.Y - edge,
                window.Width + edge * 2, window.Height + edge * 2, Color.White, s, drawShadow: false);
            return;
        }
        int w = Math.Max(2, (int)(s / 2));
        var c = new Color(90, 84, 110);
        b.Draw(Game1.staminaRect, new Rectangle(window.X - w, window.Y - w, window.Width + w * 2, w), c);
        b.Draw(Game1.staminaRect, new Rectangle(window.X - w, window.Bottom, window.Width + w * 2, w), c);
        b.Draw(Game1.staminaRect, new Rectangle(window.X - w, window.Y, w, window.Height), c);
        b.Draw(Game1.staminaRect, new Rectangle(window.Right, window.Y, w, window.Height), c);
    }

    private static bool HasSheet(string name) =>
        Textures.ContainsKey(name) || helper.GameContent.DoesAssetExist<Texture2D>(helper.GameContent.ParseAssetName(SheetPrefix + name));

    /// <summary>A shot ready to play, or null (logged) when it is unknown or its art is missing, so the event just goes on.</summary>
    private static Cinematic? Load(string id, string where)
    {
        var cine = HollowCinematics.Get(id, translate);
        if (cine == null)
        {
            monitor.Log($"{where}: no cinematic '{id}', skipping it.", LogLevel.Warn);
            return null;
        }
        var missing = cine.Sheets().Where(sheet => !HasSheet(sheet)).ToList();
        if (missing.Count > 0)
        {
            monitor.Log($"{where}: cinematic '{id}' skipped, missing art: {string.Join(", ", missing)}.", LogLevel.Warn);
            return null;
        }
        return cine;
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

    private static void DrawTiles(SpriteBatch b, TileMap map, DrawOp op, Vector2 origin, float s, Rectangle window)
    {
        var tex = Sheet(map.Sheet);
        float size = map.Tile * op.Scale * s;
        var color = Tint(op.Color, op.Alpha);
        var topLeft = origin + new Vector2(op.Dx, op.Dy) * s;
        for (int y = 0; y < map.Height; y++)
        {
            float py = topLeft.Y + y * size;
            if (py > window.Bottom || py + size < window.Y)
                continue;
            for (int x = 0; x < map.Width; x++)
            {
                float px = topLeft.X + x * size;
                if (px > window.Right || px + size < window.X)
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
