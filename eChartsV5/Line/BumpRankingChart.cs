using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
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

        protected override string GetOption()
        {
            var rankings = BumpRankings ?? [];
            return Serialize(new
            {
                title = new { text = Title },
                tooltip = new { trigger = "item" },
                grid = new { left = 30, right = 110, bottom = 30, outerBoundsMode = "same", outerBoundsContain = "axisLabel" },
                toolbox = new { feature = new { saveAsImage = new { } } },
                xAxis = new
                {
                    type = "category",
                    splitLine = new { show = true },
                    axisLabel = new { margin = 30, fontSize = 16 },
                    boundaryGap = false,
                    data = rankings.Select(ranking => ranking.Year).Distinct()
                },
                yAxis = new
                {
                    type = "value",
                    axisLabel = new { margin = 30, fontSize = 16, formatter = "#{value}" },
                    inverse = true,
                    interval = 1,
                    min = 1,
                    max = Math.Max(1, rankings.Count)
                },
                series = rankings.Select(ranking => new
                {
                    name = ranking.Name,
                    symbolSize = 20,
                    type = "line",
                    smooth = true,
                    emphasis = new { focus = "series" },
                    endLabel = new { show = true, formatter = "{a}", distance = 20 },
                    lineStyle = new { width = 4 },
                    data = ranking.Ranking
                })
            });
        }
    }
}
