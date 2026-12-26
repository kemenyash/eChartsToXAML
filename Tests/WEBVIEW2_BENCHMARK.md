# WebView2 in the WPF chart gallery

The gallery shows 12 charts in one WebView2 by default. **Individual controls** opens the selected chart in a separate WPF control. The benchmark opens all 12 individual controls at once for comparison. Both modes use the same `EChartsChart` model and WPF bindings.

## Run the gallery

Run this from the repository root on Windows with the .NET 11 SDK and WebView2 Runtime installed.

```powershell
dotnet run --project Tests/Tests.csproj
```

Select a chart from the sidebar to jump to its card. Choose **Steady**, **Growth**, or **Volatile** under **Dataset** to set the pattern for the next randomized sample. **Start** generates a sample immediately and then once a second through the existing bindings. **Stop** keeps the latest values on screen. **Update once** generates a single sample. In **Individual controls**, use **Chart background** to change the selected chart's bound WPF brush.

To supply your own sample data in the demo, pass a `GalleryDataset` to `LineViewModel.ApplyDataset`. For example, start with a generated dataset and replace the order labels, order values, and matching conversion rates:

```csharp
var dataset = viewModel.GenerateDataset(new DatasetProfile("Custom sample", 15, 0));
viewModel.ApplyDataset(dataset with
{
    Orders = [new ChartValue("North", 321), new ChartValue("South", 654)],
    Conversion = [4, 9]
});
```

## Historical performance results

The table shows the median of three runs for each mode in the earlier eight-chart prototype on .NET 8.

| Metric | 8 WebView2 instances | 1 WebView2 instance | Reduction |
| --- | ---: | ---: | ---: |
| First chart render | 2,652 ms | 1,417 ms | 47% |
| Initial render of all eight charts | 3,118 ms | 1,481 ms | 53% |
| Render of all eight charts after reopening | 4,078 ms | 784 ms | 81% |
| WPF and WebView2 private memory | 956.8 MiB | 356.4 MiB | 63% |
| WPF process private memory | 126.7 MiB | 105.8 MiB | 16% |
| CPU during scrolling and zooming | 79.6% | 37.7% | 53% |
| Idle CPU | 10.4% | 5.3% | |
| WPF and WebView2 process count | 13 | 6 | |

CPU usage is relative to one logical core. Idle CPU for eight WebView2 instances ranged from 8.6% to 41.4% across the three runs.

| Trial | WebView2 instances | First, ms | All, ms | Reopen, ms | Private memory, MiB | CPU during interaction |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 8 | 2,780 | 3,310 | 4,078 | 953.0 | 100.4% |
| 1 | 1 | 1,417 | 1,481 | 809 | 355.0 | 37.7% |
| 2 | 1 | 1,439 | 1,500 | 784 | 356.4 | 39.5% |
| 2 | 8 | 2,652 | 3,118 | 4,220 | 974.4 | 79.2% |
| 3 | 8 | 2,556 | 3,013 | 4,002 | 956.8 | 79.6% |
| 3 | 1 | 1,362 | 1,416 | 743 | 357.7 | 33.0% |

## Measurement setup

- Windows 11 build 26300, Intel Core Ultra 7 255H, 16 logical cores, 31.4 GiB RAM, WebView2 Runtime 159.0.4402.78, Release configuration, and a 1400 × 800 DIP demo window.
- The runs alternated modes and created a fresh WebView2 profile each time. They reused the operating system cache. Startup time started at `App.OnStartup` and ended at the first ECharts `rendered` event for each chart, including charts below the visible area. Reopening was measured in the same WPF process.
- The test waited 2.5 seconds after rendering, then sampled idle CPU for 2 seconds. Memory is the sum of private bytes for the WPF process and the processes reported by `CoreWebView2Environment.GetProcessInfos()`.
- The interaction measurement covered about four seconds of scripted scrolling and five changes to the temperature chart's `dataZoom` range. It used the WPF scroll viewer in individual mode and page scrolling in dashboard mode.
- Paired runs checked equivalent series, data, grids, legends, and area styles. The prototype also checked an update queued before the dashboard was ready. The benchmark did not measure frame latency or pixel-level equivalence.

## Run the current benchmark

