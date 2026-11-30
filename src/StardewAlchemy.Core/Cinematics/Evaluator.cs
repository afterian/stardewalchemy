namespace StardewAlchemy.Core.Cinematics;

/// <summary>
/// One thing to draw this frame, in canvas pixels (320x180). The game multiplies by its screen scale, the preview by
/// its canvas scale. Kind "sprite": source rectangle of <see cref="Sheet"/> drawn with its top-left at (Dx, Dy) at
/// <see cref="Scale"/> canvas pixels per art pixel, rotated by <see cref="Rotation"/> about (Px, Py).
/// Kind "tiles": the tile map <see cref="Sheet"/> drawn with its top-left at (Dx, Dy) at <see cref="Scale"/>.
/// Kind "box": a placeholder rectangle (Sheet is its label), for actors the game draws itself.
/// </summary>
public sealed record DrawOp(string Kind, string Sheet, int Sx, int Sy, int Sw, int Sh, float Dx, float Dy, float Scale,
    float Rotation, float Px, float Py, float Alpha, uint Color, Blend Blend, bool FlipX, float Z);

/// <summary>Text to draw this frame: the letters shown so far, where, in which style, how shaky.</summary>
public sealed record TextOp(string Shown, string Full, string Style, float X, float Y, float Shake, float Age);

public sealed record CineFrame(float Time, IReadOnlyList<DrawOp> Ops, IReadOnlyList<TextOp> Texts,
    float Letterbox, float Fade, float Flash, IReadOnlyList<Cue> Cues, float CameraX, float CameraY, float Zoom);

