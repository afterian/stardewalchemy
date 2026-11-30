namespace StardewAlchemy.Core.Cinematics;

/// <summary>
/// The mod's cinematic shots, built only from the art team's art (artwork/exports). Timings follow the direction in
/// docs/story. The look is the art team's: these only place, time and move their pictures. Stand-ins are named in
/// docs/cinematics.md. Add a shot here, then play it from an event with <c>afterian.StardewAlchemy_Cinematic &lt;id&gt;</c>.
///
/// Lines go through <c>t(key, english)</c>; when this is promoted, the keys move into i18n/default.json.
/// </summary>
public static class HollowCinematics
{
    public static IReadOnlyList<Cinematic> All(Func<string, string, string>? t = null)
    {
        t ??= (_, english) => english;
        return new[] { Vision(t), DenReveal(t), DenHowl(t), FarPack(t) };
    }

    public static Cinematic? Get(string id, Func<string, string, string>? t = null) =>
        All(t).FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    // ---------------------------------------------------------------- 2.2 The vision (full-screen illustrated panels)

    /// <summary>
    /// Scene 2.2, beat 4: three vision cards, each held 2.5 s with a cross-fade and a slow drift, fog and motes in
    /// front at their own speed (parallax), one distant howl over card 3.
    /// </summary>
    public static Cinematic Vision(Func<string, string, string> t)
    {
        var c = new Cinematic("vision-old-valley", "2.2 The vision: the old valley (illustrated panels)", 9.6f);
        c.Fade.Set(0, 1).Set(0.8f, 0, Ease.OutQuad).Set(9.0f, 0).Set(9.6f, 1, Ease.InQuad);
        c.Music(0, "mus_old_valley").Sound(6.6f, "sfx_distant_howl");

        // Card 1: wolves running through the old forest. Drifts right to left, slowly closer.
        var card1 = c.Card("card1", "vision-cards", 0, 0);
        card1.Scale.Set(0, 1.02f).Set(3.4f, 1.08f, Ease.Linear);
        card1.X.Set(0, 166).Set(3.4f, 154, Ease.Linear);
        card1.Window(0, 3.4f);
        card1.Alpha.Set(2.8f, 1).Set(3.4f, 0, Ease.InOutQuad);

        // Card 2: lanterns at the treeline, the pack on the pass. Drifts up and left.
        var card2 = c.Card("card2", "vision-cards", 1, 1);
        card2.Scale.Set(2.8f, 1.08f).Set(6.4f, 1.03f, Ease.Linear);
        card2.X.Set(2.8f, 152).Set(6.4f, 166, Ease.Linear);
        card2.Y.Set(2.8f, 93).Set(6.4f, 88, Ease.Linear);
        card2.FadeInOut(2.8f, 0.6f, 6.4f, 0.6f);

        // Card 3: one wolf left behind, looking back. A slow push in on the wolf (anchored on it).
        var card3 = c.Card("card3", "vision-cards", 2, 2).Origin(0.42f, 0.42f).At(0.42f * 320, 0.42f * 180);
        card3.Scale.Set(5.8f, 1.0f).Set(9.6f, 1.12f, Ease.OutQuad);
        card3.FadeInOut(5.8f, 0.6f, 9.7f, 0.01f);

        // In front of every card: a fog bank drifting left, and spirit motes rising (screen space, own speeds).
        var fog = c.Sprite("fog", "fog", 128, 64, Space.Screen, 5).Origin(0, 0).At(0, 132);
        fog.TileX = true;
        fog.ScrollX.Set(0, 0).Set(9.6f, -60, Ease.Linear);
        fog.Play(0, 10, new[] { 0, 1, 2, 3 }, 3f);
        fog.Alpha.Set(0, 0.25f);
        fog.Tint = 0xB8E0C8; // the vision's green, as a tint of the art team's fog (their call to change)
        c.Emitters.Add(new Emitter("motes", "spirit-motes", 8, 8, 6, Space.Screen, 6, 10, 120, 310, 180, 14, 4.5f,
            -3, -16, 6, 0, 9.6f, Alpha: 0.8f, Seed: 7));

        c.Beat(1.2f, "card-1", "Card 1 fills the screen, drifting; fog low in front, motes rising")
         .Beat(3.1f, "cross-1-2", "Mid cross-fade between card 1 and card 2")
         .Beat(4.8f, "card-2", "Card 2 drifting up")
         .Beat(8.5f, "card-3", "Pushed in on the lone wolf; the howl plays");
        return c;
    }

