using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using ECharts.Wpf;

namespace Tests;

internal static class VirtualizationBenchmark
{
    internal static async Task RunAsync(string output, int count, bool enabled)
    {
        static object Options(int value) => new
        {
            animation = false,
            xAxis = new { type = "category" },
            yAxis = new { type = "value" },
            dataZoom = new { type = "inside", id = "zoom", zoomOnMouseWheel = false },
            series = new[] { new { type = "bar", data = Enumerable.Range(0, 500).Select(i => i == 0 ? value : i % 100) } }
        };

        var charts = Enumerable.Range(0, count).Select(_ => new EChartsChart { Width = 800, Height = 280 }).ToArray();
        foreach (var chart in charts) chart.SetOptions(Options(0));
        var dashboard = new EChartsDashboard { ItemsSource = charts, IsVirtualizing = enabled };
        var window = new Window { Width = 900, Height = 650, Content = dashboard, Title = "Dashboard virtualization benchmark" };
        var timer = Stopwatch.StartNew();
        window.Show();
        try
        {
            async Task Check(string script)
            {
                var timeout = Stopwatch.StartNew();
                while (timeout.Elapsed < TimeSpan.FromSeconds(30))
                {
                    if (dashboard.Browser?.CoreWebView2 is not null &&
                        await dashboard.Browser.ExecuteScriptAsync(script) == "true") return;
                    await Task.Delay(10);
                }
                throw new TimeoutException(script);
            }
            await Check($$"""
                (() => {
                    const elements = [...document.querySelectorAll('main > div')];
                    return elements.length === {{count}} && elements.every(el =>
                        ({{enabled.ToString().ToLowerInvariant()}} && el.getBoundingClientRect().top >= innerHeight) ||
                        !!window.chartRenderTimes?.[el.id]);
                })()
                """);
            double loadMs = timer.Elapsed.TotalMilliseconds;
            if (enabled)
                await Check("[...document.querySelectorAll('main > div')].filter(el => echarts.getInstanceByDom(el)).length === 3");
            var page = dashboard.Browser!;
            await page.ExecuteScriptAsync("""
                echarts.getInstanceByDom(document.querySelector('main > div'))
                    .dispatchAction({ type: 'dataZoom', start: 20, end: 80 });
                """);
            await page.ExecuteScriptAsync("window.scrollTo(0, document.body.scrollHeight)");
            await Check(enabled
                ? "!!echarts.getInstanceByDom(document.querySelector('main > div:last-child')) && !echarts.getInstanceByDom(document.querySelector('main > div'))"
                : "window.scrollY > 0");

            (double Cpu, double Memory) Sample()
            {
                var ids = page.CoreWebView2.Environment.GetProcessInfos().Select(info => info.ProcessId)
                    .Append(Environment.ProcessId).Distinct();
                double cpu = 0, memory = 0;
                foreach (int id in ids)
                {
                    try
                    {
                        using var process = Process.GetProcessById(id);
                        cpu += process.TotalProcessorTime.TotalMilliseconds;
                        memory += process.PrivateMemorySize64;
                    }
                    catch (ArgumentException) { }
                    catch (InvalidOperationException) { }
                }
                return (cpu, memory / 1048576);
            }
            await Task.Delay(500);
            var before = Sample();
            timer.Restart();
            for (int update = 1; update <= 12; update++)
            {
                foreach (var chart in charts) chart.SetOptions(Options(update));
                await Task.Delay(100);
            }
            await Check("echarts.getInstanceByDom(document.querySelector('main > div:last-child')).getModel().getSeriesByIndex(0).option.data[0] === 12");
            var after = Sample();
            double cpuPercent = (after.Cpu - before.Cpu) / timer.Elapsed.TotalMilliseconds * 100;
            await page.ExecuteScriptAsync("window.scrollTo(0, 0)");
            await Check("""
                (() => {
                    const model = echarts.getInstanceByDom(document.querySelector('main > div'))?.getModel();
                    return model?.getSeriesByIndex(0).option.data[0] === 12 &&
                        model.getComponent('dataZoom').getPercentRange().join() === '20,80';
                })()
                """);
            File.WriteAllText(output, JsonSerializer.Serialize(new { count, enabled, loadMs, cpuPercent, privateMiB = after.Memory }));
        }
        finally { window.Close(); }
    }
}
