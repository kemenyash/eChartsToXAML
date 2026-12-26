using System.Text.Json;
using System.Windows;
using ECharts.Core;

namespace ECharts.Wpf;

/// <summary>Bindable chart options and preferred dashboard size.</summary>
public sealed class EChartsChart : Freezable
{
    /// <summary>Identifies the Options dependency property.</summary>
    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
        nameof(Options), typeof(JsonElement), typeof(EChartsChart),
        new PropertyMetadata(ChartDefinition.EmptyOptions),
        value => value is JsonElement options && ChartDefinition.IsOptionsObject(options));

    /// <summary>Identifies the Width dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width), typeof(double), typeof(EChartsChart), new PropertyMetadata(900d), IsValidSize);

    /// <summary>Identifies the Height dependency property.</summary>
    public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(
        nameof(Height), typeof(double), typeof(EChartsChart), new PropertyMetadata(300d), IsValidSize);

    /// <summary>Creates an empty bindable chart model.</summary>
    public EChartsChart()
    {
    }

    /// <summary>Creates a bindable chart model from a host-independent definition.</summary>
    public EChartsChart(ChartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Key = definition.Key;
        Width = definition.Width;
        Height = definition.Height;
        Options = definition.Options;
    }

    /// <summary>An optional label for identifying this chart. Placement identity belongs to the host.</summary>
    public string? Key { get; init; }

    /// <summary>Replace the JSON object to update each host displaying this chart.</summary>
    public JsonElement Options
    {
        get => (JsonElement)GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value.Clone());
    }

    /// <summary>Gets or sets the preferred dashboard width in device-independent units.</summary>
    public double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>Gets or sets the preferred dashboard height in device-independent units.</summary>
    public double Height
    {
        get => (double)GetValue(HeightProperty);
        set => SetValue(HeightProperty, value);
    }

    private readonly HashSet<object> liveDeferrals = [];
    private TaskCompletionSource? liveResumed;

    internal void DeferLive(object owner)
    {
        if (liveDeferrals.Add(owner))
            liveResumed ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    internal void ResumeLive(object owner)
    {
        if (!liveDeferrals.Remove(owner) || liveDeferrals.Count != 0) return;
        var resumed = liveResumed;
        liveResumed = null;
        resumed?.TrySetResult();
    }

    internal Task? LiveResume => liveResumed?.Task;

    internal double OverviewWorkerMs { get; set; }
    internal double ViewportWorkerMs { get; set; }
    internal double ViewportComputeMs { get; set; }
    internal Func<double, double, int, CancellationToken, Task<JsonElement>>? PendingViewport { get; set; }
    internal CancellationToken PendingViewportToken { get; set; }
    internal Func<double, double, int, CancellationToken, Task<JsonElement>>? RenderViewport { get; set; }
    internal JsonElement ViewportSource { get; set; }
    internal bool ZoomViewport { get; set; }

    internal (JsonElement Before, JsonElement After, ValueEdit[] Edits)? Change { get; private set; }

    internal void SetGeneratedOptions(JsonElement options, ValueEdit[]? edits)
    {
        Change = edits is null ? null : (Options, options, edits);
        try { Options = options; }
        finally { Change = null; }
    }

    /// <summary>Serializes and publishes a new options snapshot.</summary>
    public void SetOptions<T>(T options) => Options = JsonSerializer.SerializeToElement(options);

    /// <summary>Exports the current overview options and size as a host-independent chart definition.</summary>
    public ChartDefinition ToDefinition() => new(Options, Key, Width, Height);

    protected override Freezable CreateInstanceCore() => new EChartsChart { Key = Key };

    private static bool IsValidSize(object value) => value is double number && ChartDefinition.IsValidSize(number);
}
