using eChartsV5.Interfaces;
using System;
using ECharts.Wpf;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Tests.Models;

namespace Tests.ViewModels
{
    public class LineViewModel : ViewModelBase
    {
        public ObservableCollection<ChartValue> SampleValues { get; } =
            [new("Jan", 120), new("Feb", 150), new("Mar", 135), new("Apr", 180)];

        public EChartsChart MixedChart { get; } = new() { Key = "MixedLineBar" };

        #region Properties
        private ObservableCollection<ISeries> stackedLineChartSeries;
        public ObservableCollection<ISeries> StackedLineChartSeries
        {
            get => stackedLineChartSeries;
            set
            {
                stackedLineChartSeries = value;
                OnPropertyChanged(nameof(StackedLineChartSeries));
            }
        }

        private ObservableCollection<int> smoothedLineChartSeries;
        public ObservableCollection<int> SmoothedLineChartSeries
        {
            get => smoothedLineChartSeries;
            set
            {
                smoothedLineChartSeries = value;
                OnPropertyChanged(nameof(SmoothedLineChartSeries));
            }
        }

        private ObservableCollection<int> basicLineChartSeries;
        public ObservableCollection<int> BasicLineChartSeries
        {
            get => basicLineChartSeries;
            set
            {
                basicLineChartSeries = value;
                OnPropertyChanged(nameof(BasicLineChartSeries));
            }
        }

        private ObservableCollection<string> week;
        public ObservableCollection<string> Week
        {
            get => week;
            set
            {
                week = value;
                OnPropertyChanged(nameof(Week));
            }
        }

        private ObservableCollection<int> basicAreaChartSeries;
        public ObservableCollection<int> BasicAreaChartSeries
        {
            get => basicAreaChartSeries;
            set
            {
                basicAreaChartSeries = value;
                OnPropertyChanged(nameof(BasicAreaChartSeries));
            }
        }

        private ObservableCollection<ISeries> stackedAreaChartSeries;
        public ObservableCollection <ISeries> StackedAreaChartSeries
        {
            get => stackedAreaChartSeries;
            set
            {
                stackedAreaChartSeries = value;
                OnPropertyChanged(nameof(StackedAreaChartSeries));
            }
        }

        private ObservableCollection<ISeries> gradientStackedAreaChartSeeries;
        public ObservableCollection<ISeries> GradientStackedAreaChartSeries
        {
            get => gradientStackedAreaChartSeeries;
            set
            {
                gradientStackedAreaChartSeeries = value;
                OnPropertyChanged(nameof(GradientStackedAreaChartSeries));
            }
        }

        private ObservableCollection<IBumpRanking> bumpRankings;
        public ObservableCollection<IBumpRanking> BumpRankings
        {
            get => bumpRankings;
            set
            {
                bumpRankings = value;
                OnPropertyChanged(nameof(BumpRankings));
            }
        }

        private ObservableCollection<ISeries> temperatureChartSeries;
        public ObservableCollection<ISeries> TemperatureChartSeries
        {
            get => temperatureChartSeries;
            set
            {
                temperatureChartSeries = value;
                OnPropertyChanged(nameof(TemperatureChartSeries));
            }
        }

        private IAxis temperatureChartXAxis;
        public IAxis TemperatureChartXAxis
        {
            get => temperatureChartXAxis;
            set
            {
                temperatureChartXAxis = value;
                OnPropertyChanged(nameof(TemperatureChartXAxis));
            }
        }

        private IAxis temperatureChartYAxis;
        public IAxis TemperatureChartYAxis
        {
            get => temperatureChartYAxis;
            set
            {
                temperatureChartYAxis = value;
                OnPropertyChanged(nameof(TemperatureChartYAxis));
            }
        }

        #endregion

        public LineViewModel()
        {
            Initialiozation();
            MixedChart.SetOptions(new
            {
                title = new { text = "Orders and conversion rate" },
                tooltip = new { trigger = "axis" },
                legend = new { },
                xAxis = new { type = "category", data = new[] { "Jan", "Feb", "Mar", "Apr" } },
                yAxis = new[]
                {
                    new { type = "value", name = "Orders" },
                    new { type = "value", name = "Conversion (%)" }
                },
                series = new[]
                {
                    new { name = "Orders", type = "bar", yAxisIndex = 0, data = new[] { 120, 150, 135, 180 } },
                    new { name = "Conversion", type = "line", yAxisIndex = 1, data = new[] { 3, 4, 4, 5 } }
                }
            });
        }

