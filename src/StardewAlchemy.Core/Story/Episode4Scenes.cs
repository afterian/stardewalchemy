namespace StardewAlchemy.Core.Story;

/// <summary>Event scripts for Episode 4: Silver and Wolfsbane (docs/story/04-episode-4.md).</summary>
public static class Episode4Scenes
{
    public const string TownLocation = "Town";

    /// <summary>The graveyard in the south of Town, where Abigail practises with her slingshot (scene 4.5).</summary>
    public const int GraveX = 45, GraveY = 89;

    private static string Q(string text) => text.Replace("\"", "'");
    private static string Say(string who, string line) => $"speak {who} \"{Q(line)}\"";

    /// <summary>4.3: the Wizard takes the wolfsbane and brews; his hat ends up askew.</summary>
    public static string WizardBrews(Func<string, string> t)
    {
        string k(int n) => t($"story.e4-brew.{n}");
        int wx = Episode2Scenes.WizardX, wy = Episode2Scenes.WizardY;
        var c = new List<string>
        {
            "none",
            $"{wx + 1} {wy + 2}",
            $"farmer {Episode2Scenes.TowerFarmerX} {Episode2Scenes.TowerFarmerY} 0 Wizard {wx} {wy} 2",
            "skippable",
            "move farmer 0 -4 0",
            Say("Wizard", k(1)),
            "emote Wizard 36",
            "faceDirection Wizard 1",
            Ev.Sprite("cauldron-splash", 0, 0, 16, 16, 90, 5, 0, wx + 1, wy, extra: new[] { "color", "LimeGreen" }),
            "pause 500",
            Ev.Sprite("cauldron-splash", 0, 0, 16, 16, 90, 5, 0, wx + 1, wy, extra: new[] { "color", "LimeGreen" }),
            "pause 500",
            Ev.Sprite("cauldron-splash", 0, 0, 16, 16, 90, 5, 0, wx + 1, wy, extra: new[] { "color", "LimeGreen" }),
            "playSound bubbles",
            Ev.Sprite("smoke-puff", 0, 0, 32, 32, 110, 8, 2, wx, wy - 2, extra: new[] { "color", "LimeGreen" }),
            "screenFlash 0.6",
            "shake Wizard 600",
            "faceDirection Wizard 2",
            Say("Wizard", k(2)),
            "end",
        };
        return string.Join("/", c);
    }

    /// <summary>4.3, the next day: the draught under the starlight.</summary>
    public static string Draught(Func<string, string> t)
    {
        string k(int n) => t($"story.e4-draught.{n}");
        int wx = Episode2Scenes.WizardX, wy = Episode2Scenes.WizardY;
        var c = new List<string>
        {
            "none",
            $"{wx + 1} {wy + 2}",
            $"farmer {Episode2Scenes.TowerFarmerX} {Episode2Scenes.TowerFarmerY} 0 Wizard {wx} {wy} 2",
            "skippable",
            "move farmer 0 -4 0",
            Ev.Sprite("potion-glow", 0, 0, 16, 16, 120, 6, 1, wx, wy - 1, extra: new[] { "color", "PaleGreen" }),
            "playSound reward",
            Say("Wizard", k(1)),
            Say("Wizard", k(2)),
            "end",
        };
        return string.Join("/", c);
    }

    /// <summary>4.4: Linus drinks the draught where he stands and smells out the den. <paramref name="x"/>, <paramref name="y"/>: Linus's tile.</summary>
    public static string LinusDen(Func<string, string> t, int x, int y)
    {
        string k(int n) => t($"story.e4-linus.{n}");
        var c = new List<string>
        {
            "none",
            $"{x} {y}",
            $"farmer {x + 1} {y} 3 Linus {x} {y} 1",
            "skippable",
            "playSound pickUpItem",
            Say("Linus", k(1)),
            "emote Linus 36",
            "playSound gulp",
            "shake Linus 1000",
            Ev.Sprite("silver-aura", 0, 0, 32, 48, 100, 6, 1, x - 0.25f, y - 2),
            "pause 1000",
            Ev.PoseAs("Linus", "linus-changing", 0, 0),
            "pause 500",
            Ev.Unposed("Linus"),
            Say("Linus", k(2)),
            Say("Linus", k(3)),
            Ev.ShowCard("cindersap-map", 0, 4000),
            Say("Linus", k(4)),
            Say("Linus", k(5)),
            Episode1Scenes.Choice(new[] { k(6), k(7) }, new[] { Episode1Scenes.Branch("Linus", k(8), 15), Episode1Scenes.Branch("Linus", k(9), 0) }),
            "playSound reward",
            "end",
        };
        return string.Join("/", c);
    }

    public static string Promise(Func<string, string> t)
    {
        string k(int n) => t($"story.e4-promise.{n}");
        int ax = GraveX, ay = GraveY;
        var c = new List<string>
        {
            "none",
            $"{ax} {ay - 1}",
            $"farmer {ax + 5} {ay + 2} 3 Abigail {ax} {ay} 0",
            "skippable",
            "ambientLight 0 60 120",
        };
        for (int i = 0; i < 5; i++)
            c.Add(Ev.Sprite("tin-can", 0, 0, 16, 16, 60000, 1, 0, ax - 2 + i, ay - 3, sortTileY: ay - 2.5f));
        c.AddRange(new[]
        {
            Ev.PoseAs("Abigail", "abigail-slingshot", 0, 2),
            "pause 500",
            Ev.PoseAs("Abigail", "abigail-slingshot", 2, 2),
            "playSound hammer",
            "pause 700",
            Ev.PoseAs("Abigail", "abigail-slingshot", 3, 2),
            "playSound hammer",
            "move farmer -3 0 3",
            "move farmer 0 -1 0",
            Say("Abigail", k(1)),
        });
        for (int i = 0; i < 3; i++)
        {
            c.Add(Ev.PoseAs("Abigail", "abigail-slingshot", 2 + i % 2, 2));
            c.Add("playSound clank");
            c.Add(Ev.Sprite("tin-can", 16, 0, 16, 16, 60000, 1, 0, ax - 2 + i, ay - 3, sortTileY: ay - 2.4f, extra: new[] { "motion", "0", "-1" }));
            c.Add("pause 350");
        }
        c.AddRange(new[]
        {
            Ev.PoseAs("Abigail", "abigail-sitting", 0),
            "ambientLight 80 80 30",
            Say("Abigail", k(2)),
            Say("Abigail", k(3)),
            Ev.PoseAs("Abigail", "abigail-sitting", 1),
            Say("Abigail", k(4)),
            Episode1Scenes.Choice(new[] { k(5), k(6), k(7) }, new[] { Episode1Scenes.Branch("Abigail", k(8), 30), Episode1Scenes.Branch("Abigail", k(9), 15), Episode1Scenes.Branch("Abigail", k(10), 0) }),
            Say("Abigail", k(11)),
            Say("Abigail", k(12)),
            Episode1Scenes.Choice(new[] { k(13), k(14) }, new[] { Episode1Scenes.Branch("Abigail", k(15), 0), Episode1Scenes.Branch("Abigail", k(16), 0) }),
            Ev.ShowCard("pinky-swear", 0, 2000),
            "playSound yoba",
            Ev.Unposed("Abigail"),
            Say("Abigail", k(17)),
            "move Abigail 0 3 2",
            "move Abigail -6 0 3",
            "end",
        });
        return string.Join("/", c);
    }
}
