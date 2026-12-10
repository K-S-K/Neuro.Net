using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NN.Model;

/// <summary>
/// JSON serializer for <see cref="NetworkModel"/>.
/// Doubles are written in round-trip form, so save → load is bit-exact.
/// </summary>
public static class ModelJson
{
    private static readonly JsonSerializerOptions Compact = CreateOptions(indented: false);
    private static readonly JsonSerializerOptions Indented = CreateOptions(indented: true);

    /// <summary>
    /// Validate and serialize. Indented output puts every weight on its own line,
    /// so keep it for small models you want to read by eye.
    /// </summary>
    public static string Serialize(NetworkModel model, bool indented = false)
    {
        ModelValidator.Validate(model);
        return JsonSerializer.Serialize(model, indented ? Indented : Compact);
    }

    /// <summary>Deserialize and validate.</summary>
    public static NetworkModel Deserialize(string json)
    {
        NetworkModel model;
        try
        {
            model = JsonSerializer.Deserialize<NetworkModel>(json, Compact);
        }
        catch (JsonException ex)
        {
            throw new ModelFormatException($"Invalid JSON: {ex.Message}", ex);
        }

        ModelValidator.Validate(model);
        return model;
    }

    public static void Save(NetworkModel model, string path, bool indented = false)
    {
        File.WriteAllText(path, Serialize(model, indented));
    }

    public static NetworkModel Load(string path)
    {
        return Deserialize(File.ReadAllText(path));
    }

    /// <remarks>
    /// The type metadata comes from the source-generated <see cref="ModelJsonContext"/>,
    /// not from runtime reflection. A trimmed build (Blazor WebAssembly in Release)
    /// removes unused reflection metadata, and reflection-based loading would break there.
    /// </remarks>
    private static JsonSerializerOptions CreateOptions(bool indented) => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = indented,
        TypeInfoResolver = ModelJsonContext.Default,
    };
}

/// <summary>Compile-time generated JSON metadata for the model types.</summary>
[JsonSerializable(typeof(NetworkModel))]
internal partial class ModelJsonContext : JsonSerializerContext
{
}
