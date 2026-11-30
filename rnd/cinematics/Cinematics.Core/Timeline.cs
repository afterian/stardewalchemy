namespace StardewAlchemy.Core.Cinematics;

/// <summary>How a value moves into a key from the key before it.</summary>
public enum Ease { Linear, InQuad, OutQuad, InOutQuad, InCubic, OutCubic, InOutCubic, OutBack, Hold }

public static class Easing
{
    public static float Apply(Ease ease, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return ease switch
        {
            Ease.Linear => t,
            Ease.InQuad => t * t,
            Ease.OutQuad => 1 - (1 - t) * (1 - t),
            Ease.InOutQuad => t < 0.5f ? 2 * t * t : 1 - MathF.Pow(-2 * t + 2, 2) / 2,
            Ease.InCubic => t * t * t,
            Ease.OutCubic => 1 - MathF.Pow(1 - t, 3),
            Ease.InOutCubic => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2,
            Ease.OutBack => 1 + 2.70158f * MathF.Pow(t - 1, 3) + 1.70158f * MathF.Pow(t - 1, 2),
            Ease.Hold => t < 1f ? 0f : 1f,
            _ => t,
        };
    }
}

/// <summary>A key on a track: at <see cref="Time"/> seconds the value is <see cref="Value"/>, reached with <see cref="Ease"/>.</summary>
public readonly record struct Key(float Time, float Value, Ease Ease);

/// <summary>
/// One animated number (x, y, zoom, alpha...). Before the first key it holds the first value, after the last key the
/// last value, and between two keys it moves with the later key's ease. With no keys it is <see cref="Default"/>.
/// </summary>
public sealed class Track
{
    private readonly List<Key> keys = new();
    public float Default { get; }
    public IReadOnlyList<Key> Keys => keys;

    public Track(float @default = 0f) => Default = @default;

    /// <summary>Add a key (keys may be added in any order).</summary>
    public Track Set(float time, float value, Ease ease = Ease.InOutQuad)
    {
        keys.Add(new Key(time, value, ease));
        keys.Sort((a, b) => a.Time.CompareTo(b.Time));
        return this;
    }

    /// <summary>Jump to a value at a time (no tween from the value before).</summary>
    public Track Cut(float time, float value) => Set(time, value, Ease.Hold);

    public float At(float t)
    {
        if (keys.Count == 0)
            return Default;
        if (t <= keys[0].Time)
            return keys[0].Value;
        for (int i = 1; i < keys.Count; i++)
        {
            var b = keys[i];
            if (t < b.Time)
            {
                var a = keys[i - 1];
                float span = b.Time - a.Time;
                float p = span <= 0 ? 1 : (t - a.Time) / span;
                return a.Value + (b.Value - a.Value) * Easing.Apply(b.Ease, p);
            }
        }
        return keys[^1].Value;
    }

    public float LastTime => keys.Count == 0 ? 0 : keys[^1].Time;
}
