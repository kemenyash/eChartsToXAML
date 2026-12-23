using System.Text;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Wpf;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;
using System.Reflection;
using eChartsV5.Line;
using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Text.Json;
using ECharts.Wpf;

namespace eChartsV5
{
    public abstract class eChartsControl : Control
    {
        #region Fields
        protected static string eChartsCore;
        protected WebView2 basicContainer;
        protected JsonSerializerOptions jsonSerializeOptions;
        private EChartsControl? chartHost;
        private EChartsChart? chart;
        private DispatcherOperation? optionsRefresh;
        internal WebView2? Browser => chartHost?.Browser ?? basicContainer;
        internal static string BrowserLibrary => eChartsCore;
        #endregion

        #region Parent properties
        public static readonly DependencyProperty ContainerWidthData =
                DependencyProperty.Register("ContainerWidth", typeof(double), typeof(eChartsControl),
                    new PropertyMetadata(700d, OnContainerSizeChanged));
        public double ContainerWidth
        {
            get => (double)GetValue(ContainerWidthData);
            set
            {
                SetValue(ContainerWidthData, value);
            }
        }

        public static readonly DependencyProperty ContainerHeightData =
                DependencyProperty.Register("ContainerHeight", typeof(double), typeof(eChartsControl),
                    new PropertyMetadata(300d, OnContainerSizeChanged));
        public double ContainerHeight
        {
            get => (double)GetValue(ContainerHeightData);
            set
            {
                SetValue(ContainerHeightData, value);
            }
        }

        public static readonly DependencyProperty IsEnableScrollData =
            DependencyProperty.Register("EnableScrollData", typeof(bool), typeof(BasicLineChart));


        #endregion

        #region Contract members
        protected abstract string GetOption();
        /// <summary>The same live chart description used by the control's default host.</summary>
        public EChartsChart Chart
        {
            get
            {
                if (chart is null)
                {
                    using var options = JsonDocument.Parse(GetOption());
                    chart = new EChartsChart
                    {
                        Key = GetType().Name,
                        Width = ContainerWidth,
                        Height = ContainerHeight,
                        Options = options.RootElement
                    };
                }
                return chart;
            }
        }

        internal void ReleasePage()
        {
            chartHost?.ReleasePage();
            basicContainer?.Dispose();
            basicContainer = null!;
        }

        private protected static PropertyMetadata OptionMetadata() => new(OnOptionPropertyChanged);

        private static void OnOptionPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var chart = (eChartsControl)sender;
            if (args.OldValue is INotifyCollectionChanged previous)
                CollectionChangedEventManager.RemoveHandler(previous, chart.OnOptionCollectionChanged);
            if (args.NewValue is INotifyCollectionChanged current)
                CollectionChangedEventManager.AddHandler(current, chart.OnOptionCollectionChanged);

            chart.QueueOptionsRefresh();
        }

