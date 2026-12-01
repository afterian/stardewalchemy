namespace StardewAlchemy.Core.Cinematics;

/// <summary>
/// The mod's cinematic shots, built only from the art team's art (artwork/exports). Timings follow the direction in
/// docs/story. The look is the art team's: these only place, time and move their pictures. Stand-ins are named in
/// docs/cinematics.md. Add a shot here, then play it from an event with <c>afterian.StardewAlchemy_Cinematic &lt;id&gt;</c>.
///
/// Lines go through <c>t(key, english)</c> and show in English until their <c>cine.*</c> keys are in i18n/default.json.
/// "@" in a line is the player's name.
/// </summary>
public static class HollowCinematics
{
    public static IReadOnlyList<Cinematic> All(Func<string, string, string>? t = null)
    {
        t ??= (_, english) => english;
        var shots = new List<Cinematic>();
        for (int episode = 1; episode <= 6; episode++)
            shots.Add(TitleCard(episode, t));
        shots.Add(PinMap(t));
        shots.Add(Notebook(false, t));
        shots.Add(Vision(t));
        shots.Add(ShortVision("vision-warden", "3.1 Vision: the warden at the waterfall", 3, 2.0f, 0.45f, 0.5f, null,
            "The woman with the lantern at the waterfall, from behind"));
        shots.Add(ShortVision("vision-charm", "3.2 Vision: the young Wizard's charm", 4, 2.5f, 0.5f, 0.45f, "sfx_sparkle_soft",
            "The young Wizard handing her the charm"));
        shots.Add(ShortVision("vision-carried", "3.4 Vision: carried into the falling water", 5, 2.2f, 0.75f, 0.4f, "sfx_waterfall",
            "The wolf shape carrying the small figure into the falling water"));
        shots.Add(CindersapGlide(t));
        shots.Add(PinkySwear(t));
        shots.Add(DenReveal(t));
        shots.Add(DenHowl(t));
        shots.Add(FarPack(t));
        shots.Add(Notebook(true, t));
        return shots;
    }

    /// <summary>The event command that plays a shot (registered by the game side); list it in a scene's ExtraCommands.</summary>
    public const string EventCommand = "afterian.StardewAlchemy_Cinematic";

    /// <summary>An event script command that plays shot <paramref name="id"/>, e.g. <c>HollowCinematics.Command("pin-map")</c>.</summary>
    public static string Command(string id) => EventCommand + " " + id;

    public static Cinematic? Get(string id, Func<string, string, string>? t = null) =>
        All(t).FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    // ---------------------------------------------------------------- vision cards (row 121)

    /// <summary>The painted frame on the vision cards is about this many pixels thick (measured from row 121).</summary>
    private const float VisionFrame = 9f;

    /// <summary>
    /// One vision card between <paramref name="from"/> and <paramref name="to"/>, fading in and out. The card is drawn
    /// twice: still (so its painted frame never moves) and again inside the frame, where the returned layer can drift
    /// and zoom. When the art team's separate frame (docs/cinematics.md, C1) arrives, the still copy becomes that.
    /// </summary>
    private static Layer VisionCard(Cinematic c, string id, int card, float from, float to, float fadeIn, float fadeOut, float z)
    {
        var still = c.Card(id + "-frame", "vision-cards", card, z);
        still.FadeInOut(from, fadeIn, to, fadeOut);
        var inner = c.Card(id, "vision-cards", card, z + 0.1f);
        inner.FadeInOut(from, fadeIn, to, fadeOut);
        inner.Clip = (VisionFrame, VisionFrame, Cinematic.CanvasW - VisionFrame, Cinematic.CanvasH - VisionFrame);
        return inner;
    }

