using System.Collections.Specialized;
using System.Windows;

namespace ECharts.Wpf;

public sealed record ChartValue(string Name, double Value);

/// <summary>A chart configured with a single series of named values.</summary>
public abstract class ValueChartControl : EChartsControl
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable<ChartValue>), typeof(ValueChartControl),
        new PropertyMetadata(null, OnItemsChanged));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ValueChartControl), new PropertyMetadata("", OnOptionChanged));

    public IEnumerable<ChartValue>? ItemsSource
    {
        get => (IEnumerable<ChartValue>?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        UpdateChart();
    }

    protected abstract object CreateOptions(IReadOnlyList<ChartValue> values);

    protected static void OnOptionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((ValueChartControl)sender).UpdateChart();

    private static void OnItemsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (ValueChartControl)sender;
        if (args.OldValue is INotifyCollectionChanged oldSource)
            CollectionChangedEventManager.RemoveHandler(oldSource, control.OnCollectionChanged);
        if (args.NewValue is INotifyCollectionChanged newSource)
            CollectionChangedEventManager.AddHandler(newSource, control.OnCollectionChanged);
        control.UpdateChart();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (Dispatcher.CheckAccess())
            UpdateChart();
        else
            Dispatcher.BeginInvoke(UpdateChart);
    }

    private void UpdateChart()
    {
        if (Chart is not { } chart)
        {
            chart = new EChartsChart { Key = GetType().Name };
            SetCurrentValue(ChartProperty, chart);
        }
        chart.SetOptions(CreateOptions(ItemsSource?.ToArray() ?? []));
    }
}
