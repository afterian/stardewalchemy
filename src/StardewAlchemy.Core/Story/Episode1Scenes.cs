namespace StardewAlchemy.Core.Story;

/// <summary>
/// Event scripts for Episode 1 (docs/story/01-prologue-and-episode-1.md). Lines come from i18n through <c>t</c>
/// (story.&lt;scene&gt;.&lt;n&gt;). Rewards, quests and flags are given in code when each event ends, so a skipped scene
/// still gives them (story rule 5); only choice friendship is in the script. Art rows 101-174 aren't delivered yet, so
/// the direction's props and close-ups are left out until they are; vanilla emotes and sounds stand in.
/// </summary>
public static class Episode1Scenes
{
    public const string RoomLocation = "SeedShop";
    /// <summary>Abigail's room is the top-left room of Pierre's (her desk and game console); the farmer comes in from its door.</summary>
    public const int RoomFarmerX = 8, RoomFarmerY = 8, RoomAbigailX = 6, RoomAbigailY = 5;

    public const string StakeoutLocation = "Forest";

    /// <summary>The coop fence by Marnie's ranch, where the fur tuft clue sits (scene 1.3), and the stakeout spot.</summary>
    public const int CoopX = 86, CoopY = 17;

    /// <summary>Where Abigail waits for the stakeout (the farmer joins her from the left).</summary>
    public const int StakeoutX = 82, StakeoutY = 16;

    /// <summary>The fur by the farm's forest exit (scene P.0).</summary>
    public const int FurX = 70, FurY = 12;

    private static string Q(string text) => text.Replace("\"", "'");

    /// <summary>A speak command: the line in quotes (the game splits on slashes, so none are allowed in lines).</summary>
    private static string Say(string who, string line) => $"speak {who} \"{Q(line)}\"";

    /// <summary>
    /// A choice with no prompt (the farmer's options), each answer running its own commands. The game splits the answers
    /// on "(break)" and an answer's commands on a single backslash, so lines can't hold a backslash either.
    /// </summary>
    public static string Choice(string[] options, string[] branches) =>
        "quickQuestion #" + string.Join("#", options.Select(Q)) + "(break)" + string.Join("(break)", branches);

    /// <summary>An answer: the villager's reply, then a friendship change (0 = none).</summary>
    public static string Branch(string who, string reply, int friendship) =>
        Say(who, reply) + (friendship != 0 ? $"\\friendship {who} {friendship}" : "");

    public static string AbigailRoom(Func<string, string> t)
    {
        string k(int n) => t($"story.e1-room.{n}");
        var c = new List<string>
        {
            "none",
            $"{RoomAbigailX + 1} {RoomAbigailY + 1}",
            $"farmer {RoomFarmerX} {RoomFarmerY} 0 Abigail {RoomAbigailX} {RoomAbigailY} 0",
            "skippable",
            "ambientLight 55 55 40",
            "pause 800",
            "playSound woodyStep",
            "pause 300",
            "jump Abigail",
            "faceDirection Abigail 3",
            "emote Abigail 16",
            "pause 400",
            Say("Abigail", k(1)),
            "move Abigail -3 0 3",
            "playSound doorClose",
            "pause 400",
            "faceDirection Abigail 0",
            "move farmer 0 -2 0",
            "faceDirection farmer 3",
            Say("Abigail", k(2)),
            Choice(new[] { k(3), k(4), k(5) }, new[] { Branch("Abigail", k(6), 25), Branch("Abigail", k(7), 0), Branch("Abigail", k(8), 10) }),
            Say("Abigail", k(9)),
            Say("Abigail", k(10)),
            Say("Abigail", k(11)),
            Say("Abigail", k(12)),
            "faceDirection Abigail 2",
            Say("Abigail", k(13)),
            "playSound getNewSpecialItem",
            Say("Abigail", k(14)),
            Say("Abigail", k(15)),
            Say("Abigail", k(16)),
            "end",
        };
        return string.Join("/", c);
    }

    public static string Stakeout(Func<string, string> t)
    {
        string k(int n) => t($"story.e1-stakeout.{n}");
        // Crouched against the west wall of Marnie's ranch, out of sight of the treeline.
        int fx = StakeoutX, fy = StakeoutY;
        var c = new List<string>
        {
            "none",
            $"{fx - 4} {fy - 1}",
            $"farmer {fx - 3} {fy} 1 Abigail {fx} {fy} 3",
            "skippable",
            "ambientLight 215 215 120",
            $"addLantern 4 {fx + 1} {fy - 1} 3",
            "move farmer 2 0 1",
            Say("Abigail", k(1)),
            "pause 2000",
            "faceDirection Abigail 3",
            "emote Abigail 40",
            Say("Abigail", k(2)),
            $"addTemporaryActor {IntroScene.ActorSprite} 32 32 {fx - 12} {fy - 2} 1 false Character Werewolf",
            "showFrame Werewolf 19",
            "pause 600",
            "playSound dog_bark",
            Say("Abigail", k(3)),
            "pause 1200",
            "playSound doorCreak",
            "playSound cluck",
            "shake Abigail 400",
            $"warp Werewolf {CoopX} {CoopY + 1}",
            "showFrame Werewolf 18",
            "pause 900",
            "faceDirection Abigail 0",
            "jump Abigail",
            Say("Abigail", k(4)),
            "faceDirection Werewolf 3",
            "speed Werewolf 6",
            "move Werewolf -14 0 3",
            "warp Werewolf -100 -100",
            "move Abigail -3 0 3",
            Say("Abigail", k(5)),
            "pause 600",
            "faceDirection Abigail 1",
            Say("Abigail", k(6)),
            Choice(new[] { k(7), k(8) }, new[] { Branch("Abigail", k(9), 25), Branch("Abigail", k(10), 15) }),
            Say("Abigail", k(11)),
            Say("Abigail", k(12)),
            Say("Abigail", k(13)),
            "globalFade 0.007",
            "viewport -1000 -1000",
            "end",
        };
        return string.Join("/", c);
    }
}
