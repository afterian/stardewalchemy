namespace StardewAlchemy.Core.Cinematics;

/// <summary>
/// Where a layer lives.
/// <list type="bullet">
/// <item><see cref="Screen"/>: the 320x180 canvas (full-screen cards, letterbox, boss bar). The camera doesn't move it.</item>
/// <item><see cref="Stage"/>: stage pixels, 16 per tile (the art's own pixels). The camera moves, zooms and shakes it,
/// scaled by <see cref="Layer.Parallax"/>. In the game's world mode, stage pixels are the location's map pixels / 4.</item>
/// </list>
/// </summary>
public enum Space { Screen, Stage }

public enum Blend { Normal, Additive }

/// <summary>A sound or music change at a time. The game plays it; the preview lists it.</summary>
public sealed record Cue(float Time, string Kind, string Name);

/// <summary>A named moment, for keyframe review and for linking a beat in docs/story to a time.</summary>
public sealed record Mark(float Time, string Name, string Look);

/// <summary>Text the cinematic draws itself (not the game's dialogue box).</summary>
public sealed record TextCue(float Start, float End, string Text, string Style, float X, float Y,
    float CharsPerSecond = 30f, float Shake = 0f, Space Space = Space.Screen);

/// <summary>A grid of tiles from a sheet (a stand-in backdrop before the real map exists, or a full illustrated stage).</summary>
public sealed record TileMap(string Id, string Sheet, int Tile, int Columns, int Width, int Height, int[] Tiles, float Z = 0f, float Brightness = 1f);

/// <summary>
/// One drawn thing: a frame of a sprite sheet, animated by tracks. Frames are numbered left to right, then down,
/// with <see cref="Cols"/> frames per row (one row by default).
/// </summary>
public sealed class Layer
{
    public string Id { get; }
    public string Sheet { get; }
    public int FrameW { get; }
    public int FrameH { get; }
    public Space Space { get; }
    public float Z { get; set; }
    public int Cols { get; set; } = int.MaxValue;
    public float Parallax { get; set; } = 1f;
    public Blend Blend { get; set; } = Blend.Normal;
    public bool FlipX { get; set; }
    /// <summary>Anchor inside the frame, 0..1 (default bottom centre: feet on the ground).</summary>
    public float OriginX { get; set; } = 0.5f;
    public float OriginY { get; set; } = 1f;
    /// <summary>A fixed source rectangle (atlas pieces such as the boss bar); overrides frames.</summary>
    public (int X, int Y, int W, int H)? Src { get; set; }
    /// <summary>Shown only between these times.</summary>
    public float From { get; set; } = float.NegativeInfinity;
    public float To { get; set; } = float.PositiveInfinity;

    public Track X { get; } = new();
    public Track Y { get; } = new();
    public Track Scale { get; } = new(1f);
    public Track Alpha { get; } = new(1f);
    public Track Rotation { get; } = new();
    /// <summary>Multiplies the colour: 1 = as drawn, 0.2 = deep shadow.</summary>
    public Track Brightness { get; } = new(1f);
    /// <summary>The frame number (rounded down). Ignored while an <see cref="Anim"/> covers the time.</summary>
    public Track Frame { get; } = new();
    /// <summary>Scrolls a repeating strip sideways (fog); 0 means no tiling.</summary>
    public Track ScrollX { get; } = new();
    public bool TileX { get; set; }
    /// <summary>Tint colour (0xRRGGBB), multiplied with <see cref="Brightness"/>.</summary>
    public uint Tint { get; set; } = 0xFFFFFF;

    /// <summary>
    /// Light window in stage pixels: inside it the layer is drawn at full brightness, outside at
    /// <see cref="ShadowBrightness"/> (the Hollow Wolf stepping out of the dark: only the part in the shaft is solid).
    /// </summary>
    public (float X0, float Y0, float X1, float Y1)? LitWindow { get; set; }
    public float ShadowBrightness { get; set; } = 0.18f;

    /// <summary>Only the part inside this canvas rectangle shows (a painting zooming inside its still frame).</summary>
    public (float X0, float Y0, float X1, float Y1)? Clip { get; set; }
    /// <summary>Moves the top edge of the light window (a reveal from the paws up); unused with no keys.</summary>
    public Track LitTop { get; } = new();

    internal readonly List<Anim> Anims = new();

    public Layer(string id, string sheet, int frameW, int frameH, Space space)
    {
        Id = id;
        Sheet = sheet;
        FrameW = frameW;
        FrameH = frameH;
        Space = space;
    }

    /// <summary>Play frames at a rate between two times (loop or hold the last frame).</summary>
    public Layer Play(float from, float to, int[] frames, float fps, bool loop = true)
    {
        Anims.Add(new Anim(from, to, frames, fps, loop));
        return this;
    }

    public Layer At(float x, float y) { X.Set(0, x); Y.Set(0, y); return this; }
    public Layer Window(float from, float to) { From = from; To = to; return this; }
    public Layer Origin(float x, float y) { OriginX = x; OriginY = y; return this; }

    /// <summary>Fade in over <paramref name="inTime"/> from <paramref name="start"/>, and out ending at <paramref name="end"/>.</summary>
    public Layer FadeInOut(float start, float inTime, float end, float outTime, float peak = 1f)
    {
        Alpha.Set(start, 0).Set(start + inTime, peak, Ease.InOutQuad).Set(end - outTime, peak).Set(end, 0, Ease.InOutQuad);
        From = start;
        To = end;
        return this;
    }

