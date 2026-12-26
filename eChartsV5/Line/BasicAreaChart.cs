using System.Collections.ObjectModel;
using System.Windows;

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
            DependencyProperty.Register("XAxis", typeof(ObservableCollection<string>), typeof(BasicAreaChart), OptionMetadata());
        public ObservableCollection<string> XAxis
        {
            get => (ObservableCollection<string>)GetValue(XAxisData);
            set => SetValue(XAxisData, value);
        }

        public static readonly DependencyProperty SeriesData =
            DependencyProperty.Register("Series", typeof(ObservableCollection<int>), typeof(BasicAreaChart), OptionMetadata());

        public ObservableCollection<int> Series
        {
            get => (ObservableCollection<int>)GetValue(SeriesData);
            set
            {
                SetValue(SeriesData, value);
            }
        }

        public static readonly DependencyProperty BoundaryGapData =
            DependencyProperty.Register("BoundaryGap", typeof(bool), typeof(BasicAreaChart), OptionMetadata());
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

        protected override string GetOption() => Serialize(ECharts.Core.ChartOptions.Area(XAxis, Series, BoundaryGap));
    }
}
