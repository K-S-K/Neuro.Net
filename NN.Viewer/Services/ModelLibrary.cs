using System.Reflection;

using NN.Model;

namespace NN.Viewer.Services;

/// <summary>
/// The reference models embedded in this assembly (from the repository's models/ folder).
/// </summary>
public static class ModelLibrary
{
    private const string Prefix = "models/";
    private const string Suffix = ".model.json";

    private static readonly Assembly Assembly = typeof(ModelLibrary).Assembly;

    /// <summary>Model names, e.g. "mnist16-20-20-11", smallest first.</summary>
    public static IReadOnlyList<string> Names { get; } = Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix) && n.EndsWith(Suffix))
        .Select(n => n[Prefix.Length..^Suffix.Length])
        .OrderBy(n => n.Length).ThenBy(n => n)
        .ToArray();

    public static NetworkModel Load(string name)
    {
        using Stream s = Assembly.GetManifestResourceStream(Prefix + name + Suffix)
            ?? throw new ArgumentException($"No embedded model '{name}'.");
        using StreamReader reader = new StreamReader(s);
        return ModelJson.Deserialize(reader.ReadToEnd());
    }
}
