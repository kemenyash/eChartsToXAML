using System.Collections.Specialized;
using System.Windows;
using ECharts.Core;

namespace ECharts.Wpf;

/// <summary>Single-series category charts with optional source sampling.</summary>
public abstract class CartesianChartControl : ValueChartControl
{
    /// <summary>Identifies the Sampling dependency property.</summary>
    public static readonly DependencyProperty SamplingProperty = DependencyProperty.Register(
        nameof(Sampling), typeof(SamplingMode), typeof(CartesianChartControl),
        new PropertyMetadata(SamplingMode.None, OnOptionChanged), value => Enum.IsDefined((SamplingMode)value));

    /// <summary>Identifies the MaxVisiblePoints dependency property.</summary>
    public static readonly DependencyProperty MaxVisiblePointsProperty = DependencyProperty.Register(
        nameof(MaxVisiblePoints), typeof(int), typeof(CartesianChartControl),
        new PropertyMetadata(2000, OnOptionChanged), value => (int)value >= 4);

    /// <summary>Gets or sets the algorithm used to reduce ordered source points.</summary>
    public SamplingMode Sampling
    {
        get => (SamplingMode)GetValue(SamplingProperty);
        set => SetValue(SamplingProperty, value);
    }

    /// <summary>Gets or sets the sampling budget for a displayed series.</summary>
    public int MaxVisiblePoints
    {
        get => (int)GetValue(MaxVisiblePointsProperty);
        set => SetValue(MaxVisiblePointsProperty, value);
    }

    /// <summary>Identifies the DynamicSampling dependency property.</summary>
    public static readonly DependencyProperty DynamicSamplingProperty = DependencyProperty.Register(
        nameof(DynamicSampling), typeof(bool), typeof(CartesianChartControl), new PropertyMetadata(false, OnOptionChanged));

    /// <summary>Identifies the AdaptiveSampling dependency property.</summary>
    public static readonly DependencyProperty AdaptiveSamplingProperty = DependencyProperty.Register(
        nameof(AdaptiveSampling), typeof(bool), typeof(CartesianChartControl), new PropertyMetadata(false, OnOptionChanged));

    /// <summary>Gets or sets whether zoom resamples the visible range of the original data.</summary>
    public bool DynamicSampling
    {
        get => (bool)GetValue(DynamicSamplingProperty);
        set => SetValue(DynamicSamplingProperty, value);
    }

    /// <summary>Gets or sets whether the chart width limits the number of sampled points.</summary>
    public bool AdaptiveSampling
    {
        get => (bool)GetValue(AdaptiveSamplingProperty);
        set => SetValue(AdaptiveSamplingProperty, value);
    }

    /// <summary>Samples a stable source snapshot and publishes the latest overview on the owning dispatcher.</summary>
    internal async Task SampleOverviewAsync(EChartsChart chart)
    {
        CancelSampling();
        var request = new CancellationTokenSource();
        samplingRequest = request;
        var token = request.Token;
        var previousOptions = chart.Options;
        var mode = Sampling;
        int limit = MaxVisiblePoints;
        bool adaptive = AdaptiveSampling;
        bool zoom = DynamicSampling;
        // WPF collections are copied on their owning thread. Workers only read immutable points.
        var source = GetSamplingSnapshot();
        try
        {
            while (chart.LiveResume is { } resume)
                await resume.WaitAsync(token);
            token.ThrowIfCancellationRequested();

            Func<double, double, int, CancellationToken, Task<System.Text.Json.JsonElement>>? render = null;
            if (adaptive || zoom)
            {
                render = async (start, end, width, viewportToken) =>
                {
                    int budget = adaptive && width > 0 ? Math.Clamp(width, 4, limit) : limit;
                    var selection = await Task.Run(() =>
                    {
                        long began = System.Diagnostics.Stopwatch.GetTimestamp();
                        var points = DataSampling.SampleRange(source, point => point.Value, mode, budget, start, end, viewportToken);
                        return (Points: points, Ms: System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds);
                    }, viewportToken);
                    System.Text.Json.JsonElement BuildOptions()
                    {
                        viewportToken.ThrowIfCancellationRequested();
                        chart.ViewportWorkerMs = selection.Ms;
                        return System.Text.Json.JsonSerializer.SerializeToElement(CreateOptions(selection.Points));
                    }

                    return Dispatcher.CheckAccess() ? BuildOptions() : await Dispatcher.InvokeAsync(
                        BuildOptions, System.Windows.Threading.DispatcherPriority.Normal, viewportToken);
                };
            }
            chart.PendingViewport = render;
            chart.PendingViewportToken = token;
            var overview = await Task.Run(() =>
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                var points = DataSampling.Sample(source, point => point.Value, mode, limit, token);
                return (Points: points, Ms: System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }, token);
            void Publish()
            {
                if (token.IsCancellationRequested || !ReferenceEquals(Chart, chart) || chart.IsFrozen ||
                    !chart.Options.Equals(previousOptions)) return;
                chart.PendingViewport = null;
                chart.OverviewWorkerMs = overview.Ms;
                PublishOptions(chart, System.Text.Json.JsonSerializer.SerializeToElement(CreateOptions(overview.Points)), render, zoom);
            }

            // XAML can initialize controls before WPF installs a synchronization context.
            if (Dispatcher.CheckAccess()) Publish();
            else await Dispatcher.InvokeAsync(Publish, System.Windows.Threading.DispatcherPriority.Normal, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    internal bool UseFullSamplingCopy { get; set; }

    private object? snapshotSource;
    private SamplingSnapshot? snapshot;
    private readonly Dictionary<int, ChartValue> replacements = [];

    internal void RecordSamplingChange(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (snapshot is null || !ReferenceEquals(sender, snapshotSource) ||
            args.Action != NotifyCollectionChangedAction.Replace ||
            args.NewItems is not { Count: 1 } items || items[0] is not ChartValue point ||
            args.NewStartingIndex != args.OldStartingIndex ||
            (uint)args.NewStartingIndex >= (uint)snapshot.Count)
        {
            snapshot = null;
            replacements.Clear();
            return;
        }

        replacements[args.NewStartingIndex] = point;
    }

    private IReadOnlyList<ChartValue> GetSamplingSnapshot()
    {
        var source = ItemsSource;
        if (UseFullSamplingCopy || source is not INotifyCollectionChanged) return source?.ToArray() ?? [];
        snapshot = snapshot is not null && ReferenceEquals(source, snapshotSource)
            ? snapshot.Replace(replacements) : SamplingSnapshot.Create(source);
        snapshotSource = source;
        replacements.Clear();
        return snapshot;
    }

    internal void ClearSamplingSnapshot()
    {
        snapshotSource = null;
        snapshot = null;
        replacements.Clear();
    }

    private CancellationTokenSource? samplingRequest;

    internal void CancelSampling()
    {
        if (Chart is { } chart) chart.PendingViewport = null;
        samplingRequest?.Cancel();
        samplingRequest?.Dispose();
        samplingRequest = null;
    }
}

/// <summary>Displays one ordered category series as a line chart.</summary>
public sealed class LineChart : CartesianChartControl
{
    protected override object CreateOptions(IReadOnlyList<ChartValue> values) =>
        ChartOptions.CategoryLine(Title, values.Select(item => (item.Name, item.Value)).ToArray());
}
