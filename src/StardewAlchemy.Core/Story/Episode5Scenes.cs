namespace StardewAlchemy.Core.Story;

/// <summary>Event scripts for Episode 5: The Hollow Moon (docs/story/05-episode-5.md). The fight itself is code (HollowWolfFight).</summary>
public static class Episode5Scenes
{
    /// <summary>The eight trail marks through Cindersap, from the north entrance to the river cliffs by the den (scene 5.2).</summary>
    public static readonly (int X, int Y)[] Trail = { (68, 9), (60, 18), (52, 27), (37, 41), (29, 47), (20, 60), (14, 74), (9, 88) };

    /// <summary>What each mark looks like: a paw print, or something Abigail dropped (sheet, x, y, w, h).</summary>
    public static readonly (string Sheet, int X, int Y, int W, int H)[] Marks =
    {
        ("paw-prints", 0, 0, 16, 16), ("tin-can", 0, 0, 16, 16), ("paw-prints", 16, 0, 16, 16), ("fur-wisps", 0, 0, 8, 8),
        ("feathers", 0, 0, 16, 16), ("paw-prints", 32, 0, 16, 16), ("tin-can", 16, 0, 16, 16), ("paw-prints", 48, 0, 16, 16),
    };

    private static string Q(string text) => text.Replace("\"", "'");
    private static string Say(string who, string line) => $"speak {who} \"{Q(line)}\"";

    public static string AbigailGone(Func<string, string> t)
    {
        string k(int n) => t($"story.e5-gone.{n}");
        var c = new List<string>
        {
            "none",
            "4 18",
            "farmer 6 28 0 Caroline 4 19 2 Pierre 7 19 2",
            "skippable",
            Ev.EpisodeTitle(5),
            "ambientLight 120 120 60",
            "move farmer 0 -6 0",
            "move Caroline 1 0 1",
            "move Caroline 0 2 2",
            Say("Caroline", k(1)),
            Say("Pierre", k(2)),
            "playSound shwip",
            Say("Pierre", k(3)),
            Episode1Scenes.Choice(new[] { k(4), k(5) }, new[]
            {
                Episode1Scenes.Branch("Caroline", k(6), 10) + "\\friendship Pierre 10",
                Episode1Scenes.Branch("Pierre", k(7), 0),
            }),
            Ev.PoseAs("Caroline", "caroline-hands", 0),
            Say("Caroline", k(8)),
            Ev.Unposed("Caroline"),
            "end",
        };
        return string.Join("/", c);
    }

    public static string DenEntrance(Func<string, string> t, int x, int y)
    {
        string k(int n) => t($"story.e5-den.{n}");
        var c = new List<string>
        {
            "none",
            $"{x} {y - 1}",
            $"farmer {x + 2} {y} 3",
            "skippable",
            "ambientLight 200 200 110",
            Ev.Sprite("waterfall-spray", 0, 0, 64, 64, 120, 4, 8, x - 3, y - 3),
            "move farmer -1 0 3",
            Ev.Sprite("drips", 0, 0, 8, 16, 150, 4, 10, x - 1, y - 2),
            Ev.Sprite("hester-seal", 16, 0, 16, 16, 60000, 1, 0, x - 1, y),
            "pause 600",
            "playSound pickUpItem",
            $"message \"{Q(k(1))}\"",
            Ev.Sprite("fog", 0, 0, 128, 64, 200, 4, 3, x - 4, y - 2, alphaFade: 0.004f),
            "playSound dog_bark",
            Ev.Sprite("pebbles-fall", 0, 0, 8, 8, 90, 4, 3, x - 1, y - 3, extra: new[] { "motion", "0", "3" }),
            "pause 800",
            $"message \"{Q(k(2))}\"",
            "end",
        };
        return string.Join("/", c);
    }

