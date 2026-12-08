using StardewAlchemy.Core.Cinematics;

namespace StardewAlchemy.Core.Story;

/// <summary>Event scripts for Episode 3: The Warden's Pages (docs/story/03-episode-3.md).</summary>
public static class Episode3Scenes
{
    /// <summary>Where the first page lies by Linus's empty tent, and where Abigail finds Linus at the tree line.</summary>
    public const int Page1X = 27, Page1Y = 8, TreeLineX = 12, TreeLineY = 12;

    /// <summary>The museum, and Gunther's place behind its counter (used when he can't be found in the room).</summary>
    public const string MuseumLocation = "ArchaeologyHouse";
    public const int GuntherX = 3, GuntherY = 8;

    /// <summary>The Saloon, and Gus's place behind the bar (seen in the play test at 1 PM).</summary>
    public const string SaloonLocation = "Saloon";
    public const int GusX = 17, GusY = 6;

    private static string Q(string text) => text.Replace("\"", "'");
    private static string Say(string who, string line) => $"speak {who} \"{Q(line)}\"";

    /// <summary>
    /// Scenes 3.1b and 3.1c: Gunther (museum) and Gus (Saloon) call you over as you walk in and hand you a page. Both
    /// stand behind a counter, out of the player's reach, so the pages come in these scenes and not from a talk (play
    /// test, 2026-12-08). <paramref name="x"/>, <paramref name="y"/> are the villager's tile; the farmer walks up to the
    /// front of the counter.
    /// </summary>
    public static string CounterPage(Func<string, string> t, string npc, string key, int x, int y)
    {
        var c = new List<string>
        {
            "none",
            $"{x} {y + 2}",
            $"farmer {x} {y + 4} 0 {npc} {x} {y} 2",
            "skippable",
            "pause 500",
            $"emote {npc} 16",
            Say(npc, t(key + ".call")),
            "move farmer 0 -2 0",
            "pause 300",
            $"faceDirection {npc} 3",
            "pause 700",
            "playSound shwip",
            $"faceDirection {npc} 2",
            "pause 300",
            Say(npc, t(key)),
            "end",
        };
        return string.Join("/", c);
    }

    public static string GuntherPage(Func<string, string> t, int x, int y) => CounterPage(t, "Gunther", "story.e3-gunther", x, y);

    public static string GusPage(Func<string, string> t, int x, int y) => CounterPage(t, "Gus", "story.e3-gus", x, y);

    public static string WizardWarden(Func<string, string> t)
    {
        string k(int n) => t($"story.e3-warden.{n}");
        int wx = Episode2Scenes.WizardX, wy = Episode2Scenes.WizardY;
        var c = new List<string>
        {
            "none",
            $"{wx + 1} {wy + 2}",
            $"farmer {Episode2Scenes.TowerFarmerX} {Episode2Scenes.TowerFarmerY} 0 Wizard {wx} {wy} 2",
            "skippable",
            HollowCinematics.Command("title-3"),
            "move farmer 0 -4 0",
            "playSound pickUpItem",
            "pause 3000",
            "playSound shwip",
            Say("Wizard", k(1)),
            "move Wizard -2 0 3",
            "faceDirection Wizard 0",
            Ev.Sprite("wolf-charm", 16, 0, 16, 16, 60000, 1, 0, wx - 2, wy - 1, sortTileY: wy),
            "pause 600",
            "faceDirection Wizard 1",
            Say("Wizard", k(2)),
            HollowCinematics.Command("vision-charm"),
            Say("Wizard", k(3)),
            Say("Wizard", k(4)),
            "ambientLight 90 60 90",
            Ev.Sprite("smoke-puff", 0, 0, 32, 32, 120, 8, 1, wx, wy - 2, extra: new[] { "color", "LimeGreen" }),
            Ev.Sprite("smoke-wolf", 0, 0, 64, 64, 330, 6, 0, wx - 1, wy - 4),
            Say("Wizard", k(5)),
            Say("Wizard", k(6)),
            Say("Wizard", k(7)),
            "ambientLight 40 40 40",
            Episode1Scenes.Choice(new[] { k(8), k(9) }, new[] { Episode1Scenes.Branch("Wizard", k(10), 0), Episode1Scenes.Branch("Wizard", k(11), 0) }),
            Say("Wizard", k(12)),
            Say("Wizard", k(13)),
            Say("Wizard", k(14)),
            "playSound throwDownITem",
            Say("Wizard", k(15)),
            Say("Wizard", k(16)),
            "end",
        };
        return string.Join("/", c);
    }

    public static string LinusReturns(Func<string, string> t)
    {
        string k(int n) => t($"story.e3-linus.{n}");
        int lx = TreeLineX, ly = TreeLineY;
        var c = new List<string>
        {
            "none",
            $"{lx + 1} {ly}",
            $"farmer {lx + 6} {ly + 1} 3 Abigail {lx + 1} {ly} 3 Linus {lx} {ly} 2",
            "skippable",
            "ambientLight 60 40 10",
            Ev.OverlayOn("fog", "fog", 1, 0.6f),
            Ev.PoseAs("Abigail", "abigail-story-poses", 2, 1),
            // Linus as he is now: changing, bandaged, wrapped in his torn blanket (row 99).
            Ev.PoseAs("Linus", "linus-changing", 0),
            Say("Abigail", k(1)),
            "speed farmer 5",
            "move farmer -3 0 3", // a tile short, so Abigail can step in beside the farmer later
            Say("Linus", k(2)),
            Say("Linus", k(3)),
            HollowCinematics.Command("vision-carried"),
            Say("Linus", k(4)),
            Say("Linus", k(5)),
            Ev.OverlayOn("vignette", "vignette", 1, 0.5f),
            "playSound dog_bark",
            "shake Linus 600",
            Ev.Unposed("Abigail"),
            "move Abigail 1 0 1",
            "faceDirection Abigail 3",
            Say("Linus", k(6)),
            Ev.OverlayOn("fog", "fog", 1, 0.6f),
            Episode1Scenes.Choice(new[] { k(7), k(8) }, new[]
            {
                Episode1Scenes.Branch("Linus", k(9), 25),
                Episode1Scenes.Branch("Abigail", k(10), 10) + "\\" + $"speak Linus \"{Q(k(11))}\"",
            }),
            Say("Abigail", k(12)),
            $"quickQuestion #{Q(k(13))}(break)pause 1",
            Say("Abigail", k(14)),
            "emote Abigail 40",
            Say("Abigail", k(15)),
            Ev.OverlayOff,
            "ambientLight 0 0 0",
            "end",
        };
        return string.Join("/", c);
    }
}
