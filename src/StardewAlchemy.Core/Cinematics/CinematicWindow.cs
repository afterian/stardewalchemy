namespace StardewAlchemy.Core.Cinematics;

/// <summary>Where the 320x180 canvas goes on a screen, in real screen pixels.</summary>
/// <param name="Scale">Screen pixels per canvas pixel.</param>
/// <param name="Windowed">True on screens bigger than the Steam Deck: the shot plays in a framed window over the dimmed game.</param>
public readonly record struct WindowLayout(float Scale, float X, float Y, float W, float H, bool Windowed);

/// <summary>
/// The cinematic's fixed internal frame (user, 2026-11-30): shots are made for the Steam Deck and never grow past it.
/// At most 4x (1280x720, the Deck's 1280x800 screen with thin bars). On a bigger screen (1080p, 1440p, 4K) the shot
/// stays 1280x720 and plays in a framed window in the middle; on a smaller one it shrinks to fit, in quarter steps
/// so the pixel art stays even.
/// </summary>
public static class CinematicWindow
{
    public const int MaxScale = 4;
    public const int DeckWidth = 1280;
    public const int DeckHeight = 800;

    public static WindowLayout Fit(float screenW, float screenH)
    {
        float fit = Math.Min(screenW / Cinematic.CanvasW, screenH / Cinematic.CanvasH);
        float s = Math.Min(MaxScale, fit);
        if (s >= 1)
            s = MathF.Floor(s * 4) / 4;
        float w = Cinematic.CanvasW * s, h = Cinematic.CanvasH * s;
        bool windowed = screenW > DeckWidth || screenH > DeckHeight;
        return new WindowLayout(s, MathF.Floor((screenW - w) / 2), MathF.Floor((screenH - h) / 2), w, h, windowed);
    }
}
