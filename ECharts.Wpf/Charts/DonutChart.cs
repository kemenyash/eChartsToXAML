using System.Windows;

namespace ECharts.Wpf;

/// <summary>Displays named values as a pie with a nonzero default inner radius.</summary>
public sealed class DonutChart : PieChart
{
    static DonutChart() => InnerRadiusProperty.OverrideMetadata(typeof(DonutChart), new PropertyMetadata(40d));
}
