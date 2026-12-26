using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using ECharts.Wpf;
using ECharts.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Tests;

internal static class RenderingBenchmark
{
    private static readonly int PointCount = int.Parse(Environment.GetEnvironmentVariable("ECHARTS_POINTS") ?? "12000");
    private const int ChangesPerBatch = 60;
    private const int Trials = 5;

    internal static async Task RunAsync(string output, bool shared)
    {
        var values = new ObservableCollection<ChartValue>(
            Enumerable.Range(0, PointCount).Select(i => new ChartValue($"Category {i}", i % 250)));
        string profile = Environment.GetEnvironmentVariable("ECHARTS_PROFILE") ?? "standard";
        bool large = profile.Contains("large");
        var sampling = profile.Contains("lttb") ? SamplingMode.Lttb :
            profile.Contains("minmax") ? SamplingMode.MinMax : SamplingMode.None;
        bool viewport = profile == "viewport";
        var bar = new BarChart
        {
            Sampling = viewport ? SamplingMode.MinMax : sampling, LargeRendering = large,
            DynamicSampling = viewport, AdaptiveSampling = viewport,
            UseFullSamplingCopy = viewport && Environment.GetEnvironmentVariable("ECHARTS_BASELINE") == "1"
        };
        bar.SetBinding(ValueChartControl.ItemsSourceProperty, new Binding { Source = values });
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Loaded);
        if (!viewport)
            await WaitAsync(() => Task.FromResult(bar.Chart?.Options.TryGetProperty("series", out _) == true));
        int visible = viewport ? 0 : bar.Chart!.Options.GetProperty("series")[0].GetProperty("data").GetArrayLength();
        if (!viewport && visible != (sampling == SamplingMode.None ? PointCount : Math.Min(2000, PointCount)))
            throw new InvalidOperationException("Unexpected sample size.");
        int chartCount = int.Parse(Environment.GetEnvironmentVariable("ECHARTS_CHARTS") ?? "1");
        var peers = new List<(BarChart Chart, ObservableCollection<ChartValue> Values)>();
        for (int i = 1; i < chartCount; i++)
        {
            // Collections are independent. Only the initial immutable point objects are shared.
            var peerValues = new ObservableCollection<ChartValue>(values);
            var peer = new BarChart { Sampling = SamplingMode.MinMax, MaxVisiblePoints = 128 };
            peer.SetBinding(ValueChartControl.ItemsSourceProperty, new Binding { Source = peerValues });
            peer.Chart!.Height = 115;
            peers.Add((peer, peerValues));
        }
        if (shared && viewport) bar.Chart!.Height = 115;
        var dashboard = new EChartsDashboard { ItemsSource = [bar.Chart!, .. peers.Select(peer => peer.Chart.Chart!)] };
        var window = new Window
        {
            Title = "ECharts control rendering benchmark",
            Width = 1100,
            Height = shared && viewport ? Math.Max(900, 140 + chartCount * 125) : 440,
            Content = shared ? dashboard : bar
        };
        window.Show();

