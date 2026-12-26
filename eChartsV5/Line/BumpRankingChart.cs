using eChartsV5.Interfaces;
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
    ///     <MyNamespace:BumpRankingChart/>
    ///
    /// </summary>
    public class BumpRankingChart : eChartsControl
    {

        #region Properties
        public static readonly DependencyProperty TitleData =
               DependencyProperty.Register("Title", typeof(string), typeof(BumpRankingChart), OptionMetadata());
        public string Title
        {
            get => (string)GetValue(TitleData);
            set => SetValue(TitleData, value);
        }

        public static readonly DependencyProperty BumpRankingsData =
               DependencyProperty.Register("BumpRankings", typeof(ObservableCollection<IBumpRanking>), typeof(BumpRankingChart), OptionMetadata());
        public ObservableCollection<IBumpRanking> BumpRankings
        {
            get => (ObservableCollection<IBumpRanking>)GetValue(BumpRankingsData);
            set => SetValue(BumpRankingsData, value);
        }

        #endregion

        static BumpRankingChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(BumpRankingChart), new FrameworkPropertyMetadata(typeof(BumpRankingChart)));

        }

        protected override string GetOption() => Serialize(ECharts.Core.ChartOptions.BumpRanking(Title, BumpRankings));
    }
}
