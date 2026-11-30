using StardewAlchemy.Core.Cinematics;

public class CinematicTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "StardewAlchemy.sln")))
            dir = dir.Parent;
        return dir!.FullName;
    }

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
    public void Every_sheet_is_delivered_art_and_every_frame_is_inside_its_sheet()
    {
        string art = Path.Combine(Root(), "artwork", "exports");
        foreach (var c in HollowCinematics.All())
        {
            foreach (string sheet in c.Sheets())
                Assert.True(File.Exists(Path.Combine(art, sheet + ".png")), $"{c.Id}: {sheet}.png is not in artwork/exports");
            for (float t = 0; t <= c.Length; t += 0.1f)
                foreach (var op in Evaluator.Frame(c, t).Ops.Where(o => o.Kind == "sprite"))
                {
                    var (w, h) = PngSize(Path.Combine(art, op.Sheet + ".png"));
                    Assert.True(op.Sx >= 0 && op.Sy >= 0 && op.Sx + op.Sw <= w && op.Sy + op.Sh <= h,
                        $"{c.Id} at {t:0.0}s: {op.Sheet} source {op.Sx},{op.Sy} {op.Sw}x{op.Sh} is outside the {w}x{h} sheet");
                }
        }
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
