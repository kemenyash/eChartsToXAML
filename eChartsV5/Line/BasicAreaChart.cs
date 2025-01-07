using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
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
    ///     <MyNamespace:BasicAreaChart/>
    ///
    /// </summary>
    public class BasicAreaChart : eChartsControl
    {

        #region Properties

        public static readonly DependencyProperty XAxisData =
            DependencyProperty.Register("XAxis", typeof(string[]), typeof(BasicAreaChart));
        public string[] XAxis
        {
            get => (string[])GetValue(XAxisData);
            set => SetValue(XAxisData, value);
        }

        public static readonly DependencyProperty SeriesData =
            DependencyProperty.Register("Series", typeof(int[]), typeof(BasicAreaChart));

        public int[] Series
        {
            get => (int[])GetValue(SeriesData);
            set => SetValue(SeriesData, value);
        }

        public static readonly DependencyProperty BoundaryGapData =
            DependencyProperty.Register("BoundaryGap", typeof(bool), typeof(BasicAreaChart));
        public bool BoundaryGap
        {
            get => (bool)GetValue(BoundaryGapData);
            set => SetValue(BoundaryGapData, value);
        }

        #endregion
        static BasicAreaChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(BasicAreaChart), new FrameworkPropertyMetadata(typeof(BasicAreaChart)));
        }

        protected override void Initialization()
        {
            XAxis = new string[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            Series = new int[] { 820, 932, 901, 934, 1290, 1330, 1320 };
        }

        protected override string GetOption()
        {
            return @$"{{
                      xAxis: {{
                        type: 'category',
                        boundaryGap: {BoundaryGap.ToString().ToLower()},
                        data: {JsonSerializer.Serialize(XAxis)}
                      }},
                      yAxis: {{
                        type: 'value'
                      }},
                      series: [
                        {{
                          data: {JsonSerializer.Serialize(Series)},
                          type: 'line',
                          areaStyle: {{}}
                        }}
                      ]
                    }}";
        }
    }
}
