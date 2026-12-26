using ECharts.Core.Interfaces;
using ECharts.Core;
using ECharts.Wpf;
using System.Collections.ObjectModel;
using System.Windows.Media;
using Tests.Models;

namespace Tests.ViewModels
{
    public class LineViewModel : ViewModelBase
    {
        private Brush? chartBackground;
        public Brush? ChartBackground
        {
            get => chartBackground;
            set
            {
                chartBackground = value;
                OnPropertyChanged(nameof(ChartBackground));
            }
        }

        public ObservableCollection<ChartValue> SampleValues { get; private set; } =
            [new("Jan", 120), new("Feb", 150), new("Mar", 135), new("Apr", 180)];

        public GalleryDataset GenerateDataset(DatasetProfile profile, Random? random = null)
        {
            random ??= Random.Shared;
            int count = Week.Count;

            int NextValue(int baseline, int index)
            {
                int variation = Math.Max(1, baseline * profile.VariationPercent / 100);
                int trend = baseline * profile.TrendPercent * index / Math.Max(1, count - 1) / 100;
                return Math.Max(1, baseline + trend + random.Next(-variation, variation + 1));
            }

            int[] Points(int baseline) => Enumerable.Range(0, count)
                .Select(index => NextValue(baseline, index)).ToArray();

            int[][] Series(int seriesCount, int baseline) =>
                Enumerable.Range(0, seriesCount).Select(index => Points(baseline * (index + 1))).ToArray();

            var lows = Points(6);
            var highs = lows.Select(value => value + random.Next(3, 9)).ToArray();
            var orders = SampleValues.Select((item, index) => item with { Value = NextValue(140 + index * 12, index) }).ToArray();
            var ranksByYear = BumpRankings.Select(item => item.Year).Distinct().Select(_ =>
            {
                var ranks = Enumerable.Range(1, BumpRankings.Count).ToArray();
                random.Shuffle(ranks);
                return ranks;
            }).ToArray();

            return new GalleryDataset(
                Week.ToArray(), Points(190), Points(1050), Points(900),
                Series(StackedLineChartSeries.Count, 130), Series(StackedAreaChartSeries.Count, 150),
                Series(GradientStackedAreaChartSeries.Count, 110), highs, lows,
                BumpRankings.Select((item, index) => (IBumpRanking)new BumpRanking
                {
                    Name = item.Name,
                    Year = item.Year,
                    Ranking = ranksByYear.Select(ranks => ranks[index]).ToArray()
                }).ToArray(),
                orders, orders.Select((_, index) => NextValue(5, index)).ToArray());
        }

        public void ApplyDataset(GalleryDataset dataset)
        {
            ArgumentNullException.ThrowIfNull(dataset);
            int count = dataset.Categories.Count;
            if (dataset.Line.Count != count || dataset.SmoothLine.Count != count || dataset.Area.Count != count ||
                dataset.Highs.Count != count || dataset.Lows.Count != count || dataset.Orders.Count != dataset.Conversion.Count ||
                !Matches(dataset.StackedLines, StackedLineChartSeries.Count, count) ||
                !Matches(dataset.StackedAreas, StackedAreaChartSeries.Count, count) ||
                !Matches(dataset.GradientAreas, GradientStackedAreaChartSeries.Count, count))
                throw new ArgumentException("Dataset dimensions must match the gallery's chart series and categories.", nameof(dataset));

            if (!Week.SequenceEqual(dataset.Categories))
                Week = new ObservableCollection<string>(dataset.Categories);
            BasicLineChartSeries = new ObservableCollection<int>(dataset.Line);
            SmoothedLineChartSeries = new ObservableCollection<int>(dataset.SmoothLine);
            BasicAreaChartSeries = new ObservableCollection<int>(dataset.Area);
            StackedLineChartSeries = WithValues(StackedLineChartSeries, dataset.StackedLines);
            StackedAreaChartSeries = WithValues(StackedAreaChartSeries, dataset.StackedAreas);
            GradientStackedAreaChartSeries = WithValues(GradientStackedAreaChartSeries, dataset.GradientAreas);
            if (TemperatureChartXAxis.Data is not IEnumerable<string> temperatureCategories ||
                !temperatureCategories.SequenceEqual(dataset.Categories))
                TemperatureChartXAxis = new Axis { Type = "category", BoundaryGap = false, Data = Week.ToArray() };
            TemperatureChartSeries = WithValues(TemperatureChartSeries, [dataset.Highs.ToArray(), dataset.Lows.ToArray()]);
            BumpRankings = new ObservableCollection<IBumpRanking>(dataset.Rankings);
            SampleValues = new ObservableCollection<ChartValue>(dataset.Orders);
            OnPropertyChanged(nameof(SampleValues));
            MixedChart.SetOptions(CreateMixedOptions(dataset.Orders, dataset.Conversion));
            RefreshGalleryCharts();
        }