        private void Initialiozation()
        {
            Week = new ObservableCollection<string>(new string[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" });
            StackedLineChartSeries = new ObservableCollection<ISeries>
            {
                new Series
                {
                    Name = "Email",
                    Type = "line",
                    StackValue = "Total",
                    Data = new int[]{ 120, 132, 101, 134, 90, 230, 210 }
                },
                new Series
                {
                    Name = "Union Ads",
                    Type = "line",
                    StackValue = "Total",
                    Data = new int[]{ 20, 182, 191, 234, 290, 330, 310 }
                },
                new Series
                {
                    Name = "Video Ads",
                    Type = "line",
                    StackValue = "Total",
                    Data = new int[]{ 150, 232, 201, 154, 190, 330, 410 }
                },
                new Series
                {
                    Name = "Direct",
                    Type = "line",
                    StackValue = "Total",
                    Data = new int[]{ 320, 332, 301, 334, 390, 330, 320 }
                },
                new Series
                {
                    Name = "Search engine",
                    Type = "line",
                    StackValue = "Total",
                    Data = new int[]{ 820, 932, 901, 934, 1290, 1330, 1320 }
                },
            };
            BasicLineChartSeries = new ObservableCollection<int>(new int[] { 150, 230, 224, 218, 135, 147, 260 });
            SmoothedLineChartSeries = new ObservableCollection<int>(new int[] { 820, 932, 901, 934, 1290, 1330, 1320 });
            BasicAreaChartSeries = new ObservableCollection<int>(new int[] { 820, 932, 901, 934, 1290, 1330, 1320 });


            StackedAreaChartSeries = new ObservableCollection<ISeries>
            {
                new Series
                {
                    Name = "Email",
                    Type = "line",
                    StackValue = "Total",
                    AreaStyle = new object(),
                    Data = new int[]{ 120, 132, 101, 134, 90, 230, 210 },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    }
                },
                new Series
                {
                    Name = "Union Ads",
                    Type = "line",
                    AreaStyle = new object(),
                    StackValue = "Total",
                    Data = new int[]{ 20, 182, 191, 234, 290, 330, 310 }
                },
                new Series
                {
                    Name = "Video Ads",
                    Type = "line",
                    AreaStyle = new object(),
                    StackValue = "Total",
                    Data = new int[]{ 150, 232, 201, 154, 190, 330, 410 },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    }
                },
                new Series
                {
                    Name = "Direct",
                    Type = "line",
                    AreaStyle = new object(),
                    StackValue = "Total",
                    Data = new int[]{ 320, 332, 301, 334, 390, 330, 320 },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    }
                },
                new Series
                {
                    Name = "Search engine",
                    Type = "line",
                    StackValue = "Total",
                    AreaStyle = new object(),
                    
                    Data = new int[]{ 820, 932, 901, 934, 1290, 1330, 1320 },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    },
                    Label = new Label
                    {
                        Position = "top",
                        Show = true
                    }
                    
                },
            };
            GradientStackedAreaChartSeries = new ObservableCollection<ISeries>
            {
                new Series
                {
                    Name = "Line 1",
                    Type = "line",
                    StackValue = "Total",
                    Smooth = true,
                    LineStyle = new Properties
                    {
                        Width = 0
                    },

                    AreaStyle = new AreaGradientStyle
                    {
                        Opacity = 0.8,
                        X0 = 0,
                        Y0 = 0,
                        X1 = 0,
                        Y1 = 1,
                        GradientProps = new Properties[]
                        {
                            new Properties
                            {
                                Offset = 0,
                                Color = "rgb(128, 255, 165)"
                            },

                            new Properties
                            {
                                Offset = 1,
                                Color = "rgb(1, 191, 236)"
                            }
                        }
                    },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    },
                    Data = new int[]{ 140, 232, 101, 264, 90, 340, 250 }
                },

