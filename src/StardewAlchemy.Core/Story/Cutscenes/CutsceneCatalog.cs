namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>
/// One cutscene of the mod, as the preview tools see it: where it plays and how to build its script.
/// <paramref name="Build"/> gets a translation lookup (i18n key to text) so scripts stay free of hard-coded lines.
/// <paramref name="Answers"/> are the choices the preview and the in-game recording pick (Mod Master's answers syntax).
/// <paramref name="ExtraCommands"/> are event commands the mod registers itself (the game's own are always known).
/// </summary>
public sealed record Cutscene(string Id, string Title, string Location, string EventId, Func<Func<string, string>, string> Build,
    string Answers = "", IReadOnlyList<string>? ExtraCommands = null);

/// <summary>
/// Every cutscene in the mod. Add one entry per new scene: the offline previewer (tools/CutscenePreview), the
/// Core tests (every scene simulates with no errors and every line it uses exists in i18n), the cutscene lab files
/// (cutscenes/&lt;id&gt;.txt in the mod folder) and the in-game recordings (alchemy:cutscene-&lt;id&gt;) all read this list.
/// See docs/story-testing.md.
/// </summary>
public static class CutsceneCatalog
{
    public static readonly IReadOnlyList<Cutscene> All = new[]
    {
        new Cutscene("bus-stop", "P.1 The bus stop", IntroScene.Location, Stories.IntroEventId,
            t => IntroScene.Script(t("story.intro.thought"))),
        new Cutscene("abigail-room", "1.1 Abigail's room", Episode1Scenes.RoomLocation, HollowIds.AbigailRoom, Episode1Scenes.AbigailRoom, Answers: "1"),
        new Cutscene("stakeout", "1.5 The stakeout", Episode1Scenes.StakeoutLocation, HollowIds.Stakeout, Episode1Scenes.Stakeout, Answers: "1"),
    };

    public static Cutscene? Get(string id) => All.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The scene as a cutscene lab file (Mod Master's mm_cutscene): options, then one command per line.</summary>
    public static string LabFile(Cutscene scene, Func<string, string> translate)
    {
        var lines = new List<string>
        {
            $"# {scene.Title} ({scene.Id}), event {scene.EventId}",
            "# Written by Stardew Alchemy from its code each time the game starts: edit freely to try ideas (saving replays it),",
            "# then copy what you keep into the scene's code. Changes here are lost the next time the game starts.",
            $"# location: {scene.Location}",
        };
        if (scene.Answers.Length > 0)
            lines.Add($"# answers: {scene.Answers}");
        lines.AddRange(scene.Build(translate).Split('/'));
        return string.Join("\n", lines) + "\n";
    }
}
