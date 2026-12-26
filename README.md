# ECharts for WPF

Bind live data to Apache ECharts 6.1.0 in .NET 11 WPF. Embed a standalone chart or display a collection of charts in a dashboard that shares one WebView2.

![WPF dashboard showing a gradient stacked area chart with its legend below the axis labels](assets/dashboard.jpg)

*Gradient areas in the 12-chart gallery, hosted in a shared WebView2.*

## Built for live WPF charts

- **Update through binding.** Bind typed line, bar, pie and donut controls to an observable collection, or supply an ECharts options model for custom charts.
- **Inspect large datasets.** Line and bar controls support LTTB and MinMax sampling, and can resample the source as the user zooms. Bar charts can also opt into ECharts large rendering.
- **Share one browser across charts.** The dashboard supports optional virtualization and restores zoom when a chart returns to view.
- **Keep existing XAML.** The WPF package includes the legacy adapter assembly. Use the separate Core package for chart definitions and sampling outside WPF.

## Get started

The preview shown here targets **.NET 11 for Windows** and requires the **Microsoft Edge WebView2 Runtime**. The video shows the development build. Its NuGet packages and the latest gallery code have yet to be published.

## Try the demo

```powershell
dotnet run --project Tests -c Release
```

In the preview gallery, choose **Dashboard** to browse all 12 examples in one WebView2. Switch to **Individual controls** to host the selected example on its own and try the chart background binding.

**All 12 charts with Live updates** · 41 seconds at 30 fps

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

The preview packages use the Apache-2.0 license.
