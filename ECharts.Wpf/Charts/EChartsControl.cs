using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Web.WebView2.Wpf;

namespace ECharts.Wpf;

[TemplatePart(Name = "PART_Host", Type = typeof(ContentPresenter))]
/// <summary>Displays a single bindable chart model in WebView2.</summary>
public class EChartsControl : Control
{
    /// <summary>Identifies the Chart dependency property.</summary>
    public static readonly DependencyProperty ChartProperty = DependencyProperty.Register(
        nameof(Chart), typeof(EChartsChart), typeof(EChartsControl), new PropertyMetadata(null, OnChartChanged));

    /// <summary>Identifies the MaxRenderFps dependency property.</summary>
    public static readonly DependencyProperty MaxRenderFpsProperty =
        EChartsDashboard.MaxRenderFpsProperty.AddOwner(typeof(EChartsControl));

    /// <summary>Gets or sets the maximum rate of incoming data updates. Zero uses browser frame pacing.</summary>
    public int MaxRenderFps
    {
        get => EChartsDashboard.GetMaxRenderFps(this);
        set => EChartsDashboard.SetMaxRenderFps(this, value);
    }

    private readonly EChartsDashboard dashboard = new() { FillViewport = true };
    private ContentPresenter? presenter;

    static EChartsControl() => DefaultStyleKeyProperty.OverrideMetadata(
        typeof(EChartsControl), new FrameworkPropertyMetadata(typeof(EChartsControl)));

    /// <summary>Creates a host for a single chart.</summary>
    public EChartsControl() => dashboard.SetBinding(BackgroundProperty,
        new Binding(nameof(Background)) { Source = this });

    /// <summary>Gets or sets the chart model displayed by this host.</summary>
    public EChartsChart? Chart
    {
        get => (EChartsChart?)GetValue(ChartProperty);
        set => SetValue(ChartProperty, value);
    }

    internal IWebView2? Browser => dashboard.Browser;
    internal void ReleasePage() => dashboard.ReleasePage();

    public override void OnApplyTemplate()
    {
        if (presenter is not null)
            presenter.Content = null;

        base.OnApplyTemplate();
        presenter = GetTemplateChild("PART_Host") as ContentPresenter;
        if (presenter is not null)
            presenter.Content = dashboard;
    }

    private static void OnChartChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (EChartsControl)sender;
        control.dashboard.ItemsSource = args.NewValue is EChartsChart chart ? [chart] : [];
    }
}