Run the CLI on Windows with the .NET 11 SDK and WebView2 Runtime. Building the CLI also builds and copies the WPF worker from Tests. Run `dotnet run --project ECharts.Benchmarks -c Release -- --help` for command syntax. The `rendering` command also accepts the `viewport` profile for zoom and adaptive sampling checks.

With Node.js installed, run:

```powershell
dotnet build eChartsToXAML.sln -c Release
dotnet run --project ECharts.Benchmarks -c Release -- gallery 3
```

The script prints each run's measurements and the path to its JSON files. To open the gallery in individual mode, use `dotnet run --project Tests/Tests.csproj -- --individual-webviews`.

After measuring, the benchmark verifies WPF data and background changes for all 12 charts in each mode. It checks two timed Live updates, confirms that the WebView2 documents and charts stay in place, and verifies that values stop changing after **Stop**. It applies an explicit replacement dataset in both modes. Dashboard verification also checks navigation to every chart and inserting, moving, and removing a second bar chart.

## Control update benchmark

```powershell
dotnet build eChartsToXAML.sln -c Release
dotnet run --project ECharts.Benchmarks -c Release -- rendering after
```

The default matrix uses 10,000, 100,000 and 1,000,000 categories. To run a subset, use `dotnet run --project ECharts.Benchmarks -c Release -- rendering verify 10000,100000`. The 10,000-point case also checks incremental edits, burst coalescing, horizontal bars, pie and donut. To measure the previous library with the same harness, build against that library and use the label `baseline` to skip the new protocol assertions. Reports and isolated WebView2 profiles are written under `artifacts/benchmarks`. Set `ECHARTS_TEST_EXE` to the absolute path of an alternate worker when comparing builds.

### Incremental update results

Release, WebView2 159.0.4402.78, one bound BarChart per host, 60 consecutive value replacements per batch. Each cell reports the median of five samples after one warm-up. Latency ends at the first ECharts `rendered` event with the expected endpoint values, using the series model to avoid copying the full options. It includes deferred WPF work and excludes compositor presentation. JSON sizes are UTF-8 bytes re-encoded by the browser. Both versions sent one message per batch.

| Points | Control before → after (ms) | Dashboard before → after (ms) | JSON before → after (bytes) |
|---:|---:|---:|---:|
| 10,000 | 50 → 52 | 55 → 52 | 35,798 → 678 |
| 100,000 | 522 → 535 | 543 → 536 | 356,198 → 678 |
| 1,000,000 | 5,968 → 5,794 | 5,897 → 5,802 | 3,560,198 → 678 |

All before/after latency ranges overlap. The transfer reduction is consistent. These measurements do not establish a consistent rendering speedup. The immutable WPF snapshot still requires parsing, and ECharts still processes the full series. These are isolated updates at the default frame limit, not sustained throughput or a multi-chart load test.

### Historical binding batch results

The earlier benchmark used the public WPF controls in a dedicated window. Each run hosted the same bound `BarChart` with 12,000 categories, either by itself or inside an `EChartsDashboard`. Each batch replaces 60 collection entries on the UI thread. The table shows medians from five measured batches per mode after one warm-up batch, with WebView2 Runtime 159.0.4402.78.

| Metric | Standalone before | Standalone after | Dashboard before | Dashboard after |
| --- | ---: | ---: | ---: | ---: |
| Collection mutation on UI thread | 361.4 ms | 0.05 ms | 337.4 ms | 0.05 ms |
| From batch start to ECharts `rendered` | 426 ms | 62 ms | 403 ms | 69 ms |
| Web message JSON, UTF-8 bytes | 235,915 | 42,918 | 235,915 | 42,918 |
| Web messages per batch | 1 | 1 | 1 | 1 |

The mutation timer covers the synchronous collection changes. The render measurement includes the deferred WPF work and the ECharts render event. It does not measure compositor presentation. Message size is measured by re-encoding the message JSON in the page.

The benchmark also checks that updating one of two series omits the unchanged series from the message and preserves the legend selection and zoom range. Series removal and a change from a bar chart to a pie chart exercise the full-option path.

## Sampling and large rendering