    internal int FrameAt(float t)
    {
        for (int i = Anims.Count - 1; i >= 0; i--)
        {
            var a = Anims[i];
            if (t < a.From || t >= a.To)
                continue;
            int n = (int)MathF.Floor((t - a.From) * a.Fps);
            return a.Frames[a.Loop ? n % a.Frames.Length : Math.Min(n, a.Frames.Length - 1)];
        }
        // After an anim that holds, keep its last frame until a frame key says otherwise.
        var held = Anims.Where(a => !a.Loop && t >= a.To).OrderBy(a => a.To).LastOrDefault();
        if (held != null && (Frame.Keys.Count == 0 || Frame.LastTime < held.To))
            return held.Frames[^1];
        return (int)MathF.Floor(Frame.At(t));
    }

    internal sealed record Anim(float From, float To, int[] Frames, float Fps, bool Loop);
}

/// <summary>
/// Deterministic particles (dust motes, spirit motes, fireflies, pebbles): the same time always gives the same
/// picture, so scrubbing, skipping and the offline preview all agree. No state, no allocation per particle.
/// </summary>
public sealed record Emitter(string Id, string Sheet, int FrameW, int FrameH, int Frames, Space Space, float Z,
    float X0, float Y0, float X1, float Y1, int Count, float Life, float Vx, float Vy, float Jitter,
    float From, float To, float Alpha = 1f, int Seed = 1, Blend Blend = Blend.Additive, float Fps = 8f);

/// <summary>The camera over the stage: centre point in stage pixels, zoom, and shake in canvas pixels.</summary>
public sealed class Camera
{
    public Track X { get; } = new(160f);
    public Track Y { get; } = new(90f);
    public Track Zoom { get; } = new(1f);
    public Track Shake { get; } = new();

    /// <summary>A shake that starts at <paramref name="amount"/> canvas pixels and dies out over <paramref name="length"/>.</summary>
    public Camera Hit(float time, float amount, float length)
    {
        // Tracks hold their first key's value before it, so a first shake needs a calm key before it.
        if (Shake.Keys.Count == 0 || Shake.Keys[0].Time > time)
            Shake.Set(0, 0);
        Shake.Cut(time, amount).Set(time + length, 0, Ease.OutQuad);
        return this;
    }
}

/// <summary>
/// A premium cutscene shot: layers, particles, tiles, text, camera, letterbox and fades on one timeline, drawn on a
/// 320x180 canvas that the game scales to the screen. Played by an event command (the event waits for it), so the
/// vanilla event still owns actors, dialogue, questions, skipping and the "seen" flag.
/// </summary>
public sealed class Cinematic
{
    public const int CanvasW = 320;
    public const int CanvasH = 180;

    public string Id { get; }
    public string Title { get; }
    public float Length { get; }
    /// <summary>World mode: the stage is the event's live map (camera drives the viewport); staged mode: our own backdrop.</summary>
    public bool WorldMode { get; init; }
    /// <summary>
    /// Overlay: drawn over the live event without a backdrop and without moving its camera (episode title cards).
    /// </summary>
    public bool Overlay { get; init; }
    /// <summary>The event goes on while it plays (with "async" on the event command); for overlays.</summary>
    public bool Async { get; init; }
    /// <summary>Stage size in stage pixels; when set, the camera never shows past its edges.</summary>
    public (float W, float H)? StageSize { get; init; }

    public Camera Camera { get; } = new();
    /// <summary>Letterbox bar height in canvas pixels.</summary>
    public Track Letterbox { get; } = new();
    /// <summary>0 = clear, 1 = black.</summary>
    public Track Fade { get; } = new();
    /// <summary>0 = none, 1 = white screen flash.</summary>
    public Track Flash { get; } = new();

    public List<Layer> Layers { get; } = new();
    public List<Emitter> Emitters { get; } = new();
    public List<TileMap> TileMaps { get; } = new();
    public List<TextCue> Texts { get; } = new();
    public List<Cue> Cues { get; } = new();
    public List<Mark> Marks { get; } = new();

    public Cinematic(string id, string title, float length)
    {
        Id = id;
        Title = title;
        Length = length;
    }

    public Layer Sprite(string id, string sheet, int frameW, int frameH, Space space, float z)
    {
        var layer = new Layer(id, sheet, frameW, frameH, space) { Z = z };
        Layers.Add(layer);
        return layer;
    }

    /// <summary>A full-screen 320x180 card (frame <paramref name="frame"/> of a strip of cards), anchored at its centre.</summary>
    public Layer Card(string id, string sheet, int frame, float z)
    {
        var layer = Sprite(id, sheet, CanvasW, CanvasH, Space.Screen, z).Origin(0.5f, 0.5f).At(CanvasW / 2f, CanvasH / 2f);
        layer.Frame.Set(0, frame);
        return layer;
    }

    public Cinematic Sound(float time, string name) { Cues.Add(new Cue(time, "sound", name)); return this; }
    public Cinematic Music(float time, string name) { Cues.Add(new Cue(time, "music", name)); return this; }
    public Cinematic Beat(float time, string name, string look) { Marks.Add(new Mark(time, name, look)); return this; }

    public Cinematic Say(float start, float end, string text, string style, float x, float y, float cps = 30f, float shake = 0f)
    {
        Texts.Add(new TextCue(start, end, text, style, x, y, cps, shake));
        return this;
    }

    /// <summary>Every sheet the cinematic draws, for preloading and the art checks.</summary>
    public IEnumerable<string> Sheets() =>
        Layers.Select(l => l.Sheet).Concat(Emitters.Select(e => e.Sheet)).Concat(TileMaps.Select(m => m.Sheet))
            .Where(s => !s.StartsWith('#')).Distinct();
}