public static class Evaluator
{
    /// <summary>
    /// Everything on screen at time <paramref name="t"/>, sorted back to front, plus the cues that fire after
    /// <paramref name="since"/> up to <paramref name="t"/>. Pure: the same time always gives the same frame.
    /// </summary>
    public static CineFrame Frame(Cinematic c, float t, float since = float.NaN)
    {
        float camX = c.Camera.X.At(t), camY = c.Camera.Y.At(t), zoom = c.Camera.Zoom.At(t);
        if (c.StageSize is { } stage)
        {
            float hw = Cinematic.CanvasW / 2f / zoom, hh = Cinematic.CanvasH / 2f / zoom;
            camX = stage.W <= hw * 2 ? stage.W / 2 : Math.Clamp(camX, hw, stage.W - hw);
            camY = stage.H <= hh * 2 ? stage.H / 2 : Math.Clamp(camY, hh, stage.H - hh);
        }
        float shake = c.Camera.Shake.At(t);
        float shakeX = shake * Noise(t * 37f, 1), shakeY = shake * Noise(t * 41f, 2);
        var ops = new List<DrawOp>(64);

        foreach (var map in c.TileMaps)
        {
            var (x, y, s) = ToCanvas(c, Space.Stage, 1f, 0, 0, camX, camY, zoom, shakeX, shakeY);
            uint col = Shade(0xFFFFFF, map.Brightness);
            ops.Add(new DrawOp("tiles", map.Id, 0, 0, map.Width * map.Tile, map.Height * map.Tile, x, y, s, 0, x, y, 1, col, Blend.Normal, false, map.Z));
        }

        foreach (var l in c.Layers)
        {
            int first = ops.Count;
            try
            {
                if (t < l.From || t > l.To)
                    continue;
                float alpha = l.Alpha.At(t);
                if (alpha <= 0.001f)
                    continue;
                int frame = l.FrameAt(t);
                int sx, sy, sw, sh;
                if (l.Src is { } src)
                    (sx, sy, sw, sh) = src;
                else
                {
                    int cols = Math.Max(1, l.Cols);
                    sx = frame % cols * l.FrameW;
                    sy = frame / cols * l.FrameH;
                    sw = l.FrameW;
                    sh = l.FrameH;
                }
                float lx = l.X.At(t), ly = l.Y.At(t), ls = l.Scale.At(t), rot = l.Rotation.At(t);
                float scroll = l.ScrollX.At(t);
                uint color = Shade(l.Tint, l.Brightness.At(t));
                string kind = l.Sheet.StartsWith('#') ? "box" : "sprite";
                string sheet = kind == "box" ? l.Sheet[1..] : l.Sheet;

                // Top-left of the frame in the layer's own space, before the camera.
                float left = lx - l.OriginX * sw * ls, top = ly - l.OriginY * sh * ls;
                var (cx, cy, cs) = ToCanvas(c, l.Space, l.Parallax, left, top, camX, camY, zoom, shakeX, shakeY);
                var (px, py, _) = ToCanvas(c, l.Space, l.Parallax, lx, ly, camX, camY, zoom, shakeX, shakeY);
                float scale = ls * cs;

                if (l.TileX)
                {
                    // A repeating strip across the canvas (fog banks): draw enough copies to cover it.
                    float w = sw * scale;
                    float start = cx + scroll * cs;
                    start -= MathF.Ceiling(start / w) * w;
                    for (float x = start; x < Cinematic.CanvasW; x += w)
                        ops.Add(new DrawOp(kind, sheet, sx, sy, sw, sh, x, cy, scale, 0, x, cy, alpha, color, l.Blend, l.FlipX, l.Z));
                    continue;
                }

                if (l.LitWindow is { } win && rot == 0 && l.Space == Space.Stage)
                {
                    // Whole body in shadow, then the part inside the light window at full brightness.
                    ops.Add(new DrawOp(kind, sheet, sx, sy, sw, sh, cx, cy, scale, 0, px, py, alpha, Shade(l.Tint, l.ShadowBrightness), l.Blend, l.FlipX, l.Z));
                    float litTop = l.LitTop.Keys.Count > 0 ? l.LitTop.At(t) : win.Y0;
                    // A soft edge: three thin see-through bands above the light line, then the solid lit part.
                    (float lift, float a)[] bands = { (6, 0.3f), (4, 0.4f), (2, 0.5f), (0, 1f) };
                    foreach (var (lift, bandAlpha) in bands)
                    {
                        float x0 = Math.Max(win.X0, left), y0 = Math.Max(litTop - lift, top);
                        float x1 = Math.Min(win.X1, left + sw * ls), y1 = Math.Min(win.Y1, top + sh * ls);
                        if (x1 <= x0 || y1 <= y0)
                            continue;
                        int a0 = (int)MathF.Floor((x0 - left) / ls), b0 = (int)MathF.Floor((y0 - top) / ls);
                        int a1 = (int)MathF.Ceiling((x1 - left) / ls), b1 = (int)MathF.Ceiling((y1 - top) / ls);
                        int srcX = l.FlipX ? sx + (sw - a1) : sx + a0;
                        var (dx, dy, _) = ToCanvas(c, l.Space, l.Parallax, left + a0 * ls, top + b0 * ls, camX, camY, zoom, shakeX, shakeY);
                        ops.Add(new DrawOp(kind, sheet, srcX, sy + b0, a1 - a0, b1 - b0, dx, dy, scale, 0, dx, dy, alpha * bandAlpha, color, l.Blend, l.FlipX, l.Z + 0.001f));
                    }
                    continue;
                }

                ops.Add(new DrawOp(kind, sheet, sx, sy, sw, sh, cx, cy, scale, rot, px, py, alpha, color, l.Blend, l.FlipX, l.Z));
            }
            finally
            {
                // A layer with a clip only shows inside it (a zoomed painting inside its still frame).
                if (l.Clip is { } clip)
                    ClipOps(ops, first, clip);
            }
        }

        foreach (var e in c.Emitters)
            EmitParticles(c, e, t, camX, camY, zoom, shakeX, shakeY, ops);

        // Stable: layers with the same Z keep the order they were added in.
        var sorted = ops.OrderBy(o => o.Z).ToList();

        var texts = new List<TextOp>();
        foreach (var tx in c.Texts)
        {
            if (t < tx.Start || t > tx.End)
                continue;
            int n = Math.Min(tx.Text.Length, (int)((t - tx.Start) * tx.CharsPerSecond));
            float x = tx.X, y = tx.Y;
            if (tx.Space == Space.Stage)
                (x, y, _) = ToCanvas(c, Space.Stage, 1, x, y, camX, camY, zoom, shakeX, shakeY);
            texts.Add(new TextOp(tx.Text[..n], tx.Text, tx.Style, x, y, tx.Shake, t - tx.Start));
        }

        var cues = float.IsNaN(since)
            ? (IReadOnlyList<Cue>)Array.Empty<Cue>()
            : c.Cues.Where(q => q.Time > since && q.Time <= t).ToList();

        return new CineFrame(t, sorted, texts, c.Letterbox.At(t), c.Fade.At(t), c.Flash.At(t), cues, camX, camY, zoom);
    }

