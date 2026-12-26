using System.Diagnostics;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using ECharts.Core.Interfaces;
using ECharts.Wpf;
using Microsoft.Web.WebView2.Wpf;
using Tests.Models;
using Tests.ViewModels;
using Tests.Views;

namespace Tests;

internal static class ChartBenchmark
{
    private const string ChartStateScript = """
        (() => {
            const elements = document.querySelectorAll('main > div, #main');
            return Array.from(elements, element => {
                const chart = window.echarts?.getInstanceByDom(element);
                const renderedAt = window.chartRenderTimes?.[element.id] ?? window.firstChartRender;
                if (!chart || !renderedAt) return null;
                const option = chart.getOption();
                return {
                    RenderedAt: renderedAt, Version: echarts.version,
                    Series: JSON.stringify(option.series.map(s => [s.name, s.type, s.smooth, s.data])),
                    Layout: JSON.stringify([option.grid, option.legend, option.series.map(s => s.areaStyle)]),
                    Shapes: chart.getZr().storage.getDisplayList().length
                };
            }).filter(Boolean);
        })()
        """;

    internal static async Task RunAsync(MainWindow window, string output, DateTimeOffset started)
    {
        var viewModel = (MainWindowViewModel)window.DataContext;
        var view = (Line)viewModel.CurrentCharts;
        var first = await WaitForChartsAsync(view);
        var shared = view.Browsers.Length == 1;
        await Task.Delay(2500);
        var idleBefore = Snapshot(view.Browsers);
        var idleTimer = Stopwatch.StartNew();
        await Task.Delay(2000);
        var idleAfter = Snapshot(view.Browsers);
        var idleCpu = CpuUsage(idleBefore, idleAfter, idleTimer.Elapsed);

        var zoomBrowser = shared ? view.Browsers[0] : view.Browsers[7];
        var interactionBefore = Snapshot(view.Browsers);
        var timer = Stopwatch.StartNew();
        const int steps = 40;
        for (int step = 0; step < steps; step++)
        {
            var fraction = step <= steps / 2 ? step / (steps / 2.0) : (steps - step) / (steps / 2.0);
            await view.ScrollAsync(fraction);
            if (step is 18 or 19 or 20 or 21 or 22)
            {
                int end = 100 - 10 * (step - 17);
                var appliedZoom = await zoomBrowser.ExecuteScriptAsync($$"""
                    (() => {
                        const element = document.querySelector('[data-chart-key="TemperatureChangeChart"]');
                        const chart = echarts.getInstanceByDom(element);
                        chart.dispatchAction({ type: 'dataZoom', start: 0, end: {{end}} });
                        return Math.round(chart.getModel().getComponent('dataZoom').getPercentRange()[1]);
                    })()
                    """);
                if (JsonSerializer.Deserialize<int>(appliedZoom) != end)
                    throw new InvalidOperationException("The temperature chart did not apply the requested zoom.");
            }
            var remaining = TimeSpan.FromMilliseconds((step + 1) * 100) - timer.Elapsed;
            if (remaining > TimeSpan.Zero)
                await Task.Delay(remaining);
        }
        var interactionAfter = Snapshot(view.Browsers);
        var interactionCpu = CpuUsage(interactionBefore, interactionAfter, timer.Elapsed);
        var runtime = view.Browsers[0].CoreWebView2.Environment.BrowserVersionString;

        var reopenStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        view.DisposeBrowsers();
        var reopened = new Line();
        var chartData = (LineViewModel)reopened.DataContext;
        if (shared)
            chartData.BasicLineChartSeries = [901, .. chartData.BasicLineChartSeries.Skip(1)];
            chartData.RefreshGalleryCharts();
        viewModel.CurrentCharts = reopened;
        var reopenedCharts = await WaitForChartsAsync(reopened);

        if (shared)
            await VerifyBindingsAsync(reopened, chartData);
        else
            await VerifyStandaloneBindingsAsync(reopened.Browsers, chartData);
        await VerifyBackgroundsAsync(reopened.Browsers, chartData);
        await VerifyLiveAsync(window, reopened.Browsers, reopened.ChartCount);
        await VerifyDatasetAsync(reopened.Browsers, chartData);
        if (shared)
            await VerifyDashboardNavigationAsync(window, reopened.Browsers[0]);

        var origin = started.ToUnixTimeMilliseconds();
        var result = new
        {
            Mode = shared ? "shared" : "individual",
            Runtime = runtime,
            Version = first[0].Version,
            FirstRenderMs = first.Min(chart => chart.RenderedAt) - origin,
            AllRenderMs = first.Max(chart => chart.RenderedAt) - origin,
            ReopenAllRenderMs = reopenedCharts.Max(chart => chart.RenderedAt) - reopenStart,
            AppPrivateMiB = idleAfter.Single(p => p.Id == Environment.ProcessId).PrivateBytes / 1048576.0,
            TotalPrivateMiB = idleAfter.Sum(p => p.PrivateBytes) / 1048576.0,
            ProcessCount = idleAfter.Length,
            BindingUpdatesVerified = reopened.ChartCount,
            BackgroundUpdatesVerified = reopened.ChartCount,
            LiveUpdatesVerified = reopened.ChartCount,
            DatasetVerified = true,
            NavigationVerified = shared ? reopened.ChartCount : 0,
            IdleCpuOneCorePercent = idleCpu,
            InteractionCpuOneCorePercent = interactionCpu,
            Series = first.Select(chart => chart.Series),
            Layout = first.Select(chart => chart.Layout)
        };
        File.WriteAllText(output, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        reopened.DisposeBrowsers();
    }

    private static async Task VerifyDatasetAsync(IWebView2[] browsers, LineViewModel data)
    {
        var generated = data.GenerateDataset(new DatasetProfile("Test profile", 20, 30), new Random(123));
        data.ApplyDataset(generated with
        {
            Orders = [new ChartValue("North", 321), new ChartValue("South", 654)],
            Conversion = [4, 9]
        });

        const string script = """
            Array.from(document.querySelectorAll('main > div'), element => {
                const key = element.dataset.chartKey;
                const chart = echarts.getInstanceByDom(element).getOption();
                if (key === 'BarChart' || key === 'MixedLineBar') {
                    const expected = JSON.stringify(chart.xAxis[0].data) === '["North","South"]' &&
                        JSON.stringify(chart.series[0].data) === '[321,654]';
                    return expected && (key === 'BarChart' || JSON.stringify(chart.series[1].data) === '[4,9]');
                }
                if (key === 'PieChart' || key === 'DonutChart') {
                    return JSON.stringify(chart.series[0].data.map(point => [point.name, point.value]))
                        === '[["North",321],["South",654]]';
                }
                return null;
            }).filter(value => value !== null)
            """;
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            var pages = await Task.WhenAll(browsers.Select(browser => browser.ExecuteScriptAsync(script)));
            var checks = pages.SelectMany(page => JsonSerializer.Deserialize<bool[]>(page) ?? []).ToArray();
            if (checks.Length == 4 && checks.All(value => value))
                return;
            await Task.Delay(50);
        }
        throw new InvalidOperationException("The replacement dataset did not reach the bound charts.");
    }

