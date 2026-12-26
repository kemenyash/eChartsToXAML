# ECharts.Wpf

Display [Apache ECharts](https://echarts.apache.org/en/index.html) 6.1.0 charts in a .NET 11 WPF application. The package bundles the ECharts script for offline use and requires the Microsoft Edge WebView2 Runtime on the client machine.

Add the local feed to a Windows WPF project targeting .NET 11, then add this reference. NuGet also resolves `ECharts.Core` and `Microsoft.Web.WebView2`.

```xml
<PackageReference Include="ECharts.Wpf" Version="0.1.0-preview.4" />
```

## Quick start

Use the .NET 11 SDK and install the Microsoft Edge WebView2 Runtime on the client machine. The managed WebView2 dependency is restored with the package. Initialize the window's data context after `InitializeComponent()` so the XAML bindings can resolve their properties.

## WPF controls

Declare `xmlns:charts="clr-namespace:ECharts.Wpf;assembly=ECharts.Wpf"` and add a standalone chart or a dashboard.

```xml
<charts:BarChart Height="300" ItemsSource="{Binding MonthlyOrders}" />
<charts:EChartsControl Height="300" Chart="{Binding SummaryChart}" />
<charts:EChartsDashboard Height="650" ItemsSource="{Binding DashboardCharts}" />
```

`MonthlyOrders` can be an `ObservableCollection<ChartValue>`. `SummaryChart` accepts an `EChartsChart`, and `DashboardCharts` accepts a collection of `EChartsChart` objects. The dashboard shares one WebView2 across its charts. Create chart descriptions without WPF using `ECharts.Core.ChartDefinition.FromOptions` and pass them to `new EChartsChart(definition)` in the WPF app.

Use the WPF `Background` property to paint a control's viewport or the shared dashboard. Set a brush directly with `Background="#E7F2F1"` or bind one with `Background="{Binding ChartBackground}"`. A chart's ECharts `backgroundColor` can paint its own canvas over the host background. The WPF gallery includes a background selector.

## Live updates

### Sampling and large bars

```xml
<charts:LineChart ItemsSource="{Binding Readings}" Sampling="Lttb" MaxVisiblePoints="2000" />
<charts:BarChart ItemsSource="{Binding Readings}" Sampling="MinMax" MaxVisiblePoints="2000" />
<charts:BarChart ItemsSource="{Binding Readings}" LargeRendering="True" />
```

Sampling defaults to `None`. LTTB selects representative points for the trend. MinMax retains bucket extremes. Both work on the full ordered source and keep each selected label with its value. The category axis spaces retained points evenly. Omitted points are unavailable to zoom and tooltips. Keep sampling off for independent categories, exact totals or detail inspection.

The limit defaults to 2,000 (minimum 4). Sampling rebuilds the selection on collection changes and leaves the source intact. The chart's `Options` and `ToDefinition()` describe the selected data. Share the control's `Chart` in `EChartsDashboard.ItemsSource` to display the same selection.

`LargeRendering` defaults to false. It enables the ECharts large bar path with progressive drawing disabled. It keeps all supplied bars, but individual bar styling and interaction can differ. It can also be combined with sampling. Existing raw options, legacy controls, Pie and Donut keep their existing behavior.

### Zoom and adaptive sampling

```xml
<charts:LineChart ItemsSource="{Binding Readings}" Sampling="Lttb"
                  DynamicSampling="True" AdaptiveSampling="True" MaxVisiblePoints="2000" />
```

Ctrl+wheel zooms around the cursor, Shift+wheel pans, and double-click resets the range. Adaptive sampling uses approximately one point per CSS pixel of chart width, capped by MaxVisiblePoints. These settings apply to typed Line and Bar charts with sampling enabled. Share the chart model from the configured control with the dashboard. Each placement tracks its own viewport. The Options property describes the latest completed overview. The control snapshots the source on its dispatcher, samples in the background and cancels obsolete requests. The current view stays visible while the next selection is calculated.

Single-point replacements in notifying collections copy only the affected snapshot pages. Other collection edits and source replacements rebuild the snapshot.

An active DynamicSampling zoom takes priority over Live snapshots for its placement. The next zoom gesture can replace the active request. After the zoom frame, the placement refreshes from the latest available model.

### Dashboard virtualization

Use `IsVirtualizing="True"` on `EChartsDashboard` to create ECharts instances only for charts that intersect the dashboard viewport. Offscreen cards keep their layout space. Returning charts load the latest model and restore the percentage range of ECharts dataZoom and the viewport used by DynamicSampling. Transient interaction state such as hovered points is recreated with the chart. The flag defaults to false. Changing it on a loaded dashboard recreates the WebView2 and resets the scroll position and zoom.

### Live binding behavior

The host combines newer changes while the browser processes the current batch. A shared dashboard applies this pacing across all charts in its WebView2.

For Bar, Pie and Donut, replace individual `ChartValue` entries in an `ObservableCollection<ChartValue>` on the UI thread. Single-item add, remove, move and replace notifications are sent as edits. Resets, range notifications, configuration changes and large backlogs use snapshot comparison. Custom options and legacy controls retain series-level updates. The public `Options` snapshot stays current after dispatcher processing. Large series still incur snapshot parsing and ECharts layout costs.

## Legacy XAML

Existing XAML can continue using `xmlns:line="clr-namespace:eChartsV5.Line;assembly=eChartsV5"`. The package includes the adapter assembly, so this markup works with the same package reference.

The adapter keeps its original assembly name for XAML compatibility. Its charts render through the Apache ECharts 6.1.0 bundle in `ECharts.Wpf`.

```xml
<line:BasicLineChart XAxis="{Binding LegacyLabels}" Series="{Binding LegacySeries}" />
```

## Live binding example

Bind the LineChart example above to a view model with an observable collection. Update the collection on its owning WPF dispatcher.

```csharp
public ObservableCollection<ChartValue> Readings { get; } =
    [new("Mon", 20), new("Tue", 25), new("Wed", 22)];

public void ApplyReading(double reading) =>
    Readings[1] = Readings[1] with { Value = reading };
```

The host preserves the selected source range while applying Live changes. The preview uses category charts for dynamic sampling. Its performance depends on the dataset, sampling algorithm and number of updating charts.

## Build the local feed

Run the following from the repository root using the .NET 11 SDK.

```powershell
dotnet build eChartsToXAML.sln -c Release
dotnet pack ECharts.Core/ECharts.Core.csproj -c Release --no-build -o artifacts/nuget
dotnet pack ECharts.Wpf/ECharts.Wpf.csproj -c Release --no-build -o artifacts/nuget
```

The solution build supplies the legacy adapter DLL. The project is licensed under Apache-2.0. The WPF package includes the Apache ECharts license and notice in `third-party/`.
