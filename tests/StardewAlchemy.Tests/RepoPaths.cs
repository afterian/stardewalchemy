namespace StardewAlchemy.Tests;

/// <summary>Finds the repository root (the folder with StardewAlchemy.sln) from the test output folder.</summary>
internal static class RepoPaths
{
    public static string Root { get; } = FindRoot();

    public static string Manifest => Path.Combine(Root, "src", "StardewAlchemy", "manifest.json");

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "StardewAlchemy.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Could not find StardewAlchemy.sln above " + AppContext.BaseDirectory);
    }
}