    /// <summary>Fog low in front and spirit motes rising: the vision's own air, in front of every card.</summary>
    private static void VisionAir(Cinematic c, float length, int seed)
    {
        var fog = c.Sprite("fog", "fog", 128, 64, Space.Screen, 5).Origin(0, 0).At(0, 132);
        fog.TileX = true;
        fog.ScrollX.Set(0, 0).Set(length, -length * 6, Ease.Linear);
        fog.Play(0, length + 1, new[] { 0, 1, 2, 3 }, 3f);
        fog.Alpha.Set(0, 0).Set(0.8f, 0.25f).Set(length - 0.6f, 0.25f).Set(length, 0);
        fog.Tint = 0xB8E0C8; // the vision's green, as a tint of the art team's fog (their call to change)
        fog.Clip = (VisionFrame, VisionFrame, Cinematic.CanvasW - VisionFrame, Cinematic.CanvasH - VisionFrame);
        c.Emitters.Add(new Emitter("motes", "spirit-motes", 8, 8, 6, Space.Screen, 6, 14, 110, 306, 175, 14, 4.5f,
            -3, -16, 6, 0, length, Alpha: 0.8f, Seed: seed));
    }

    /// <summary>
    /// Scene 2.2, beat 4: three vision cards, each held 2.5 s with a cross-fade and a slow drift inside its frame, fog
    /// and motes in front at their own speed, one distant howl over card 3.
    /// </summary>
    public static Cinematic Vision(Func<string, string, string> t)
    {
        var c = new Cinematic("vision-old-valley", "2.2 The vision: the old valley (illustrated panels)", 9.6f);
        c.Fade.Set(0, 1).Set(0.8f, 0, Ease.OutQuad).Set(9.0f, 0).Set(9.6f, 1, Ease.InQuad);
        c.Music(0, "mus_old_valley").Sound(6.6f, "sfx_distant_howl");

        // Card 1: wolves running through the old forest. Drifts right to left, slowly closer.
        var card1 = VisionCard(c, "card1", 0, 0, 3.4f, 0.01f, 0.6f, 0);
        card1.Scale.Set(0, 1.03f).Set(3.4f, 1.09f, Ease.Linear);
        card1.X.Set(0, 166).Set(3.4f, 154, Ease.Linear);

        // Card 2: lanterns at the treeline, the pack on the pass. Drifts up and left, easing out of the zoom.
        var card2 = VisionCard(c, "card2", 1, 2.8f, 6.4f, 0.6f, 0.6f, 1);
        card2.Scale.Set(2.8f, 1.09f).Set(6.4f, 1.04f, Ease.OutQuad);
        card2.X.Set(2.8f, 152).Set(6.4f, 166, Ease.Linear);
        card2.Y.Set(2.8f, 94).Set(6.4f, 88, Ease.Linear);

        // Card 3: one wolf left behind, looking back. A slow push in anchored on the wolf.
        var card3 = VisionCard(c, "card3", 2, 5.8f, 9.7f, 0.6f, 0.01f, 2).Origin(0.42f, 0.42f).At(0.42f * 320, 0.42f * 180);
        card3.Scale.Set(5.8f, 1.0f).Set(9.6f, 1.14f, Ease.OutQuad);

        VisionAir(c, 9.6f, 7);
        c.Beat(1.2f, "card-1", "Card 1 drifting inside its still frame; fog low in front, motes rising")
         .Beat(3.1f, "cross-1-2", "Mid cross-fade between card 1 and card 2")
         .Beat(4.8f, "card-2", "Card 2 drifting up")
         .Beat(8.5f, "card-3", "Pushed in on the lone wolf; the howl plays");
        return c;
    }

    /// <summary>A short single vision card (3.1, 3.2, 3.4): fades in, holds with a slow push, fades out.</summary>
    private static Cinematic ShortVision(string id, string title, int card, float hold, float focusX, float focusY, string? sound, string look)
    {
        float length = hold + 1.2f;
        var c = new Cinematic(id, title, length);
        var layer = VisionCard(c, "card", card, 0, length, 0.6f, 0.6f, 0).Origin(focusX, focusY).At(focusX * 320, focusY * 180);
        layer.Scale.Set(0, 1.0f).Set(length, 1.08f, Ease.OutQuad);
        VisionAir(c, length, card + 11);
        if (sound != null)
            c.Sound(0.4f, sound);
        c.Beat(length / 2, "card", look);
        return c;
    }

