using System.Collections.Specialized;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace ECharts.Wpf;

/// <summary>Represents an immutable named value in a typed chart.</summary>
public sealed record ChartValue(string Name, double Value);

/// <summary>A chart configured with a single series of named values.</summary>
public abstract class ValueChartControl : EChartsControl
{
    private readonly List<ValueEdit> edits = [];
    private bool rebuild;
    private JsonElement generated;
    private DispatcherOperation? scheduledOptions;

    /// <summary>Identifies the ItemsSource dependency property.</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable<ChartValue>), typeof(ValueChartControl),
        new PropertyMetadata(null, OnItemsChanged));

    /// <summary>Identifies the Title dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ValueChartControl), new PropertyMetadata("", OnOptionChanged));

    /// <summary>Gets or sets the source values. Notifying collections can update the rendered chart.</summary>
    public IEnumerable<ChartValue>? ItemsSource
    {
        get => (IEnumerable<ChartValue>?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Gets or sets the chart title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        scheduledOptions?.Abort();
        scheduledOptions = null;
        rebuild = true;
        UpdateChart();
    }

    /// <summary>Creates ECharts options for the supplied display values.</summary>
    protected abstract object CreateOptions(IReadOnlyList<ChartValue> values);

    /// <summary>Queues an options refresh after a dependency property changes.</summary>
    protected static void OnOptionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((ValueChartControl)sender).QueueOptions();

    private static void OnItemsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (ValueChartControl)sender;
        if (args.OldValue is INotifyCollectionChanged oldSource)
            CollectionChangedEventManager.RemoveHandler(oldSource, control.OnCollectionChanged);
        if (args.NewValue is INotifyCollectionChanged newSource)
            CollectionChangedEventManager.AddHandler(newSource, control.OnCollectionChanged);
        (control as CartesianChartControl)?.ClearSamplingSnapshot();
        control.QueueOptions();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (this is CartesianChartControl cartesian)
        {
            if (Dispatcher.CheckAccess()) cartesian.RecordSamplingChange(sender, args);
            else Dispatcher.BeginInvoke(cartesian.ClearSamplingSnapshot, DispatcherPriority.Send);
        }
        if (!Dispatcher.CheckAccess() || rebuild || edits.Count >= ValueEdit.Limit ||
            this is CartesianChartControl { Sampling: not ECharts.Core.SamplingMode.None } ||
            !(this is BarChart or DonutChart || GetType() == typeof(PieChart)) ||
            ValueEdit.Create(args) is not { } edit)
        {
            QueueOptions();
            return;
        }

        edits.Add(edit);
        ScheduleOptions();
    }

    private void QueueOptions()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(QueueOptions);
            return;
        }

        (this as CartesianChartControl)?.CancelSampling();
        rebuild = true;
        edits.Clear();
        ScheduleOptions();
    }

    private void ScheduleOptions()
    {
        if (Chart is null)
        {
            UpdateChart();
            return;
        }

        scheduledOptions ??= Dispatcher.InvokeAsync(() =>
        {
            scheduledOptions = null;
            UpdateChart();
        }, DispatcherPriority.DataBind);
    }

    private async void UpdateChart()
    {
        if (Chart is not { } chart)
        {
            chart = new EChartsChart { Key = GetType().Name };
            SetCurrentValue(ChartProperty, chart);
        }
        var changes = !rebuild && generated.Equals(chart.Options) && edits.Count > 0
            ? edits.ToArray() : null;
        edits.Clear();
        rebuild = false;
        if (this is CartesianChartControl { Sampling: not ECharts.Core.SamplingMode.None } cartesian)
        {
            await cartesian.SampleOverviewAsync(chart);
            return;
        }
        (this as CartesianChartControl)?.ClearSamplingSnapshot();
        // Preserve the public Options dependency property for bindings, clones and late subscribers.
        var option = (changes is null ? null : ValueEdit.ReplaceNumbers(generated, changes))
            ?? JsonSerializer.SerializeToElement(CreateOptions(ItemsSource?.ToArray() ?? []));
        PublishOptions(chart, option, null, false, changes);
    }

    private protected void PublishOptions(EChartsChart chart, JsonElement option,
        Func<double, double, int, CancellationToken, Task<JsonElement>>? viewport, bool zoom, ValueEdit[]? changes = null)
    {
        generated = option;
        chart.RenderViewport = viewport;
        chart.ZoomViewport = zoom;
        chart.ViewportSource = generated;
        chart.SetGeneratedOptions(generated, changes);
    }
}
