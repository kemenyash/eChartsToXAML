using System.Windows;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using eChartsV5;
using ECharts.Wpf;
using Microsoft.Web.WebView2.Wpf;
using Tests.ViewModels;

namespace Tests.Views
{
    /// <summary>
    /// Interaction logic for Line.xaml
    /// </summary>
    public partial class Line : UserControl
    {
        public const double ChartHeight = 460;

        private readonly Control[] charts;
        private readonly StackPanel[] panels;
        private readonly List<Border> chartCards = [];
        private readonly EChartsDashboard? dashboard;
        private readonly bool compareAllControls;
        private CancellationTokenSource? galleryLifetime;
        private int navigationVersion;

        public Line() : this(Environment.GetCommandLineArgs().Contains("--individual-webviews"))
        {
        }

        internal Line(bool useIndividualWebViews, LineViewModel? data = null)
        {
            UsesIndividualWebViews = useIndividualWebViews;
            compareAllControls = Environment.GetCommandLineArgs().Contains("--benchmark");
            InitializeComponent();
            if (!compareAllControls)
                SetValue(EChartsDashboard.UseCompositionProperty, true);
            if (data is not null)
                DataContext = data;
            panels = ChartPanel.Children.OfType<StackPanel>().ToArray();
            charts = panels
                .SelectMany(panel => panel.Children.OfType<Control>())
                .ToArray();
            Loaded += DecorateGallery;
            Unloaded += (_, _) => galleryLifetime?.Cancel();

            if (useIndividualWebViews)
            {
                StyleIndividualCharts();
                return;
            }

            // Keep the existing data bindings in the tree without instantiating chart templates.
            ChartScrollViewer.Visibility = Visibility.Collapsed;
            var layout = new Grid();
            Content = layout;
            layout.Children.Add(ChartScrollViewer);
            DashboardCharts = new ObservableCollection<EChartsChart>(charts.Select(control => control switch
            {
                eChartsControl legacy => legacy.Chart,
                EChartsControl { Chart: { } chart } => chart,
                _ => throw new InvalidOperationException("The demo chart has no description.")
            }));
            foreach (var chart in DashboardCharts)
                chart.Height = ChartHeight;
            dashboard = new EChartsDashboard { ItemsSource = DashboardCharts };
            dashboard.SetBinding(Control.BackgroundProperty,
                new Binding(nameof(LineViewModel.ChartBackground)) { Source = SampleData });
            layout.Children.Add(dashboard);
        }

        internal bool UsesIndividualWebViews { get; }
        internal LineViewModel SampleData => (LineViewModel)DataContext;
        internal ObservableCollection<EChartsChart>? DashboardCharts { get; }
        internal int ChartCount => charts.Length;

        internal IWebView2[] Browsers => dashboard is not null
            ? dashboard.Browser is { } browser ? [browser] : []
            : charts.Select(control => control switch
              {
                  eChartsControl legacy => legacy.Browser,
                  EChartsControl chart => chart.Browser,
                  _ => null
              }).OfType<IWebView2>().ToArray();

        private void StyleIndividualCharts()
        {
            ChartPanel.Children.Clear();
            for (int index = 0; index < panels.Length; index++)
            {
                var panel = panels[index];
                panel.DataContext = SampleData;
                charts[index].Width = double.NaN;
                panel.Children.Insert(0, new TextBlock
                {
                    Text = MainWindowViewModel.Examples[index].Title,
                    Foreground = new SolidColorBrush(Color.FromRgb(21, 45, 50)),
                    FontSize = 16,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(16, 12, 16, 5)
                });
                var card = new Border
                {
                    Child = panel,
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(222, 232, 233)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(6, 0, 6, 6),
                    Margin = new Thickness(0, 0, 0, 18)
                };
                chartCards.Add(card);
                if (compareAllControls || index == 0)
                    ChartPanel.Children.Add(card);
            }
        }

        private async void DecorateGallery(object sender, RoutedEventArgs e)
        {
            galleryLifetime?.Cancel();
            galleryLifetime = new CancellationTokenSource();
            if (dashboard is null)
                return;

            var titles = JsonSerializer.Serialize(MainWindowViewModel.Examples.ToDictionary(item => item.Key, item => item.Title));
            await RunChartScriptAsync(() => dashboard.Browser, GalleryScript.Replace("CHART_TITLES", titles)
                .Replace("CHART_SPACE", (ChartHeight + 64).ToString(System.Globalization.CultureInfo.InvariantCulture)), galleryLifetime.Token);
        }

        internal async Task ShowChartAsync(ChartExample example)
        {
            var request = ++navigationVersion;
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);
            if (request != navigationVersion || !IsLoaded)
                return;

