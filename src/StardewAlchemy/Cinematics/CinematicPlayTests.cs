using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Cinematics;
using StardewAlchemy.Testing;
using StardewModdingAPI;
using StardewValley;

namespace StardewAlchemy.Cinematics;

/// <summary>
/// Play tests for the cinematic shots, through Stardew Mod Master's test API (only when named, so the watcher's normal
/// runs stay short): <c>alchemy:cine-&lt;id&gt;</c> plays a shot, photographs every beat at Steam Deck size (1280x800)
/// and checks the shot draws and ends; <c>alchemy:cine-window</c> photographs one beat on a 1920x1080 window, where the
/// shot must stay 1280x720 in a framed window. Run on the PC: <c>deploy\selftest.ps1 -Only alchemy:cine-*</c>.
/// </summary>
internal static class CinematicPlayTests
{
    public static void Register(IModHelper helper)
    {
        var api = helper.ModRegistry.GetApi<IModMasterTestApi>("afterian.StardewModMaster");
        if (api == null)
            return;
        foreach (var shot in HollowCinematics.All())
        {
            string id = shot.Id;
            api.AddScenario("cine-" + id, $"Cinematic {shot.Title}: plays, draws, photographs each beat at Steam Deck size, ends",
                t => PlayShot(t, id), onlyWhenNamed: true);
        }
        api.AddScenario("cine-window", "Cinematics on a screen bigger than the Steam Deck stay 1280x720 in a framed window",
            Window, onlyWhenNamed: true);
    }

    private static IEnumerable<object?> PlayShot(IPlayTest t, string id)
    {
        var shot = HollowCinematics.Get(id)!;
        t.Check("starts", CinematicPlayer.Play(id), "art loaded and the shot started");
        if (!CinematicPlayer.Playing)
            yield break;
        foreach (var beat in shot.Marks)
        {
            yield return t.WaitUntil(() => CinematicPlayer.Time >= beat.Time || !CinematicPlayer.Playing, $"{beat.Name} at {beat.Time:0.0} s",
                (int)(shot.Length * 60) + 120);
            yield return t.Screenshot($"{id} {beat.Time:0.0}s {beat.Name}: {beat.Look}", 1280, 800);
            yield return t.Capture(beat.Name);
            if (t.Captured(beat.Name) is { } pic)
            {
                // Not a black or empty screen: some of the picture is lit.
                int lit = pic.GetPixels().Count(c => c.R + c.G + c.B > 60);
                t.Check($"draws at {beat.Name}", lit > pic.Width * pic.Height / 50, $"{lit} lit pixels of {pic.Width * pic.Height}");
            }
        }
        yield return t.WaitUntil(() => !CinematicPlayer.Playing, "the shot ends", (int)(shot.Length * 60) + 300);
        t.Check("ends", !CinematicPlayer.Playing, "no shot left playing");
    }

    private static IEnumerable<object?> Window(IPlayTest t)
    {
        t.Check("starts", CinematicPlayer.Play("den-howl"), "art loaded and the shot started");
        yield return t.WaitUntil(() => CinematicPlayer.Time >= 4f, "the name bar has settled", 600);
        var layout = CinematicWindow.Fit(1920, 1080);
        t.Check("window size", layout.Windowed && layout.W == 1280 && layout.H == 720, $"{layout.W}x{layout.H} at {layout.X},{layout.Y}");
        yield return t.Screenshot("den-howl on a 1920x1080 window: 1280x720 framed in the middle", 1920, 1080);
        CinematicPlayer.Stop();
        yield return t.WaitTicks(2);
    }
}
