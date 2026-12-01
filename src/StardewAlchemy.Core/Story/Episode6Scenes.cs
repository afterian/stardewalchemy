namespace StardewAlchemy.Core.Story;

/// <summary>Event scripts for Episode 6: Fur and Moonlight (docs/story/06-episode-6.md).</summary>
public static class Episode6Scenes
{
    public const string SaloonLocation = "Saloon", WitchHutLocation = "WitchHut";
    public const string WitchActor = "Witch", WitchSprite = BuildInfo.UniqueId + "_Witch";

    private static string Q(string text) => text.Replace("\"", "'");
    private static string Say(string who, string line) => $"speak {who} \"{Q(line)}\"";

    public static string LinusFree(Func<string, string> t)
    {
        string k(int n) => t($"story.e6-linus.{n}");
        int x = Episode2Scenes.CampfireX, y = Episode2Scenes.CampfireY;
        var c = new List<string>
        {
            "none",
            $"{x} {y}",
            $"farmer {x - 4} {y + 2} 1 Linus {x + 1} {y + 1} 3",
            "skippable",
            Ev.Sprite("sunbeams", 0, 0, 64, 128, 400, 2, 20, x - 3, y - 6),
            Ev.PoseAs("Linus", "linus-cooking", 0),
            "move farmer 3 0 1",
            Say("Linus", k(1)),
            Ev.PoseAs("Linus", "linus-cooking", 2),
            Ev.Sprite("little-bird", 0, 0, 8, 8, 200, 2, 0, x + 1, y - 1, extra: new[] { "hold_last_frame" }),
            Say("Linus", k(2)),
            Ev.Unposed("Linus"),
            "faceDirection Linus 0",
            Say("Linus", k(3)),
            "faceDirection Linus 3",
            Say("Linus", k(4)),
            Episode1Scenes.Choice(new[] { k(5), k(6) }, new[] { Episode1Scenes.Branch("Linus", k(7), 0), Episode1Scenes.Branch("Linus", k(8), 20) }),
            Say("Linus", k(9)),
            "playSound pickUpItem",
            "end",
        };
        return string.Join("/", c);
    }

    public static string WizardLesson(Func<string, string> t)
    {
        string k(int n) => t($"story.e6-wizard.{n}");
        int wx = Episode2Scenes.WizardX, wy = Episode2Scenes.WizardY;
        var c = new List<string>
        {
            "none",
            $"{wx + 1} {wy + 2}",
            $"farmer {Episode2Scenes.TowerFarmerX} {Episode2Scenes.TowerFarmerY} 0 Wizard {wx} {wy} 2",
            "skippable",
            "move farmer 0 -4 0",
            Ev.Sprite("potion-glow", 0, 0, 16, 16, 120, 6, 2, wx, wy - 1, extra: new[] { "color", "Silver" }),
            Say("Wizard", k(1)),
            "faceDirection Wizard 1",
            "ambientLight 90 90 90",
            Ev.Sprite("silver-flare", 0, 0, 32, 96, 100, 8, 0, wx + 1, wy - 5),
            "screenFlash 0.8",
            Ev.Sprite("spirit-wolf-run", 0, 32, 32, 32, 90, 6, 4, wx - 4, wy - 1, extra: new[] { "motion", "6", "0" }),
            "faceDirection Wizard 2",
            Say("Wizard", k(2)),
            Say("Wizard", k(3)),
            Say("Wizard", k(4)),
            Episode1Scenes.Choice(new[] { k(5), k(6) }, new[] { Episode1Scenes.Branch("Wizard", k(7), 0), Episode1Scenes.Branch("Wizard", k(8), 0) }),
            Say("Wizard", k(9)),
            Say("Wizard", k(10)),
            Say("Wizard", k(11)),
            Ev.Sprite("trapdoor", 16, 0, 16, 16, 60000, 1, 0, wx - 2, wy + 2),
            Ev.Sprite("smoke-puff", 0, 0, 32, 32, 110, 8, 1, wx - 2.5f, wy + 1, extra: new[] { "color", "MediumPurple" }),
            "playSound boulderBreak",
            Ev.Sprite("witchs-cauldron", 0, 0, 32, 32, 60000, 1, 0, wx - 2.5f, wy + 1),
            "ambientLight 40 40 40",
            Say("Wizard", k(12)),
            "playSound newRecipe",
            "end",
        };
        return string.Join("/", c);
    }

