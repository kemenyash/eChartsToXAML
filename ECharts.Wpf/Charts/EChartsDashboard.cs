using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Wpf;

namespace ECharts.Wpf;

[TemplatePart(Name = "PART_BrowserHost", Type = typeof(Grid))]
/// <summary>Displays multiple chart models in a shared WebView2 instance.</summary>
public sealed class EChartsDashboard : Control
{
    /// <summary>Identifies the ItemsSource dependency property.</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable<EChartsChart>), typeof(EChartsDashboard),
        new PropertyMetadata(null, OnItemsSourceChanged));

    internal static readonly DependencyProperty UseCompositionProperty = DependencyProperty.RegisterAttached(
        "UseComposition", typeof(bool), typeof(EChartsDashboard),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Maximum update rate per browser. Zero follows the display refresh rate.</summary>
    public static readonly DependencyProperty MaxRenderFpsProperty = DependencyProperty.RegisterAttached(
        nameof(MaxRenderFps), typeof(int), typeof(EChartsDashboard),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits),
        value => (int)value >= 0);

    /// <summary>Reads the inherited update-rate limit from a WPF element.</summary>
    public static int GetMaxRenderFps(DependencyObject target) => (int)target.GetValue(MaxRenderFpsProperty);
    /// <summary>Sets an inherited update-rate limit on a WPF element.</summary>
    public static void SetMaxRenderFps(DependencyObject target, int value) => target.SetValue(MaxRenderFpsProperty, value);

    /// <summary>Gets or sets the maximum data update rate for the shared browser.</summary>
    public int MaxRenderFps
    {
        get => GetMaxRenderFps(this);
        set => SetMaxRenderFps(this, value);
    }

    /// <summary>Identifies the IsVirtualizing dependency property.</summary>
    public static readonly DependencyProperty IsVirtualizingProperty = DependencyProperty.Register(
        nameof(IsVirtualizing), typeof(bool), typeof(EChartsDashboard), new PropertyMetadata(false, OnVirtualizationChanged));

    /// <summary>Gets or sets whether the host creates chart instances only for visible placements.</summary>
    public bool IsVirtualizing
    {
        get => (bool)GetValue(IsVirtualizingProperty);
        set => SetValue(IsVirtualizingProperty, value);
    }

    private static void OnVirtualizationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var dashboard = (EChartsDashboard)sender;
        dashboard.ReleasePage();
        if (dashboard.IsLoaded) dashboard.StartPage();
    }

    private ChartPage? page;
    private Grid? browserHost;

    static EChartsDashboard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(EChartsDashboard), new FrameworkPropertyMetadata(typeof(EChartsDashboard)));
        BackgroundProperty.OverrideMetadata(typeof(EChartsDashboard),
            new FrameworkPropertyMetadata(null, OnBackgroundChanged));
    }

    /// <summary>Creates a dashboard host.</summary>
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
    internal IWebView2? Browser => page?.Browser;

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

        page = new ChartPage(browserHost, FillViewport, (bool)GetValue(UseCompositionProperty), Background, IsVirtualizing && !FillViewport);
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

    private static void OnBackgroundChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((EChartsDashboard)sender).page?.SetBackground((Brush?)args.NewValue);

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