Build Release, then run the matrix sequentially. The optional host argument selects `control` or `dashboard`.

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- rendering matrix 10000,100000,1000000 standard,large,lttb,minmax,large-lttb,large-minmax
```

The same bound BarChart runs standalone or as the only chart in a shared browser. Input values are index modulo 250. Each trial replaces the first 60 entries. Timing starts before the mutations and ends at the first ECharts rendered event with the new first value. Full-data trials also check entry 59. The sampled runs check the entire final series and category order against Core. Browser startup, initial paint and compositor presentation are excluded. The harness checks that the actual ECharts pipeline uses large mode when requested. Progressive drawing is disabled in that mode.

See [individual measurements](sampling-results.csv) for five timed batches after warm-up in Release on WebView2 159.0.4402.78. Standard is the previous build. Large keeps every input. Both sampling algorithms select 2,000 categories before serialization. Their update messages can exceed the original 678-byte incremental batch because the mapping from source indices to selected indices can change.

The million-point standard dashboard showed substantial run-to-run variability. The isolated repeat measured 11,807 ms, compared with 5,802 ms in the earlier incremental-update benchmark. An overlapping run measured 8,682 ms and was excluded. Treat the figures as observations on this machine. In particular, large rendering combined with sampling was inconsistent on the standalone control. These measurements do not establish a universal speedup factor.

## Background sampling responsiveness

The tables in this section are historical. The current viewport profile measures zoom using ECharts rendered events as described below.

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- rendering after 1000000 viewport
```

On one million categories, each trial replaces 60 values, waits for an Input-priority dispatcher operation, then polls WebView2 for the updated view. The zoom measurement runs from dispatching a 2× wheel zoom until the browser model has the expected range. Live and zoom include WebView2 round trips and polling. The measurements exclude compositor presentation. The table reports medians from five measured trials after warm-up.

| Host | Sampling | Input delay before → after (ms) | Live before → after (ms) | Zoom before → after (ms) |
|---|---|---:|---:|---:|
| Control | MinMax | 8.1 → 2.8 | 93.0 → 47.5 | 94.5 → 78.0 |
| Control | LTTB | 13.6 → 1.7 | 93.5 → 62.4 | 77.9 → 77.9 |
| Dashboard | MinMax | 7.4 → 2.6 | 93.2 → 46.5 | 95.3 → 77.8 |
| Dashboard | LTTB | 10.1 → 1.6 | 94.1 → 62.4 | 78.0 → 94.4 |

The input probe measures the delay after the Live changes. It includes the cost of copying the WPF collection. Dashboard hosts one active chart in this benchmark. Zoom latency varies independently of the input probe.

### Live snapshot updates

Run the same viewport scenario with the labels `baseline` and `after`. For this profile, baseline forces the previous full copy, and after uses the paged snapshot. Both runs use the background sampler. The workload replaces 60 adjacent points in an observable collection of one million entries. The table pools ten measured trials from two runs per variant with reversed execution order.

| Host | Sampling | Input delay, full → paged (ms) | Live, full → paged (ms) | Zoom, full → paged (ms) |
|---|---|---:|---:|---:|
| Control | MinMax | 2.75 → 0.15 | 60.3 → 46.8 | 79.6 → 78.0 |
| Control | LTTB | 1.56 → 0.21 | 62.8 → 63.0 | 78.8 → 78.0 |
| Dashboard | MinMax | 2.61 → 0.15 | 57.3 → 47.1 | 77.3 → 78.8 |
| Dashboard | LTTB | 1.49 → 0.21 | 108.2 → 62.1 | 78.4 → 77.9 |

The previous 94.4 ms Dashboard LTTB zoom median did not recur. Dashboard LTTB took about 16 ms from starting viewport work to preparing the option and 34 ms from the wheel event to the browser's rendered event in both variants. Those intervals overlap. The CLI's zoom latency includes script round trips and 20 ms polling, so its timing cannot isolate the cause of the earlier fluctuation.

