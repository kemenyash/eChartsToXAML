using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    ///     <MyNamespace:StackedLineChart/>
    ///
    /// </summary>
    public class StackedLineChart : eChartsControl
    {

        #region Properties

        public static readonly DependencyProperty XAxisData =
            DependencyProperty.Register("XAxis", typeof(ObservableCollection<string>), typeof(StackedLineChart));
        public ObservableCollection<string> XAxis
        {
            get => (ObservableCollection<string>)GetValue(XAxisData);
            set => SetValue(XAxisData, value);
        }

        
        public static readonly DependencyProperty BoundaryGapData =
            DependencyProperty.Register("BoundaryGap", typeof(bool), typeof(StackedLineChart));
        public bool BoundaryGap
        {
            get => (bool)GetValue(BoundaryGapData);
            set => SetValue(BoundaryGapData, value);
        }

        public static readonly DependencyProperty TitleData =
                DependencyProperty.Register("Title", typeof(string), typeof(StackedLineChart));
        public string Title
        {
            get => (string)GetValue(TitleData);
            set => SetValue(TitleData, value);
        }

        public static readonly DependencyProperty SeriesData =
            DependencyProperty.Register("Series", typeof(ObservableCollection<ISeries>), typeof(StackedLineChart));

        public ObservableCollection<ISeries> Series
        {
            get => (ObservableCollection<ISeries>)GetValue(SeriesData);
            set
            {
                SetValue(SeriesData, value);
                Legend = new ObservableCollection<string>(Series.Select(x => x.Name));
            }
        }

        public ObservableCollection<string> Legend { get; set; }

        #endregion
        static StackedLineChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(StackedLineChart), new FrameworkPropertyMetadata(typeof(StackedLineChart)));
        }

        protected override string GetOption()
        {
          return @$"{{
                  title: {{
                    text: '{Title}'
                  }},
                  tooltip: {{
                    trigger: 'axis'
                  }},
                  legend: {{
                    data: {JsonSerializer.Serialize(Legend)}
                  }},
                  grid: {{
                    left: '3%',
                    right: '4%',
                    bottom: '3%',
                    containLabel: true
                  }},
                  toolbox: {{
                    feature: {{
                      saveAsImage: {{}}
                    }}
                  }},
                  xAxis: {{
                    type: 'category',
                    boundaryGap: false,
                    data: {JsonSerializer.Serialize(XAxis)}
                  }},
                  yAxis: {{
                    type: 'value'
                  }},
                  series: {JsonSerializer.Serialize(Series)}
                }}";
        }

    }
}