    // ---------------------------------------------------------------- episode title cards (row 104)

    private static readonly string[] EpisodeNames =
    {
        "Something in the Dark", "Tracks in the Forest", "The Warden's Pages", "Silver and Wolfsbane", "The Hollow Moon", "Fur and Moonlight",
    };

    /// <summary>
    /// An episode's title card over the start of its first scene: the event goes on underneath (overlay, async). The
    /// card is the art team's backing (row 104); the code writes the name on it.
    /// </summary>
    public static Cinematic TitleCard(int episode, Func<string, string, string> t)
    {
        var c = new Cinematic($"title-{episode}", $"Episode {episode} title card", 3.4f) { Overlay = true, Async = true };
        c.Music(0, episode == 5 ? "mus_episode_sting_dark" : "mus_episode_sting");
        var card = c.Sprite("card", "episode-cards", 160, 48, Space.Screen, 0).Origin(0.5f, 0.5f);
        card.Frame.Set(0, episode - 1);
        card.X.Set(0, 160);
        card.Y.Set(0, 48).Set(0.8f, 42, Ease.OutCubic);
        card.Scale.Set(0, 1.5f);
        card.Alpha.Set(0, 0).Set(0.7f, 1, Ease.OutQuad).Set(2.7f, 1).Set(3.4f, 0, Ease.InQuad);
        string name = t($"story.episode.{episode}", $"Episode {episode}: {EpisodeNames[episode - 1]}");
        c.Texts.Add(new TextCue(0.35f, 3.1f, name, "title", 160, 42, CharsPerSecond: 200));
        c.Beat(1.6f, "title", "The episode card with its name, over the scene's first moment");
        return c;
    }

    // ---------------------------------------------------------------- close-up cards

    /// <summary>1.1 beat 4: a slow 3 s pan across the close-up of Abigail's sighting map (row 106).</summary>
    public static Cinematic PinMap(Func<string, string, string> t)
    {
        var c = new Cinematic("pin-map", "1.1 Abigail's sighting map (close-up pan)", 3.8f);
        c.Fade.Set(0, 1).Set(0.4f, 0, Ease.OutQuad).Set(3.4f, 0).Set(3.8f, 1, Ease.InQuad);
        var map = c.Card("map", "pin-map-closeup", 0, 0);
        map.Scale.Set(0, 1.3f);
        map.X.Set(0, 196).Set(3.8f, 124, Ease.InOutQuad);
        map.Y.Set(0, 98).Set(3.8f, 84, Ease.InOutQuad);
        c.Beat(1.9f, "pan", "Half way across the pinned map, strings between the sightings");
        return c;
    }

    /// <summary>The notebook close-up (row 109): 1.1 with Abigail's name, 6.5 with both names (the code writes them).</summary>
    public static Cinematic Notebook(bool both, Func<string, string, string> t)
    {
        var c = new Cinematic(both ? "notebook-ours" : "notebook", both ? "6.5 The notebook with both names" : "1.1 Abigail's notebook (close-up)", 2.8f);
        c.Fade.Set(0, 1).Set(0.4f, 0, Ease.OutQuad).Set(2.4f, 0).Set(2.8f, 1, Ease.InQuad);
        // Anchored on the name plate so the push in closes on the names.
        var cover = c.Card("cover", "notebook-cover", both ? 1 : 0, 0).Origin(0.5f, 0.35f).At(160, 0.35f * 180);
        cover.Scale.Set(0, 1.0f).Set(2.8f, 1.07f, Ease.OutQuad);
        // Name plates measured from row 109: one plate at x 129-184 (frame 0); two at 112-156 and 162-206 (frame 1).
        float Zoomed(float x) => 160 + (x - 160) * 1.035f;
        if (both)
        {
            c.Say(0.5f, 2.8f, t("cine.notebook.abigail", "Abigail"), "plate", Zoomed(134), 63, cps: 40);
            c.Say(0.9f, 2.8f, "@", "plate", Zoomed(184), 63, cps: 40);
        }
        else
            c.Say(0.5f, 2.8f, t("cine.notebook.abigail", "Abigail"), "plate", Zoomed(156.5f), 63, cps: 40);
        c.Sound(0.2f, "sfx_page_turn");
        c.Beat(1.6f, "cover", both ? "The cover with both names on their plates" : "The cover with Abigail's name on its plate");
        return c;
    }