### Event-based zoom during Live updates

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- rendering event 1000000 viewport
```

Each host measures 40 zooms per algorithm after three warm-ups. The browser starts its timer immediately before a 2× wheel zoom and stops at the first ECharts rendered event whose category range and Live batch match the trial. A 60-replacement Live batch starts with each zoom, and more batches can arrive every 33 ms while waiting. The event sends the measured duration to the .NET worker. The CLI reports the median and nearest-rank p95. The measurement excludes compositor presentation. Polling used in other functional assertions is outside the zoom timing.

### LTTB bucket reuse during Live

In the million-point viewport profile, LTTB now reuses the values read for the next bucket centroid during triangle scoring. The before and after builds each ran twice in before–after–after–before order. Each cell pools 80 timed zooms per host and algorithm. Times are milliseconds.

| Host | Algorithm | Zoom median before → after | Zoom p95 before → after | Overview worker p95 before → after | Viewport worker p95 before → after |
|---|---|---:|---:|---:|---:|
| Control | MinMax | 32.6 → 32.5 | 33.1 → 33.1 | 7.6 → 7.7 | 8.1 → 6.1 |
| Control | LTTB | 33.2 → 33.0 | 50.0 → 49.7 | 16.9 → 13.7 | 13.3 → 11.1 |
| Dashboard | MinMax | 32.7 → 32.6 | 33.4 → 39.3 | 7.7 → 9.0 | 7.6 → 7.9 |
| Dashboard | LTTB | 33.3 → 33.0 | 49.8 → 49.9 | 18.3 → 12.9 | 13.5 → 10.5 |

Worker timings cover the successful overview and viewport calculations. They exclude dispatcher and browser scheduling and do not account for time spent on canceled attempts. Before the change a second 33 ms Live batch arrived in 30/80 standalone and 35/80 Dashboard LTTB zooms, compared with 2/80 in either MinMax host. The additional batch can cancel outstanding work, but these observations do not isolate its causal effect. The worker tail improved, while the end-to-end LTTB p95 stayed near 50 ms.

### Zoom priority during Live updates

The viewport trial now primes the chart with the first batch for the trial. It then measures zoom while subsequent batches update the source, and separately verifies the latest batch appears at the same zoom. This separates zoom latency from the time to display the newest Live batch. On one million points, two runs per variant contributed 80 zooms per host and algorithm. The before and after builds use the same priming sequence.

| Host | Algorithm | Zoom median before → after (ms) | Zoom p95 before → after (ms) |
|---|---|---:|---:|
| Control | MinMax | 38.0 → 24.1 | 45.1 → 32.2 |
| Control | LTTB | 38.4 → 17.5 | 47.8 → 32.4 |
| Dashboard | MinMax | 37.6 → 24.0 | 43.7 → 32.2 |
| Dashboard | LTTB | 40.3 → 18.1 | 49.9 → 31.9 |

The functional check also holds a zoom request across a completed Live update, verifies its cancellation token remains active, and checks the final chart contains the new value.

### Live catch-up after zoom

The viewport profile also reports the elapsed time after the zoom frame until the most recent Live batch is rendered in the same range. The driver stops the Live timer when it receives the zoom notification and uses the last batch it produced as the target. Both timestamps come from ECharts rendered events and use the same browser clock. The event handler retains timestamps for batches rendered before the .NET driver announces the final batch. A zero measurement means the target batch was already present in the zoom frame.

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- rendering catchup 1000000 viewport
```

Results from two runs with 40 measured trials per algorithm and host each. Latencies are in milliseconds. The p95 uses the nearest rank over all 80 samples, including same-frame updates.

| Host | Algorithm | Median | p95 | Latest batch in zoom frame | Median when a later frame was needed |
|---|---|---:|---:|---:|---:|
| Control | MinMax | 11.0 | 29.7 | 40/80 | 28.6 |
| Control | LTTB | 26.8 | 29.8 | 32/80 | 28.0 |
| Dashboard | MinMax | 0.0 | 29.3 | 41/80 | 28.5 |
| Dashboard | LTTB | 26.5 | 29.4 | 29/80 | 27.9 |

#### Prepare Live while the zoom frame is in flight

The host starts preparing the latest viewport once it has sent the zoom frame. It keeps the frame acknowledgement gate in place and replaces obsolete Live preparations as newer data arrives. The before and after builds each ran twice in before–after–after–before order. Each cell contains 80 measurements, in milliseconds.

| Host | Sampling | Catch-up median before → after | Catch-up p95 before → after | Median for later frames only |
|---|---|---:|---:|---:|
| Control | MinMax | 24.8 → 0.0 | 30.0 → 12.4 | 28.6 → 11.7 |
| Control | LTTB | 26.0 → 10.4 | 29.4 → 27.2 | 27.8 → 11.6 |
| Dashboard | MinMax | 0.0 → 9.0 | 29.0 → 12.7 | 28.4 → 11.8 |
| Dashboard | LTTB | 26.2 → 10.9 | 29.8 → 23.5 | 28.1 → 11.7 |

