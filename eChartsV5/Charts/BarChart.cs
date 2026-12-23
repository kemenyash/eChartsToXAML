using System.Windows;

namespace ECharts.Wpf;

public sealed class BarChart : ValueChartControl
{
    public static readonly DependencyProperty IsHorizontalProperty = DependencyProperty.Register(
        nameof(IsHorizontal), typeof(bool), typeof(BarChart), new PropertyMetadata(false, OnOptionChanged));

    public bool IsHorizontal
    {
        get => (bool)GetValue(IsHorizontalProperty);
        set => SetValue(IsHorizontalProperty, value);
    }

    protected override object CreateOptions(IReadOnlyList<ChartValue> values)
    {
        var categoryAxis = new { type = "category", data = values.Select(item => item.Name) };
        var valueAxis = new { type = "value" };
        return new
        {
            title = new { text = Title },
            tooltip = new { trigger = "axis" },
            xAxis = IsHorizontal ? (object)valueAxis : categoryAxis,
            yAxis = IsHorizontal ? (object)categoryAxis : valueAxis,
            series = new[] { new { type = "bar", data = values.Select(item => item.Value) } }
        };
    }
}
