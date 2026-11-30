using StardewAlchemy.Core.Cinematics;

namespace StardewAlchemy.Tests;

/// <summary>The cinematic layer (docs/cinematics.md): timeline, evaluator, shots and the Steam Deck window.</summary>
public class CinematicTests
{
    private static string Root() => RepoPaths.Root;

    [Theory]
    [InlineData(Ease.Linear)]
    [InlineData(Ease.InOutCubic)]
    [InlineData(Ease.OutBack)]
    [InlineData(Ease.OutQuad)]
    public void Eases_start_at_0_and_end_at_1(Ease ease)
    {
        Assert.Equal(0f, Easing.Apply(ease, 0f), 3);
        Assert.Equal(1f, Easing.Apply(ease, 1f), 3);
    }

    [Fact]
    public void Track_holds_ends_and_tweens_between()
    {
        var t = new Track().Set(1, 10, Ease.Linear).Set(3, 30, Ease.Linear);
        Assert.Equal(10f, t.At(0));
        Assert.Equal(20f, t.At(2), 3);
        Assert.Equal(30f, t.At(9));
        var cut = new Track().Set(0, 1).Cut(2, 5);
        Assert.Equal(1f, cut.At(1.99f));
        Assert.Equal(5f, cut.At(2f));
    }

    [Fact]
    public void A_hit_shakes_only_after_it_lands()
    {
        var c = HollowCinematics.Get("den-reveal")!;
        Assert.Equal(0f, c.Camera.Shake.At(5f));
        Assert.True(c.Camera.Shake.At(18.85f) > 3f);
        Assert.Equal(0f, c.Camera.Shake.At(25f));
    }

    [Fact]
    public void Same_time_gives_the_same_frame()
    {
        foreach (var c in HollowCinematics.All())
            for (float t = 0; t <= c.Length; t += 0.7f)
            {
                var a = Evaluator.Frame(c, t);
                var b = Evaluator.Frame(c, t);
                Assert.Equal(a.Ops, b.Ops);
            }
    }

    [Fact]
    public void Every_cue_fires_once_when_played_through()
    {
        foreach (var c in HollowCinematics.All())
        {
            var fired = new List<Cue>();
            float prev = -1;
            for (int f = 0; f <= c.Length * 60; f++)
            {
                float t = f / 60f;
                fired.AddRange(Evaluator.Frame(c, t, prev).Cues);
                prev = t;
            }
            Assert.Equal(c.Cues.OrderBy(q => q.Time), fired);
        }
    }

    [Fact]
    public void Every_frame_is_inside_its_sheet()
    {
        // The art team commits their sheets themselves, so a sheet may not be in a fresh checkout yet; the preview
        // tool fails on a missing one, and the game skips a shot whose art is missing. Here: every sheet that is
        // present must hold every frame the shots ask for.
        string art = Path.Combine(Root(), "artwork", "exports");
        foreach (var c in HollowCinematics.All())
            for (float t = 0; t <= c.Length; t += 0.1f)
                foreach (var op in Evaluator.Frame(c, t).Ops.Where(o => o.Kind == "sprite"))
                {
                    string file = Path.Combine(art, op.Sheet + ".png");
                    if (!File.Exists(file))
                        continue;
                    var (w, h) = PngSize(file);
                    Assert.True(op.Sx >= 0 && op.Sy >= 0 && op.Sx + op.Sw <= w && op.Sy + op.Sh <= h,
                        $"{c.Id} at {t:0.0}s: {op.Sheet} source {op.Sx},{op.Sy} {op.Sw}x{op.Sh} is outside the {w}x{h} sheet");
                }
    }

    [Theory]
    [InlineData(1280, 800, 4, false)]   // Steam Deck: full screen, 1280x720 with thin bars
    [InlineData(1280, 720, 4, false)]
    [InlineData(1920, 1080, 4, true)]   // bigger: the same 1280x720, in a framed window
    [InlineData(3840, 2160, 4, true)]   // 4K: never scaled past the Deck
    [InlineData(1024, 600, 3, false)]   // smaller: shrinks in quarter steps
    public void The_window_never_grows_past_the_Steam_Deck(int w, int h, float scale, bool windowed)
    {
        var layout = CinematicWindow.Fit(w, h);
        Assert.Equal(scale, layout.Scale);
        Assert.Equal(windowed, layout.Windowed);
        Assert.True(layout.W <= 1280 && layout.H <= 720);
        Assert.True(layout.X >= 0 && layout.Y >= 0 && layout.X + layout.W <= w && layout.Y + layout.H <= h, "centred on screen");
    }

    [Fact]
    public void Lit_window_draws_the_part_in_light_brighter()
    {
        var c = HollowCinematics.Get("den-reveal")!;
        var ops = Evaluator.Frame(c, 17.6f).Ops.Where(o => o.Sheet == "hollow-wolf-reveal").ToList();
        Assert.True(ops.Count >= 2);
        Assert.True(ops[^1].Sh < ops[0].Sh && ops[^1].Sh > 0, "part of the wolf is lit, not all of it");
        Assert.True((ops[^1].Color & 0xFF) > (ops[0].Color & 0xFF), "the lit part is brighter");
        Assert.Equal(ops[0].Alpha, ops[^1].Alpha);
    }

    [Fact]
    public void A_clipped_layer_stays_inside_its_clip()
    {
        // The vision cards zoom inside their still frame: the moving copy never covers the frame.
        var c = HollowCinematics.Get("vision-old-valley")!;
        var ops = Evaluator.Frame(c, 2f).Ops.Where(o => o.Sheet == "vision-cards").ToList();
        Assert.Equal(2, ops.Count);
        var moving = ops[1];
        Assert.True(moving.Dx >= 9 - 0.01f && moving.Dy >= 9 - 0.01f, $"{moving.Dx},{moving.Dy}");
        Assert.True(moving.Dx + moving.Sw * moving.Scale <= 311.01f && moving.Dy + moving.Sh * moving.Scale <= 171.01f);
        Assert.Equal(320, ops[0].Sw); // the still copy is whole, frame and all
    }

    [Fact]
    public void Title_cards_play_over_the_event_without_holding_it()
    {
        for (int episode = 1; episode <= 6; episode++)
        {
            var c = HollowCinematics.Get($"title-{episode}")!;
            Assert.True(c.Overlay && c.Async);
            Assert.Contains(c.Texts, x => x.Text.StartsWith($"Episode {episode}: "));
        }
    }

    [Fact]
    public void Particles_stay_put_for_the_same_time_and_move_over_time()
    {
        var c = HollowCinematics.Get("vision-old-valley")!;
        var a = Evaluator.Frame(c, 4f).Ops.Where(o => o.Sheet == "spirit-motes").ToList();
        var b = Evaluator.Frame(c, 4.5f).Ops.Where(o => o.Sheet == "spirit-motes").ToList();
        Assert.Equal(a.Count, b.Count);
        Assert.NotEqual(a.Select(o => o.Dy), b.Select(o => o.Dy));
    }

    private static (int W, int H) PngSize(string path)
    {
        var b = File.ReadAllBytes(path);
        return ((b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23]);
    }
}