The dashboard MinMax median includes zero samples and changes as the same-frame count crosses half the trials (41/80 before, 38/80 after). Zoom p95 remained approximately 31–32 ms.

#### Overlap viewport preparation with the Live overview

After the zoom packet is sent, the dashboard host can sample the viewport from the pending immutable Live snapshot while the full-range overview is still being computed. The result is eligible for reuse only when that snapshot is published and the viewport matches. The zoom frame acknowledgement remains the publication gate.

The million-point viewport profile ran twice per variant in before–after–after–before order. Each row pools 80 trials per variant and includes same-frame updates.

| Host | Sampling | Catch-up median before → after (ms) | Catch-up p95 before → after (ms) |
|---|---|---:|---:|
| Control | MinMax | 8.9 → 3.7 | 12.8 → 12.3 |
| Control | LTTB | 10.7 → 8.9 | 19.3 → 12.3 |
| Dashboard | MinMax | 9.8 → 4.9 | 12.8 → 12.7 |
| Dashboard | LTTB | 9.3 → 9.7 | 27.5 → 16.6 |

In the baseline, the LTTB overview worker p95 was 14.0–14.7 ms versus 8.5 ms for MinMax. The old path had to wait for this work before starting a catch-up viewport sample. Overlap removes that dependency for matching prepared results. The experiment does not isolate a cause for every slow trial. The zoom p95 stayed within 31–33 ms.

#### Concurrent Live charts in a dashboard

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- rendering load 1000000 viewport dashboard 1,3,6
dotnet run --project ECharts.Benchmarks -c Release -- rendering load-reverse 1000000 viewport dashboard 6,3,1
```

The last argument selects the dashboard chart counts. Each chart has one million source points and its own bound collection. The collections share the initial immutable point objects. On each Live batch, the driver replaces 60 entries in every collection on the same dispatcher. All charts use the selected algorithm and a 128-point display budget. The driver zooms only the first chart and observes its ECharts rendered events. Before continuing, it verifies every other chart displays its latest value and still covers the full source range. Dashboard virtualization is off.

Two runs in opposite chart-count order yielded 80 measurements per configuration. Live catch-up is measured from the zoom rendered event to the first rendered event with the last Live batch.

| Active charts | MinMax median (ms) | MinMax p95 (ms) | LTTB median (ms) | LTTB p95 (ms) |
|---:|---:|---:|---:|---:|
| 1 | 8.7 | 14.3 | 8.1 | 13.2 |
| 3 | 12.5 | 19.6 | 16.3 | 43.1 |
| 6 | 15.5 | 36.7 | 21.5 | 52.9 |

#### Dashboard zoom priority over peer Live updates

During a DynamicSampling zoom, the dashboard defers new peer sampling and keeps peer updates queued while sending the focused chart's zoom and catch-up frames. Deferred charts resume with their latest data. A 150 ms dispatcher timer bounds each deferral window. The check holds the focused zoom open, verifies that peers are deferred, and then checks that they display their newest values.

Two runs per version in before–after–after–before order yielded 80 measurements per combination. Each chart had one million points.

| Active charts | Algorithm | Live after zoom median before → after (ms) | Live after zoom p95 before → after (ms) |
|---:|---|---:|---:|
| 3 | MinMax | 16.3 → 10.8 | 39.3 → 25.6 |
| 3 | LTTB | 25.7 → 15.0 | 49.7 → 25.0 |
| 6 | MinMax | 17.1 → 9.6 | 46.9 → 28.9 |
| 6 | LTTB | 29.7 → 11.8 | 52.8 → 34.1 |

#### Staggered peer Live resume after zoom

Historical experiment. The current dashboard resumes peers together after zoom, based on the CPU comparison below.

After the focused chart finishes zoom catch-up, the dashboard resumes the first peer immediately and one further peer on each 16 ms dispatcher timer tick. A new zoom takes over scheduling. Dashboard teardown and item changes release the queue.

The viewport benchmark also reports the last peer's catch-up time. All timestamps come from ECharts rendered events on the same browser clock. The end time is the latest first render of the final Live batch across the peers. A peer that already displayed the batch in the zoom frame adds no delay. This measures latency and does not measure peak CPU.

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- rendering stagger 1000000 viewport dashboard 3,6
```

