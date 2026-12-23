using System.Windows;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using eChartsV5;
using ECharts.Wpf;
using Microsoft.Web.WebView2.Wpf;

namespace Tests.Views
{
    /// <summary>
    /// Interaction logic for Line.xaml
    /// </summary>
    public partial class Line : UserControl
    {
        private readonly Control[] charts;
        private readonly EChartsDashboard? dashboard;

        public Line()
        {
            InitializeComponent();
            charts = ChartPanel.Children.OfType<StackPanel>()
                .SelectMany(panel => panel.Children.OfType<Control>())
                .ToArray();

            if (Environment.GetCommandLineArgs().Contains("--individual-webviews"))
                return;

            // Keep the existing data bindings in the tree without instantiating chart templates.
            ChartScrollViewer.Visibility = Visibility.Collapsed;
            var layout = new Grid { Height = ChartScrollViewer.Height, Width = 950 };
            Content = layout;
            layout.Children.Add(ChartScrollViewer);
            DashboardCharts = new ObservableCollection<EChartsChart>(charts.Select(control => control switch
            {
                eChartsControl legacy => legacy.Chart,
                EChartsControl { Chart: { } chart } => chart,
                _ => throw new InvalidOperationException("The demo chart has no description.")
            }));
            dashboard = new EChartsDashboard { ItemsSource = DashboardCharts };
            layout.Children.Add(dashboard);
        }

        internal ObservableCollection<EChartsChart>? DashboardCharts { get; }
        internal int ChartCount => charts.Length;

        internal WebView2[] Browsers => dashboard is not null
            ? dashboard.Browser is { } browser ? [browser] : []
            : charts.Select(control => control switch
              {
                  eChartsControl legacy => legacy.Browser,
                  EChartsControl chart => chart.Browser,
                  _ => null
              }).OfType<WebView2>().ToArray();

        internal async Task ScrollAsync(double fraction)
        {
            if (dashboard?.Browser is { } browser)
            {
                await browser.ExecuteScriptAsync(FormattableString.Invariant(
                    $"scrollTo(0, (document.documentElement.scrollHeight - innerHeight) * {fraction})"));
            }
            else
            {
                ChartScrollViewer.ScrollToVerticalOffset(ChartScrollViewer.ScrollableHeight * fraction);
            }
        }

        internal void DisposeBrowsers()
        {
            if (dashboard is not null)
                dashboard.ReleasePage();
            else
                foreach (var control in charts)
                    if (control is eChartsControl legacy)
                        legacy.ReleasePage();
                    else if (control is EChartsControl chart)
                        chart.ReleasePage();
        }
    }
}
