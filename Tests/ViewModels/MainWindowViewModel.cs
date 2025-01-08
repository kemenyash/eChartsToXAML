using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;
using Tests.Models;
using Tests.Views;

namespace Tests.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        #region Fields
        private Dictionary<ChartsType, UserControl> charts;
        #endregion

        #region Properties

        private ObservableCollection<ChartsType> chartItems;
        public ObservableCollection<ChartsType> ChartItems
        {
            get => chartItems;
            set
            {
                chartItems = value;
                OnPropertyChanged(nameof(ChartItems));
            }
        }

        private ChartsType selectedChartType;
        public ChartsType SelectedChartType
        {
            get => selectedChartType;
            set
            {
                selectedChartType = value;
                SelectCharts();
                OnPropertyChanged(nameof(SelectedChartType));
            }
        }

        private UserControl currentCharts;
        public UserControl CurrentCharts
        {
            get => currentCharts;
            set
            {
                currentCharts = value;
                OnPropertyChanged(nameof(CurrentCharts));
            }
        }
        #endregion


        public MainWindowViewModel() => Initialization();

        private void Initialization()
        {
            charts = new Dictionary<ChartsType, UserControl>();
            charts.Add(ChartsType.Line, new Line());
;
            SelectedChartType = charts.FirstOrDefault().Key;
            ChartItems = new ObservableCollection<ChartsType>(charts.Keys);

        }

        private void SelectCharts()
        {
            if (charts.TryGetValue(SelectedChartType, out var currentCharts))
            {
                CurrentCharts = currentCharts;
            }
        }

    }
}