The builds ran in before–after–after–before order. Each row pools 80 trials per build.

| Active charts | Algorithm | Focused median before → after (ms) | Focused p95 before → after (ms) | Last peer median before → after (ms) | Last peer p95 before → after (ms) |
|---:|---|---:|---:|---:|---:|
| 3 | MinMax | 11.3 → 9.9 | 36.4 → 35.8 | 35.1 → 61.3 | 66.9 → 89.0 |
| 3 | LTTB | 12.9 → 17.0 | 26.4 → 50.4 | 39.7 → 68.3 | 66.0 → 113.0 |
| 6 | MinMax | 14.5 → 9.9 | 42.3 → 33.7 | 49.8 → 139.4 | 98.7 → 165.3 |
| 6 | LTTB | 17.0 → 16.4 | 34.3 → 45.7 | 49.6 → 148.4 | 91.7 → 172.5 |

#### CPU during peer Live recovery

Set `ECHARTS_BENCHMARK_CPU=1` before running the multi-chart viewport profile. The worker samples total processor time for the WPF process and its WebView2 processes on a background task. For each trial, the peak is the largest CPU rate in a sampled window of at least 50 ms starting between the sample preceding the zoom notification and the last peer notification. A window can extend past the last peer notification. The reported p95 is across per-trial peaks. A value of 100% corresponds to one fully busy logical core. This is a process-level CPU measurement and includes other work those processes perform during the window.

Two runs per variant yielded 80 trials per configuration. The staggered build used a 16 ms dispatcher timer. The order was staggered, simultaneous, simultaneous, staggered, with the second run of each variant reversing the chart counts.

| Charts | Algorithm | CPU peak p95 simultaneous → staggered (% of one core) | Last peer p95 simultaneous → staggered (ms) |
|---:|---|---:|---:|
| 3 | MinMax | 274.0 → 270.8 | 33.7 → 61.9 |
| 3 | LTTB | 226.2 → 226.9 | 30.2 → 65.5 |
| 6 | MinMax | 247.1 → 327.3 | 35.5 → 153.6 |
| 6 | LTTB | 253.3 → 299.0 | 47.1 → 157.1 |

The CPU tail was effectively unchanged with three charts and higher with six. The last peer was slower in every measured configuration. The dashboard therefore resumes all peers together once zoom priority ends.

#### WPF and WebView2 contributions to recovery CPU

The CPU report also records the WPF and WebView2 contributions in the same window that maximized total CPU for each trial. Their values sum to that trial's peak. Percentiles computed separately for each component generally do not sum to the total percentile. For peak attribution, compare the components in the highest 10% of total-CPU trials for each configuration.

The experiment limited resumed peer overview sampling to two concurrent jobs per dashboard. The focused chart kept zoom priority. The cap had no queue to limit with two peers, making the three-chart run a check on run-to-run variation.

Two runs per variant yielded 80 zooms per configuration. CPU is reported as a percentage of one logical core. The WPF and WebView2 columns average the two contributions in the eight highest-total baseline trials.

| Charts | Algorithm | WPF CPU in baseline tail | WebView2 CPU in baseline tail | CPU peak p95 baseline → capped | Last peer p95 baseline → capped (ms) |
|---:|---|---:|---:|---:|---:|
| 3 | MinMax | 84.9 | 96.9 | 171.6 → 228.9 | 33.9 → 36.9 |
| 3 | LTTB | 75.1 | 169.3 | 246.7 → 225.1 | 33.8 → 69.6 |
| 6 | MinMax | 98.3 | 139.7 | 224.8 → 254.4 | 47.5 → 74.4 |
| 6 | LTTB | 133.8 | 123.2 | 228.8 → 277.8 | 80.1 → 102.8 |

The two-job cap was removed after the experiment. At six charts, it failed to reduce total CPU p95 and extended peer catch-up. Measurements identify process-level contributions and cannot attribute WPF process time solely to sampling or WebView2 time solely to chart rendering.