        private void OnOptionCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) =>
            QueueOptionsRefresh();

        private void QueueOptionsRefresh()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(QueueOptionsRefresh);
                return;
            }

            if (chart is not null && optionsRefresh is null)
                optionsRefresh = Dispatcher.InvokeAsync(RefreshOptions, DispatcherPriority.DataBind);
        }

        private void RefreshOptions()
        {
            optionsRefresh = null;
            if (chart is null)
                return;

            using var options = JsonDocument.Parse(GetOption());
            chart.Options = options.RootElement;
        }

        private static void OnContainerSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var control = (eChartsControl)sender;
            control.SetCurrentValue(args.Property == ContainerWidthData ? WidthProperty : HeightProperty,
                (double)args.NewValue + 10);
            if (control.chart is { } chart)
            {
                chart.Width = control.ContainerWidth;
                chart.Height = control.ContainerHeight;
            }

            if (control.basicContainer is not null)
            {
                _ = control.basicContainer.ExecuteScriptAsync(FormattableString.Invariant(
                    $"updateContainerSize({control.ContainerWidth}, {control.ContainerHeight})"));
            }
        }
        #endregion

        #region Constructors
        static eChartsControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(eChartsControl),
                new FrameworkPropertyMetadata(typeof(eChartsControl)));
            eChartsCore = GetEmbeddedResourceContent($"Static.js.eCharts.js");
        }

        public eChartsControl()
        {
            jsonSerializeOptions = new JsonSerializerOptions
            {
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
            SetCurrentValue(HeightProperty, 310d);
            SetCurrentValue(WidthProperty, 710d);
        }
        #endregion

        #region JS functions

        protected string UpdateOverflowForBody()
        {
            return $@"function toggleBodyOverflow(value) {{
                            const body = document.body;
                            body.style.overflow = value;
                        }}";
        }
        protected string UpdateActualContainerSizeFunction()
        {
            return $@"function updateContainerSize(containerWidth, containerHeight) {{
                    var container = document.getElementById(""main"");
                    container.style.width = containerWidth + ""px""; 
                    container.style.height = containerHeight + ""px"";
                    eChart.resize();
                }}";
        }
        protected string HexToRgbaConverterFunction()
        {
            return $@"
                function hexToRgba(hex) {{

                    hex = hex.replace(/^#/, '');

                    if (hex.length === 8) {{
                        const r = parseInt(hex.substr(2, 2), 16);
                        const g = parseInt(hex.substr(4, 2), 16);
                        const b = parseInt(hex.substr(6, 2), 16);
                        const a = parseInt(hex.substr(0, 2), 16) / 255;
                        return `rgba(${{r}}, ${{g}}, ${{b}}, ${{a}})`;
                    }}

                    else if (hex.length === 6) {{
                        const r = parseInt(hex.substr(0, 2), 16);
                        const g = parseInt(hex.substr(2, 2), 16);
                        const b = parseInt(hex.substr(4, 2), 16);
                        return `rgba(${{r}}, ${{g}}, ${{b}}, 1)`;
                    }} else {{
                        throw new Error('Invalid hex color format');
                    }}
                }}";
        }
        protected string GraphHtml()
        {
            var hexToRgbaConverter = HexToRgbaConverterFunction();
            var containerUpdater = UpdateActualContainerSizeFunction();
            var option = GetOption();

            return $@"<!DOCTYPE html>
                            <html>
                              <head>
                                <meta charset=""utf-8"" />
                                <script>
                                    {JSInject()}
                                </script>
                              </head>
                    <body style=""overflow: hidden;"">
                        <div id=""main"" style=""width: {ContainerWidth}px;height:{ContainerHeight}px;""></div>
                        <script>

                          var eChart = echarts.init(document.getElementById('main'));
                          var option = {option};
                          eChart.on('rendered', () => window.firstChartRender ??= Date.now());
                          eChart.setOption(option);
                        </script>
                      </body>
                            </html>";
        }
        #endregion

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            chartHost = GetTemplateChild("PART_ChartHost") as EChartsControl;
            if (chartHost is not null)
            {
                chartHost.Chart = Chart;
                return;
            }

            basicContainer = GetTemplateChild("PART_WebView") as WebView2;
            if (basicContainer != null)
            {
                InitializeWebView();
                BindWebViewSize();
            }
        }

        protected virtual string JSInject()
        {
            var hexToRgbaConverter = HexToRgbaConverterFunction();
            var containerUpdater = UpdateActualContainerSizeFunction();
            var option = GetOption();

            return $"{eChartsCore} {hexToRgbaConverter} {containerUpdater}";
        }

        private async void InitializeWebView()
        {
            if (basicContainer == null)
                return;

            await basicContainer.EnsureCoreWebView2Async();

            string graphHtml = GraphHtml(); ;

            basicContainer.NavigateToString(graphHtml);
        }
        private static string GetEmbeddedResourceContent(string resourceName)
        {
            string fullResourceName = $"{Assembly.GetExecutingAssembly().GetName().Name}.{resourceName}";

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fullResourceName))
            {
                if (stream == null)
                {
                    throw new FileNotFoundException($"Resource '{fullResourceName}' not found.");
                }

                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }
        private void BindWebViewSize()
        {
            if (basicContainer == null)
                return;

            basicContainer.SetBinding(WidthProperty, new Binding
            {
                Source = this,
                Path = new PropertyPath("ActualWidth"),
                Mode = BindingMode.OneWay
            });

            basicContainer.SetBinding(HeightProperty, new Binding
            {
                Source = this,
                Path = new PropertyPath("ActualHeight"),
                Mode = BindingMode.OneWay
            });
        }
        protected string Serialize(object data, JsonSerializerOptions customOptions = null)
        {
            if(customOptions != null)
            {
                return JsonSerializer.Serialize(data, customOptions);
            }
            return JsonSerializer.Serialize(data, jsonSerializeOptions);
        }
    }
}