    /// <summary>Cuts the ops from <paramref name="first"/> on to a canvas rectangle, trimming whole art pixels.</summary>
    private static void ClipOps(List<DrawOp> ops, int first, (float X0, float Y0, float X1, float Y1) clip)
    {
        for (int i = ops.Count - 1; i >= first; i--)
        {
            var o = ops[i];
            if (o.Rotation != 0 || o.Kind == "tiles" || o.Scale <= 0)
                continue;
            float w = o.Sw * o.Scale, h = o.Sh * o.Scale;
            if (o.Dx >= clip.X0 && o.Dy >= clip.Y0 && o.Dx + w <= clip.X1 && o.Dy + h <= clip.Y1)
                continue;
            int left = Math.Max(0, (int)MathF.Ceiling((clip.X0 - o.Dx) / o.Scale));
            int top = Math.Max(0, (int)MathF.Ceiling((clip.Y0 - o.Dy) / o.Scale));
            int right = Math.Max(0, (int)MathF.Ceiling((o.Dx + w - clip.X1) / o.Scale));
            int bottom = Math.Max(0, (int)MathF.Ceiling((o.Dy + h - clip.Y1) / o.Scale));
            int sw = o.Sw - left - right, sh = o.Sh - top - bottom;
            if (sw <= 0 || sh <= 0)
            {
                ops.RemoveAt(i);
                continue;
            }
            int sx = o.FlipX ? o.Sx + right : o.Sx + left;
            float dx = o.Dx + left * o.Scale, dy = o.Dy + top * o.Scale;
            ops[i] = o with { Sx = sx, Sy = o.Sy + top, Sw = sw, Sh = sh, Dx = dx, Dy = dy, Px = dx, Py = dy };
        }
    }

    /// <summary>Stage or screen point to canvas point, and the canvas pixels per art pixel there.</summary>
    private static (float X, float Y, float Scale) ToCanvas(Cinematic c, Space space, float parallax, float x, float y,
        float camX, float camY, float zoom, float shakeX, float shakeY)
    {
        if (space == Space.Screen)
            return (x, y, 1f);
        const float cx = Cinematic.CanvasW / 2f, cy = Cinematic.CanvasH / 2f;
        // Parallax: a layer at 0.5 moves and zooms half as much as the stage (1). At the default camera all agree.
        float z = 1 + (zoom - 1) * parallax;
        float ox = camX * parallax + cx * (1 - parallax), oy = camY * parallax + cy * (1 - parallax);
        return (cx + (x - ox) * z + shakeX * parallax, cy + (y - oy) * z + shakeY * parallax, z);
    }

    private static void EmitParticles(Cinematic c, Emitter e, float t, float camX, float camY, float zoom, float shakeX,
        float shakeY, List<DrawOp> ops)
    {
        if (t < e.From || t > e.To)
            return;
        // Whole-emitter fade at both ends, so motes never pop.
        float edge = Math.Clamp(Math.Min(t - e.From, e.To - t) / 0.6f, 0, 1);
        for (int i = 0; i < e.Count; i++)
        {
            float offset = Hash(e.Seed, i, 0) * e.Life;
            float run = t - e.From + offset;
            int cycle = (int)MathF.Floor(run / e.Life);
            float age = run - cycle * e.Life;
            float sx = e.X0 + Hash(e.Seed, i, cycle * 2 + 1) * (e.X1 - e.X0);
            float sy = e.Y0 + Hash(e.Seed, i, cycle * 2 + 2) * (e.Y1 - e.Y0);
            float x = sx + e.Vx * age + e.Jitter * MathF.Sin(age * 1.7f + i);
            float y = sy + e.Vy * age + e.Jitter * 0.5f * MathF.Cos(age * 1.3f + i * 0.7f);
            float a = e.Alpha * edge * MathF.Sin(MathF.PI * age / e.Life);
            int frame = (int)(age * e.Fps + i) % Math.Max(1, e.Frames);
            var (cx, cy, cs) = ToCanvas(c, e.Space, 1f, x - e.FrameW / 2f, y - e.FrameH / 2f, camX, camY, zoom, shakeX, shakeY);
            ops.Add(new DrawOp("sprite", e.Sheet, frame * e.FrameW, 0, e.FrameW, e.FrameH, cx, cy, cs, 0, cx, cy, a, 0xFFFFFF, e.Blend, false, e.Z));
        }
    }

    private static uint Shade(uint rgb, float brightness)
    {
        brightness = Math.Clamp(brightness, 0, 1);
        uint r = (uint)((rgb >> 16 & 0xFF) * brightness), g = (uint)((rgb >> 8 & 0xFF) * brightness), b = (uint)((rgb & 0xFF) * brightness);
        return r << 16 | g << 8 | b;
    }

    /// <summary>Smooth deterministic noise in -1..1.</summary>
    internal static float Noise(float x, int seed) =>
        (MathF.Sin(x + seed * 12.9898f) * 0.6f + MathF.Sin(x * 2.31f + seed * 4.1414f) * 0.4f);

    /// <summary>A repeatable 0..1 number for (seed, i, j).</summary>
    internal static float Hash(int seed, int i, int j)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u + (uint)i * 668265263u + (uint)j * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
