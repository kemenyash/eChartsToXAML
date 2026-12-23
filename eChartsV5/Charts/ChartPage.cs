using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ECharts.Wpf;

internal sealed class ChartPage : IDisposable
{
    private readonly Grid host;
    private readonly bool fillViewport;
    private readonly WebView2 browser = new();
    private List<Placement> placements = [];
    private readonly HashSet<Placement> pending = [];
    private DispatcherOperation? scheduledUpdate;
    private TextBlock? errorMessage;
    private int nextId;
    private bool itemsChanged;
    private bool ready;
    private bool disposed;

    internal WebView2 Browser => browser;

    internal ChartPage(Grid host, bool fillViewport)
    {
        this.host = host;
        this.fillViewport = fillViewport;
        host.Children.Add(browser);
        Load();
    }

    internal void SetItems(IEnumerable<EChartsChart> items)
    {
        var available = placements.ToLookup(entry => entry.Chart)
            .ToDictionary(group => group.Key, group => new Queue<Placement>(group));
        var next = new List<Placement>();
        foreach (var chart in items)
        {
            if (available.TryGetValue(chart, out var queue) && queue.TryDequeue(out var existing))
            {
                next.Add(existing);
                continue;
            }

            var entry = new Placement(++nextId, chart);
            entry.OnChanged = (_, _) => QueueUpdate(entry);
            if (!chart.IsFrozen)
                chart.Changed += entry.OnChanged;
            next.Add(entry);
        }

        foreach (var queue in available.Values)
            foreach (var removed in queue)
                Detach(removed);

        placements = next;
        itemsChanged = true;
        ScheduleUpdate();
    }

    private void QueueUpdate(Placement entry)
    {
        pending.Add(entry);
        ScheduleUpdate();
    }

    private void ScheduleUpdate()
    {
        if (ready && scheduledUpdate is null)
            scheduledUpdate = host.Dispatcher.InvokeAsync(Flush, DispatcherPriority.Background);
    }

    private void Flush()
    {
        scheduledUpdate = null;
        if (itemsChanged)
        {
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                type = "items",
                items = placements.Select(Snapshot)
            }));
        }
        else if (pending.Count > 0)
        {
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                type = "update",
                items = pending.Select(Snapshot)
            }));
        }
        itemsChanged = false;
        pending.Clear();
    }

    private static object Snapshot(Placement entry) => new
    {
        id = entry.Id,
        key = entry.Chart.Key,
        width = entry.Chart.Width,
        height = entry.Chart.Height,
        option = entry.Chart.Options
    };

    private async void Load()
    {
        try
        {
            await browser.EnsureCoreWebView2Async();
            if (disposed)
                return;

            browser.WebMessageReceived += Receive;
            browser.NavigateToString(BuildPage());
        }
        catch (Exception) when (disposed)
        {
            // The control was unloaded while the runtime was starting.
        }
        catch (Exception error)
        {
            // Keep the page owner responsible for teardown and later retries on reload.
            browser.Visibility = System.Windows.Visibility.Collapsed;
            errorMessage = new TextBlock { Text = error.Message, TextWrapping = System.Windows.TextWrapping.Wrap };
            host.Children.Add(errorMessage);
        }
    }

    private string BuildPage() => $$"""
        <!doctype html>
        <html>
        <head>
        <meta charset="utf-8">
        <style>
            html, body { margin: 0; }
            body.dashboard { overflow-y: scroll; }
            body.dashboard main { display: flex; flex-direction: column; gap: 10px; padding: 0 20px 10px; }
            body.dashboard main > div { max-width: 100%; }
            body.single, body.single main { width: 100vw; height: 100vh; overflow: hidden; }
            body.single main > div { width: 100%; height: 100%; }
        </style>
        </head>
        <body class="{{(fillViewport ? "single" : "dashboard")}}">
        <main></main>
        <script>
        {{eChartsV5.eChartsControl.BrowserLibrary}}
        const main = document.querySelector('main');
        const charts = new Map();
        window.chartRenderTimes = {};
        const pendingResize = new Set();
        let resizeFrame = 0;
        const observer = new ResizeObserver(entries => {
            for (const entry of entries) pendingResize.add(entry.target);
            if (!resizeFrame) resizeFrame = requestAnimationFrame(() => {
                resizeFrame = 0;
                for (const element of pendingResize) echarts.getInstanceByDom(element)?.resize();
                pendingResize.clear();
            });
        });

        function upsert(item) {
            let entry = charts.get(item.id);
            if (!entry) {
                const element = document.createElement('div');
                element.id = 'chart-' + item.id;
                if (item.key !== null) element.dataset.chartKey = item.key;
                main.append(element);
                size(element, item);
                const chart = echarts.init(element);
                chart.on('rendered', () => window.chartRenderTimes[element.id] ??= Date.now());
                entry = { element, chart, option: null };
                charts.set(item.id, entry);
                observer.observe(element);
            } else {
                size(entry.element, item);
            }
            const previous = entry.option;
            const next = JSON.stringify(item.option);
            if (previous?.json !== next) {
                const removedKeys = previous?.keys.some(key => !Object.hasOwn(item.option, key));
                entry.chart.setOption(item.option, removedKeys
                    ? { notMerge: true }
                    : { replaceMerge: ['series', 'xAxis', 'yAxis', 'legend', 'grid', 'dataset'] });
                entry.option = { json: next, keys: Object.keys(item.option) };
            }
            return entry;
        }

        function size(element, item) {
            if (document.body.classList.contains('single')) return;
            element.style.width = item.width + 'px';
            element.style.height = item.height + 'px';
        }

        function remove(id, entry) {
            observer.unobserve(entry.element);
            entry.chart.dispose();
            entry.element.remove();
            delete window.chartRenderTimes[entry.element.id];
            charts.delete(id);
        }

        function sync(items) {
            const ids = new Set(items.map(item => item.id));
            for (const [id, entry] of charts)
                if (!ids.has(id)) remove(id, entry);
            let cursor = main.firstElementChild;
            for (const item of items) {
                const { element } = upsert(item);
                if (element !== cursor) main.insertBefore(element, cursor);
                cursor = element.nextElementSibling;
            }
        }

        chrome.webview.addEventListener('message', ({ data }) => {
            if (data.type === 'items') sync(data.items);
            if (data.type === 'update') for (const item of data.items) upsert(item);
        });
        addEventListener('pagehide', () => {
            observer.disconnect();
            cancelAnimationFrame(resizeFrame);
            for (const [id, entry] of charts) remove(id, entry);
        });
        chrome.webview.postMessage('ready');
        </script>
        </body>
        </html>
        """;

    private void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (args.WebMessageAsJson != "\"ready\"" || ready)
            return;

        ready = true;
        ScheduleUpdate();
    }

    private void Detach(Placement entry)
    {
        if (!entry.Chart.IsFrozen)
            entry.Chart.Changed -= entry.OnChanged;
        pending.Remove(entry);
    }

    public void Dispose()
    {
        disposed = true;
        ready = false;
        scheduledUpdate?.Abort();
        foreach (var entry in placements)
            Detach(entry);
        placements.Clear();
        browser.WebMessageReceived -= Receive;
        host.Children.Remove(browser);
        if (errorMessage is not null)
            host.Children.Remove(errorMessage);
        browser.Dispose();
    }

    private sealed record Placement(int Id, EChartsChart Chart)
    {
        internal EventHandler? OnChanged { get; set; }
    }
}