        private static bool Matches(IReadOnlyList<int[]> values, int seriesCount, int categories) =>
            values.Count == seriesCount && values.All(series => series.Length == categories);

        private static ObservableCollection<ISeries> WithValues(IReadOnlyList<ISeries> series, IReadOnlyList<int[]> values)
        {
            for (int index = 0; index < series.Count; index++)
                series[index].Data = values[index].ToArray();

            return new ObservableCollection<ISeries>(series);
        }

        public EChartsChart MixedChart { get; }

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

        /// <summary>Chart models shared by the standalone controls and dashboard.</summary>
        public Dictionary<string, EChartsChart> GalleryCharts { get; } = new(StringComparer.Ordinal);

        /// <summary>Applies the current demo data to the charts built from ECharts options.</summary>
        internal void RefreshGalleryCharts()
        {
            void Apply(string key, object options)
            {
                if (!GalleryCharts.TryGetValue(key, out var chart))
                    GalleryCharts.Add(key, chart = new EChartsChart { Key = key });
                chart.Options = System.Text.Json.JsonSerializer.SerializeToElement(options, ChartDefinition.SerializerOptions);
            }

            Apply("BasicLineChart", ChartOptions.Line(Week, BasicLineChartSeries));
            Apply("SmoothedLineChart", ChartOptions.SmoothLine(Week, SmoothedLineChartSeries));
            Apply("BasicAreaChart", ChartOptions.Area(Week, BasicAreaChartSeries, false));
            Apply("StackedLineChart", ChartOptions.StackedLine("Stacked Line Chart", Week, StackedLineChartSeries));
            Apply("StackedAreaChart", ChartOptions.StackedArea("Stacked Area Chart", Week, StackedAreaChartSeries));
            Apply("GradientStackedAreaChart", ChartOptions.GradientArea("Gradient Stacked Area Chart", Week, GradientStackedAreaChartSeries));
            Apply("BumpRankingChart", ChartOptions.BumpRanking("Bump Chart (Ranking)", BumpRankings));
            Apply("TemperatureChangeChart", ChartOptions.Temperature("Temperature Change", TemperatureChartXAxis,
                TemperatureChartYAxis, TemperatureChartSeries));
        }

        public LineViewModel()
        {
            Initialiozation();
            MixedChart = new EChartsChart(ChartDefinition.FromOptions(
                CreateMixedOptions(SampleValues, [3, 4, 4, 5]), key: "MixedLineBar"));
        }

        private static object CreateMixedOptions(IReadOnlyList<ChartValue> orders, IReadOnlyList<int> conversion) => new
        {
            title = new { text = "Orders and conversion rate" },
            tooltip = new { trigger = "axis" },
            legend = new { },
            xAxis = new { type = "category", data = orders.Select(order => order.Name) },
            yAxis = new[]
            {
                new { type = "value", name = "Orders" },
                new { type = "value", name = "Conversion (%)" }
            },
            series = new object[]
            {
                new { name = "Orders", type = "bar", yAxisIndex = 0, data = orders.Select(order => order.Value) },
                new { name = "Conversion", type = "line", yAxisIndex = 1, data = conversion }
            }
        };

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
            RefreshGalleryCharts();
        }
    }
}
