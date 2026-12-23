using System.Windows;

namespace ECharts.Wpf;

public sealed class DonutChart : PieChart
{
    static DonutChart() => InnerRadiusProperty.OverrideMetadata(typeof(DonutChart), new PropertyMetadata(40d));
}
