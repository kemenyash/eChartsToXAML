using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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

namespace eChartsV5
{
    public abstract class eChartsControl : Control
    {
        #region Fields
        protected static string eChartsCore;
        protected WebView2 basicContainer;
        protected JsonSerializerOptions jsonSerializeOptions;
        #endregion

        #region Parent properties
        public static readonly DependencyProperty ContainerWidthData =
                DependencyProperty.Register("ContainerWidth", typeof(double), typeof(BasicLineChart));
        public double ContainerWidth
        {
            get => (double)GetValue(ContainerWidthData);
            set
            {
                SetValue(ContainerWidthData, value);
                Width = value + 10;
                _ = basicContainer?.ExecuteScriptAsync($"updateContainerSize({ContainerWidth}, {ContainerHeight})");
            }
        }

        public static readonly DependencyProperty ContainerHeightData =
                DependencyProperty.Register("ContainerHeight", typeof(double), typeof(BasicLineChart));
        public double ContainerHeight
        {
            get => (double)GetValue(ContainerHeightData);
            set
            {
                SetValue(ContainerHeightData, value);
                Height = value + 10;
                _ = basicContainer?.ExecuteScriptAsync($"updateContainerSize({ContainerWidth}, {ContainerHeight})");
            }
        }

        public static readonly DependencyProperty IsEnableScrollData =
            DependencyProperty.Register("EnableScrollData", typeof(bool), typeof(BasicLineChart));


        #endregion

        #region Contract members
        protected abstract string GetOption();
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
            ContainerHeight = 300;
            ContainerWidth = 700;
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
                          eChart.setOption(option);
                        </script>
                      </body>
                            </html>";
        }
        #endregion

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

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