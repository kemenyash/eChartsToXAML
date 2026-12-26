using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ECharts.Wpf;

/// <summary>Owns the WebView2 host, chart placements, and the WPF-to-browser update lifecycle.</summary>
internal sealed partial class ChartPage : IDisposable
{
    private readonly Grid host;
    private readonly bool fillViewport;
    private readonly bool virtualize;
    private readonly IWebView2 browser;
    private readonly FrameworkElement browserElement;
    private readonly bool useComposition;
    private List<Placement> placements = [];
    private readonly HashSet<Placement> pending = [];
    private Placement? zoomPriority;
    private DispatcherTimer? zoomPriorityTimeout;
    private bool priorityFrameSent;
    private readonly HashSet<Placement> zoomRefreshes = [];
    private DispatcherOperation? scheduledUpdate;
    private Border? loadingCover;
    private Brush? background;
    private bool backgroundChanged;
    private TextBlock? errorMessage;
    private int nextId;
    private bool itemsChanged;
    private bool awaitingFrame;
    private bool ready;
    private bool disposed;

    internal IWebView2 Browser => browser;

    internal ChartPage(Grid host, bool fillViewport, bool useComposition, Brush? background, bool virtualize = false)
    {
        this.host = host;
        this.virtualize = virtualize;
        this.fillViewport = fillViewport;
        this.useComposition = useComposition;
        SetBackground(background);
        if (useComposition)
        {
            var composition = new WebView2CompositionControl
            {
                DefaultBackgroundColor = System.Drawing.Color.White,
                IsHitTestVisible = false
            };
            browser = composition;
            browserElement = composition;
        }
        else
        {
            var native = new WebView2();
            browser = native;
            browserElement = native;
        }
        host.Children.Add(browserElement);
        if (useComposition)
        {
            loadingCover = new Border
            {
                Background = LoadingBackground,
                Child = new TextBlock
                {
                    Text = "Loading charts…",
                    Foreground = Brushes.DimGray,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            host.Children.Add(loadingCover);
        }
        host.SizeChanged += OnSizeChanged;
        Load();
    }

    private Brush LoadingBackground => background is SolidColorBrush { Color.A: 255, Opacity: 1 }
        ? background
        : Brushes.White;

    internal void SetBackground(Brush? value)
    {
        if (!ReferenceEquals(background, value))
        {
            if (background is { IsFrozen: false })
                background.Changed -= OnBrushChanged;
            background = value;
            if (background is { IsFrozen: false })
                background.Changed += OnBrushChanged;
        }
        RefreshBackground();
    }

    private void OnBrushChanged(object? sender, EventArgs args) => RefreshBackground();

    private void RefreshBackground()
    {
        if (loadingCover is not null)
            loadingCover.Background = LoadingBackground;
        backgroundChanged = true;
        ScheduleUpdate();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (background is not null and not SolidColorBrush)
        {
            backgroundChanged = true;
            ScheduleUpdate();
        }
    }

    internal void SetItems(IEnumerable<EChartsChart> items)
    {
        EndZoomPriority();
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
            entry.OnChanged = (_, _) =>
            {
                if (virtualize && !entry.Visible) return;
                if (entry.PrioritizeZoom && entry.ViewportRequest is not null && chart.ZoomViewport &&
                    chart.ViewportSource.Equals(chart.Options))
                    return;
                if (zoomRefreshes.Contains(entry))
                    PrepareLiveAfterZoom(entry);
                entry.TrackChanges();
                QueueUpdate(entry);
            };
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
        if (ready && !awaitingFrame && scheduledUpdate is null &&
            (itemsChanged || backgroundChanged || (zoomPriority is { } focus ? pending.Contains(focus) : pending.Count > 0)))
            scheduledUpdate = host.Dispatcher.InvokeAsync(Flush, DispatcherPriority.Background);
    }

    private void Flush()
    {
        scheduledUpdate = null;
        if (backgroundChanged)
        {
            var (css, image) = WebBackground.ToCss(background, host.RenderSize);
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "background", css, image }));
            backgroundChanged = false;
        }
        var updates = zoomPriority is { } focus
            ? (pending.Contains(focus) ? new[] { focus } : [])
            : pending.ToArray();
        awaitingFrame = itemsChanged || updates.Length > 0;
        priorityFrameSent = zoomPriority is { } priority && updates.Contains(priority);
        foreach (var entry in updates) pending.Remove(entry);
        if (itemsChanged)
        {
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                type = "items",
                fps = EChartsDashboard.GetMaxRenderFps(host),
                items = placements.Select(Snapshot)
            }));
        }
        else if (updates.Length > 0)
        {
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                type = "update",
                fps = EChartsDashboard.GetMaxRenderFps(host),
                items = updates.Select(Snapshot)
            }));
        }
        itemsChanged = false;
        // The browser still owns the zoom frame. Prepare its successor while waiting for the acknowledgement.
        foreach (var entry in zoomRefreshes)
            PrepareLiveAfterZoom(entry);
    }

    private void BeginZoomPriority(Placement placement)
    {
        if (fillViewport || placements.Count < 2) return;
        if (!ReferenceEquals(zoomPriority, placement))
        {
            EndZoomPriority();
            zoomPriority = placement;
            foreach (var peer in placements)
                if (!ReferenceEquals(peer.Chart, placement.Chart)) peer.Chart.DeferLive(this);
        }

        // Bound the deferral even when zoom gestures or Live updates keep arriving.
        if (zoomPriorityTimeout is null)
        {
            zoomPriorityTimeout = new DispatcherTimer(DispatcherPriority.Normal, host.Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            zoomPriorityTimeout.Tick += (_, _) =>
            {
                EndZoomPriority();
                ScheduleUpdate();
            };
            zoomPriorityTimeout.Start();
        }
    }

    private void EndZoomPriority()
    {
        if (zoomPriority is null) return;
        zoomPriority = null;
        priorityFrameSent = false;
        zoomPriorityTimeout?.Stop();
        zoomPriorityTimeout = null;
        foreach (var peer in placements) peer.Chart.ResumeLive(this);
    }

    private void PrepareLiveAfterZoom(Placement entry)
    {
        var chart = entry.Chart;
        var source = chart.Options;
        if (!entry.PrioritizeZoom && !entry.ViewportDirty && chart.ZoomViewport &&
            source.Equals(entry.SourceOption) && chart.PendingViewport is { } pendingRender &&
            entry.PreparedViewport?.Render != pendingRender && !chart.PendingViewportToken.IsCancellationRequested)
        {
            entry.DiscardPreparedViewport();
            var cancellation = CancellationTokenSource.CreateLinkedTokenSource(chart.PendingViewportToken);
            entry.PreparedViewport = new PreparedViewport(pendingRender, entry.Start, entry.End, entry.PixelWidth,
                cancellation, PrepareViewportAsync(entry, pendingRender, cancellation.Token));
        }
        if (entry.PrioritizeZoom || !chart.ZoomViewport || entry.ViewportDirty ||
            entry.SourceOption.Equals(source) || !chart.ViewportSource.Equals(source) ||
            chart.RenderViewport is not { } render) return;

        entry.SourceOption = source;
        StartViewportSampling(entry, render, source, prioritizeZoom: false);
    }

    private static async Task<JsonElement> PrepareViewportAsync(Placement entry,
        Func<double, double, int, CancellationToken, Task<JsonElement>> render, CancellationToken token)
    {
        try { return await render(entry.Start, entry.End, entry.PixelWidth, token); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return default; }
    }

    private object Snapshot(Placement entry)
    {
        var chart = entry.Chart;
        var current = chart.Options;
        bool renderChart = !virtualize || entry.Visible;
        if (renderChart && chart.ViewportSource.Equals(current) && chart.RenderViewport is { } render)
        {
            if (!chart.ZoomViewport) entry.PrioritizeZoom = false;
            if (entry.ViewportDirty || (!entry.PrioritizeZoom && !entry.SourceOption.Equals(current)))
            {
                entry.SourceOption = current;
                entry.ViewportDirty = false;
                StartViewportSampling(entry, render, current, entry.PrioritizeZoom);
            }
            if (entry.ViewportOption.ValueKind != JsonValueKind.Undefined)
            {
                bool obsolete = !entry.PrioritizeZoom && entry.ViewportRequest is not null &&
                    !entry.ViewportResultSource.Equals(chart.Options);
                current = obsolete && entry.LastOption.ValueKind != JsonValueKind.Undefined
                    ? entry.LastOption : entry.ViewportOption;
            }
            if (entry.PrioritizeZoom && entry.ViewportRequest is null)
            {
                // The Live snapshot can be prepared after this zoom packet is sent.
                entry.PrioritizeZoom = false;
                zoomRefreshes.Add(entry);
            }
        }
        else if (renderChart)
        {
            entry.CancelViewport();
            entry.PrioritizeZoom = false;
            entry.DiscardPreparedViewport();
            zoomRefreshes.Remove(entry);
            entry.SourceOption = default;
            entry.ViewportOption = default;
        }
        JsonElement? option = null;
        List<ChartOptionDiff.SeriesData>? seriesData = null;
        object? categoryData = null;
        var edits = entry.TakeEdits(current);
        if (edits is not null)
            entry.LastOption = current;
        else if (renderChart && !entry.LastOption.Equals(current))
        {
            if (entry.LastOption.ValueKind == JsonValueKind.Undefined)
                option = current;
            else if (ChartOptionDiff.TryGetSeriesData(entry.LastOption, current, out var updates))
                seriesData = updates.Count > 0 ? updates : null;
            else if (chart.ViewportSource.Equals(chart.Options) &&
                     ChartOptionDiff.TryGetCategoryUpdate(entry.LastOption, current, out var axis, out var labels, out var categorySeries))
            {
                categoryData = new { axis, labels };
                seriesData = categorySeries;
            }
            else if (!JsonElement.DeepEquals(entry.LastOption, current))
                option = current;

            entry.LastOption = current;
        }

        return new
        {
            id = entry.Id,
            generation = entry.Generation,
            viewport = chart.ViewportSource.Equals(chart.Options) && chart.RenderViewport is not null,
            zoom = chart.ViewportSource.Equals(chart.Options) && chart.ZoomViewport,
            key = chart.Key,
            width = chart.Width,
            height = chart.Height,
            option,
            seriesData,
            categoryData,
            edits = edits is not null && edits.Any(edit => edit.Rename) ? edits : null,
            replacements = edits is not null && edits.All(edit => !edit.Rename)
                ? edits.Select(edit => new double[] { edit.Index, edit.Item!.Value }) : null
        };
    }

    private async void StartViewportSampling(Placement entry,
        Func<double, double, int, CancellationToken, Task<JsonElement>> render, JsonElement source, bool prioritizeZoom)
    {
        entry.CancelViewport();
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        var request = new CancellationTokenSource();
        entry.ViewportRequest = request;
        var token = request.Token;
        try
        {
            using var prepared = entry.PreparedViewport;
            entry.PreparedViewport = null;
            var result = default(JsonElement);
            if (!prioritizeZoom && prepared is not null && prepared.Render == render &&
                prepared.Start == entry.Start && prepared.End == entry.End && prepared.Width == entry.PixelWidth)
                result = await prepared.Result.WaitAsync(token);
            if (result.ValueKind == JsonValueKind.Undefined)
                result = await render(entry.Chart.ZoomViewport ? entry.Start : 0,
                    entry.Chart.ZoomViewport ? entry.End : 1, entry.PixelWidth, token);
            if (token.IsCancellationRequested ||
                (!entry.Chart.Options.Equals(source) &&
                    !(prioritizeZoom && entry.PrioritizeZoom && entry.Chart.ZoomViewport &&
                      entry.Chart.ViewportSource.Equals(entry.Chart.Options)))) return;
            entry.Chart.ViewportComputeMs = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            entry.ViewportOption = result;
            entry.ViewportResultSource = source;
            QueueUpdate(entry);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(entry.ViewportRequest, request)) entry.ViewportRequest = null;
            request.Dispose();
        }
    }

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
            browserElement.Visibility = Visibility.Collapsed;
            RemoveLoadingCover();
            errorMessage = new TextBlock { Text = error.Message, TextWrapping = System.Windows.TextWrapping.Wrap };
            host.Children.Add(errorMessage);
        }
    }

    private void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        string message = args.WebMessageAsJson;
        if (ready && virtualize && message.StartsWith("\"visible:", StringComparison.Ordinal))
        {
            var parts = message.Trim('"').Split(':');
            if (parts.Length == 4 && int.TryParse(parts[1], out int placementId) &&
                int.TryParse(parts[3], out int generation) &&
                placements.Find(item => item.Id == placementId) is { } placement)
            {
                placement.Generation = generation;
                placement.Visible = parts[2] == "1";
                placement.LastOption = default;
                placement.TakeEdits(default);
                if (placement.Visible) QueueUpdate(placement);
                else
                {
                    if (ReferenceEquals(zoomPriority, placement)) EndZoomPriority();
                    placement.CancelViewport();
                    placement.PrioritizeZoom = false;
                    placement.DiscardPreparedViewport();
                    zoomRefreshes.Remove(placement);
                    placement.ViewportDirty = true;
                    pending.Remove(placement);
                }
            }
            return;
        }

        if (ready && message.StartsWith("\"viewport:", StringComparison.Ordinal))
        {
            var parts = message.Trim('"').Split(':');
            if (parts.Length == 5 && int.TryParse(parts[1], out int viewportId) &&
                double.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out double start) &&
                double.TryParse(parts[3], System.Globalization.CultureInfo.InvariantCulture, out double end) &&
                int.TryParse(parts[4], out int width) && start >= 0 && end <= 1 && start < end && width > 0 &&
                placements.Find(item => item.Id == viewportId) is { } placement && placement.Chart.RenderViewport is not null)
            {
                bool rangeChanged = placement.Start != start || placement.End != end;
                if (rangeChanged && placement.Chart.ZoomViewport && (!virtualize || placement.Visible))
                    BeginZoomPriority(placement);
                placement.PrioritizeZoom = placement.Chart.ZoomViewport && (rangeChanged || placement.PrioritizeZoom);
                placement.Start = start;
                placement.End = end;
                placement.PixelWidth = width;
                placement.CancelViewport();
                placement.DiscardPreparedViewport();
                if (placement.PrioritizeZoom && placement.Chart.ViewportSource.Equals(placement.Chart.Options) &&
                    placement.Chart.RenderViewport is { } render && (!virtualize || placement.Visible))
                {
                    placement.SourceOption = placement.Chart.Options;
                    placement.ViewportDirty = false;
                    StartViewportSampling(placement, render, placement.SourceOption, prioritizeZoom: true);
                }
                else
                {
                    placement.ViewportDirty = true;
                    QueueUpdate(placement);
                }
            }
            return;
        }
        if (message == "\"frame\"")
        {
            awaitingFrame = false;
            foreach (var placement in zoomRefreshes)
            {
                if ((!virtualize || placement.Visible) && !placement.SourceOption.Equals(placement.Chart.Options))
                    pending.Add(placement);
            }
            zoomRefreshes.Clear();
            if (priorityFrameSent && zoomPriority is { } focus && !focus.PrioritizeZoom &&
                focus.ViewportRequest is null && focus.Chart.PendingViewport is null &&
                focus.SourceOption.Equals(focus.Chart.Options) && !pending.Contains(focus))
                EndZoomPriority();
            priorityFrameSent = false;
            if (itemsChanged || pending.Count > 0 || backgroundChanged)
                ScheduleUpdate();
            return;
        }
        if (message == "\"presented\"" && useComposition)
        {
            RemoveLoadingCover();
            browserElement.IsHitTestVisible = true;
            return;
        }

        if (ready && message.StartsWith("\"resync:", StringComparison.Ordinal) &&
            int.TryParse(message.AsSpan(8, message.Length - 9), out int id))
        {
            var entry = placements.Find(item => item.Id == id);
            if (entry is not null)
            {
                entry.LastOption = default;
                QueueUpdate(entry);
            }
            return;
        }

        if (message != "\"ready\"" || ready)
            return;

        ready = true;
        // The document provides an opaque default. Explicit transparent brushes can now show the WPF surface.
        browser.DefaultBackgroundColor = System.Drawing.Color.Transparent;
        ScheduleUpdate();
    }

    private void Detach(Placement entry)
    {
        entry.CancelViewport();
        entry.DiscardPreparedViewport();
        if (!entry.Chart.IsFrozen)
            entry.Chart.Changed -= entry.OnChanged;
        pending.Remove(entry);
        zoomRefreshes.Remove(entry);
    }

    private void RemoveLoadingCover()
    {
        if (loadingCover is null)
            return;

        host.Children.Remove(loadingCover);
        loadingCover = null;
    }

    public void Dispose()
    {
        EndZoomPriority();
        disposed = true;
        ready = false;
        scheduledUpdate?.Abort();
        foreach (var entry in placements)
            Detach(entry);
        placements.Clear();
        browser.WebMessageReceived -= Receive;
        host.SizeChanged -= OnSizeChanged;
        if (background is { IsFrozen: false })
            background.Changed -= OnBrushChanged;
        RemoveLoadingCover();
        host.Children.Remove(browserElement);
        if (errorMessage is not null)
            host.Children.Remove(errorMessage);
        browser.Dispose();
    }

    private sealed record PreparedViewport(
        Func<double, double, int, CancellationToken, Task<JsonElement>> Render,
        double Start, double End, int Width, CancellationTokenSource Cancellation, Task<JsonElement> Result) : IDisposable
    {
        public void Dispose()
        {
            Cancellation.Cancel();
            Cancellation.Dispose();
        }
    }

    private sealed class Placement(int id, EChartsChart chart)
    {
        internal int Id { get; } = id;
        internal EChartsChart Chart { get; } = chart;
        internal EventHandler? OnChanged { get; set; }
        internal JsonElement LastOption { get; set; }
        internal double Start { get; set; }
        internal double End { get; set; } = 1;
        internal int PixelWidth { get; set; }
        internal int Generation { get; set; }
        internal bool Visible { get; set; }
        internal CancellationTokenSource? ViewportRequest { get; set; }

        internal void CancelViewport()
        {
            ViewportRequest?.Cancel();
            ViewportRequest = null;
        }

        internal PreparedViewport? PreparedViewport { get; set; }

        internal void DiscardPreparedViewport()
        {
            PreparedViewport?.Dispose();
            PreparedViewport = null;
        }
        internal bool PrioritizeZoom { get; set; }
        internal bool ViewportDirty { get; set; }
        internal JsonElement SourceOption { get; set; }
        internal JsonElement ViewportResultSource { get; set; }
        internal JsonElement ViewportOption { get; set; }
        private readonly List<ValueEdit> edits = [];
        private JsonElement tail;

        internal void TrackChanges()
        {
            var previous = edits.Count == 0 ? LastOption : tail;
            if (previous.Equals(Chart.Options)) return;
            if (Chart.Change is { } change && change.Before.Equals(previous) &&
                change.After.Equals(Chart.Options) && edits.Count + change.Edits.Length <= ValueEdit.Limit)
            {
                edits.AddRange(change.Edits);
                tail = change.After;
            }
            else
            {
                edits.Clear();
                tail = default;
            }
        }

        internal ValueEdit[]? TakeEdits(JsonElement current)
        {
            var batch = edits.Count > 0 && tail.Equals(current) && LastOption.ValueKind != JsonValueKind.Undefined
                ? edits.ToArray() : null;
            edits.Clear();
            tail = default;
            return batch;
        }
    }
}
