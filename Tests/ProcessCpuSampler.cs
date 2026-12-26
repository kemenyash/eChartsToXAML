using System.Diagnostics;

namespace Tests;

// Process CPU is reported as a percentage of one logical core.
internal sealed class ProcessCpuSampler(int[] processIds)
{
    internal readonly record struct Peak(double DotNet, double WebView)
    {
        internal double Total => DotNet + WebView;
    }

    private readonly List<(long Time, double DotNet, double WebView)> samples = [];
    private const int WindowMs = 50;

    internal async Task CollectAsync(CancellationToken stop)
    {
        var processes = processIds.Select(Process.GetProcessById).ToArray();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                double dotNet = 0, webView = 0;
                foreach (var process in processes)
                {
                    process.Refresh();
                    double elapsed = process.TotalProcessorTime.TotalMilliseconds;
                    if (process.Id == Environment.ProcessId) dotNet = elapsed;
                    else webView += elapsed;
                }

                lock (samples) samples.Add((Stopwatch.GetTimestamp(), dotNet, webView));
                await Task.Delay(10, stop).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }

    internal Peak PeakPercent(long start, long end)
    {
        lock (samples)
        {
            int first = samples.FindLastIndex(sample => sample.Time <= start);
            if (first < 0) throw new InvalidOperationException("Missing initial CPU sample.");
            Peak peak = default;
            bool found = false;
            for (int i = first, right = first + 1; i < samples.Count && (i == first || samples[i].Time < end); i++)
            {
                right = Math.Max(i + 1, right);
                while (right < samples.Count &&
                    Stopwatch.GetElapsedTime(samples[i].Time, samples[right].Time).TotalMilliseconds < WindowMs)
                    right++;
                if (right == samples.Count) break;
                double wall = Stopwatch.GetElapsedTime(samples[i].Time, samples[right].Time).TotalMilliseconds;
                var window = new Peak(
                    (samples[right].DotNet - samples[i].DotNet) * 100 / wall,
                    (samples[right].WebView - samples[i].WebView) * 100 / wall);
                if (!found || window.Total > peak.Total) peak = window;
                found = true;
            }
            return found ? peak : throw new InvalidOperationException("Missing complete CPU window.");
        }
    }
}
