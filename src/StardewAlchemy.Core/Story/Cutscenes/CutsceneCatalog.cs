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
            t => IntroScene.Script(t("story.intro.thought")), ExtraCommands: Ev.Commands),
        new Cutscene("abigail-room", "1.1 Abigail's room", Episode1Scenes.RoomLocation, HollowIds.AbigailRoom, Episode1Scenes.AbigailRoom, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("stakeout", "1.5 The stakeout", Episode1Scenes.StakeoutLocation, HollowIds.Stakeout, Episode1Scenes.Stakeout, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("wizard-lore", "2.2 The Wizard's lore", Episode2Scenes.TowerLocation, HollowIds.WizardLore, t => Episode2Scenes.WizardLore(t, 7), Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("lake", "2.5 The suspect at the lake", Episode2Scenes.MountainLocation, HollowIds.Lake, Episode2Scenes.Lake, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("empty-tent", "2.6 Linus is gone", Episode2Scenes.MountainLocation, HollowIds.EmptyTent, Episode2Scenes.EmptyTent, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("gunther-page", "3.1 Gunther's page", Episode3Scenes.MuseumLocation, HollowIds.GuntherPage, t => Episode3Scenes.GuntherPage(t, Episode3Scenes.GuntherX, Episode3Scenes.GuntherY), ExtraCommands: Ev.Commands),
        new Cutscene("gus-page", "3.1 Gus's page", Episode3Scenes.SaloonLocation, HollowIds.GusPage, t => Episode3Scenes.GusPage(t, Episode3Scenes.GusX, Episode3Scenes.GusY), ExtraCommands: Ev.Commands),
        new Cutscene("wizard-warden", "3.2 The Wizard and the warden", Episode2Scenes.TowerLocation, HollowIds.WizardWarden, Episode3Scenes.WizardWarden, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("linus-returns", "3.4 Linus comes back", Episode2Scenes.MountainLocation, HollowIds.LinusReturns, Episode3Scenes.LinusReturns, Answers: "1,1", ExtraCommands: Ev.Commands),
        new Cutscene("wizard-brews", "4.3 The Wizard brews the draught", Episode2Scenes.TowerLocation, HollowIds.WizardBrews, Episode4Scenes.WizardBrews, ExtraCommands: Ev.Commands),
        new Cutscene("draught", "4.3 The draught, the next day", Episode2Scenes.TowerLocation, HollowIds.DraughtScene, Episode4Scenes.Draught, ExtraCommands: Ev.Commands),
        new Cutscene("linus-den", "4.4 Linus finds the den", Episode2Scenes.MountainLocation, HollowIds.LinusDraught, t => Episode4Scenes.LinusDen(t, 29, 11), Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("promise", "4.5 Abigail's promise", Episode4Scenes.TownLocation, HollowIds.Promise, Episode4Scenes.Promise, Answers: "1,1", ExtraCommands: Ev.Commands),
        new Cutscene("abigail-gone", "5.1 Abigail is gone", Episode1Scenes.RoomLocation, HollowIds.AbigailGone, Episode5Scenes.AbigailGone, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("confront", "5.4 The Hollow Wolf", HollowWolf.DenLocation, HollowIds.Confront, Episode5Scenes.Confront, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("victory", "5.6 The Hollow Wolf goes home", HollowWolf.DenLocation, HollowIds.Victory, Episode5Scenes.Victory, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("linus-free", "6.2 Linus is himself", Episode2Scenes.MountainLocation, HollowIds.LinusFree, Episode6Scenes.LinusFree, Answers: "2", ExtraCommands: Ev.Commands),
        new Cutscene("wizard-lesson", "6.3 The Wizard's lesson", Episode2Scenes.TowerLocation, HollowIds.WizardLesson, Episode6Scenes.WizardLesson, Answers: "2", ExtraCommands: Ev.Commands),
        new Cutscene("saloon", "6.4 The town talks", Episode6Scenes.SaloonLocation, HollowIds.SaloonParty, Episode6Scenes.Saloon, ExtraCommands: Ev.Commands),
        new Cutscene("notebook", "6.5 Abigail's notebook", Episode1Scenes.RoomLocation, HollowIds.NotebookScene, Episode6Scenes.Notebook, Answers: "1", ExtraCommands: Ev.Commands),
        new Cutscene("epilogue", "6.6 The first Hollow Moon", "Farm", HollowIds.Epilogue, t => Episode6Scenes.Epilogue(t, 64, 15), ExtraCommands: Ev.Commands),
        new Cutscene("witch-a", "The Witch remembers (during the story)", Episode6Scenes.WitchHutLocation, HollowIds.WitchScene, t => Episode6Scenes.Witch(t, false), ExtraCommands: Ev.Commands),
        new Cutscene("witch-b", "The Witch remembers (after the story)", Episode6Scenes.WitchHutLocation, HollowIds.WitchScene + "B", t => Episode6Scenes.Witch(t, true), ExtraCommands: Ev.Commands),
        new Cutscene("den-entrance", "5.3 Behind the falling water", "Forest", HollowIds.DenEntrance, t => Episode5Scenes.DenEntrance(t, HollowWolf.EnterX, HollowWolf.EnterY), ExtraCommands: Ev.Commands),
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