    private static async Task VerifyDashboardNavigationAsync(MainWindow window, IWebView2 browser)
    {
        var examples = MainWindowViewModel.Examples;
        foreach (var example in new[] { examples[7], examples[^1], examples[0] }
                     .Concat(examples.Where(item => item != examples[7] && item != examples[^1] && item != examples[0])))
        {
            window.SelectExample(example);
            string key = JsonSerializer.Serialize(example.Key);
            var deadline = Stopwatch.StartNew();
            bool aligned = false;
            while (deadline.Elapsed < TimeSpan.FromSeconds(5))
            {
                var result = await browser.ExecuteScriptAsync($$"""
                    (() => {
                        const gallery = document.querySelector('main');
                        const card = Array.from(gallery.children).find(element => element.dataset.chartKey === {{key}});
                        const top = gallery.getBoundingClientRect().top + parseFloat(getComputedStyle(gallery).scrollPaddingTop);
                        return card && Math.abs(top - card.getBoundingClientRect().top) < 2;
                    })()
                    """);
                if (result == "true")
                {
                    aligned = true;
                    break;
                }
                await Task.Delay(50);
            }
            if (!aligned)
                throw new InvalidOperationException("Dashboard did not scroll to " + example.Key);
        }
    }

    private static async Task VerifyLiveAsync(MainWindow window, IWebView2[] browsers, int count)
    {
        const string stateScript = """
            Array.from(document.querySelectorAll('main > div'), element => ({
                Key: element.dataset.chartKey,
                Document: performance.timeOrigin,
                FirstRender: window.chartRenderTimes[element.id],
                Data: JSON.stringify(echarts.getInstanceByDom(element).getOption().series.map(series => series?.data))
            }))
            """;
        async Task<LiveChartState[]> ReadAsync()
        {
            var pages = await Task.WhenAll(browsers.Select(browser => browser.ExecuteScriptAsync(stateScript)));
            return pages.SelectMany(page => JsonSerializer.Deserialize<LiveChartState[]>(page) ?? [])
                .OrderBy(chart => chart.Key, StringComparer.Ordinal).ToArray();
        }

        async Task<LiveChartState[]> WaitForUpdateAsync(LiveChartState[] previous)
        {
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed < TimeSpan.FromSeconds(5))
            {
                var current = await ReadAsync();
                if (current.Length == count && previous.Zip(current).All(pair => pair.First.Data != pair.Second.Data))
                {
                    if (previous.Zip(current).Any(pair => pair.First.Key != pair.Second.Key ||
                        pair.First.Document != pair.Second.Document || pair.First.FirstRender != pair.Second.FirstRender))
                        throw new InvalidOperationException("Live updates reloaded a page or recreated a chart.");
                    return current;
                }
                await Task.Delay(50);
            }
            throw new InvalidOperationException("Live mode did not update every chart.");
        }

