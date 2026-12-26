using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tests.ViewModels;
using Tests.Views;

namespace Tests;

public partial class MainWindow : Window
{
    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext;
    internal static TimeSpan LiveInterval { get; } = TimeSpan.FromSeconds(1);
    private readonly DispatcherTimer liveTimer = new(DispatcherPriority.Background) { Interval = LiveInterval };

    public MainWindow()
    {
        InitializeComponent();
        SharedMode.IsChecked = !ViewModel.CurrentCharts.UsesIndividualWebViews;
        IndividualMode.IsChecked = ViewModel.CurrentCharts.UsesIndividualWebViews;
        ChartNavigation.SelectedIndex = 0;
        liveTimer.Tick += (_, _) => ViewModel.UpdateSampleData();
        Closed += (_, _) => StopLive();
    }

    private async void SelectChart(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && ChartNavigation.SelectedItem is ChartExample example)
            await ViewModel.CurrentCharts.ShowChartAsync(example);
    }

    private async void ScrollToSelectedChart(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(ChartNavigation, source) is ListBoxItem { IsSelected: true, Content: ChartExample example })
            await ViewModel.CurrentCharts.ShowChartAsync(example);
    }

    internal void SelectExample(ChartExample example) => ChartNavigation.SelectedItem = example;

    private async void ChangeMode(object sender, RoutedEventArgs e)
    {
        bool useIndividual = ReferenceEquals(sender, IndividualMode);
        if (ViewModel.CurrentCharts.UsesIndividualWebViews == useIndividual)
            return;

        var previous = ViewModel.CurrentCharts;
        previous.DisposeBrowsers();
        ViewModel.CurrentCharts = new Line(useIndividual, previous.SampleData);
        if (ChartNavigation.SelectedItem is ChartExample example)
            await ViewModel.CurrentCharts.ShowChartAsync(example);
    }

    private void UpdateData(object sender, RoutedEventArgs e) => ViewModel.UpdateSampleData();

    private void StartLiveClick(object sender, RoutedEventArgs e) => StartLive();

    private void StopLiveClick(object sender, RoutedEventArgs e) => StopLive();

    internal void StartLive()
    {
        if (liveTimer.IsEnabled)
            return;

        ViewModel.UpdateSampleData();
        ViewModel.IsLive = true;
        liveTimer.Start();
    }

    internal void StopLive()
    {
        liveTimer.Stop();
        ViewModel.IsLive = false;
    }
}