                new Series
                {
                    Name = "Line 2",
                    Type = "line",
                    StackValue = "Total",
                    Smooth = true,
                    LineStyle = new Properties
                    {
                        Width = 0
                    },

                    AreaStyle = new AreaGradientStyle
                    {
                        Opacity = 0.8,
                        X0 = 0,
                        Y0 = 0,
                        X1 = 0,
                        Y1 = 1,
                        GradientProps = new Properties[]
                        {
                            new Properties
                            {
                                Offset = 0,
                                Color = "rgb(0, 221, 255)"
                            },

                            new Properties
                            {
                                Offset = 1,
                                Color = "rgb(77, 119, 255)"
                            }
                        }
                    },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    },
                    Data = new int[]{ 120, 282, 111, 234, 220, 340, 310 }
                },

                new Series
                {
                    Name = "Line 3",
                    Type = "line",
                    StackValue = "Total",
                    Smooth = true,
                    LineStyle = new Properties
                    {
                        Width = 0
                    },

                    AreaStyle = new AreaGradientStyle
                    {
                        Opacity = 0.8,
                        X0 = 0,
                        Y0 = 0,
                        X1 = 0,
                        Y1 = 1,
                        GradientProps = new Properties[]
                        {
                            new Properties
                            {
                                Offset = 0,
                                Color = "rgb(55, 162, 255)"
                            },

                            new Properties
                            {
                                Offset = 1,
                                Color = "rgb(116, 21, 219)"
                            }
                        }
                    },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    },
                    Data = new int[]{ 320, 132, 201, 334, 190, 130, 220 }
                },

                new Series
                {
                    Name = "Line 3",
                    Type = "line",
                    StackValue = "Total",
                    Smooth = true,
                    LineStyle = new Properties
                    {
                        Width = 0
                    },
                    AreaStyle = new AreaGradientStyle
                    {
                        Opacity = 0.8,
                        X0 = 0,
                        Y0 = 0,
                        X1 = 0,
                        Y1 = 1,
                        GradientProps = new Properties[]
                        {
                            new Properties
                            {
                                Offset = 0,
                                Color = "rgb(255, 0, 135)"
                            },

                            new Properties
                            {
                                Offset = 1,
                                Color = "rgb(135, 0, 157)"
                            }
                        }
                    },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    },
                    Data = new int[]{ 220, 402, 231, 134, 190, 230, 120 }
                },

                new Series
                {
                    Name = "Line 4",
                    Type = "line",
                    StackValue = "Total",
                    Smooth = true,
                    LineStyle = new Properties
                    {
                        Width = 0
                    },

                    AreaStyle = new AreaGradientStyle
                    {
                        Opacity = 0.8,
                        X0 = 0,
                        Y0 = 0,
                        X1 = 0,
                        Y1 = 1,
                        GradientProps = new Properties[]
                        {
                            new Properties
                            {
                                Offset = 0,
                                Color = "rgb(255, 191, 0)"
                            },

                            new Properties
                            {
                                Offset = 1,
                                Color = "rgb(224, 62, 76)"
                            }
                        }
                    },
                    Emphasis = new Emphasis
                    {
                        Focus = "series"
                    },
                    Data = new int[]{ 220, 302, 181, 234, 210, 290, 150 }
                }
            };

            BumpRankings = new ObservableCollection<IBumpRanking>()
            {
                new BumpRanking
                {
                    Name = "Orange",
                    Year = 2001,
                    Ranking = new int[] { 1, 2, 3, 4, 5, 6 }
                },


                new BumpRanking
                {
                    Name = "Tomato",
                    Year = 2002,
                    Ranking = new int[] { 2, 3, 1, 5, 4, 6 }
                },

                new BumpRanking
                {
                    Name = "Apple",
                    Year = 2003,
                    Ranking = new int[] { 3, 1, 2, 6, 5, 4 }
                },


                new BumpRanking
                {
                    Name = "Sakana",
                    Year = 2004,
                    Ranking = new int[] { 4, 5, 6, 1, 2, 3 }
                },

                new BumpRanking
                {
                    Name = "Banana",
                    Year = 2005,
                    Ranking = new int[] { 5, 4, 6, 3, 1, 2 }
                },

                new BumpRanking
                {
                    Name = "Iwashi",
                    Year = 2006,
                    Ranking = new int[] { 6, 1, 5, 2, 4, 3 }
                },

                new BumpRanking
                {
                    Name = "Snappy Fish",
                    Year = 2004,
                    Ranking = new int[] { 2, 5, 1, 3, 6, 4 }
                },

                new BumpRanking
                {
                    Name = "Lemon",
                    Year = 2003,
                    Ranking = new int[] { 3, 6, 4, 2, 1, 5 }
                },

                new BumpRanking
                {
                    Name = "Pasta",
                    Year = 2001,
                    Ranking = new int[] { 4, 2, 5, 6, 3, 1 }
                },
            };

            TemperatureChartXAxis = new Axis
            {
                Type = "category",
                BoundaryGap = false,
                Data = Week.ToArray(),
            };

            TemperatureChartYAxis = new Axis
            {
                Type = "value",
                AxisLabel = new Properties
                {
                    Formatter = "{value} °C"
                }
            };

            TemperatureChartSeries = new ObservableCollection<ISeries>()
            {
                new Series
                {
                    Name = "Highest",
                    Type = "line",
                    Data =  new int[]{ 10, 11, 13, 11, 12, 12, 9 },
                    MarkPoint = new Properties
                    {
                        Data = (IProperties[])
                        [
                            new Properties
                            {
                                Type = "max",
                                Name = "Max"
                            },

                            new Properties
                            {
                                Type = "min",
                                Name = "Min"
                            }
                        ]
                    },
                    MarkLine = new Properties
                    {
                        Data = (IProperties[])
                        [
                            new Properties
                            {
                                Type = "average",
                                Name = "Avg"
                            }
                        ]
                    }
                },

                new Series
                {
                    Name = "Lowest",
                    Type = "line",
                    Data =  new int[]{ 10, 11, 13, 11, 12, 12, 9 },
                    MarkPoint = new Properties
                    {
                        Data = (IProperties[])
                        [
                            new Properties
                            {
                                Type = "min",
                                Name = "Min"
                            },
                        ]
                    },
                    MarkLine = new Properties
                    {
                        Data = (IProperties[])
                        [
                            new Properties
                            {
                                Type = "average",
                                Name = "Avg"
                            }
                        ]
                    }
                },
            };
        }
    }
}