    // ---------------------------------------------------------------- 5.4 The Hollow Wolf (staged, in the den)

    /// <summary>The Hollow Den as a stand-in stage (20 x 16 tiles) from row 95's tiles, until the real map exists.</summary>
    private static void DenStage(Cinematic c, float light = 1f)
    {
        const int w = 20, h = 16;
        var tiles = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tiles[y * w + x] = y < 2 ? 4 + (x * 7 + y * 3) % 4 : (x * 5 + y * 11 + x * y) % 4;
        c.TileMaps.Add(new TileMap("den", "hollow-den", 16, 4, w, h, tiles, Z: 0, Brightness: 0.30f * light));

        // Nests with sleeping hens along both walls (tile 10), empty nests (12), stalagmites (15), rocks (13).
        (int frame, float x, float y)[] props =
        {
            (10, 40, 72), (10, 36, 140), (10, 44, 206), (12, 30, 106), (10, 284, 80), (10, 288, 150), (10, 280, 214),
            (12, 292, 116), (15, 70, 44), (15, 252, 46), (13, 120, 236), (13, 214, 58), (15, 300, 196), (13, 18, 176),
        };
        int i = 0;
        foreach (var (frame, x, y) in props)
        {
            var p = c.Sprite("prop" + i++, "hollow-den", 16, 16, Space.Stage, 2).At(x, y);
            p.Cols = 4;
            p.Frame.Set(0, frame);
            // Hens near a shaft catch a little moonlight ("glow faintly where the moonlight touches them").
            bool lit = frame == 10 && (y < 90 || y > 200);
            p.Brightness.Set(0, (lit ? 0.75f : 0.35f) * light);
        }

        // Five moonlight shafts (row 94), looping, additive, through roof cracks.
        (float x, float y)[] shafts = { (80, 96), (240, 96), (160, 158), (64, 212), (256, 212) };
        i = 0;
        foreach (var (x, y) in shafts)
        {
            var s = c.Sprite("shaft" + i, "moon-shaft", 48, 48, Space.Stage, 8).At(x, y);
            s.Scale.Set(0, i == 2 ? 2.0f : 1.5f);
            s.Blend = Blend.Additive;
            s.Play(0, 999, new[] { 0, 1, 2, 3 }, 5f);
            s.Alpha.Set(0, 0.9f);
            // Dust drifting in each shaft (row 149).
            c.Emitters.Add(new Emitter("dust" + i, "dust-motes", 16, 16, 6, Space.Stage, 9, x - 18, y - 60, x + 18, y - 4, 4, 5f,
                1.5f, 3f, 4, 0, 999, Alpha: 0.6f, Seed: 31 + i));
            i++;
        }
    }

