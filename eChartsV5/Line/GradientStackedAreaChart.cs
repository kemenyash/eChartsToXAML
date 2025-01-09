using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace eChartsV5.Line
{
    /// <summary>
    /// Follow steps 1a or 1b and then 2 to use this custom control in a XAML file.
    ///
    /// Step 1a) Using this custom control in a XAML file that exists in the current project.
    /// Add this XmlNamespace attribute to the root element of the markup file where it is 
    /// to be used:
    ///
    ///     xmlns:MyNamespace="clr-namespace:eChartsV5.Line"
    ///
    ///
    /// Step 1b) Using this custom control in a XAML file that exists in a different project.
    /// Add this XmlNamespace attribute to the root element of the markup file where it is 
    /// to be used:
    ///
    ///     xmlns:MyNamespace="clr-namespace:eChartsV5.Line;assembly=eChartsV5.Line"
    ///
    /// You will also need to add a project reference from the project where the XAML file lives
    /// to this project and Rebuild to avoid compilation errors:
    ///
    ///     Right click on the target project in the Solution Explorer and
    ///     "Add Reference"->"Projects"->[Browse to and select this project]
    ///
    ///
    /// Step 2)
    /// Go ahead and use your control in the XAML file.
    ///
    ///     <MyNamespace:GradientStackedAreaChart/>
    ///
    /// </summary>
    public class GradientStackedAreaChart : eChartsControl
    {
        #region Properties
        public static readonly DependencyProperty TitleData =
                DependencyProperty.Register("Title", typeof(string), typeof(GradientStackedAreaChart));
        public string Title
        {
            get => (string)GetValue(TitleData);
            set => SetValue(TitleData, value);
        }

        public static readonly DependencyProperty XAxisData =
            DependencyProperty.Register("XAxis", typeof(ObservableCollection<string>), typeof(GradientStackedAreaChart));
        public ObservableCollection<string> XAxis
        {
            get => (ObservableCollection<string>)GetValue(XAxisData);
            set => SetValue(XAxisData, value);
        }

        public static readonly DependencyProperty SeriesData =
            DependencyProperty.Register("Series", typeof(ObservableCollection<ISeries>), typeof(GradientStackedAreaChart));

        public ObservableCollection<ISeries> Series
        {
            get => (ObservableCollection<ISeries>)GetValue(SeriesData);
            set
            {
                SetValue(SeriesData, value);
            }
        }

        #endregion

        static GradientStackedAreaChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(GradientStackedAreaChart), new FrameworkPropertyMetadata(typeof(GradientStackedAreaChart)));
        }

        protected string GetSeries()
        {
            const string seriesTemplate = @"
            {
                name: '[name]',
                type: 'line',
                stack: '[total]',
                smooth: [smooth],
                lineStyle: [line_style],
                showSymbol: false,
                areaStyle: {
                    opacity: 0.8,
                    color: new echarts.graphic.LinearGradient([x0], [y0], [x1], [y1], [[color]])
                },
                emphasis: [emphasis],
                data: [data]
            }";

            const string colorTemplate = @"
            {
                offset: [offset],
                color: '[color]'
            }";

            var series = Series.Select(serie =>
            {
                var areaGradientStyle = serie.AreaStyle as IAreaGradientStyle;
                var colors = areaGradientStyle.GradientProps
                    .Select(gradientProp => colorTemplate
                        .Replace("[offset]", gradientProp.Offset.ToString())
                        .Replace("[color]", gradientProp.Color))
                    .ToArray();

                var colorString = string.Join(",", colors);

                return seriesTemplate
                    .Replace("[x0]", areaGradientStyle.X0.ToString())
                    .Replace("[x1]", areaGradientStyle.X1.ToString())
                    .Replace("[y0]", areaGradientStyle.Y0.ToString())
                    .Replace("[y1]", areaGradientStyle.Y1.ToString())
                    .Replace("[name]", serie.Name)
                    .Replace("[total]", serie.StackValue)
                    .Replace("[smooth]", serie.Smooth.ToString().ToLower())
                    .Replace("[line_style]", Serialize(serie.LineStyle).ToLower())
                    .Replace("[color]", colorString)
                    .Replace("[emphasis]", Serialize(serie.Emphasis).ToLower())
                    .Replace("[data]", Serialize(serie.Data));
            });

            return string.Join(",", series);
        }


        protected override string GetOption()
        {
            var legend = new ObservableCollection<string>(Series?.Select(x => x.Name) ?? new string[] { });
            var series = GetSeries();

            var option = $@"{{
                  color: ['#80FFA5', '#00DDFF', '#37A2FF', '#FF0087', '#FFBF00'],
                  title: {{
                    text: '{Title}'
                  }},
                  tooltip: {{
                    trigger: 'axis',
                    axisPointer: {{
                      type: 'cross',
                      label: {{
                        backgroundColor: '#6a7985'
                      }}
                    }}
                  }},
                  legend: {{
                    data: {Serialize(legend)}
                  }},
                  toolbox: {{
                    feature: {{
                      saveAsImage: {{}}
                    }}
                  }},
                  grid: {{
                    left: '3%',
                    right: '4%',
                    bottom: '3%',
                    containLabel: true
                  }},
                  xAxis: [
                    {{
                      type: 'category',
                      boundaryGap: false,
                      data: {Serialize(XAxis)}
                    }}
                  ],
                  yAxis: [
                    {{
                      type: 'value'
                    }}
                  ],
                  series: [{series}]
                }}";

            return option;
        }
    }
}