#### setOption cost during zoom recovery

With `ECHARTS_BENCHMARK_CPU=1`, the viewport benchmark times each synchronous `setOption` call in the current dashboard using the browser clock. `Calls` counts invocations from the zoom gesture through the final peer frame. `RecoveryElapsedMs` sums only the part of each call that overlaps the interval from the zoom frame to the final peer frame. WebView2 CPU is measured at the busiest combined process window. The browser timer measures elapsed time, which can include scheduling interruptions. It does not attribute CPU cycles to the function or count asynchronous browser work.

The candidate sends compatible category labels and series data as a single merge patch. A superseded viewport result can be held back while the newest result is being prepared. Protected zoom results still cross the bridge first.

Two runs per build contributed 80 trials per combination on one million source points per chart.

| Charts | Algorithm | Calls p95 before → after | setOption recovery time p95 before → after (ms) | WebView2 CPU p95 before → after (% of one core) | Live after zoom p95 before → after (ms) |
|---:|---|---:|---:|---:|---:|
| 3 | MinMax | 4 → 4 | 12.4 → 8.2 | 194.4 → 172.9 | 12.5 → 13.0 |
| 3 | LTTB | 6 → 6 | 21.6 → 18.4 | 174.6 → 176.7 | 33.1 → 31.4 |
| 6 | MinMax | 12 → 13 | 32.3 → 26.7 | 226.7 → 201.8 | 17.3 → 17.6 |
| 6 | LTTB | 13 → 12 | 33.6 → 39.6 | 278.4 → 176.8 | 31.8 → 25.9 |

On six LTTB charts, median setOption recovery time fell from 20.3 to 9.6 ms despite the higher p95. The p95 until the last peer rendered changed from 78.7 to 83.0 ms. The results distinguish CPU peaks, synchronous call duration and user-visible latency.

## Dashboard virtualization

```powershell
dotnet run --project ECharts.Benchmarks -c Release -- virtualization 3
```

Each run opens 10, 50 or 100 bar charts with 500 points and animations disabled. Load time starts at window show and ends when the initial visible charts have rendered with virtualization, or when all charts have rendered in eager mode. The test then zooms the first chart to 20–80%, scrolls to the last chart, and applies 12 updates to every chart model. CPU is the combined process CPU time of the WPF app and its WebView2 processes during those updates, as a percentage of one logical core. Private memory is the combined private bytes at the end of the updates. The test scrolls back and asserts the first chart has the final data and the saved zoom range. Each run uses a separate browser profile.

Median of three runs per configuration, rounded. The initial viewport showed three charts.

| Charts | Load off → on (ms) | CPU off → on (% of one core) | Private memory off → on (MiB) |
|---:|---:|---:|---:|
| 10 | 899 → 853 | 101 → 59 | 413 → 350 |
| 50 | 1057 → 870 | 189 → 70 | 732 → 352 |
| 100 | 1285 → 889 | 193 → 69 | 818 → 355 |

## Public controls

Use `xmlns:charts="clr-namespace:ECharts.Wpf;assembly=ECharts.Wpf"` for the public controls. Existing `eChartsV5.Line` controls retain `clr-namespace:eChartsV5.Line;assembly=eChartsV5`.

```xml
<charts:BarChart ItemsSource="{Binding MonthlyOrders}" Height="300" />
<charts:EChartsControl Chart="{Binding MixedChart}" Height="300" />
<charts:EChartsDashboard ItemsSource="{Binding DashboardCharts}" Height="650" />
```

`MonthlyOrders` accepts a collection of `ChartValue`. `MixedChart` is an `EChartsChart`, and `DashboardCharts` can be an `ObservableCollection<EChartsChart>`. Build options outside WPF with `ECharts.Core.ChartDefinition.FromOptions` and pass the definition to the `EChartsChart` constructor. See `LineViewModel` for a mixed line and bar chart with two axes.

## Project dependencies

- `ECharts.Core` targets `net11.0` and contains the chart model, option builders, and data contracts.
- `ECharts.Wpf` targets `net11.0-windows`, depends on Core, and contains the WPF controls, WebView2 host, and embedded ECharts bundle.
- `eChartsV5` retains the existing XAML controls and delegates option generation to Core and rendering to `ECharts.Wpf`.