    public static Cinematic DenReveal(Func<string, string, string> t)
    {
        var c = new Cinematic("den-reveal", "5.4 The Hollow Wolf: the reveal (staged shot, before the choice)", 30f) { StageSize = (320, 256) };
        DenStage(c);
        c.Fade.Set(0, 1).Set(1.2f, 0, Ease.OutQuad);
        c.Letterbox.Set(0, 0).Set(1.0f, 16, Ease.OutCubic);
        c.Music(12.4f, "mus_hollow_choir").Sound(18.8f, "sfx_heavy_step").Sound(19.6f, "sfx_spirit_voice");

        // Camera: slow push in from the entrance (3 s), pan across the hens (2 s), to Abigail, up into the dark.
        c.Camera.X.Set(0, 160).Set(3.0f, 160).Set(4.2f, 72).Set(5.6f, 248).Set(7.0f, 104, Ease.InOutCubic)
                  .Set(12.0f, 104).Set(13.6f, 124, Ease.InOutCubic).Set(15.6f, 124).Set(17.2f, 160, Ease.InOutCubic);
        c.Camera.Y.Set(0, 200).Set(3.0f, 176, Ease.InOutCubic).Set(4.2f, 160).Set(5.6f, 140).Set(7.0f, 84, Ease.InOutCubic)
                  .Set(12.0f, 84).Set(13.6f, 46, Ease.InOutCubic).Set(15.6f, 46).Set(17.2f, 112, Ease.InOutCubic);
        c.Camera.Zoom.Set(0, 1.0f).Set(3.0f, 1.2f, Ease.InOutCubic).Set(5.6f, 1.3f).Set(7.0f, 1.45f, Ease.InOutCubic)
                  .Set(12.0f, 1.45f).Set(13.6f, 1.7f, Ease.InOutCubic).Set(15.6f, 1.7f).Set(17.2f, 1.35f, Ease.InOutCubic)
                  .Set(29f, 1.45f, Ease.Linear);
        c.Camera.Hit(18.8f, 3.5f, 0.8f);

        // The farmer walks in at the bottom (the game draws the real farmer; a box stands in here).
        var farmer = c.Sprite("farmer", "#Farmer", 16, 32, Space.Stage, 10);
        farmer.X.Set(0, 160);
        farmer.Y.Set(0, 262).Set(2.6f, 222, Ease.Linear);
        farmer.Brightness.Set(0, 0.7f);

        // Abigail against the far wall by a shaft, slingshot raised and trembling (row 100, aim frames facing down).
        var abby = c.Sprite("abigail", "abigail-slingshot", 16, 32, Space.Stage, 10).At(104, 92);
        abby.Cols = 5;
        abby.Play(0, 999, new[] { 0, 1 }, 7f);
        abby.Brightness.Set(0, 0.85f);

        // The eyes open high in the dark above her (row 89): blink, then glare. Huge (2x).
        var eyes = c.Sprite("eyes", "hollow-wolf-eyes", 32, 16, Space.Stage, 20).Origin(0.5f, 0.5f).At(128, 34);
        eyes.Scale.Set(0, 2f);
        eyes.Window(12.9f, 16.6f);
        eyes.Alpha.Set(12.9f, 0).Set(13.4f, 1, Ease.OutQuad).Set(15.8f, 1).Set(16.6f, 0);
        eyes.Frame.Cut(12.9f, 0).Cut(13.5f, 3).Cut(14.3f, 1).Cut(14.6f, 3);

        // Fear edge (row 134, dark) while the eyes hold.
        var vig = c.Card("vignette", "vignette", 0, 30);
        vig.Alpha.Set(12.6f, 0).Set(13.6f, 0.9f).Set(18.6f, 0.9f).Set(19.6f, 0.55f);

        // The reveal (row 150): it steps down out of the dark into the central shaft. Only the part in the light is
        // solid: the light line climbs from its paws to its head as it steps in. Screen shake on the last step.
        var wolf = c.Sprite("wolf", "hollow-wolf-reveal", 64, 64, Space.Stage, 12);
        wolf.Window(15.4f, 999);
        wolf.Alpha.Set(15.4f, 0).Set(16.4f, 1);
        wolf.X.Set(15.4f, 140).Set(18.8f, 160, Ease.OutQuad);
        wolf.Y.Set(15.4f, 112).Set(18.8f, 160, Ease.OutQuad);
        wolf.Play(15.8f, 999, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, 2.6f, loop: false);
        wolf.LitWindow = (124, 0, 196, 400);
        wolf.ShadowBrightness = 0.12f;
        wolf.LitTop.Set(15.4f, 170).Set(16.4f, 165).Set(18.6f, 88, Ease.InOutQuad);

        // Abigail's lines play as the game's own dialogue boxes in the event; the preview shows them as captions.
        c.Say(7.2f, 9.6f, t("cine.den.abigail1", "Abigail: @! You came! I'm so sorry, I'm so stupid, I'm so glad you're here!"), "dialogue", 160, 148);
        c.Say(9.7f, 12.2f, t("cine.den.abigail2", "Abigail: It hasn't hurt me. It just keeps... circling. Like it's waiting for something."), "dialogue", 160, 148);
        // Its own words: shaking, letter by letter, no portrait, in the spirit box (row 151).
        c.Say(19.6f, 22.0f, t("cine.den.wolf1", "...PACK."), "spirit", 160, 122, cps: 6, shake: 1.2f);
        c.Say(22.2f, 25.6f, t("cine.den.wolf2", "THE HERMIT DID NOT COME. YOU CAME INSTEAD."), "spirit", 160, 122, cps: 18, shake: 1.2f);
        c.Say(25.8f, 30f, t("cine.den.wolf3", "STAY. STAY AND BE PACK. NO ONE LEAVES AGAIN."), "spirit", 160, 122, cps: 18, shake: 1.2f);
        c.Sound(22.2f, "sfx_spirit_voice").Sound(25.8f, "sfx_spirit_voice");

        c.Beat(2.0f, "enter", "Push in from the entrance; the farmer walks in at the bottom")
         .Beat(4.6f, "hens", "Pan across the sleeping hens; the ones near a shaft glow faintly")
         .Beat(8.0f, "abigail", "Abigail against the far wall, slingshot raised and trembling")
         .Beat(14.0f, "eyes", "Huge eyes open in the dark above her; edges darken")
         .Beat(17.4f, "reveal", "Half in the light: paws and chest solid, head still shadow")
         .Beat(20.6f, "pack", "Fully in the central shaft; spirit text shaking");
        return c;
    }

