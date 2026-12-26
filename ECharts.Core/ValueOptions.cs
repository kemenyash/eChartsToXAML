using System.Globalization;

namespace ECharts.Core;

internal static partial class ChartOptions
{
    internal static object Bar(string? title, IReadOnlyList<(string Name, double Value)> values, bool horizontal, bool large = false) =>
        Cartesian(title, values, horizontal, large, "bar");

    internal static object CategoryLine(string? title, IReadOnlyList<(string Name, double Value)> values) =>
        Cartesian(title, values, false, false, "line");

    private static object Cartesian(string? title, IReadOnlyList<(string Name, double Value)> values,
        bool horizontal, bool large, string type)
    {
        var data = values.Select(item => item.Value);
        object series = large
            ? new { type, data, large = true, largeThreshold = 1, progressive = 0 }
            : type == "bar" ? new { type, data, large = false } : new { type, data };
        var categoryAxis = new { type = "category", data = values.Select(item => item.Name) };
        var valueAxis = new { type = "value" };
        return new
        {
            title = new { text = title },
            tooltip = new { trigger = "axis" },
            xAxis = horizontal ? (object)valueAxis : categoryAxis,
            yAxis = horizontal ? (object)categoryAxis : valueAxis,
            series = new[] { series }
        };
    }

    internal static object Pie(string? title, IReadOnlyList<(string Name, double Value)> values, double innerRadius) => new
    {
        title = new { text = title },
        tooltip = new { trigger = "item" },
        legend = new { },
        series = new[]
        {
            new
            {
                type = "pie",
                radius = new[] { innerRadius.ToString(CultureInfo.InvariantCulture) + "%", "70%" },
                data = values.Select(item => new { name = item.Name, value = item.Value })
            }
        }
    };
}
