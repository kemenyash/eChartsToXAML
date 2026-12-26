using System.Text.Json;
using System.Text.Json.Serialization;

namespace ECharts.Wpf;

internal static class ChartOptionDiff
{
    internal sealed record SeriesData(
        [property: JsonPropertyName("index")] int Index,
        [property: JsonPropertyName("data")] JsonElement Data);

    internal static bool TryGetCategoryUpdate(JsonElement previous, JsonElement current,
        out string? axis, out JsonElement labels, out List<SeriesData> updates)
    {
        axis = null;
        labels = default;
        updates = [];
        foreach (string property in new[] { "xAxis", "yAxis" })
        {
            if (!previous.TryGetProperty(property, out var before) || before.ValueKind != JsonValueKind.Object ||
                !current.TryGetProperty(property, out var after) || after.ValueKind != JsonValueKind.Object ||
                !after.TryGetProperty("type", out var type) || !type.ValueEquals("category") ||
                !before.TryGetProperty("data", out var oldLabels) || oldLabels.ValueKind != JsonValueKind.Array ||
                !after.TryGetProperty("data", out var newLabels) || newLabels.ValueKind != JsonValueKind.Array ||
                JsonElement.DeepEquals(oldLabels, newLabels) || !MatchesExcept(before, after, "data"))
                continue;

            if (!TryGetSeriesData(previous, current, out updates, property)) return false;
            axis = property;
            labels = newLabels;
            return true;
        }
        return false;
    }

    // Matching option structure keeps the existing ECharts components and interaction state in place.
    internal static bool TryGetSeriesData(JsonElement previous, JsonElement current, out List<SeriesData> updates, string? ignoredAxis = null)
    {
        updates = [];
        if (!previous.TryGetProperty("series", out var oldSeries) || oldSeries.ValueKind != JsonValueKind.Array ||
            !current.TryGetProperty("series", out var newSeries) || newSeries.ValueKind != JsonValueKind.Array ||
            oldSeries.GetArrayLength() != newSeries.GetArrayLength() || !MatchesExcept(previous, current, "series", ignoredAxis))
            return false;

        int index = 0;
        foreach (var (oldItem, newItem) in oldSeries.EnumerateArray().Zip(newSeries.EnumerateArray()))
        {
            if (!JsonElement.DeepEquals(oldItem, newItem))
            {
                if (oldItem.ValueKind != JsonValueKind.Object || newItem.ValueKind != JsonValueKind.Object ||
                    !oldItem.TryGetProperty("data", out var oldData) || oldData.ValueKind != JsonValueKind.Array ||
                    !newItem.TryGetProperty("data", out var newData) || newData.ValueKind != JsonValueKind.Array ||
                    !MatchesExcept(oldItem, newItem, "data"))
                    return false;

                updates.Add(new SeriesData(index, newData));
            }
            index++;
        }
        return true;
    }

    private static bool MatchesExcept(JsonElement previous, JsonElement current, string excludedProperty, string? ignoredAxis = null)
    {
        var before = previous.EnumerateObject().Where(property => !property.NameEquals(excludedProperty) &&
            (ignoredAxis is null || !property.NameEquals(ignoredAxis)));
        var after = current.EnumerateObject().Where(property => !property.NameEquals(excludedProperty) &&
            (ignoredAxis is null || !property.NameEquals(ignoredAxis)));
        return before.SequenceEqual(after, PropertyComparer.Instance);
    }

    private sealed class PropertyComparer : IEqualityComparer<JsonProperty>
    {
        internal static readonly PropertyComparer Instance = new();

        public bool Equals(JsonProperty x, JsonProperty y) =>
            x.NameEquals(y.Name) && JsonElement.DeepEquals(x.Value, y.Value);

        public int GetHashCode(JsonProperty obj) => StringComparer.Ordinal.GetHashCode(obj.Name);
    }
}