    /// <summary>5.4 beat 6, after the choice: it rears up and howls, the name bar slides in, the fight begins.</summary>
    public static Cinematic DenHowl(Func<string, string, string> t)
    {
        var c = new Cinematic("den-howl", "5.4 The Hollow Wolf: the howl and the boss bar (after the choice)", 6f) { StageSize = (320, 256) };
        DenStage(c);
        c.Letterbox.Set(0, 16).Set(4.6f, 16).Set(5.4f, 0, Ease.InOutCubic);
        c.Music(0.2f, "mus_boss_hollow_intro").Sound(0.6f, "sfx_spirit_howl");
        c.Camera.X.Set(0, 160);
        c.Camera.Y.Set(0, 112).Set(1.4f, 124, Ease.InOutCubic);
        c.Camera.Zoom.Set(0, 1.45f).Set(0.5f, 1.55f, Ease.OutQuad).Set(1.4f, 1.05f, Ease.InOutCubic);
        c.Camera.Shake.Set(0.5f, 0).Set(0.7f, 3f).Set(2.4f, 0, Ease.OutQuad);
        c.Flash.Set(0.55f, 0).Set(0.65f, 0.35f).Set(1.0f, 0);

        // Howl (row 87, howl: 4 frames, facing down = row 0, columns 18-21).
        var wolf = c.Sprite("wolf", "hollow-wolf-attacks", 64, 64, Space.Stage, 12).At(160, 160);
        wolf.Cols = 28;
        wolf.Play(0.2f, 999, new[] { 18, 19, 20, 21 }, 6f, loop: false);

        var abby = c.Sprite("abigail", "abigail-slingshot", 16, 32, Space.Stage, 10).At(104, 92);
        abby.Cols = 5;
        abby.Play(0, 999, new[] { 0, 1 }, 9f);
        abby.Brightness.Set(0, 0.85f);

        // Small stones shaken loose from the roof while the den shakes (row 148).
        c.Emitters.Add(new Emitter("pebbles", "pebbles-fall", 8, 8, 4, Space.Stage, 14, 40, 0, 280, 30, 10, 1.1f,
            0, 120, 1, 0.6f, 2.6f, Alpha: 1f, Seed: 5, Blend: Blend.Normal, Fps: 10f));

        var vig = c.Card("vignette-red", "vignette", 1, 30);
        vig.Alpha.Set(0.4f, 0).Set(1.0f, 0.85f).Set(3.0f, 0.4f);

        // The name bar slides down from the top (row 152 atlas: frame, fill, mood icon Calm).
        float slideIn(float baseY, Layer l)
        {
            l.Y.Set(0, baseY - 40).Set(2.0f, baseY - 40).Set(2.7f, baseY, Ease.OutBack);
            return baseY;
        }
        var frame = c.Sprite("bar-frame", "boss-bar", 160, 16, Space.Screen, 40).Origin(0, 0);
        frame.Src = (0, 0, 160, 16);
        frame.X.Set(0, 80);
        slideIn(20, frame);
        var fill = c.Sprite("bar-fill", "boss-bar", 128, 8, Space.Screen, 41).Origin(0, 0);
        fill.Src = (16, 20, 128, 8);
        fill.X.Set(0, 96);
        slideIn(24, fill);
        var icon = c.Sprite("bar-mood", "boss-bar", 12, 12, Space.Screen, 42).Origin(0, 0);
        icon.Src = (0, 32, 12, 12);
        icon.X.Set(0, 66);
        slideIn(22, icon);
        c.Say(2.7f, 6f, t("cine.den.bossname", "The Hollow Wolf"), "bossname", 160, 13, cps: 40);

        c.Beat(0.8f, "howl", "It rears up and howls; white flash, red edges, the den shakes")
         .Beat(2.4f, "bar", "The name bar sliding in from the top")
         .Beat(4.0f, "ready", "Bar settled with the Calm mood icon; wide shot of the arena, ready to fight");
        return c;
    }

