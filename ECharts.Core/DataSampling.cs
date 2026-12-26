using System.Buffers;

namespace ECharts.Core;

/// <summary>Selects how ordered source points are reduced for display.</summary>
public enum SamplingMode { None, Lttb, MinMax }

/// <summary>Sampling for ordered, equally spaced observations. Both endpoints are retained.</summary>
public static class DataSampling
{
    internal static IReadOnlyList<T> SampleRange<T>(IReadOnlyList<T> source, Func<T, double> value,
        SamplingMode mode, int budget, double start, double end, CancellationToken cancellationToken = default)
    {
        int first = (int)Math.Floor(start * Math.Max(0, source.Count - 1));
        int last = (int)Math.Ceiling(end * Math.Max(0, source.Count - 1));
        return Sample(new RangeView<T>(source, first, source.Count == 0 ? 0 : last - first + 1), value, mode, budget, cancellationToken);
    }

    private sealed class RangeView<T>(IReadOnlyList<T> source, int first, int count) : IReadOnlyList<T>
    {
        public int Count => count;
        public T this[int index] => source[first + index];
        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < count; i++) yield return this[i];
        }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Selects points in source order and preserves the endpoints. The selector must return a stable value for each point.</summary>
    public static IReadOnlyList<T> Sample<T>(IReadOnlyList<T> source, Func<T, double> value,
        SamplingMode mode, int maxPoints) => Sample(source, value, mode, maxPoints, default);

    internal static IReadOnlyList<T> Sample<T>(IReadOnlyList<T> source, Func<T, double> value,
        SamplingMode mode, int maxPoints, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(value);
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPoints, 4);
        int count = source.Count;
        if (mode == SamplingMode.None || count <= maxPoints) return source;

        if (mode == SamplingMode.Lttb)
            return SampleLttb(source, value, maxPoints, cancellationToken);

        int buckets = (maxPoints - 2) / 2;
        int Start(int i) => 1 + (int)((long)i * (count - 2) / buckets);
        var result = new List<T>(maxPoints) { source[0] };
        for (int i = 0; i < buckets; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int start = Start(i), end = Start(i + 1);
            int min = start, max = start;
            double low = value(source[start]), high = low;
            for (int j = start + 1; j < end; j++)
            {
                if ((j & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                double y = value(source[j]);
                if (y < low) { low = y; min = j; }
                if (y >= high) { high = y; max = j; }
            }
            result.Add(source[Math.Min(min, max)]);
            if (min != max) result.Add(source[Math.Max(min, max)]);
        }
        result.Add(source[count - 1]);
        return result;
    }

    private static IReadOnlyList<T> SampleLttb<T>(IReadOnlyList<T> source, Func<T, double> value,
        int maxPoints, CancellationToken cancellationToken)
    {
        int count = source.Count;
        int buckets = maxPoints - 2;
        int Start(int bucket) => 1 + (int)((long)bucket * (count - 2) / buckets);
        int capacity = (int)(((long)count - 2 + buckets - 1) / buckets);
        var result = new List<T>(maxPoints) { source[0] };
        // Keep the values read for the next centroid and reuse them when scoring that bucket.
        var rented = ArrayPool<double>.Shared.Rent(checked(capacity * 2));
        try
        {
            Span<double> current = rented.AsSpan(0, capacity);
            Span<double> following = rented.AsSpan(capacity, capacity);
            int anchor = 0;
            double anchorY = value(source[0]);
            for (int j = 1; j < Start(1); j++)
            {
                if ((j & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                current[j - 1] = value(source[j]);
            }

            for (int bucket = 0; bucket < buckets; bucket++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int start = Start(bucket), end = Start(bucket + 1);
                int next = bucket + 1 == buckets ? count : Start(bucket + 2);
                double meanX = end + (next - end - 1) / 2d;
                double meanY = 0;
                for (int j = end; j < next; j++)
                {
                    if ((j & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                    double y = value(source[j]);
                    following[j - end] = y;
                    meanY += y;
                }
                meanY /= next - end;

                double best = -1;
                int chosen = start;
                for (int j = start; j < end; j++)
                {
                    if ((j & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                    double area = Math.Abs((meanX - anchor) * (current[j - start] - anchorY) -
                                           (j - anchor) * (meanY - anchorY));
                    if (area > best) { best = area; chosen = j; }
                }

                anchor = chosen;
                anchorY = current[chosen - start];
                result.Add(source[chosen]);
                var previous = current;
                current = following;
                following = previous;
            }

            result.Add(source[count - 1]);
            return result;
        }
        finally { ArrayPool<double>.Shared.Return(rented); }
    }
}