    public static string Confront(Func<string, string> t)
    {
        string k(int n) => t($"story.e5-confront.{n}");
        var f = HollowWolf.FarmerSpawn;
        var a = HollowWolf.AbigailSpawn;
        var c = new List<string>
        {
            "none",
            $"{f.X} {f.Y - 3}",
            $"farmer {f.X} {f.Y} 0 Abigail {a.X} {a.Y + 1} 2",
            "skippable",
            "ambientLight 150 145 85", // as the fight: moody but readable
            "move farmer 0 -2 0",
            Ev.PoseAs("Abigail", "abigail-slingshot", 0, 0),
            "viewport move 0 -1 3000",
            Say("Abigail", k(1)),
            Say("Abigail", k(2)),
            Ev.Sprite("hollow-wolf-eyes", 0, 0, 32, 16, 600, 4, 0, a.X - 1, a.Y - 2, extra: new[] { "hold_last_frame" }),
            "pause 2000",
            Ev.Sprite("hollow-wolf-reveal", 0, 0, 64, 64, 220, 8, 0, HollowWolf.BossSpawn.X - 1.5f, HollowWolf.BossSpawn.Y - 3, extra: new[] { "hold_last_frame" }),
            "pause 1800",
            "playSound boulderBreak",
            $"message \"{Q(k(3))}\"",
            $"message \"{Q(k(4))}\"",
            $"message \"{Q(k(5))}\"",
            Episode1Scenes.Choice(new[] { k(6), k(7) }, new[] { $"message \"{Q(k(8))}\"", $"message \"{Q(k(9))}\"" }),
            Ev.Unposed("Abigail"),
            $"move Abigail 0 {f.Y - a.Y - 4} 2",
            Say("Abigail", k(10)),
            "end",
        };
        return string.Join("/", c);
    }

    public static string Victory(Func<string, string> t)
    {
        string k(int n) => t($"story.e5-victory.{n}");
        var p = HollowWolf.PoolCenter;
        var c = new List<string>
        {
            "none",
            $"{p.X} {p.Y}",
            $"farmer {p.X} {p.Y + 4} 0 Abigail {p.X + 2} {p.Y + 4} 0",
            "skippable",
            "ambientLight 150 145 85", // readable, as the fight
            Ev.Sprite("hollow-wolf-states", 384, 0, 64, 64, 400, 3, 0, p.X - 1.5f, p.Y - 3, extra: new[] { "hold_last_frame" }),
            "pause 1500",
            Ev.Sprite("hollow-wolf-spirit", 0, 0, 64, 64, 350, 8, 0, p.X - 1.5f, p.Y - 3, extra: new[] { "hold_last_frame" }),
            "pause 2900",
            $"message \"{Q(k(1))}\"",
            $"message \"{Q(k(2))}\"",
            $"message \"{Q(k(3))}\"",
            "afterian.StardewAlchemy_witchTip",
            Ev.ShowCard("night-sky-mountains", 0, 3000),
            "playSound dog_bark",
            Ev.Sprite("spirit-motes", 0, 0, 8, 8, 120, 6, 6, p.X, p.Y - 1, extra: new[] { "motion", "0", "-2" }),
            Ev.Sprite("spirit-motes", 0, 0, 8, 8, 140, 6, 6, p.X + 1, p.Y - 2, extra: new[] { "motion", "0.5", "-2" }),
            "pause 2000",
            Ev.Sprite("potion-glow", 0, 0, 16, 16, 120, 6, 6, p.X, p.Y, extra: new[] { "color", "Silver" }),
            "playSound cluck",
            Ev.PoseAs("Abigail", "abigail-sitting", 2),
            "emote Abigail 32",
            Say("Abigail", k(4)),
            Say("Abigail", k(5)),
            Episode1Scenes.Choice(new[] { k(6), k(7) }, new[] { Episode1Scenes.Branch("Abigail", k(8), 40), Episode1Scenes.Branch("Abigail", k(9), 25) }),
            Ev.PoseAs("Abigail", "abigail-hens", 0),
            Say("Abigail", k(10)),
            Say("Abigail", k(11)),
            "move farmer 0 -3 0",
            "playSound getNewSpecialItem",
            "globalFade 0.01",
            "viewport -1000 -1000",
            "end newDay",
        };
        return string.Join("/", c);
    }
}