    public static string Saloon(Func<string, string> t)
    {
        string k(int n) => t($"story.e6-saloon.{n}");
        var c = new List<string>
        {
            "none",
            "14 20",
            "farmer 14 23 0 Gus 14 18 2 Lewis 21 20 3 Marnie 23 20 3 Shane 6 20 1 Pam 7 20 1 Abigail 16 21 3 Linus 12 21 1 Sebastian 25 21 3 Sam 24 22 3",
            "skippable",
            Ev.Sprite("bunting", 0, 0, 64, 16, 500, 2, 30, 4, 17),
            Ev.Sprite("bunting", 0, 0, 64, 16, 500, 2, 30, 20, 17),
            Ev.Sprite("saloon-banner", 0, 0, 96, 16, 60000, 1, 0, 11, 16),
            "move farmer 0 -1 0",
            "faceDirection Lewis 2", "faceDirection Marnie 2", "faceDirection Abigail 2", "faceDirection Linus 2", "faceDirection Sam 2",
            "playSound yoba",
            Ev.Sprite("confetti", 0, 0, 32, 32, 90, 6, 0, 13.5f, 20),
            Say("Gus", k(1)),
            Ev.PoseAs("Lewis", "lewis-chair", 0),
            Say("Lewis", k(2)),
            Ev.PoseAs("Lewis", "lewis-chair", 1),
            Say("Marnie", k(3)),
            Ev.PoseAs("Lewis", "lewis-chair", 0),
            Say("Lewis", k(4)),
            Ev.Unposed("Lewis"),
            Say("Shane", k(5)),
            Ev.PoseAs("Pam", "pam-elbow", 0),
            Say("Pam", k(6)),
            Ev.Unposed("Pam"),
            Say("Shane", k(7)),
            "jump Sam", "pause 300", "jump Sam", "pause 300", "jump Sam",
            Say("Sam", k(8)),
            Say("Abigail", k(9)),
            Say("Sebastian", k(10)),
            Say("Abigail", k(11)),
            Say("Linus", k(12)),
            "playSound yoba",
            Ev.Sprite("raised-glass", 0, 0, 8, 8, 2500, 1, 0, 12.2f, 19.7f),
            Ev.Sprite("raised-glass", 0, 0, 8, 8, 2500, 1, 0, 16.2f, 19.7f),
            Ev.Sprite("raised-glass", 0, 0, 8, 8, 2500, 1, 0, 21.2f, 18.7f),
            Ev.Sprite("raised-glass", 0, 0, 8, 8, 2500, 1, 0, 23.2f, 18.7f),
            "pause 2000",
            "globalFade 0.01",
            "viewport -1000 -1000",
            "end",
        };
        return string.Join("/", c);
    }

    public static string Notebook(Func<string, string> t)
    {
        string k(int n) => t($"story.e6-notebook.{n}");
        int ax = Episode1Scenes.RoomAbigailX, ay = Episode1Scenes.RoomAbigailY;
        var c = new List<string>
        {
            "none",
            $"{ax + 1} {ay + 1}",
            $"farmer {Episode1Scenes.RoomFarmerX} {Episode1Scenes.RoomFarmerY} 0 Abigail {ax} {ay} 2",
            "skippable",
            Ev.Sprite("sunbeams", 0, 0, 64, 128, 400, 2, 20, ax + 1, ay - 4),
            Ev.Sprite("pin-map", 32, 0, 32, 32, 60000, 1, 0, ax + 2, ay - 3, sortTileY: ay - 2),
            Ev.Sprite("photo", 0, 0, 8, 8, 60000, 1, 0, ax + 2.4f, ay - 2.6f, sortTileY: ay - 1.9f),
            Ev.PoseAs("Abigail", "abigail-sitting", 3),
            "move farmer 0 -2 0",
            Say("Abigail", k(1)),
            Ev.PoseAs("Abigail", "abigail-notebook-pose", 0),
            Say("Abigail", k(2)),
            Ev.ShowCard("notebook-cover", 1, 2500),
            Ev.Unposed("Abigail"),
            Say("Abigail", k(3)),
            Episode1Scenes.Choice(new[] { k(4), k(5) }, new[] { Episode1Scenes.Branch("Abigail", k(6), 30) + "\\emote Abigail 20", Episode1Scenes.Branch("Abigail", k(7), 15) }),
            Say("Abigail", k(8)),
            Say("Abigail", k(9)),
            "end",
        };
        return string.Join("/", c);
    }

    /// <summary>6.6 on the farm, after the werewolf howls under the full Hollow Moon. <paramref name="x"/>, <paramref name="y"/>: the farmer's tile.</summary>
    public static string Epilogue(Func<string, string> t, int x, int y)
    {
        string k(int n) => t($"story.e6-epilogue.{n}");
        var c = new List<string>
        {
            "none",
            $"{x} {y - 2}",
            $"farmer {x} {y} 0",
            "skippable",
            "ambientLight 200 200 100",
            Ev.Sprite("hollow-moon-sky", 0, 0, 64, 64, 300, 4, 10, x - 2, y - 9),
            "viewport move 0 -1 3000",
            "pause 2000",
            "playSound dog_bark",
            "pause 1200",
            "playSound dog_bark",
            Ev.Sprite("eyes-other", 96, 0, 32, 16, 1000, 1, 0, x - 8, y - 3, alphaFade: 0.003f),
            "pause 1200",
            $"message \"{Q(k(1))}\"",
            $"message \"{Q(k(2))}\"",
            "globalFade 0.01",
            "viewport -1000 -1000",
            "end",
        };
        return string.Join("/", c);
    }

    /// <summary>The optional Witch scene: version A during the story, B after it.</summary>
    public static string Witch(Func<string, string> t, bool after)
    {
        string v = after ? "b" : "a";
        string k(int n) => t($"story.ex-witch-{v}.{n}");
        var c = new List<string>
        {
            "none",
            "7 6",
            $"farmer 7 13 0",
            "skippable",
            $"addTemporaryActor {WitchSprite} 16 32 7 7 0 false Character {WitchActor}",
            "move farmer 0 -3 0", // a tile of room between the farmer and the Witch
            "faceDirection Witch 2",
            "move Witch 0 1 2",
            Ev.PoseAs(WitchActor, "witch-poses", 0),
            "pause 500",
            Ev.PoseAs(WitchActor, "witch-poses", 1),
            "pause 500",
            Ev.Unposed(WitchActor),
            Say(WitchActor, k(1)),
            Say(WitchActor, k(2)),
            Say(WitchActor, k(3)),
        };
        if (after)
            c.Add(Ev.Sprite("cauldron-splash", 0, 0, 16, 16, 100, 5, 0, 7, 6, extra: new[] { "color", "LimeGreen" }));
        else
            c.Add(Ev.PoseAs(WitchActor, "witch-poses", 2));
        c.Add(Say(WitchActor, k(4)));
        if (!after)
            c.Add(Say(WitchActor, k(5)));
        c.Add("end");
        return string.Join("/", c);
    }
}
