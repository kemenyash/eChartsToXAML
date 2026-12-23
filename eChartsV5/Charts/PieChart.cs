using System.Globalization;
using System.Windows;

namespace ECharts.Wpf;

public class PieChart : ValueChartControl
{
    public static readonly DependencyProperty InnerRadiusProperty = DependencyProperty.Register(
        nameof(InnerRadius), typeof(double), typeof(PieChart), new PropertyMetadata(0d, OnOptionChanged),
        value => value is double radius && radius >= 0 && radius < 70);

    /// <summary>The inner radius as a percentage. Zero displays a solid pie.</summary>
    public double InnerRadius
    {
        get => (double)GetValue(InnerRadiusProperty);
        set => SetValue(InnerRadiusProperty, value);
    }

    protected override object CreateOptions(IReadOnlyList<ChartValue> values) => new
    {
        title = new { text = Title },
        tooltip = new { trigger = "item" },
        legend = new { },
        series = new[]
        {
            new
            {
                type = "pie",
                radius = new[] { InnerRadius.ToString(CultureInfo.InvariantCulture) + "%", "70%" },
                data = values.Select(item => new { name = item.Name, value = item.Value })
            }
        }
    };
}
