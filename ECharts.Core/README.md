# ECharts.Core

Create platform-independent Apache ECharts chart definitions in .NET 11. The package includes the chart model and options contracts used by `ECharts.Wpf`.

Reference the preview directly for host-independent chart definitions or sampling.

```xml
<PackageReference Include="ECharts.Core" Version="0.1.0-preview.4" />
```

```csharp
using ECharts.Core;

var chart = ChartDefinition.FromOptions(new
{
    xAxis = new { type = "category", data = new[] { "Jan", "Feb" } },
    yAxis = new { type = "value" },
    series = new[] { new { type = "bar", data = new[] { 12, 18 } } }
}, key: "monthly-orders");
```

Pass the definition to `new EChartsChart(chart)` when displaying it with `ECharts.Wpf`. The package is licensed under Apache-2.0.

## Ordered data

```csharp
var points = Enumerable.Range(0, 100_000).Select(i => (Index: i, Value: Math.Sin(i / 50d))).ToArray();
var selected = DataSampling.Sample(points, p => p.Value, SamplingMode.Lttb, 2000);
```

Use finite, equally spaced observations. LTTB uses the input index as the horizontal coordinate. MinMax keeps each bucket's minimum and maximum in original order. Both preserve the endpoints and return at most the requested limit (minimum 4). MinMax may leave one slot unused for odd limits. The original list is returned unchanged for None and for inputs within the limit. For aligned series, use the selected indices to filter every series consistently.
