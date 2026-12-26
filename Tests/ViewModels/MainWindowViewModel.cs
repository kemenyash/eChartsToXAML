using Tests.Views;
using System.Windows.Media;
using Tests.Models;

namespace Tests.ViewModels;

public sealed record ChartExample(string Key, string Title, string Description);
public sealed record ChartBackgroundChoice(string Name, Brush? Brush);

public sealed class MainWindowViewModel : ViewModelBase
{
    internal static IReadOnlyList<ChartExample> Examples { get; } =
    [
        new("BasicLineChart", "Line", "Daily values plotted on a category axis."),
        new("SmoothedLineChart", "Smooth line", "A line chart with smooth transitions between points."),
        new("BasicAreaChart", "Area", "A filled region beneath the line emphasizes magnitude."),
        new("StackedLineChart", "Stacked lines", "Multiple series build up a cumulative total."),
        new("StackedAreaChart", "Stacked areas", "Each area shows a series' contribution to the total."),
        new("GradientStackedAreaChart", "Gradient areas", "Gradient fills distinguish the stacked series."),
        new("BumpRankingChart", "Rankings over time", "An inverted Y-axis puts the highest rank at the top."),
        new("TemperatureChangeChart", "Temperature", "Daily highs and lows. Use the chart toolbar to zoom."),
        new("BarChart", "Bar", "Compare order counts across months."),
        new("PieChart", "Pie", "See each month's share of total orders."),
        new("DonutChart", "Donut", "See the same monthly shares with an open center."),
        new("MixedLineBar", "Line + bar", "Orders and conversion rates on separate Y-axes.")
    ];

    private Line currentCharts = new();
    private ChartBackgroundChoice? selectedBackground;
    private DatasetProfile? selectedDataset;
    private bool isLive;

    public IReadOnlyList<ChartBackgroundChoice> BackgroundChoices { get; } =
    [
        new("Default", null),
        new("Mint", new SolidColorBrush(Color.FromRgb(219, 244, 235))),
        new("Blue gradient", new LinearGradientBrush(
            Color.FromRgb(220, 234, 252), Color.FromRgb(231, 247, 248), 35))
    ];

    public ChartBackgroundChoice? SelectedBackground
    {
        get => selectedBackground ?? BackgroundChoices[0];
        set
        {
            selectedBackground = value;
            CurrentCharts.SampleData.ChartBackground = value?.Brush;
            OnPropertyChanged(nameof(SelectedBackground));
        }
    }

    public IReadOnlyList<ChartExample> ChartItems => Examples;

    public IReadOnlyList<DatasetProfile> DatasetProfiles { get; } =
    [
        new("Steady", 12, 0),
        new("Growth", 12, 42),
        new("Volatile", 48, 0)
    ];

    public DatasetProfile SelectedDataset
    {
        get => selectedDataset ?? DatasetProfiles[0];
        set
        {
            selectedDataset = value;
            OnPropertyChanged(nameof(SelectedDataset));
        }
    }

    internal void UpdateSampleData()
    {
        var sample = CurrentCharts.SampleData;
        sample.ApplyDataset(sample.GenerateDataset(SelectedDataset));
    }

    public bool IsLive
    {
        get => isLive;
        internal set
        {
            isLive = value;
            OnPropertyChanged(nameof(IsLive));
            OnPropertyChanged(nameof(CanStartLive));
            OnPropertyChanged(nameof(LiveStatus));
        }
    }

    public bool CanStartLive => !IsLive;
    public string LiveStatus => IsLive ? "Live updates every second" : "Live updates paused";

    public Line CurrentCharts
    {
        get => currentCharts;
        set
        {
            currentCharts = value;
            OnPropertyChanged(nameof(CurrentCharts));
            OnPropertyChanged(nameof(ModeDescription));
            OnPropertyChanged(nameof(ShowChartBackgroundPicker));
        }
    }

    public bool ShowChartBackgroundPicker => CurrentCharts.UsesIndividualWebViews;

    public string ModeDescription => CurrentCharts.UsesIndividualWebViews
        ? "The selected chart has its own WPF control and WebView2."
        : "12 charts share one WebView2. Choose a chart from the sidebar.";
}
