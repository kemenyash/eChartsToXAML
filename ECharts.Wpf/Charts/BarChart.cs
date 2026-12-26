using System.Windows;
using ECharts.Core;

namespace ECharts.Wpf;

/// <summary>Displays one category series as vertical or horizontal bars.</summary>
public sealed class BarChart : CartesianChartControl
{
    /// <summary>Identifies the IsHorizontal dependency property.</summary>
    public static readonly DependencyProperty IsHorizontalProperty = DependencyProperty.Register(
        nameof(IsHorizontal), typeof(bool), typeof(BarChart), new PropertyMetadata(false, OnOptionChanged));

    /// <summary>Gets or sets whether categories are shown on the vertical axis.</summary>
    public bool IsHorizontal
    {
        get => (bool)GetValue(IsHorizontalProperty);
        set => SetValue(IsHorizontalProperty, value);
    }

    /// <summary>Identifies the LargeRendering dependency property.</summary>
    public static readonly DependencyProperty LargeRenderingProperty = DependencyProperty.Register(
        nameof(LargeRendering), typeof(bool), typeof(BarChart), new PropertyMetadata(false, OnOptionChanged));

    /// <summary>Gets or sets whether ECharts uses its large bar rendering mode.</summary>
    public bool LargeRendering
    {
        get => (bool)GetValue(LargeRenderingProperty);
        set => SetValue(LargeRenderingProperty, value);
    }

    protected override object CreateOptions(IReadOnlyList<ChartValue> values) =>
        ChartOptions.Bar(Title, values.Select(item => (item.Name, item.Value)).ToArray(), IsHorizontal, LargeRendering);
}
