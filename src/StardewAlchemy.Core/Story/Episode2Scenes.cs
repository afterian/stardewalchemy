using StardewAlchemy.Core.Cinematics;

namespace StardewAlchemy.Core.Story;

/// <summary>Event scripts for Episode 2: Tracks in the Forest (docs/story/02-episode-2.md). Same rules as <see cref="Episode1Scenes"/>.</summary>
public static class Episode2Scenes
{
    public const string TowerLocation = "WizardHouse";
    public const int WizardX = 7, WizardY = 17, TowerFarmerX = 8, TowerFarmerY = 23;

    public const string MountainLocation = "Mountain";

    /// <summary>The dock by Robin's where Sebastian and Sam watch the stars (scene 2.5), and Abigail's hiding rock.</summary>
    public const int DockX = 54, DockY = 32, HideX = 44, HideY = 32;

    /// <summary>Linus's camp: the tent's door, the campfire, the tree with claw marks (scene 2.6).</summary>
    public const int TentDoorX = 29, TentDoorY = 6, CampfireX = 29, CampfireY = 9;

    /// <summary>Linus's camp staging while he's missing (art list rows 129-131, 97): top-left tiles.</summary>
    public const int TornTentX = 28, TornTentY = 2, ClawTreeX = 31, ClawTreeY = 3, BlanketX = 26, BlanketY = 12;

    /// <summary>
    /// The five paw prints in Cindersap Forest (scene 2.3): along the pond's north bank and out onto the wooden pier
    /// (x 33-35, y 18-25), the last one at the pier's end over the water (user, 2026-12-11: "by the bridge by the lake").
    /// Each sits on open ground, clear of the bushes (a bush hid the first one at 24,15).
    /// </summary>
    public static readonly (int X, int Y)[] Prints = { (26, 15), (30, 16), (33, 17), (34, 21), (34, 25) };

    /// <summary>Where the eyes show after the 5th print: the pond's east bank, across the water from the pier.</summary>
    public const int PrintEyesX = 50, PrintEyesY = 23;

    private static string Q(string text) => text.Replace("\"", "'");
    private static string Say(string who, string line) => $"speak {who} \"{Q(line)}\"";

    public static string WizardLore(Func<string, string> t, int nights)
    {
        string k(int n) => t($"story.e2-wizard.{n}").Replace("{{nights}}", nights.ToString());
        var c = new List<string>
        {
            "none",
            $"{WizardX + 1} {WizardY + 2}",
            $"farmer {TowerFarmerX} {TowerFarmerY} 0 Wizard {WizardX} {WizardY} 1",
            "skippable",
            HollowCinematics.Command("title-2"),
            "move farmer 0 -3 0",
            Say("Wizard", k(1)),
            Ev.Sprite("biting-stool", 0, 0, 16, 16, 120, 4, 1, TowerFarmerX + 1, TowerFarmerY - 3),
            Say("Wizard", k(2)),
            "move farmer -1 0 0",
            "faceDirection farmer 0",
            "ambientLight 90 60 90",
            Ev.Sprite("smoke-puff", 0, 0, 32, 32, 120, 8, 1, WizardX + 1.5f, WizardY - 1, extra: new[] { "color", "LimeGreen" }),
            Say("Wizard", k(3)),
            HollowCinematics.Command("vision-old-valley"),
            Say("Wizard", k(4)),
            Say("Wizard", k(5)),
            Say("Wizard", k(6)),
            "faceDirection Wizard 2",
            Episode1Scenes.Choice(new[] { k(7), k(8) }, new[] { Episode1Scenes.Branch("Wizard", k(9), 0), Episode1Scenes.Branch("Wizard", k(10), 0) }),
            Ev.Sprite("silver-aura", 0, 0, 32, 48, 100, 6, 1, TowerFarmerX - 1.25f, TowerFarmerY - 5),
            Say("Wizard", k(11)),
            Say("Wizard", k(12)),
            Ev.Sprite("moon-spirit", 0, 0, 24, 24, 100, 6, 4, WizardX + 1, WizardY - 2, extra: new[] { "motion", "3", "-3" }),
            "playSound reward",
            Say("Wizard", k(13)),
            Say("Wizard", k(14)),
            "ambientLight 40 40 40",
            Say("Wizard", k(15)),
            "end",
        };
        return string.Join("/", c);
    }