    /// <summary>4.4 beat 5: a 4 s glide across the illustrated Cindersap map, ending on the waterfall with the den marker.</summary>
    public static Cinematic CindersapGlide(Func<string, string, string> t)
    {
        var c = new Cinematic("cindersap-glide", "4.4 The glide to the waterfall (illustrated map)", 5f) { StageSize = (320, 180) };
        c.Fade.Set(0, 1).Set(0.5f, 0, Ease.OutQuad).Set(4.6f, 0).Set(5f, 1, Ease.InQuad);
        c.Sprite("map", "cindersap-map", 320, 180, Space.Stage, 0).Origin(0, 0).At(0, 0);
        c.Camera.X.Set(0, 200).Set(4.2f, 96, Ease.InOutCubic);
        c.Camera.Y.Set(0, 110).Set(4.2f, 44, Ease.InOutCubic);
        c.Camera.Zoom.Set(0, 1.15f).Set(4.2f, 2.0f, Ease.InOutCubic);
        // The den marker (row 140) pops in over the waterfall as the glide settles.
        var marker = c.Sprite("marker", "map-marker", 16, 16, Space.Stage, 2).At(92, 30);
        marker.Window(3.4f, 9);
        marker.Play(3.4f, 9, new[] { 0, 1, 2, 3 }, 6f);
        marker.Scale.Set(3.4f, 0.2f).Set(3.8f, 1f, Ease.OutBack);
        c.Sound(3.5f, "sfx_map_marker");
        c.Beat(2.0f, "glide", "Mid glide across the forest toward the cliffs")
         .Beat(4.3f, "waterfall", "Settled on the waterfall, the den marker bobbing");
        return c;
    }

    /// <summary>4.5 beat 5: the pinky swear close-up (row 143), 2 s, with a soft sparkle where the pinkies hook.</summary>
    public static Cinematic PinkySwear(Func<string, string, string> t)
    {
        var c = new Cinematic("pinky-swear", "4.5 The pinky swear (close-up)", 2.8f);
        c.Fade.Set(0, 1).Set(0.4f, 0, Ease.OutQuad).Set(2.4f, 0).Set(2.8f, 1, Ease.InQuad);
        var card = c.Card("card", "pinky-swear", 0, 0).Origin(0.5f, 0.42f).At(160, 0.42f * 180);
        card.Scale.Set(0, 1.0f).Set(2.8f, 1.05f, Ease.OutQuad);
        // The sparkle (row 138, tintable) where the pinkies hook, about (160, 75) on the card.
        var glow = c.Sprite("glow", "potion-glow", 16, 16, Space.Screen, 1).Origin(0.5f, 0.5f).At(160, 74);
        glow.Blend = Blend.Additive;
        glow.Window(0.8f, 2.4f);
        glow.Play(0.8f, 2.4f, new[] { 0, 1, 2, 3, 4, 5 }, 6f, loop: false);
        glow.Scale.Set(0, 2f);
        c.Sound(0.8f, "sfx_sparkle_soft");
        c.Beat(1.2f, "swear", "Pinkies hooked, the sparkle where they meet");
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
                  .Set(12.0f, 84).Set(13.6f, 46, Ease.InOutCubic).Set(15.6f, 46).Set(17.2f, 112, Ease.InOutCubic)
                  // Drop a little while it speaks, so the spirit box sits under the wolf instead of over it.
                  .Set(19.0f, 112).Set(20.0f, 138, Ease.InOutCubic);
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