        var initial = await ReadAsync();
        if (initial.Length != count)
            throw new InvalidOperationException("Live verification did not find every chart.");

        LiveChartState[] latest;
        window.StartLive();
        try
        {
            var first = await WaitForUpdateAsync(initial);
            latest = await WaitForUpdateAsync(first);
        }
        finally
        {
            window.StopLive();
        }

        await Task.Delay(MainWindow.LiveInterval + TimeSpan.FromMilliseconds(200));
        var afterStop = await ReadAsync();
        if (!latest.SequenceEqual(afterStop))
            throw new InvalidOperationException("Chart data continued changing after Stop.");
    }

    private sealed record LiveChartState(string Key, double Document, double FirstRender, string Data);

    private static async Task VerifyBackgroundsAsync(IWebView2[] browsers, LineViewModel data)
    {
        const string pageIdentity = "JSON.stringify([performance.timeOrigin, window.chartRenderTimes])";
        var identities = await Task.WhenAll(browsers.Select(browser => browser.ExecuteScriptAsync(pageIdentity)));

        async Task WaitForBackgroundAsync(string predicate)
        {
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed < TimeSpan.FromSeconds(5))
            {
                var results = await Task.WhenAll(browsers.Select(browser => browser.ExecuteScriptAsync($$"""
                    (() => {
                        const css = document.documentElement.style.getPropertyValue('--echarts-background').trim();
                        return {{predicate}};
                    })()
                    """)));
                if (results.All(result => result == "true"))
                    return;
                await Task.Delay(60);
            }
            throw new InvalidOperationException("A chart host did not apply Background: " + predicate);
        }

        var solid = new SolidColorBrush(Color.FromRgb(219, 244, 235));
        data.ChartBackground = solid;
        await WaitForBackgroundAsync("css === 'rgba(219, 244, 235, 1)'");
        solid.Color = Color.FromArgb(128, 31, 110, 190);
        await WaitForBackgroundAsync("css.startsWith('rgba(31, 110, 190, 0.501')");
        data.ChartBackground = new LinearGradientBrush(Colors.LightBlue, Colors.White, 35);
        await WaitForBackgroundAsync("css.includes('data:image/png;base64,')");
        data.ChartBackground = Brushes.Transparent;
        await WaitForBackgroundAsync("css === 'rgba(255, 255, 255, 0)'");
        data.ChartBackground = null;
        await WaitForBackgroundAsync("css === ''");

        var current = await Task.WhenAll(browsers.Select(browser => browser.ExecuteScriptAsync(pageIdentity)));
        if (!identities.SequenceEqual(current))
            throw new InvalidOperationException("Changing Background reloaded a chart host or recreated its charts.");
    }

    private static async Task VerifyStandaloneBindingsAsync(IWebView2[] browsers, LineViewModel data)
    {
        ApplyBindingChanges(data);
        string[] predicates =
        [
            "option.series[0].data[0] === 101",
            "option.series[0].data[0] === 102",
            "option.series[0].data[0] === 103 && option.xAxis[0].data[0] === 'Updated weekday'",
            "option.series.filter(Boolean).length === 4 && option.series.some(series => series?.data[0] === 104)",
            "option.series[0].data[0] === 105",
            "option.series[0].data[0] === 106 && option.series[0].areaStyle.color.type === 'linear'",
            "option.series.some(series => series?.name === 'Updated ranking' && series.data[0] === 9)",
            "option.series[0].data[0] === 107 && option.xAxis[0].data[0] === 'Updated temperature axis'",
            "option.series[0].type === 'bar' && option.series[0].data[0] === 501",
            "option.series[0].data[0].value === 501",
            "option.series[0].data[0].value === 501 && option.series[0].radius[0] === '40%'",
            "option.series[0].data[0] === 702 && option.series[1].type === 'line' && option.yAxis.length === 2"
        ];
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            var results = await Task.WhenAll(predicates.Select((predicate, index) => browsers[index].ExecuteScriptAsync($$"""
                (() => {
                    const element = document.querySelector('main > div');
                    const option = echarts.getInstanceByDom(element).getOption();
                    return {{predicate}};
                })()
                """)));
            if (results.All(result => result == "true"))
                return;
            await Task.Delay(50);
        }
        throw new InvalidOperationException("An independently hosted chart did not receive its updated data.");
    }

    private static async Task VerifyBindingsAsync(Line view, LineViewModel data)
    {
        var browser = view.Browsers[0];
        async Task WaitForAsync(string predicate)
        {
            var deadline = Stopwatch.StartNew();
            while (deadline.Elapsed < TimeSpan.FromSeconds(5))
            {
                var result = await browser.ExecuteScriptAsync($$"""
                    (() => {
                        const node = key => document.querySelector('[data-chart-key="' + key + '"]');
                        const option = key => echarts.getInstanceByDom(node(key))?.getOption();
                        return {{predicate}};
                    })()
                    """);
                if (result == "true")
                    return;
                await Task.Delay(50);
            }
            var actual = await browser.ExecuteScriptAsync("""
                Array.from(document.querySelectorAll('main > div'), node => {
                    const {series, xAxis} = echarts.getInstanceByDom(node).getOption();
                    return [node.id, xAxis[0]?.data?.[0],
                        series.map(item => item && [item.name, item.data?.[0], item.areaStyle?.color?.type])];
                })
                """);
            throw new InvalidOperationException("WPF binding did not update the chart: " + predicate + "\nActual: " + actual);
        }

        await WaitForAsync("""
            option('BasicLineChart').series[0].data[0] === 901 &&
            option('BasicAreaChart').series[0].data[0] !== 901
            """);

        ApplyBindingChanges(data);

        await WaitForAsync("""
            option('BasicLineChart').series[0].data[0] === 101 &&
            option('SmoothedLineChart').series[0].data[0] === 102 &&
            option('BasicAreaChart').series[0].data[0] === 103 &&
            option('BasicAreaChart').xAxis[0].data[0] === 'Updated weekday' &&
            option('StackedLineChart').series.filter(Boolean).length === 4 &&
            option('StackedLineChart').series.some(series => series?.data[0] === 104) &&
            option('StackedAreaChart').series[0].data[0] === 105 &&
            option('GradientStackedAreaChart').series[0].data[0] === 106 &&
            option('GradientStackedAreaChart').series[0].areaStyle.color.type === 'linear' &&
            option('BumpRankingChart').series.some(series => series?.name === 'Updated ranking' && series.data[0] === 9) &&
            option('TemperatureChangeChart').series[0].data[0] === 107 &&
            option('TemperatureChangeChart').xAxis[0].data[0] === 'Updated temperature axis' &&
            option('BarChart').series[0].type === 'bar' &&
            option('BarChart').series[0].data[0] === 501 &&
            option('PieChart').series[0].data[0].value === 501 &&
            option('DonutChart').series[0].data[0].value === 501 &&
            option('DonutChart').series[0].radius[0] === '40%' &&
            option('MixedLineBar').series[0].data[0] === 702 &&
            option('MixedLineBar').series[1].type === 'line' &&
            option('MixedLineBar').yAxis.length === 2
            """);

        var extra = new EChartsChart { Key = "ExtraBar" };
        extra.SetOptions(new
        {
            xAxis = new { type = "category", data = new[] { "Standalone category" } },
            yAxis = new { type = "value" },
            series = new[] { new { type = "bar", data = new[] { 801 } } }
        });
        var items = view.DashboardCharts!;
        items.Add(extra);
        items.Move(items.Count - 1, 0);
        await WaitForAsync("""
            document.querySelector('main > div').dataset.chartKey === 'ExtraBar' &&
            option('ExtraBar')?.series[0].data[0] === 801 &&
            option('BarChart').series[0].data[0] === 501
            """);
        items.Remove(extra);
        await WaitForAsync("!node('ExtraBar') && option('BarChart').series[0].data[0] === 501");
    }

    private static void ApplyBindingChanges(LineViewModel data)
    {
        data.BasicLineChartSeries[0] = 101;
        data.SmoothedLineChartSeries[0] = 102;
        data.BasicAreaChartSeries = [103, .. data.BasicAreaChartSeries.Skip(1)];
        data.Week[0] = "Updated weekday";
        data.StackedLineChartSeries = new ObservableCollection<ISeries>(data.StackedLineChartSeries.Skip(1));
        data.StackedLineChartSeries[0].Data = [104, .. data.StackedLineChartSeries[0].Data.Skip(1)];
        data.StackedAreaChartSeries[0].Data = [105, .. data.StackedAreaChartSeries[0].Data.Skip(1)];
        data.StackedAreaChartSeries = new ObservableCollection<ISeries>(data.StackedAreaChartSeries);
        data.GradientStackedAreaChartSeries[0].Data = [106, .. data.GradientStackedAreaChartSeries[0].Data.Skip(1)];
        data.GradientStackedAreaChartSeries = new ObservableCollection<ISeries>(data.GradientStackedAreaChartSeries);
        var ranking = data.BumpRankings[0];
        data.BumpRankings[0] = new BumpRanking
        {
            Name = "Updated ranking",
            Year = ranking.Year,
            Ranking = [9, .. ranking.Ranking.Skip(1)]
        };
        data.TemperatureChartXAxis = new Axis { Type = "category", Data = new[] { "Updated temperature axis" } };
        data.TemperatureChartSeries[0].Data = [107, .. data.TemperatureChartSeries[0].Data.Skip(1)];
        data.TemperatureChartSeries = new ObservableCollection<ISeries>(data.TemperatureChartSeries);
        data.SampleValues[0] = new ChartValue("Updated month", 501);
        using var mixed = JsonDocument.Parse("""
            {"xAxis":{"type":"category","data":["Updated mixed"]},"yAxis":[{"type":"value"},{"type":"value"}],
             "series":[{"type":"bar","data":[702]},{"type":"line","yAxisIndex":1,"data":[9]}]}
            """);
        data.MixedChart.Options = mixed.RootElement;
        data.RefreshGalleryCharts();
    }

    private static async Task<ChartState[]> WaitForChartsAsync(Line view)
    {
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(30))
        {
            var browsers = view.Browsers;
            if (browsers.Length > 0 && browsers.All(b => b.CoreWebView2 is not null))
            {
                var states = await Task.WhenAll(browsers.Select(b => b.ExecuteScriptAsync(ChartStateScript)));
                var charts = states.SelectMany(state => JsonSerializer.Deserialize<ChartState[]>(state) ?? []).ToArray();
                if (charts.Length == view.ChartCount && charts.All(c => c.Version == "6.1.0" && c.Shapes > 0))
                    return charts;
            }
            await Task.Delay(80);
        }
        throw new TimeoutException($"{view.ChartCount} rendered ECharts 6.1.0 charts were not detected.");
    }

    private static ProcessSample[] Snapshot(IWebView2[] browsers)
    {
        var ids = browsers.SelectMany(b => b.CoreWebView2.Environment.GetProcessInfos())
            .Select(p => p.ProcessId).Append(Environment.ProcessId).Distinct();
        var samples = new List<ProcessSample>();
        foreach (var id in ids)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                samples.Add(new(id, process.PrivateMemorySize64, process.TotalProcessorTime.TotalMilliseconds));
            }
            catch (ArgumentException)
            {
                // A browser helper may exit between enumeration and sampling.
            }
            catch (InvalidOperationException)
            {
                // The process exited while being sampled.
            }
        }
        return samples.ToArray();
    }

    private static double CpuUsage(ProcessSample[] before, ProcessSample[] after, TimeSpan elapsed)
    {
        var previous = before.ToDictionary(sample => sample.Id, sample => sample.CpuMs);
        return after.Sum(sample => sample.CpuMs - previous.GetValueOrDefault(sample.Id)) /
            elapsed.TotalMilliseconds * 100;
    }

    private sealed record ChartState(double RenderedAt, string Version, string Series, string Layout, int Shapes);
    private sealed record ProcessSample(int Id, long PrivateBytes, double CpuMs);
}