            if (dashboard is null)
            {
                for (int index = 0; index < panels.Length; index++)
                {
                    bool selected = MainWindowViewModel.Examples[index] == example;
                    if (!selected)
                        continue;

                    if (compareAllControls)
                    {
                        ChartScrollViewer.ScrollToVerticalOffset(panels[index].TranslatePoint(new Point(), ChartPanel).Y);
                    }
                    else if (!ChartPanel.Children.Contains(chartCards[index]))
                    {
                        ChartPanel.Children.Clear();
                        ChartPanel.Children.Add(chartCards[index]);
                        ChartScrollViewer.ScrollToTop();
                    }
                    break;
                }
                return;
            }

            string key = JsonSerializer.Serialize(example.Key);
            await RunChartScriptAsync(() => dashboard.Browser, $$"""
                (() => {
                    const gallery = document.querySelector('main');
                    if (!gallery || !document.getElementById('gallery-style')) return false;
                    const chart = Array.from(gallery.children).find(node => node.dataset.chartKey === {{key}});
                    if (!chart || !gallery.clientHeight) return false;
                    const top = gallery.getBoundingClientRect().top;
                    const inset = parseFloat(getComputedStyle(gallery).scrollPaddingTop);
                    const offset = chart.getBoundingClientRect().top - top - inset;
                    gallery.scrollTop += offset;
                    return Math.abs(chart.getBoundingClientRect().top - top - inset) < 2;
                })()
                """, galleryLifetime?.Token ?? CancellationToken.None, request);
        }

        private async Task RunChartScriptAsync(Func<IWebView2?> getBrowser, string script, CancellationToken token, int? request = null)
        {
            for (int attempt = 0; attempt < 80 && !token.IsCancellationRequested; attempt++)
            {
                if (request.HasValue && request != navigationVersion)
                    return;
                if (getBrowser() is { CoreWebView2: not null } browser)
                {
                    try
                    {
                        if (await browser.ExecuteScriptAsync(script) == "true")
                            return;
                    }
                    catch (InvalidOperationException) when (token.IsCancellationRequested || getBrowser() != browser)
                    {
                        return;
                    }
                }
                await Task.Delay(100);
            }
        }

        private const string GalleryScript = """
            (() => {
                const main = document.querySelector('main');
                if (!main) return false;
                if (document.getElementById('gallery-style')) return true;
                const titles = CHART_TITLES;
                const label = node => {
                    const title = titles[node.dataset.chartKey];
                    if (title) node.dataset.galleryTitle = title;
                };
                for (const node of main.children) label(node);
                const observer = new MutationObserver(records => {
                    for (const record of records)
                        for (const node of record.addedNodes)
                            if (node instanceof HTMLElement) label(node);
                });
                observer.observe(main, { childList: true });
                const style = document.createElement('style');
                style.id = 'gallery-style';
                style.textContent = `
                    html { --echarts-default-background: #f3f6f8; scrollbar-color: #a3b7b8 #f3f6f8; }
                    html, body.dashboard { height: 100%; overflow: hidden; }
                    body.dashboard main {
                        box-sizing: border-box; height: 100%; overflow-y: auto; overflow-anchor: none;
                        padding: 64px 24px max(22px, calc(100vh - CHART_SPACEpx)); gap: 64px;
                        scroll-padding-top: 64px;
                    }
                    body.dashboard main > div {
                        flex: none; position: relative; width: 100% !important; background: white;
                        border-radius: 0 0 12px 12px; box-shadow: 0 0 0 1px #dee8e9;
                    }
                    main > div[data-gallery-title]::before {
                        content: attr(data-gallery-title); box-sizing: border-box; position: absolute;
                        inset: -44px -1px auto; height: 44px; padding: 12px 20px;
                        background: white; color: #152d32;
                        border: 1px solid #dee8e9; border-bottom: 0; border-radius: 12px 12px 0 0;
                        font: 600 16px "Segoe UI", sans-serif; pointer-events: none;
                    }`;
                document.head.append(style);
                return true;
            })()
            """;

        internal async Task ScrollAsync(double fraction)
        {
            if (dashboard?.Browser is { } browser)
            {
                await browser.ExecuteScriptAsync(FormattableString.Invariant(
                    $"(() => {{ const gallery = document.querySelector('main'); gallery.scrollTop = (gallery.scrollHeight - gallery.clientHeight) * {fraction}; }})()"));
            }
            else
            {
                ChartScrollViewer.ScrollToVerticalOffset(ChartScrollViewer.ScrollableHeight * fraction);
            }
        }

        internal void DisposeBrowsers()
        {
            galleryLifetime?.Cancel();
            ++navigationVersion;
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