    public static string Lake(Func<string, string> t)
    {
        string k(int n) => t($"story.e2-lake.{n}");
        var c = new List<string>
        {
            "none",
            $"{HideX + 5} {HideY}",
            $"farmer {HideX - 3} {HideY} 1 Abigail {HideX} {HideY} 1 Sebastian {HideX - 2} {HideY + 3} 1 Sam {DockX + 2} {DockY - 1} 2",
            "skippable",
            "ambientLight 200 200 110",
            Ev.Sprite("water-stars", 0, 0, 8, 8, 300, 4, 40, DockX - 2, DockY + 2),
            Ev.Sprite("water-stars", 0, 0, 8, 8, 260, 4, 40, DockX + 1, DockY + 3),
            Ev.Sprite("telescope", 0, 0, 16, 32, 60000, 1, 0, DockX + 2, DockY - 2),
            "warp Sam -100 -100",
            Ev.PoseAs("Abigail", "abigail-story-poses", 0, 2),
            "move farmer 2 0 1",
            Say("Abigail", k(1)),
            $"move Sebastian {DockX - HideX + 2} 0 1",
            "move Sebastian 0 -2 0",
            "faceDirection Sebastian 3",
            "pause 400",
            "faceDirection Sebastian 1",
            "pause 400",
            Ev.PoseAs("Sebastian", "sebastian-startled", 0),
            Say("Abigail", k(2)),
            Ev.Sprite("countdown-bubbles", 0, 0, 16, 16, 700, 1, 0, HideX, HideY - 2, alphaFade: 0.002f),
            "pause 700",
            Ev.Sprite("countdown-bubbles", 16, 0, 16, 16, 700, 1, 0, HideX, HideY - 2, alphaFade: 0.002f),
            "pause 700",
            Ev.Sprite("countdown-bubbles", 32, 0, 16, 16, 700, 1, 0, HideX, HideY - 2, alphaFade: 0.002f),
            "pause 700",
            Ev.Unposed("Abigail"),
            "jump Abigail",
            Say("Abigail", k(3)),
            Ev.PoseAs("Sebastian", "sebastian-startled", 1),
            "playSound dropItemInWater",
            Say("Sebastian", k(4)),
            $"warp Sam {DockX + 2} {DockY - 1}",
            "emote Sam 16",
            Say("Sam", k(5)),
            Say("Abigail", k(6)),
            Ev.Sprite("meteor", 0, 16, 64, 16, 80, 6, 0, HideX + 2, HideY - 6, extra: new[] { "motion", "6", "2" }),
            "faceDirection Abigail 0",
            "faceDirection farmer 0",
            "faceDirection Sam 0",
            "pause 1000",
            Say("Sam", k(7)),
            Ev.PoseAs("Sebastian", "sebastian-startled", 2),
            Say("Sebastian", k(8)),
            Say("Abigail", k(9)),
            Ev.Unposed("Sebastian"),
            Say("Sebastian", k(10)),
            Episode1Scenes.Choice(new[] { k(11), k(12) }, new[]
            {
                Episode1Scenes.Branch("Sebastian", k(13), 10) + "\\" + $"speak Sam \"{Q(k(14))}\"\\friendship Sam 10",
                Episode1Scenes.Branch("Sam", k(15), 0) + "\\" + $"speak Abigail \"{Q(k(16))}\"\\friendship Abigail 10",
            }),
            Ev.Sprite("meteor", 0, 0, 64, 16, 80, 6, 0, DockX - 4, DockY - 8, extra: new[] { "motion", "5", "2" }),
            Say("Sebastian", k(17)),
            Say("Sebastian", k(18)),
            "move Sebastian 2 0 1",
            "faceDirection Abigail 3",
            Say("Abigail", k(19)),
            Say("Abigail", k(20)),
            "end",
        };
        return string.Join("/", c);
    }

    public static string EmptyTent(Func<string, string> t)
    {
        string k(int n) => t($"story.e2-tent.{n}");
        var c = new List<string>
        {
            "none",
            $"{CampfireX} {CampfireY - 1}",
            $"farmer {CampfireX - 4} {CampfireY + 2} 1 Abigail {CampfireX + 1} {CampfireY + 1} 3",
            "skippable",
            "ambientLight 60 40 10",
            // The camp as the creature left it (rows 129-131, 97). Each sorts in front of the map's own tent, fire and tree
            // (sorting at their own row put them behind, so the fire still burned in the pictures).
            Ev.Sprite("linus-tent-torn", 0, 0, 48, 96, 90000, 1, 0, TornTentX, TornTentY, sortTileY: TornTentY + 7f),
            Ev.Sprite("campfire-cold", 0, 0, 16, 16, 90000, 1, 0, CampfireX, CampfireY, sortTileY: CampfireY + 1.5f),
            Ev.Sprite("claw-marks", 0, 0, 16, 32, 90000, 1, 0, ClawTreeX, ClawTreeY, sortTileY: ClawTreeY + 3f),
            Ev.Sprite("snagged-blanket", 0, 0, 16, 16, 90000, 1, 0, BlanketX, BlanketY, sortTileY: BlanketY + 1.5f),
            Ev.PoseAs("Abigail", "abigail-story-poses", 2, 1),
            "move farmer 3 0 1",
            Say("Abigail", k(1)),
            Ev.Unposed("Abigail"),
            "move Abigail 0 -2 0",
            Say("Abigail", k(2)),
            "faceDirection Abigail 1",
            "faceDirection farmer 0",
            $"viewport move 1 -1 1500",
            Say("Abigail", k(3)),
            Episode1Scenes.Choice(new[] { k(4), k(5) }, new[] { Episode1Scenes.Branch("Abigail", k(6), 15), Episode1Scenes.Branch("Abigail", k(7), 0) }),
            Say("Abigail", k(8)),
            "move Abigail 0 4 2",
            "move Abigail 4 0 1",
            "end",
        };
        return string.Join("/", c);
    }
}
