using System.Text.Json;
using System.Text.Json.Serialization;

namespace ECharts.Core;

/// <summary>A chart's configuration and preferred dashboard size, independent of its host.</summary>
public sealed class ChartDefinition
{
    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal static JsonElement EmptyOptions { get; } = JsonSerializer.SerializeToElement(new { });

    /// <summary>Creates a chart definition from an ECharts options object.</summary>
    public ChartDefinition(JsonElement options, string? key = null, double width = 900, double height = 300)
    {
        if (!IsOptionsObject(options))
            throw new ArgumentException("Expected an ECharts options JSON object.", nameof(options));
        if (!IsValidSize(width))
            throw new ArgumentOutOfRangeException(nameof(width));
        if (!IsValidSize(height))
            throw new ArgumentOutOfRangeException(nameof(height));

        Options = options.Clone();
        Key = key;
        Width = width;
        Height = height;
    }

    /// <summary>Gets the immutable ECharts options snapshot.</summary>
    public JsonElement Options { get; }
    /// <summary>Gets the optional label used by the host.</summary>
    public string? Key { get; }
    /// <summary>Gets the preferred dashboard width.</summary>
    public double Width { get; }
    /// <summary>Gets the preferred dashboard height.</summary>
    public double Height { get; }

    /// <summary>Serializes a typed options object into a chart definition.</summary>
    public static ChartDefinition FromOptions<T>(T options, string? key = null, double width = 900, double height = 300) =>
        new(JsonSerializer.SerializeToElement(options), key, width, height);

    internal static bool IsOptionsObject(JsonElement options) => options.ValueKind == JsonValueKind.Object;
    internal static bool IsValidSize(double value) => value > 0 && double.IsFinite(value);
}
