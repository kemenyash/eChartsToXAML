using System.Collections;

namespace ECharts.Wpf;

/// <summary>Immutable indexed snapshot with copy-on-write pages for Live replacements.</summary>
internal sealed class SamplingSnapshot(ChartValue[][] pages, int count) : IReadOnlyList<ChartValue>
{
    private const int PageSize = 1024;

    public int Count => count;
    public ChartValue this[int index] => pages[index / PageSize][index % PageSize];

    internal static SamplingSnapshot Create(IEnumerable<ChartValue>? source)
    {
        var pages = new List<ChartValue[]>();
        int count = 0;
        if (source is not null)
        {
            foreach (var point in source)
            {
                int offset = count % PageSize;
                if (offset == 0) pages.Add(new ChartValue[PageSize]);
                pages[^1][offset] = point;
                count++;
            }
        }
        return new SamplingSnapshot(pages.ToArray(), count);
    }

    internal SamplingSnapshot Replace(Dictionary<int, ChartValue> changes)
    {
        if (changes.Count == 0) return this;
        var updated = (ChartValue[][])pages.Clone();
        foreach (var (index, value) in changes)
        {
            int page = index / PageSize;
            if (ReferenceEquals(updated[page], pages[page]))
                updated[page] = (ChartValue[])pages[page].Clone();
            updated[page][index % PageSize] = value;
        }
        return new SamplingSnapshot(updated, count);
    }

    public IEnumerator<ChartValue> GetEnumerator()
    {
        for (int i = 0; i < Count; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
