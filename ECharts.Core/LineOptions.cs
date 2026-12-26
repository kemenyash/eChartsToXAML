using ECharts.Core.Interfaces;

namespace ECharts.Core;

internal static partial class ChartOptions
{
    internal static object Line(IEnumerable<string>? categories, IEnumerable<int>? values)
    {
        return new
        {
            xAxis = new { type = "category", data = categories ?? [] },
            yAxis = new { type = "value" },
            series = new[] { new { type = "line", data = values ?? [] } }
        };
    }

    internal static object Area(IEnumerable<string>? categories, IEnumerable<int>? values, bool boundaryGap)
    {
        return new
        {
            xAxis = new { type = "category", boundaryGap = boundaryGap, data = categories ?? [] },
            yAxis = new { type = "value" },
            series = new[] { new { type = "line", data = values ?? [], areaStyle = new { } } }
        };
    }

    internal static object SmoothLine(IEnumerable<string>? categories, IEnumerable<int>? values)
    {
        return new
        {
            xAxis = new { type = "category", data = categories ?? [] },
            yAxis = new { type = "value" },
            series = new[] { new { type = "line", data = values ?? [], smooth = true } }
        };
    }

    internal static object StackedLine(string? title, IEnumerable<string>? categories, IEnumerable<ISeries>? seriesValues)
    {
        return new
        {
            title = new { text = title },
            tooltip = new { trigger = "axis" },
            legend = new { bottom = 12, data = seriesValues?.Select(series => series.Name) ?? [] },
            grid = new { left = "3%", right = "4%", bottom = 64, outerBoundsMode = "same", outerBoundsContain = "axisLabel" },
            toolbox = new { feature = new { saveAsImage = new { } } },
            xAxis = new { type = "category", boundaryGap = false, data = categories },
            yAxis = new { type = "value" },
            series = seriesValues ?? []
        };
    }

    internal static object StackedArea(string? title, IEnumerable<string>? categories, IEnumerable<ISeries>? seriesValues)
    {
        return new
        {
            title = new { text = title },
            tooltip = new
            {
                trigger = "axis",
                axisPointer = new { type = "cross", label = new { backgroundColor = "#6a7985" } }
            },
            legend = new { bottom = 12, data = seriesValues?.Select(series => series.Name) ?? [] },
            toolbox = new { feature = new { saveAsImage = new { } } },
            grid = new { left = "3%", right = "4%", bottom = 64, outerBoundsMode = "same", outerBoundsContain = "axisLabel" },
            xAxis = new[] { new { type = "category", boundaryGap = false, data = categories } },
            yAxis = new[] { new { type = "value" } },
            series = seriesValues ?? []
        };
    }

    internal static object GradientArea(string? title, IEnumerable<string>? categories, IEnumerable<ISeries>? seriesValues)
    {
        return new
        {
            color = new[] { "#80FFA5", "#00DDFF", "#37A2FF", "#FF0087", "#FFBF00" },
            title = new { text = title },
            tooltip = new
            {
                trigger = "axis",
                axisPointer = new { type = "cross", label = new { backgroundColor = "#6a7985" } }
            },
            legend = new { bottom = 12, data = seriesValues?.Select(series => series.Name) ?? [] },
            toolbox = new { feature = new { saveAsImage = new { } } },
            grid = new { left = "3%", right = "4%", bottom = 64, outerBoundsMode = "same", outerBoundsContain = "axisLabel" },
            xAxis = new[] { new { type = "category", boundaryGap = false, data = categories } },
            yAxis = new[] { new { type = "value" } },
            series = GradientSeries(seriesValues)
        };
    }

    internal static IEnumerable<object> GradientSeries(IEnumerable<ISeries>? seriesValues)
    {
        return (seriesValues ?? []).Select(series => new
        {
            name = series.Name,
            type = "line",
            stack = series.StackValue,
            smooth = series.Smooth,
            lineStyle = series.LineStyle,
            showSymbol = false,
            areaStyle = new
            {
                opacity = 0.8,
                color = series.AreaStyle is IAreaGradientStyle style ? new
                {
                    type = "linear",
                    x = style.X0,
                    y = style.Y0,
                    x2 = style.X1,
                    y2 = style.Y1,
                    colorStops = style.GradientProps.Select(stop => new { offset = stop.Offset, color = stop.Color }),
                    global = false
                } : null
            },
            emphasis = series.Emphasis,
            data = series.Data
        });
    }

    internal static object Temperature(string? title, IAxis? xAxis, IAxis? yAxis, IEnumerable<ISeries>? seriesValues)
    {
        return new
        {
            title = new { text = title },
            tooltip = new { trigger = "axis" },
            legend = new { },
            toolbox = new
            {
                show = true,
                feature = new
                {
                    dataZoom = new { yAxisIndex = "none" },
                    dataView = new { readOnly = false },
                    magicType = new { type = new[] { "line", "bar" } },
                    restore = new { },
                    saveAsImage = new { }
                }
            },
            xAxis = AxisOption(xAxis),
            yAxis = AxisOption(yAxis),
            series = seriesValues ?? []
        };
    }

    private static object? AxisOption(IAxis? axis) => axis is null ? null : new
    {
        type = axis.Type,
        splitLine = axis.SplitLine,
        axisLabel = axis.AxisLabel,
        boundaryGap = axis.BoundaryGap,
        data = axis.Data,
        inverse = axis.Inverse,
        interval = axis.Interval == 0 ? (int?)null : axis.Interval,
        min = axis.Min == 0 && axis.Max == 0 ? (int?)null : axis.Min,
        max = axis.Min == 0 && axis.Max == 0 ? (int?)null : axis.Max
    };

    internal static object BumpRanking(string? title, IReadOnlyCollection<IBumpRanking>? values)
    {
        var rankings = values ?? [];
        return new
        {
            title = new { text = title },
            tooltip = new { trigger = "item" },
            grid = new { left = 30, right = 110, bottom = 30, outerBoundsMode = "same", outerBoundsContain = "axisLabel" },
            toolbox = new { feature = new { saveAsImage = new { } } },
            xAxis = new
            {
                type = "category",
                splitLine = new { show = true },
                axisLabel = new { margin = 30, fontSize = 16 },
                boundaryGap = false,
                data = rankings.Select(ranking => ranking.Year).Distinct()
            },
            yAxis = new
            {
                type = "value",
                axisLabel = new { margin = 30, fontSize = 16, formatter = "#{value}" },
                inverse = true,
                interval = 1,
                min = 1,
                max = Math.Max(1, rankings.Count)
            },
            series = rankings.Select(ranking => new
            {
                name = ranking.Name,
                symbolSize = 20,
                type = "line",
                smooth = true,
                emphasis = new { focus = "series" },
                endLabel = new { show = true, formatter = "{a}", distance = 20 },
                lineStyle = new { width = 4 },
                data = ranking.Ranking
            })
        };
    }
}
