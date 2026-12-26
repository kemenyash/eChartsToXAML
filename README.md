# ECharts for WPF

Add [Apache ECharts](https://echarts.apache.org/en/index.html) 6.1.0 to a .NET 11 WPF app. Start with a single chart bound to your view model, or put several charts together in a dashboard that shares one WebView2.

![WPF dashboard showing a gradient stacked area chart with its legend below the axis labels](assets/dashboard.jpg)

*Gradient areas in the 12-chart gallery, hosted in a shared WebView2.*

## Built for live WPF charts

- **Update through binding.** Bind typed line, bar, pie and donut controls to an observable collection, or supply an ECharts options model for custom charts.
- **Inspect large datasets.** Line and bar controls support LTTB and MinMax sampling, and can resample the source as the user zooms. Bar charts can also opt into ECharts large rendering.
- **Share one browser across charts.** The dashboard supports optional virtualization and restores zoom when a chart returns to view.
- **Keep existing XAML.** The WPF package includes the legacy adapter assembly. Use the separate Core package for chart definitions and sampling outside WPF.

## Get started

The preview targets **.NET 11 for Windows** and requires the **Microsoft Edge WebView2 Runtime**. The packages are available from a local feed built from this repository. See the [package setup guide](NUGET.md) for build and install commands.

In your WPF project, reference the package from that feed.

```xml
<PackageReference Include="ECharts.Wpf" Version="0.1.0-preview.4" />
```

Add a chart to a window whose data context exposes an `ObservableCollection<ChartValue>` named `Readings`. Replacing an entry in that collection updates the chart.

```xml
<charts:LineChart xmlns:charts="clr-namespace:ECharts.Wpf;assembly=ECharts.Wpf"
                  ItemsSource="{Binding Readings}"
                  Sampling="Lttb"
                  DynamicSampling="True"
                  Height="320" />
```

To show several charts together, bind the dashboard to a collection of `EChartsChart` models.

```xml
<charts:EChartsDashboard xmlns:charts="clr-namespace:ECharts.Wpf;assembly=ECharts.Wpf"
                          ItemsSource="{Binding DashboardCharts}"
                          IsVirtualizing="True"
                          Height="640" />
```

The [package guide](NUGET.md) also shows bar, pie, donut and legacy XAML usage.

## Try the demo

```powershell
dotnet run --project Tests -c Release
```

In the preview gallery, choose **Dashboard** to browse all 12 examples in one WebView2. Switch to **Individual controls** to host the selected example on its own and try the chart background binding.

**All 12 charts with Live updates**

https://github.com/user-attachments/assets/9e266ed8-3cb5-420c-bf1f-3bff81fbe323

### Update two series together

Select **Line + bar** and press **Start**. Orders and conversion rate update once a second through WPF bindings and use separate vertical axes. Choose another dataset to see a different update pattern.

![Standalone line and bar chart with live updates running in the WPF gallery](assets/live-line-bar.jpg)

## Preview architecture

| Project or folder | Responsibility |
|---|---|
| ECharts.Core | Host-independent chart definitions, option builders, legacy contracts and sampling algorithms |
| ECharts.Wpf/Charts | Public WPF controls, dependency properties and chart models |
| ECharts.Wpf/Binding | Collection snapshots and incremental edits |
| ECharts.Wpf/Rendering | Option comparison and WebView2 hosting, rendering schedule and browser document |
| eChartsV5 | Compatibility assembly for existing XAML namespaces and types |
| Tests | WPF gallery and benchmark worker |
| ECharts.Benchmarks | .NET CLI that runs and verifies the benchmark scenarios |

The WPF layer depends on Core. The adapter assembly depends on the current libraries and is included in the WPF package for old XAML. Core can be referenced independently. The gallery and benchmark runner stay outside the packages.

The `eChartsV5` name comes from the original assembly. It preserves existing XAML references. Those controls render through the same Apache ECharts 6.1.0 bundle in `ECharts.Wpf`.

The preview packages use the Apache-2.0 license.
