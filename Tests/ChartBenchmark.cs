using System.Diagnostics;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using eChartsV5.Interfaces;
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
        viewModel.CurrentCharts = reopened;
        var reopenedCharts = await WaitForChartsAsync(reopened);

        if (shared)
            await VerifyBindingsAsync(reopened, chartData);
        else
            await VerifyStandaloneBindingsAsync(reopened.Browsers, chartData);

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
            BindingUpdatesVerified = shared ? reopened.ChartCount : 4,
            IdleCpuOneCorePercent = idleCpu,
            InteractionCpuOneCorePercent = interactionCpu,
            Series = first.Select(chart => chart.Series),
            Layout = first.Select(chart => chart.Layout)
        };
        File.WriteAllText(output, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        reopened.DisposeBrowsers();
    }

    private static async Task VerifyStandaloneBindingsAsync(WebView2[] browsers, LineViewModel data)
    {
        data.BasicLineChartSeries[0] = 801;
        data.SampleValues[0] = new ChartValue("Standalone month", 802);
        using var mixed = JsonDocument.Parse("""
            {"xAxis":{"type":"category","data":["Standalone mixed"]},"yAxis":[{"type":"value"},{"type":"value"}],
             "series":[{"type":"bar","data":[803]},{"type":"line","yAxisIndex":1,"data":[4]}]}
            """);
        data.MixedChart.Options = mixed.RootElement;

        var checks = new (int Browser, string Predicate)[]
        {
            (0, "option.series[0].data[0] === 801"),
            (8, "option.series[0].data[0] === 802"),
            (10, "option.series[0].data[0].value === 802 && option.series[0].radius[0] === '40%'"),
            (11, "option.series[0].data[0] === 803 && option.series[1].type === 'line'")
        };
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            var results = await Task.WhenAll(checks.Select(check => browsers[check.Browser].ExecuteScriptAsync($$"""
                (() => {
                    const element = document.querySelector('main > div');
                    const option = echarts.getInstanceByDom(element).getOption();
                    return {{check.Predicate}};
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

    private static ProcessSample[] Snapshot(WebView2[] browsers)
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