    // ---------------------------------------------------------------- 5.6 The far howls (stage + illustrated sky)

    /// <summary>
    /// Scene 5.6 beat 5: from the den the camera tilts up through the roof to the sky card (row 156), where the far
    /// pack runs along the ridge (row 157). The card is a stage layer above the den, so the tilt is one camera move.
    /// </summary>
    public static Cinematic FarPack(Func<string, string, string> t)
    {
        var c = new Cinematic("far-pack", "5.6 The far howls (camera tilt from the den to the sky card)", 9f);
        DenStage(c, light: 1.4f);
        c.Letterbox.Set(0, 16);
        c.Music(0, "mus_old_valley").Sound(2.8f, "sfx_far_pack_howl");

        // The sky sits directly above the den's roof in stage space (y -180..0).
        var sky = c.Sprite("sky", "night-sky-mountains", 320, 180, Space.Stage, -1).Origin(0, 0).At(0, -180);
        // A soft hand-off between the rock and the sky: the roof band darkens to black (no roof-crack art yet).
        var roof = c.Sprite("roof", "#Roof crack (no art yet)", 320, 30, Space.Stage, 1).Origin(0, 0).At(0, -14);
        roof.Brightness.Set(0, 0.08f);

        c.Camera.X.Set(0, 160);
        c.Camera.Y.Set(0, 120).Set(0.8f, 120).Set(3.6f, -90, Ease.InOutCubic);
        c.Camera.Zoom.Set(0, 1.2f).Set(3.6f, 1.0f, Ease.InOutCubic).Set(9f, 1.06f, Ease.Linear);

        // Seven wolves along the ridge, staggered, running right (8-frame run).
        for (int i = 0; i < 7; i++)
        {
            float start = 2.4f + i * 0.28f;
            var w = c.Sprite("pack" + i, "distant-pack", 16, 8, Space.Stage, 3);
            w.Window(start, 9f);
            w.X.Set(start, -12 - (i % 3) * 5).Set(start + 7.5f, 336, Ease.Linear);
            w.Y.Set(start, -83 + (i % 2) * 2);
            w.Play(start, 99, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, 12f);
            w.Brightness.Set(0, 0.9f);
        }

        // Motes of light drifting up through the crack with the camera.
        c.Emitters.Add(new Emitter("rise", "spirit-motes", 8, 8, 6, Space.Stage, 9, 120, -20, 200, 160, 18, 6f,
            0, -26, 8, 0, 9f, Alpha: 0.8f, Seed: 99));

        c.Beat(0.5f, "den", "In the den, the light pool and rising motes")
         .Beat(2.2f, "tilt", "Mid tilt: rock giving way to sky")
         .Beat(5.5f, "pack", "The pack running along the ridge under the moon");
        return c;
    }
}
