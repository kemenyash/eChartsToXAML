using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;

namespace ECharts.Wpf;

[TemplatePart(Name = "PART_Host", Type = typeof(ContentPresenter))]
public class EChartsControl : Control
{
    public static readonly DependencyProperty ChartProperty = DependencyProperty.Register(
        nameof(Chart), typeof(EChartsChart), typeof(EChartsControl), new PropertyMetadata(null, OnChartChanged));

    private readonly EChartsDashboard dashboard = new() { FillViewport = true };
    private ContentPresenter? presenter;

    static EChartsControl() => DefaultStyleKeyProperty.OverrideMetadata(
        typeof(EChartsControl), new FrameworkPropertyMetadata(typeof(EChartsControl)));

    public EChartsChart? Chart
    {
        get => (EChartsChart?)GetValue(ChartProperty);
        set => SetValue(ChartProperty, value);
    }

    internal WebView2? Browser => dashboard.Browser;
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
