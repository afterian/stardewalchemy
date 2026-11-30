using System.Text.Json;

namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>The mod's i18n/default.json read without SMAPI, for building scripts offline. Missing keys are recorded, and
/// come back as "(no translation: key)" the way SMAPI shows them.</summary>
public sealed class Translations
{
    private readonly Dictionary<string, string> values;
    private readonly HashSet<string> missing = new();

    public Translations(IDictionary<string, string> values) => this.values = new Dictionary<string, string>(values);

    public static Translations Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return new Translations(doc.RootElement.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String)
            .ToDictionary(p => p.Name, p => p.Value.GetString() ?? ""));
    }

    /// <summary>Keys asked for that i18n doesn't have.</summary>
    public IReadOnlyCollection<string> Missing => missing;

    public string Get(string key)
    {
        if (values.TryGetValue(key, out string? v))
            return v;
        missing.Add(key);
        return $"(no translation: {key})";
    }
}