        try
        {
            if (viewport)
            {
                var responsiveness = await VerifyViewportAsync(window, shared ? () => dashboard.Browser : () => bar.Browser, bar, values, peers);
                File.WriteAllText(output, JsonSerializer.Serialize(new { PointCount, ChartCount = chartCount, ViewportVerified = true, Responsiveness = responsiveness }));
                return;
            }
            IWebView2? browser = null;
            await WaitAsync(async () =>
            {
                browser = shared ? dashboard.Browser : bar.Browser;
                return browser?.CoreWebView2 is not null && await browser.ExecuteScriptAsync($$"""
                    (() => {
                        const element = document.querySelector('main > div');
                        const series = element && echarts.getInstanceByDom(element)?.getModel()?.getSeriesByIndex(0);
                        return series?.option.data.length === {{visible}} &&
                            !!series.pipelineContext.large === {{(large ? "true" : "false")}};
                    })()
                    """) == "true";
            });
            var page = browser!;
            await page.ExecuteScriptAsync("""
                (() => {
                    const chart = echarts.getInstanceByDom(document.querySelector('main > div'));
                    window.renderMeasurement = { bytes: 0, messages: 0, rendered: 0 };
                    const encoder = new TextEncoder();
                    chrome.webview.addEventListener('message', ({data}) => {
                        window.renderMeasurement.bytes += encoder.encode(JSON.stringify(data)).length;
                        window.renderMeasurement.messages++;
                        window.renderMeasurement.last = data;
                    });
                    chart.on('rendered', () => {
                        const m = window.renderMeasurement;
                        const data = chart.getModel().getSeriesByIndex(0).option.data;
                        if (data[0] === m.expected && (m.sampled || data[59] === m.expected + 59))
                            m.rendered ||= Date.now();
                    });
                })()
                """);
            var results = new List<Sample>();
            for (int trial = 0; trial <= Trials; trial++)
            {
                int value = 500 + trial * ChangesPerBatch;
                await page.ExecuteScriptAsync(
                    $"window.renderMeasurement = {{ bytes: 0, messages: 0, rendered: 0, expected: {value}, sampled: {(sampling != SamplingMode.None ? "true" : "false")} }}");
                long wallStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                long allocatedStart = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                for (int i = 0; i < ChangesPerBatch; i++)
                    values[i] = values[i] with { Value = value + i };
                var mutation = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedStart;

                BrowserSample? rendered = null;
                await WaitAsync(async () =>
                {
                    var json = await page.ExecuteScriptAsync("""
                        (() => {
                            const {bytes, messages, rendered} = window.renderMeasurement;
                            return rendered ? { Bytes: bytes, Messages: messages, Rendered: rendered } : null;
                        })()
                        """);
                    rendered = JsonSerializer.Deserialize<BrowserSample>(json);
                    return rendered is not null;
                });
                if (trial > 0)
                    results.Add(new Sample(mutation, allocated, rendered!.Rendered - wallStart, rendered.Bytes, rendered.Messages));
            }
            if (sampling != SamplingMode.None)
            {
                var actual = await page.ExecuteScriptAsync("""
                    (() => {
                        const model = echarts.getInstanceByDom(document.querySelector('main > div')).getModel();
                        return [model.getComponent('xAxis').option.data, model.getSeriesByIndex(0).option.data];
                    })()
                    """);
                var expected = DataSampling.Sample(values, p => p.Value, sampling, 2000);
                if (!JsonElement.DeepEquals(JsonElement.Parse(actual), JsonSerializer.SerializeToElement(
                    new object[] { expected.Select(p => p.Name), expected.Select(p => p.Value) })))
                    throw new InvalidOperationException("Sample or category mismatch in browser.");
            }
            bool verifyEdits = profile == "standard" && PointCount == 10000 && Environment.GetEnvironmentVariable("ECHARTS_BASELINE") != "1";
            if (verifyEdits)
                await VerifyEditsAsync(page, bar, dashboard, values, shared);
            await VerifyPartialUpdatesAsync(page, bar.Chart!);
            if (verifyEdits)
            {
                await VerifyPieAsync(page, bar, dashboard, shared);
                await VerifySamplingAsync(page, bar, dashboard, shared);
            }
            File.WriteAllText(output, JsonSerializer.Serialize(new
            {
                Mode = shared ? "dashboard" : "control",
                PointCount,
                Profile = profile,
                Visible = visible,
                ChangesPerBatch,
                Runtime = page.CoreWebView2.Environment.BrowserVersionString,
                PartialUpdatesVerified = true,
                EditsVerified = verifyEdits,
                Samples = results
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task<List<object>> VerifyViewportAsync(Window window, Func<IWebView2?> browser, BarChart bar,
        ObservableCollection<ChartValue> values, IReadOnlyList<(BarChart Chart, ObservableCollection<ChartValue> Values)> peers)
    {
        async Task Check(string condition) => await WaitAsync(async () =>
            browser()?.CoreWebView2 is not null && await browser()!.ExecuteScriptAsync($$"""
                (() => {
                    const el = document.querySelector('main > div');
                    const axis = el && globalThis.echarts?.getInstanceByDom(el)?.getModel()?.getComponent('xAxis');
                    if (!axis) return false;
                    const labels = axis.option.data;
                    return {{condition}};
                })()
                """) == "true");
        await Check($"labels.length === el.clientWidth - el.clientWidth % 2 && labels.at(-1) === 'Category {PointCount - 1}'");
        await browser()!.ExecuteScriptAsync("""
            (() => {
                const el = document.querySelector('main > div');
                for (let i = 0; i < 20; i++)
                    el.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, ctrlKey: true,
                        clientX: el.getBoundingClientRect().left, cancelable: true }));
            })()
            """);
        await Check("labels.join() === 'Category 0,Category 1'");
        values[1] = new("Updated", 99);
        await Check("labels.join() === 'Category 0,Updated'");
        await browser()!.ExecuteScriptAsync("document.querySelector('main > div').dispatchEvent(new MouseEvent('dblclick'))");
        await Check($"labels.length === el.clientWidth - el.clientWidth % 2 && labels.at(-1) === 'Category {PointCount - 1}'");
        window.Width = 520;
        bar.Chart!.Width = 480;
        await Check("el.clientWidth <= 520 && labels.length === el.clientWidth - el.clientWidth % 2");
        bar.Sampling = SamplingMode.Lttb;
        bar.MaxVisiblePoints = 128;
        await Check($"labels.length === 128 && labels.at(-1) === 'Category {PointCount - 1}'");
        bar.AdaptiveSampling = false;
        bar.DynamicSampling = false;
        await Check("labels.length === 128");
        var samples = new List<object>();
        var page = browser()!;
        foreach (var algorithm in new[] { SamplingMode.MinMax, SamplingMode.Lttb })
        {
            bar.Sampling = algorithm;
            foreach (var peer in peers) peer.Chart.Sampling = algorithm;
            bar.DynamicSampling = true;
            for (int trial = 0; trial < 43; trial++)
            {
                string prefix = $"Live {algorithm}-{trial}-";
                int updates = 0;
                void UpdateLive()
                {
                    int batch = ++updates;
                    for (int i = 0; i < 60; i++)
                    {
                        string label = $"{prefix}{batch}-{i}";
                        values[i] = new(label, batch + i);
                        for (int p = 0; p < peers.Count; p++)
                            peers[p].Values[i] = new(label, batch + i + p + 1);
                    }
                }

                UpdateLive();
                await Check($"labels[0] === '{prefix}1-0'");
                bool measureCpu = peers.Count > 0 && Environment.GetEnvironmentVariable("ECHARTS_BENCHMARK_CPU") == "1";
                if (measureCpu)
                {
                    await Check("[...document.querySelectorAll('main > div')].every(el => !!echarts.getInstanceByDom(el))");
                    await page.ExecuteScriptAsync("""
                        (() => {
                            window.benchmarkOptionCalls = [];
                            for (const el of document.querySelectorAll('main > div')) {
                                const chart = echarts.getInstanceByDom(el);
                                if (chart.benchmarkOptionWrapped) continue;
                                chart.benchmarkOptionWrapped = true;
                                const setOption = chart.setOption;
                                chart.setOption = function (...args) {
                                    const start = performance.now();
                                    try { return setOption.apply(this, args); }
                                    finally { window.benchmarkOptionCalls.push([start, performance.now()]); }
                                };
                            }
                        })()
                        """);
                }
                using var cpuStop = new CancellationTokenSource();
                ProcessCpuSampler? cpuSampler = null;
                Task? cpuTask = null;
                if (measureCpu)
                {
                    var processIds = page.CoreWebView2.Environment.GetProcessInfos()
                        .Select(process => process.ProcessId).Append(Environment.ProcessId).Distinct().ToArray();
                    cpuSampler = new ProcessCpuSampler(processIds);
                    cpuTask = Task.Run(() => cpuSampler.CollectAsync(cpuStop.Token));
                    await Task.Delay(30);
                }
                var live = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(33)
                };
                live.Tick += (_, _) => UpdateLive();
                double elapsed;
                long recoveryStarted;
                try
                {
                    live.Start();
                    elapsed = await MeasureZoomAsync(page, $"Category {PointCount / 2}", prefix, zoomIn: true, UpdateLive, captureLive: true);
                    recoveryStarted = Stopwatch.GetTimestamp();
                }
                finally { live.Stop(); }

                var viewportWorkerMs = bar.Chart!.ViewportWorkerMs;
                var overviewWorkerMs = bar.Chart.OverviewWorkerMs;
                string finalLabel = $"{prefix}{updates}-0";
                double liveAfterZoomMs = await MeasureBrowserEventAsync(page, "benchmark-live-catchup:", $$"""
                    window.benchmarkZoomCapture.finish({{JsonSerializer.Serialize(finalLabel)}});
                    """);
                double? peerCatchupMs = peers.Count == 0 ? null :
                    await MeasureBrowserEventAsync(page, "benchmark-peer-catchup:", "window.benchmarkZoomCapture.finishPeers()");
                ProcessCpuSampler.Peak? recoveryCpuPeak = null;
                OptionSample? optionSample = null;
                if (cpuSampler is not null)
                {
                    long recoveryEnded = Stopwatch.GetTimestamp();
                    optionSample = JsonSerializer.Deserialize<OptionSample>(await page.ExecuteScriptAsync("""
                        (() => {
                            const { start, zoom, end } = window.benchmarkOptionWindow;
                            const calls = window.benchmarkOptionCalls.filter(([a, b]) => a <= end && b >= start);
                            const elapsed = from => calls.reduce((sum, [a, b]) =>
                                sum + Math.max(0, Math.min(b, end) - Math.max(a, from)), 0);
                            return { Calls: calls.length, ElapsedMs: elapsed(start), RecoveryElapsedMs: elapsed(zoom) };
                        })()
                        """));
                    await Task.Delay(80);
                    cpuStop.Cancel();
                    await cpuTask!;
                    recoveryCpuPeak = cpuSampler.PeakPercent(recoveryStarted, recoveryEnded);
                }
                if (trial >= 3) samples.Add(new
                {
                    Algorithm = algorithm.ToString(), ZoomRenderedMs = elapsed, LiveBatches = updates,
                    LiveAfterZoomMs = liveAfterZoomMs, PeerCatchupMs = peerCatchupMs, RecoveryCpuPeak = recoveryCpuPeak?.Total, RecoveryDotNetCpu = recoveryCpuPeak?.DotNet,
                    RecoveryWebViewCpu = recoveryCpuPeak?.WebView, SetOption = optionSample, OverviewWorkerMs = overviewWorkerMs, ViewportWorkerMs = viewportWorkerMs,
                    CatchupOverviewWorkerMs = bar.Chart.OverviewWorkerMs, CatchupViewportWorkerMs = bar.Chart.ViewportWorkerMs
                });
                if (peers.Count > 0)
                {
                    await Check($$"""
                        document.querySelectorAll('main > div').length === {{peers.Count + 1}} &&
                        [...document.querySelectorAll('main > div')].slice(1).every((element, index) => {
                            const model = echarts.getInstanceByDom(element)?.getModel();
                            const categories = model?.getComponent('xAxis').option.data;
                            return categories?.[0] === '{{finalLabel}}' &&
                                categories.at(-1) === 'Category {{PointCount - 1}}' &&
                                model.getSeriesByIndex(0).option.data[0] === {{updates}} + index + 1;
                        })
                        """);
                }
                await MeasureZoomAsync(page, $"Category {PointCount - 1}", prefix, zoomIn: false);
            }
        }
        // Hold one viewport request across a completed Live overview to exercise the priority boundary.
        var chart = bar.Chart!;
        var originalRender = chart.RenderViewport!;
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        chart.RenderViewport = async (start, end, width, cancellation) =>
        {
            if (end < 1)
            {
                entered.TrySetResult(cancellation);
                await release.Task.WaitAsync(cancellation);
            }
            return await originalRender(start, end, width, cancellation);
        };
        var protectedZoom = MeasureZoomAsync(page, $"Category {PointCount / 2}", "Live ", zoomIn: true);
        try
        {
            var zoomToken = await entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
            values[0] = new("Priority latest", 100);
            foreach (var peer in peers)
                peer.Values[0] = new("Peer latest", 101);
            await WaitAsync(() => Task.FromResult(
                chart.Options.GetProperty("xAxis").GetProperty("data")[0].GetString() == "Priority latest"));
            if (peers.Any(peer => peer.Chart.Chart!.LiveResume is null))
                throw new InvalidOperationException("Dashboard peers were not deferred during the protected zoom.");
            if (zoomToken.IsCancellationRequested)
                throw new InvalidOperationException("A Live update canceled the protected zoom.");
        }
        finally { release.TrySetResult(); }
        await protectedZoom;
        await Check($"labels[0] === 'Priority latest' && labels.at(-1) === 'Category {PointCount / 2}'");
        if (peers.Count > 0)
            await Check("""
                [...document.querySelectorAll('main > div')].slice(1).every(element =>
                    echarts.getInstanceByDom(element)?.getModel()?.getComponent('xAxis').option.data[0] === 'Peer latest')
                """);

        // Allow successive sampling requests to start while the source and zoom keep changing.
        for (int update = 0; update < 12; update++)
        {
            values[0] = new($"Latest {update}", update);
            await browser()!.ExecuteScriptAsync("""
                (() => {
                    const el = document.querySelector('main > div');
                    el.dispatchEvent(new MouseEvent('dblclick'));
                    el.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, ctrlKey: true,
                        clientX: el.getBoundingClientRect().left, cancelable: true }));
                })()
                """);
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Input);
        }
        await Check($"labels[0] === 'Latest 11' && labels.at(-1) === 'Category {PointCount / 2}'");
        await Task.Delay(150);
        await Check($"labels[0] === 'Latest 11' && labels.at(-1) === 'Category {PointCount / 2}'");
        values.Add(new("Appended", 42));
        await browser()!.ExecuteScriptAsync("document.querySelector('main > div').dispatchEvent(new MouseEvent('dblclick'))");
        await Check("labels.at(-1) === 'Appended'");
        values.RemoveAt(values.Count - 1);
        await Check($"labels.at(-1) === 'Category {PointCount - 1}'");
        bar.ItemsSource = new ObservableCollection<ChartValue> { new("Replacement source", 1) };
        await Check("labels.join() === 'Replacement source'");
        return samples;
    }

    private static Task<double> MeasureZoomAsync(IWebView2 page, string lastLabel, string livePrefix,
        bool zoomIn, Action? updateLive = null, bool captureLive = false) =>
        MeasureBrowserEventAsync(page, "benchmark-zoom:", $$"""
            (() => {
                const el = document.querySelector('main > div');
                const chart = echarts.getInstanceByDom(el);
                const expected = {{JsonSerializer.Serialize(lastLabel)}};
                const prefix = {{JsonSerializer.Serialize(livePrefix)}};
                const capture = {{(captureLive ? "true" : "false")}};
                const frames = new Map();
                const peers = capture ? [...document.querySelectorAll('main > div')].slice(1)
                    .map(element => echarts.getInstanceByDom(element)) : [];
                const peerFrames = peers.map(() => new Map());
                let waitingForPeers = false;
                const peerHandlers = peers.map((peer, index) => () => {
                    const model = peer.getModel();
                    const labels = model?.getComponent('xAxis')?.option.data;
                    const first = labels?.[0];
                    if (!first?.startsWith(prefix) || peerFrames[index].has(first)) return;
                    peerFrames[index].set(first, performance.now());
                    sendPeers();
                });

                function sendPeers() {
                    if (!waitingForPeers || !peerFrames.every(frames => frames.has(target))) return;
                    const latest = Math.max(zoomFrame, ...peerFrames.map(frames => frames.get(target)));
                    window.benchmarkOptionWindow = { start: started, zoom: zoomFrame, end: latest };
                    peers.forEach((peer, index) => peer.off('rendered', peerHandlers[index]));
                    delete window.benchmarkZoomCapture;
                    chrome.webview.postMessage('benchmark-peer-catchup:' + (latest - zoomFrame));
                }

                peers.forEach((peer, index) => peer.on('rendered', peerHandlers[index]));
                let zoomFrame;
                let target;

                function sendCatchup() {
                    if (target === undefined || !frames.has(target)) return;
                    chart.off('rendered', measured);
                    if (!peers.length) delete window.benchmarkZoomCapture;
                    chrome.webview.postMessage('benchmark-live-catchup:' + (frames.get(target) - zoomFrame));
                }

                function measured() {
                    const labels = chart.getModel().getComponent('xAxis').option.data;
                    const first = labels[0];
                    if (labels.at(-1) !== expected || !first?.startsWith(prefix)) return;
                    const now = performance.now();
                    if (capture && !frames.has(first)) frames.set(first, now);
                    if (zoomFrame === undefined) {
                        zoomFrame = now;
                        chrome.webview.postMessage('benchmark-zoom:' + (now - started));
                        if (!capture) chart.off('rendered', measured);
                    }
                    if (capture) sendCatchup();
                }

                if (capture) window.benchmarkZoomCapture = {
                    finish(label) {
                        target = label;
                        sendCatchup();
                    },
                    finishPeers() {
                        waitingForPeers = true;
                        sendPeers();
                    }
                };
                chart.on('rendered', measured);
                const started = performance.now();
                if ({{(zoomIn ? "true" : "false")}})
                    el.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, ctrlKey: true,
                        clientX: el.getBoundingClientRect().left, cancelable: true }));
                else el.dispatchEvent(new MouseEvent('dblclick'));
            })()
            """, updateLive);

    private static async Task<double> MeasureBrowserEventAsync(IWebView2 page, string messagePrefix, string script,
        Action? afterDispatch = null)
    {
        var completion = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Receive(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs args)
        {
            string message = args.TryGetWebMessageAsString();
            if (message.StartsWith(messagePrefix, StringComparison.Ordinal) &&
                double.TryParse(message.AsSpan(messagePrefix.Length), System.Globalization.CultureInfo.InvariantCulture, out double elapsed))
                completion.TrySetResult(elapsed);
        }

        page.CoreWebView2.WebMessageReceived += Receive;
        try
        {
            await page.ExecuteScriptAsync(script);
            afterDispatch?.Invoke();
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(15));
        }
        finally { page.CoreWebView2.WebMessageReceived -= Receive; }
    }

    private static async Task VerifyEditsAsync(IWebView2 page, BarChart bar, EChartsDashboard dashboard,
        ObservableCollection<ChartValue> values, bool shared)
    {
        async Task CheckAsync(string condition) => await WaitAsync(async () =>
            await page.ExecuteScriptAsync($$"""
                (() => {
                    const option = echarts.getInstanceByDom(document.querySelector('main > div')).getOption();
                    const data = option.series[0].data;
                    const last = window.renderMeasurement.last;
                    return {{condition}};
                })()
                """) == "true");

        await CheckAsync("last.items[0].replacements?.length === 60 && !last.items[0].seriesData");
        if (shared) dashboard.MaxRenderFps = 5;
        else bar.MaxRenderFps = 5;
        values.Clear();
        values.Add(new("A", 1));
        values.Add(new("B", 2));
        await CheckAsync("data.length === 2 && last.fps === 5");
        values.Insert(1, new("C", 3));
        values.Move(2, 0);
        values.RemoveAt(1);
        values[1] = new("D", 4);
        await CheckAsync("""
            data.join() === '2,4' && option.xAxis[0].data.join() === 'B,D' &&
            last.items[0].edits?.length === 4
            """);

        await page.ExecuteScriptAsync("window.renderMeasurement.messages = 0");
        for (int i = 1; i <= 30; i++)
        {
            values[0] = new("B", i);
            await Task.Delay(2);
        }
        await CheckAsync("data[0] === 30 && data[1] === 4");
        if (await page.ExecuteScriptAsync("window.renderMeasurement.messages < 30") != "true" ||
            bar.Chart!.ToDefinition().Options.GetProperty("series")[0].GetProperty("data")[0].GetDouble() != 30)
            throw new InvalidOperationException("Burst was not coalesced or chart snapshot is stale.");

        if (shared) dashboard.MaxRenderFps = 0;
        else bar.MaxRenderFps = 0;
        bar.IsHorizontal = true;
        await CheckAsync("option.yAxis[0].type === 'category'");
        values.Add(new("E", 5));
        await CheckAsync("data[2] === 5 && option.yAxis[0].data[2] === 'E'");
    }

    private static async Task VerifySamplingAsync(IWebView2 page, BarChart host, EChartsDashboard dashboard, bool shared)
    {
        var source = new ObservableCollection<ChartValue>(
            new double[] { 0, 2, 15, -10, 1, 0, 2, 0 }.Select((v, i) => new ChartValue($"P{i}", v)));
        var extrema = DataSampling.Sample(source, p => p.Value, SamplingMode.MinMax, 4);
        if (!extrema.Select(p => p.Name).SequenceEqual(["P0", "P2", "P3", "P7"]))
            throw new InvalidOperationException("MinMax must keep both extrema in source order.");
        var triangle = DataSampling.Sample(source, p => p.Value, SamplingMode.Lttb, 4);
        if (triangle.Count != 4 || triangle[0] != source[0] || triangle[1] != source[2] || triangle[^1] != source[^1])
            throw new InvalidOperationException("Unexpected LTTB selection.");
        foreach (var mode in new[] { SamplingMode.MinMax, SamplingMode.Lttb })
        {
            for (int limit = 4; limit <= source.Count + 1; limit++)
            {
                var result = DataSampling.Sample(source, p => p.Value, mode, limit);
                var indices = result.Select(source.IndexOf).ToArray();
                if (indices.Length > limit || indices.First() != 0 || indices.Last() != source.Count - 1 ||
                    !indices.SequenceEqual(indices.Distinct().Order()))
                    throw new InvalidOperationException("Invalid sampling bounds or order.");
            }
        }

        async Task CheckAsync(string condition) => await WaitAsync(async () =>
            await page.ExecuteScriptAsync($$"""
                (() => {
                    const model = echarts.getInstanceByDom(document.querySelector('main > div')).getModel();
                    const series = model.getSeriesByIndex(0);
                    const data = series.option.data;
                    return {{condition}};
                })()
                """) == "true");

        var line = new LineChart { ItemsSource = source, MaxVisiblePoints = 4, Sampling = SamplingMode.Lttb };
        if (shared) dashboard.ItemsSource = [line.Chart!];
        else host.Chart = line.Chart;
        await CheckAsync("series.subType === 'line' && data.length === 4 && data[1] === 15");
        line.Sampling = SamplingMode.None;
        await CheckAsync("data.length === 8 && data[3] === -10");

        var bars = new BarChart { ItemsSource = source, MaxVisiblePoints = 4, Sampling = SamplingMode.MinMax,
            IsHorizontal = true, LargeRendering = true };
        if (shared) dashboard.ItemsSource = [bars.Chart!];
        else host.Chart = bars.Chart;
        await CheckAsync("""
            series.subType === 'bar' && series.pipelineContext.large &&
            model.getComponent('yAxis').option.data.join() === 'P0,P2,P3,P7'
            """);
        source[4] = new("Changed", 100);
        await CheckAsync("data[2] === 100 && model.getComponent('yAxis').option.data[2] === 'Changed'");
        bars.LargeRendering = false;
        bars.Sampling = SamplingMode.None;
        await CheckAsync("!series.pipelineContext.large && data.length === 8 && data[4] === 100");
    }

    private static async Task VerifyPieAsync(IWebView2 page, BarChart host, EChartsDashboard dashboard, bool shared)
    {
        foreach (PieChart pie in new PieChart[] { new PieChart(), new DonutChart() })
        {
            var values = new ObservableCollection<ChartValue> { new("Alpha", 3), new("Beta", 7) };
            pie.ItemsSource = values;
            if (shared) dashboard.ItemsSource = [pie.Chart!];
            else host.Chart = pie.Chart;

            async Task CheckAsync(string condition) => await WaitAsync(async () =>
                await page.ExecuteScriptAsync($$"""
                    (() => {
                        const chart = echarts.getInstanceByDom(document.querySelector('main > div'));
                        const data = chart.getOption().series[0].data;
                        const item = window.renderMeasurement.last.items[0];
                        return {{condition}};
                    })()
                    """) == "true");

            await CheckAsync("data.length === 2 && data[0].name === 'Alpha'");
            var original = pie.Chart!.Options;
            values[1] = new("Beta", 1234.5);
            values[0] = new("Alpha", 500);
            values[1] = new("Beta", 0.125);
            await CheckAsync("data[0].value === 500 && data[1].value === 0.125 && !!item.replacements");
            var updated = pie.Chart.Options;
            if (original.GetProperty("series")[0].GetProperty("data")[1].GetProperty("value").GetDouble() != 7 ||
                updated.GetProperty("series")[0].GetProperty("data")[1].GetProperty("value").GetDouble() != 0.125)
                throw new InvalidOperationException("Unexpected pie snapshot.");

            values.Move(1, 0);
            values.Add(new("Gamma", 2));
            values.RemoveAt(1);
            await CheckAsync("data.map(x => x.name).join() === 'Beta,Gamma' && item.edits?.length === 3");
        }
    }

    private static async Task VerifyPartialUpdatesAsync(IWebView2 page, EChartsChart chart)
    {
        static object Options(int first, bool includeSecond = true) => new
        {
            animation = false,
            xAxis = new { type = "category", data = Enumerable.Range(1, 10).Select(i => "Category " + i) },
            yAxis = new { type = "value" },
            legend = new { data = includeSecond ? new[] { "First", "Second" } : ["First"] },
            dataZoom = new[] { new { type = "inside" } },
            series = (includeSecond ? new[] { "First", "Second" } : ["First"]).Select(name => new
            {
                id = name,
                name,
                type = "bar",
                data = Enumerable.Range(name == "First" ? first : 11, 10)
            })
        };

        async Task WaitForChartAsync(string condition) => await WaitAsync(async () =>
            await page.ExecuteScriptAsync($$"""
                (() => {
                    const chart = echarts.getInstanceByDom(document.querySelector('main > div'));
                    const option = chart.getOption();
                    const message = window.renderMeasurement.last;
                    return {{condition}};
                })()
                """) == "true");

        chart.SetOptions(Options(1));
        await WaitForChartAsync("option.series.some(series => series?.id === 'Second')");
        await page.ExecuteScriptAsync("""
            (() => {
                const chart = echarts.getInstanceByDom(document.querySelector('main > div'));
                chart.dispatchAction({ type: 'legendUnSelect', name: 'Second' });
                chart.dispatchAction({ type: 'dataZoom', start: 20, end: 80 });
            })()
            """);
        chart.SetOptions(Options(21));
        await WaitForChartAsync("""
            option.series[0].data[0] === 21 && option.series[1].data[0] === 11 &&
            option.legend[0].selected.Second === false &&
            Math.round(chart.getModel().getComponent('dataZoom').getPercentRange()[0]) === 20 &&
            Math.round(chart.getModel().getComponent('dataZoom').getPercentRange()[1]) === 80 &&
            message?.items[0]?.option === null && message.items[0].seriesData.length === 1 &&
            message.items[0].seriesData[0].index === 0
            """);

        chart.SetOptions(Options(31, includeSecond: false));
        await WaitForChartAsync("""
            option.series.filter(Boolean).length === 1 && option.series[0].data[0] === 31 &&
            message?.items[0]?.option?.series.length === 1
            """);

        chart.SetOptions(new { series = new[] { new { type = "pie", data = new[] { 4, 5 } } } });
        await WaitForChartAsync("""
            option.series[0].type === 'pie' && !option.xAxis?.length && !option.dataZoom?.length
            """);
    }

    private static async Task WaitAsync(Func<Task<bool>> condition)
    {
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(120))
        {
            if (await condition())
                return;
            await Task.Delay(20);
        }
        throw new TimeoutException("The expected chart data did not render.");
    }

    private sealed record OptionSample(int Calls, double ElapsedMs, double RecoveryElapsedMs);
    private sealed record BrowserSample(int Bytes, int Messages, double Rendered);
    private sealed record Sample(double MutationMs, long AllocatedBytes, double RenderMs, int PayloadBytes, int Messages);
}
