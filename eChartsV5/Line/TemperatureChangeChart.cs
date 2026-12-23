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
    ///     <MyNamespace:TemperatureChangeChart/>
    ///
    /// </summary>
    public class TemperatureChangeChart : eChartsControl
    {
        #region Properties
        public static readonly DependencyProperty TitleData =
                DependencyProperty.Register("Title", typeof(string), typeof(TemperatureChangeChart), OptionMetadata());
        public string Title
        {
            get => (string)GetValue(TitleData);
            set => SetValue(TitleData, value);
        }

        public static readonly DependencyProperty XAxisData =
                DependencyProperty.Register("XAxis", typeof(IAxis), typeof(TemperatureChangeChart), OptionMetadata());
        public IAxis XAxis
        {
            get => (IAxis)GetValue(XAxisData);
            set => SetValue(XAxisData, value);
        }

        public static readonly DependencyProperty YAxisData =
                DependencyProperty.Register("YAxis", typeof(IAxis), typeof(TemperatureChangeChart), OptionMetadata());
        public IAxis YAxis
        {
            get => (IAxis)GetValue(YAxisData);
            set => SetValue(YAxisData, value);
        }

        public static readonly DependencyProperty SeriesData =
            DependencyProperty.Register("Series", typeof(ObservableCollection<ISeries>), typeof(TemperatureChangeChart), OptionMetadata());

        public ObservableCollection<ISeries> Series
        {
            get => (ObservableCollection<ISeries>)GetValue(SeriesData);
            set
            {
                SetValue(SeriesData, value);
            }
        }

        #endregion

        static TemperatureChangeChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TemperatureChangeChart), new FrameworkPropertyMetadata(typeof(TemperatureChangeChart)));
        }

        protected override string GetOption()
        {
            return Serialize(new
            {
                title = new { text = Title },
                tooltip = new { trigger = "axis" },
                legend = new { },
                toolbox = new
                {
                    show = true,
                    feature = new
                    {
                        dataZoom = new { yAxisIndex = "none" },
                        dataView = new { readOnly = false },
                        magicType = new { type = new[] { "line", "bar" } },
                        restore = new { },
                        saveAsImage = new { }
                    }
                },
                xAxis = AxisOption(XAxis),
                yAxis = AxisOption(YAxis),
                series = Series ?? []
            });
        }

        private static object? AxisOption(IAxis? axis) => axis is null ? null : new
        {
            type = axis.Type,
            splitLine = axis.SplitLine,
            axisLabel = axis.AxisLabel,
            boundaryGap = axis.BoundaryGap,
            data = axis.Data,
            inverse = axis.Inverse,
            interval = axis.Interval == 0 ? (int?)null : axis.Interval,
            min = axis.Min == 0 && axis.Max == 0 ? (int?)null : axis.Min,
            max = axis.Min == 0 && axis.Max == 0 ? (int?)null : axis.Max
        };
    }
}
