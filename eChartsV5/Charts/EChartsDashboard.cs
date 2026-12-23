using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;

namespace ECharts.Wpf;

[TemplatePart(Name = "PART_BrowserHost", Type = typeof(Grid))]
public sealed class EChartsDashboard : Control
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable<EChartsChart>), typeof(EChartsDashboard),
        new PropertyMetadata(null, OnItemsSourceChanged));

    private ChartPage? page;
    private Grid? browserHost;

    static EChartsDashboard() => DefaultStyleKeyProperty.OverrideMetadata(
        typeof(EChartsDashboard), new FrameworkPropertyMetadata(typeof(EChartsDashboard)));

    public EChartsDashboard()
    {
        Loaded += (_, _) => StartPage();
        Unloaded += (_, _) => ReleasePage();
    }

    /// <summary>Observable collections support adding, removing and reordering charts while displayed.</summary>
    public IEnumerable<EChartsChart>? ItemsSource
    {
        get => (IEnumerable<EChartsChart>?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    internal bool FillViewport { get; init; }
    internal WebView2? Browser => page?.Browser;

    public override void OnApplyTemplate()
    {
        ReleasePage();
        base.OnApplyTemplate();
        browserHost = GetTemplateChild("PART_BrowserHost") as Grid;
        if (IsLoaded)
            StartPage();
    }

    private void StartPage()
    {
        if (page is not null || browserHost is null)
            return;

        page = new ChartPage(browserHost, FillViewport);
        ObserveItems(ItemsSource, subscribe: true);
        UpdateItems();
    }

    internal void ReleasePage()
    {
        if (page is null)
            return;

        ObserveItems(ItemsSource, subscribe: false);
        page.Dispose();
        page = null;
    }

    private static void OnItemsSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var dashboard = (EChartsDashboard)sender;
        if (dashboard.page is null)
            return;

        dashboard.ObserveItems(args.OldValue, subscribe: false);
        dashboard.ObserveItems(args.NewValue, subscribe: true);
        dashboard.UpdateItems();
    }

    private void ObserveItems(object? source, bool subscribe)
    {
        if (source is not INotifyCollectionChanged collection)
            return;

        if (subscribe)
            CollectionChangedEventManager.AddHandler(collection, OnCollectionChanged);
        else
            CollectionChangedEventManager.RemoveHandler(collection, OnCollectionChanged);
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => UpdateItems();

    private void UpdateItems() => page?.SetItems(ItemsSource ?? []);
}
