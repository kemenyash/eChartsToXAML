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
                DependencyProperty.Register("Title", typeof(string), typeof(GradientStackedAreaChart), OptionMetadata());
        public string Title
        {
            get => (string)GetValue(TitleData);
            set => SetValue(TitleData, value);
        }

        public static readonly DependencyProperty XAxisData =
            DependencyProperty.Register("XAxis", typeof(ObservableCollection<string>), typeof(GradientStackedAreaChart), OptionMetadata());
        public ObservableCollection<string> XAxis
        {
            get => (ObservableCollection<string>)GetValue(XAxisData);
            set => SetValue(XAxisData, value);
        }

        public static readonly DependencyProperty SeriesData =
            DependencyProperty.Register("Series", typeof(ObservableCollection<ISeries>), typeof(GradientStackedAreaChart), OptionMetadata());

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

        protected string GetSeries() =>
            string.Join(",", GetSeriesOptions().Select(series => Serialize(series)));

        private IEnumerable<object> GetSeriesOptions()
        {
            return (Series ?? []).Select(series => new
            {
                name = series.Name,
                type = "line",
                stack = series.StackValue,
                smooth = series.Smooth,
                lineStyle = series.LineStyle,
                showSymbol = false,
                areaStyle = new
                {
                    opacity = 0.8,
                    color = series.AreaStyle is IAreaGradientStyle style ? new
                    {
                        type = "linear",
                        x = style.X0,
                        y = style.Y0,
                        x2 = style.X1,
                        y2 = style.Y1,
                        colorStops = style.GradientProps.Select(stop => new { offset = stop.Offset, color = stop.Color }),
                        global = false
                    } : null
                },
                emphasis = series.Emphasis,
                data = series.Data
            });
        }

        protected override string GetOption()
        {
            return Serialize(new
            {
                color = new[] { "#80FFA5", "#00DDFF", "#37A2FF", "#FF0087", "#FFBF00" },
                title = new { text = Title },
                tooltip = new
                {
                    trigger = "axis",
                    axisPointer = new { type = "cross", label = new { backgroundColor = "#6a7985" } }
                },
                legend = new { data = Series?.Select(series => series.Name) ?? [] },
                toolbox = new { feature = new { saveAsImage = new { } } },
                grid = new { left = "3%", right = "4%", bottom = "3%", outerBoundsMode = "same", outerBoundsContain = "axisLabel" },
                xAxis = new[] { new { type = "category", boundaryGap = false, data = XAxis } },
                yAxis = new[] { new { type = "value" } },
                series = GetSeriesOptions()
            });
        }
    }
}
