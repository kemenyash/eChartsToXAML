using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

const string usage = """
    ECharts.Benchmarks gallery [trials]
    ECharts.Benchmarks rendering [label] [points,...] [profiles,...] [control,dashboard] [charts,...]
    ECharts.Benchmarks virtualization [trials]

    Profiles: standard,lttb,minmax,large,large-lttb,large-minmax,viewport
    Set ECHARTS_TEST_EXE to run against a different benchmark worker.
    """;

if (args.Length == 0 || args is ["--help"] or ["-h"])
{
    Console.WriteLine(usage);
    return 0;
}

try
{
    string command = args[0];
    Require(command is "gallery" or "rendering" or "virtualization", usage);
    Require(args.Length <= (command == "rendering" ? 6 : 2), usage);
    string executable = Path.GetFullPath(Environment.GetEnvironmentVariable("ECHARTS_TEST_EXE") ??
        Path.Combine(AppContext.BaseDirectory, "worker", "Tests.exe"));
    Require(File.Exists(executable), $"Benchmark worker not found: {executable}");
    string folder = Path.GetFullPath(Path.Combine("artifacts", "benchmarks", command + "-" + Guid.NewGuid().ToString("N")));
    Directory.CreateDirectory(folder);
    Console.WriteLine(folder);

    async Task<JsonElement> Run(string name, int timeoutSeconds, Dictionary<string, string>? environment,
        Func<string, string[]> workerArguments)
    {
        string output = Path.Combine(folder, name + ".json");
        var info = new ProcessStartInfo(executable) { UseShellExecute = false };
        foreach (string argument in workerArguments(output)) info.ArgumentList.Add(argument);
        info.Environment["WEBVIEW2_USER_DATA_FOLDER"] = output + ".profile";
        if (environment is not null)
            foreach (var pair in environment) info.Environment[pair.Key] = pair.Value;

        using var process = Process.Start(info) ?? throw new InvalidOperationException("Cannot start benchmark worker.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) when (process.HasExited) { }
            await process.WaitForExitAsync();
            throw new TimeoutException($"{name} exceeded {timeoutSeconds} seconds.");
        }

        string result = File.Exists(output) ? await File.ReadAllTextAsync(output) : "";
        Require(process.ExitCode == 0, $"{name} exited {process.ExitCode}\n{result}");
        using var report = JsonDocument.Parse(result);
        return report.RootElement.Clone();
    }

    if (command == "gallery")
    {
        for (int trial = 1; trial <= Positive(Argument(1, "3")); trial++)
        {
            string[] modes = trial % 2 == 1 ? ["individual", "shared"] : ["shared", "individual"];
            var reports = new List<JsonElement>();
            foreach (string mode in modes)
            {
                var result = await Run($"{mode}-{trial}", 70, null, output => mode == "individual"
                    ? ["--benchmark", output, "--individual-webviews"] : ["--benchmark", output]);
                Require(result.GetProperty("Mode").GetString() == mode &&
                    result.GetProperty("BindingUpdatesVerified").GetInt32() == 12 &&
                    result.GetProperty("BackgroundUpdatesVerified").GetInt32() == 12 &&
                    result.GetProperty("LiveUpdatesVerified").GetInt32() == 12 &&
                    result.GetProperty("DatasetVerified").GetBoolean() &&
                    result.GetProperty("NavigationVerified").GetInt32() == (mode == "shared" ? 12 : 0),
                    $"Gallery assertions failed for {mode}.");
                reports.Add(result);
                var metrics = result.EnumerateObject().Where(p => p.Name is not ("Series" or "Layout"))
                    .ToDictionary(p => p.Name, p => (object)p.Value);
                metrics.Add("trial", trial);
                Console.WriteLine(JsonSerializer.Serialize(metrics));
            }
            foreach (string property in new[] { "Series", "Layout", "Runtime" })
                Require(JsonElement.DeepEquals(reports[0].GetProperty(property), reports[1].GetProperty(property)),
                    $"Gallery modes differ in {property}.");
        }
    }
    else if (command == "rendering")
    {
        string label = Argument(1, "run");
        Require(label.Length > 0 && label.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'), "Invalid report label.");
        var sizes = Argument(2, "10000,100000,1000000").Split(',').Select(Positive).ToArray();
        string[] profiles = Argument(3, "standard").Split(',');
        string[] hosts = Argument(4, "control,dashboard").Split(',');
        Require(profiles.All(p => p is "standard" or "lttb" or "minmax" or "large" or "large-lttb" or "large-minmax" or "viewport"),
            "Unknown rendering profile.");
        Require(hosts.All(h => h is "control" or "dashboard"), "Unknown rendering host.");

        var chartCounts = Argument(5, "1").Split(',').Select(Positive).ToArray();
        Require(chartCounts.All(count => count == 1 || (count <= 12 &&
            profiles.SequenceEqual(["viewport"]) && hosts.SequenceEqual(["dashboard"]))),
            "Multi-chart runs require the viewport profile and dashboard host (2 to 12 charts).");

        foreach (int points in sizes)
        foreach (string profile in profiles)
        foreach (string host in hosts)
        foreach (int chartCount in chartCounts)
        {
            string name = $"{label}-{profile}-{points}-{host}-{chartCount}charts";
            var result = await Run(name, 600, new()
            {
                ["ECHARTS_PROFILE"] = profile,
                ["ECHARTS_CHARTS"] = chartCount.ToString(CultureInfo.InvariantCulture),
                ["ECHARTS_POINTS"] = points.ToString(CultureInfo.InvariantCulture),
                ["ECHARTS_BASELINE"] = label == "baseline" ? "1" : "0"
            }, output => ["--render-benchmark", output, host]);
            Require(result.GetProperty("PointCount").GetInt32() == points, "Unexpected point count.");
            if (chartCount > 1)
                Require(result.GetProperty("ChartCount").GetInt32() == chartCount, "Unexpected chart count.");
            if (result.TryGetProperty("Samples", out var samples))
            {
                double[] times = samples.EnumerateArray().Select(s => s.GetProperty("RenderMs").GetDouble()).Order().ToArray();
                Console.WriteLine($"{name}: median {times[times.Length / 2]} ms");
            }
            else
            {
                Require(result.GetProperty("ViewportVerified").GetBoolean(), "Viewport checks did not complete.");
                if (result.TryGetProperty("Responsiveness", out var measurements))
                {
                    var zoomSamples = measurements.EnumerateArray().Where(sample => sample.TryGetProperty("ZoomRenderedMs", out _));
                    foreach (var algorithm in zoomSamples.GroupBy(sample => sample.GetProperty("Algorithm").GetString()))
                    {
                        foreach (var metric in new[] { ("ZoomRenderedMs", "zoom"), ("LiveAfterZoomMs", "Live after zoom"), ("PeerCatchupMs", "last peer after zoom"), ("RecoveryCpuPeak", "recovery CPU peak"),
                            ("RecoveryDotNetCpu", "WPF CPU at recovery peak"), ("RecoveryWebViewCpu", "WebView2 CPU at recovery peak"),
                            ("SetOption.Calls", "setOption calls"), ("SetOption.RecoveryElapsedMs", "setOption time after zoom") })
                        {
                            var times = algorithm.Select(sample => ReadMetric(sample, metric.Item1))
                                .Where(value => value.HasValue).Select(value => value!.Value).Order().ToArray();
                            if (times.Length == 0) continue;
                            double median = (times[(times.Length - 1) / 2] + times[times.Length / 2]) / 2;
                            double p95 = times[(int)Math.Ceiling(times.Length * 0.95) - 1];
                            string unit = metric.Item1.StartsWith("Recovery", StringComparison.Ordinal)
                                ? "% of one core" : metric.Item1 == "SetOption.Calls" ? "calls" : "ms";
                            Console.WriteLine($"{name} {algorithm.Key} {metric.Item2}: n={times.Length}, median {median:F1} {unit}, p95 {p95:F1} {unit}");
                        }
                    }
                }
            }
            Console.WriteLine(result.GetRawText());
        }
    }
    else
    {
        foreach (int count in new[] { 10, 50, 100 })
        for (int trial = 0; trial < Positive(Argument(1, "3")); trial++)
        foreach (bool enabled in new[] { trial % 2 == 1, trial % 2 == 0 })
        {
            var result = await Run($"{count}-{enabled}-{trial}", 90, null,
                output => ["--virtualization-benchmark", output, count.ToString(CultureInfo.InvariantCulture), enabled.ToString()]);
            Require(result.GetProperty("count").GetInt32() == count && result.GetProperty("enabled").GetBoolean() == enabled,
                "Unexpected virtualization report.");
            Console.WriteLine(result.GetRawText());
        }
    }
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

string Argument(int index, string fallback) => args.Length > index ? args[index] : fallback;

static int Positive(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count > 0
    ? count : throw new ArgumentException($"Expected a positive integer: {value}");

static double? ReadMetric(JsonElement sample, string path)
{
    foreach (string part in path.Split('.'))
    {
        if (sample.ValueKind != JsonValueKind.Object || !sample.TryGetProperty(part, out var value))
            return null;
        sample = value;
    }
    return sample.ValueKind == JsonValueKind.Number ? sample.GetDouble() : null;
}

static void Require(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
}
