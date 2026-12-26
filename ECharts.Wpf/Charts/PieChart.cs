using System.Windows;
using ECharts.Core;

namespace ECharts.Wpf;

/// <summary>Displays a series of named values as pie slices.</summary>
public class PieChart : ValueChartControl
{
    /// <summary>Identifies the InnerRadius dependency property.</summary>
    public static readonly DependencyProperty InnerRadiusProperty = DependencyProperty.Register(
        nameof(InnerRadius), typeof(double), typeof(PieChart), new PropertyMetadata(0d, OnOptionChanged),
        value => value is double radius && radius >= 0 && radius < 70);

    /// <summary>The inner radius as a percentage. Zero displays a solid pie.</summary>
    public double InnerRadius
    {
        get => (double)GetValue(InnerRadiusProperty);
        set => SetValue(InnerRadiusProperty, value);
    }

    protected override object CreateOptions(IReadOnlyList<ChartValue> values) =>
        ChartOptions.Pie(Title, values.Select(item => (item.Name, item.Value)).ToArray(), InnerRadius);
}
