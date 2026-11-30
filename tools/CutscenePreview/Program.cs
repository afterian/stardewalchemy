using StardewAlchemy.Core.Story.Cutscenes;

// Cutscene previews without the game. For every scene in CutsceneCatalog: build its script from the code and
// i18n/default.json, simulate it on the exported map (cutscenes/maps/<location>.map.json, if there is one), and write
//   previews/<id>.html   the scene playing, with its commands and problems
//   previews/<id>.txt    the script as a cutscene lab file (mm_cutscene) to try changes in the game
//   previews/index.html  every scene, its length and whether it has problems
// Usage: dotnet run --project tools/CutscenePreview [-- --only <id>] [--out <folder>]
// Exit code 1 if a scene has an error (a warning or note doesn't fail).

string root = FindRoot();
string outDir = Path.Combine(root, "previews");
string? only = null;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--out" && i + 1 < args.Length) outDir = Path.GetFullPath(args[++i]);
    else if (args[i] == "--only" && i + 1 < args.Length) only = args[++i];
}
Directory.CreateDirectory(outDir);
var tr = Translations.Load(Path.Combine(root, "src", "StardewAlchemy", "i18n", "default.json"));
string maps = Path.Combine(root, "cutscenes", "maps");
var built = DateTime.Now;
var done = new List<(Cutscene, SimResult, string)>();
int errors = 0;
foreach (var scene in CutsceneCatalog.All.Where(s => only == null || s.Id.Equals(only, StringComparison.OrdinalIgnoreCase)))
{
    var map = MapGrid.Load(maps, scene.Location);
    var sim = CutsceneSim.Run(scene.Build(tr.Get), map, scene.Answers, scene.ExtraCommands);
    string file = scene.Id + ".html";
    File.WriteAllText(Path.Combine(outDir, file), PreviewPage.Build(scene, sim, built, Keyframes.Plan(scene, sim)));
    File.WriteAllText(Path.Combine(outDir, scene.Id + ".txt"), CutsceneCatalog.LabFile(scene, tr.Get));
    done.Add((scene, sim, file));
    Console.WriteLine($"{scene.Id}: {sim.Seconds:0.0} s, {sim.Script.Commands.Count} commands{(map == null ? ", no map export (grid only)" : "")}");
    foreach (var issue in sim.Issues.Where(i => i.Severity != "note"))
        Console.WriteLine("  " + issue);
    errors += sim.Errors.Count();
}
foreach (string key in tr.Missing)
{
    Console.WriteLine($"  error: i18n/default.json has no \"{key}\"");
    errors++;
}
File.WriteAllText(Path.Combine(outDir, "index.html"), PreviewPage.Index(done, built));
Console.WriteLine($"Wrote {done.Count} preview(s) to {outDir}");
return errors > 0 ? 1 : 0;

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "StardewAlchemy.sln")))
        dir = dir.Parent;
    return dir?.FullName ?? Directory.GetCurrentDirectory();
}
