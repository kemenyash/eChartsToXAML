using System.Buffers;
using System.Collections.Specialized;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace ECharts.Wpf;

// Indices refer to the collection after all preceding edits in this batch.
internal sealed record ValueEdit(int Index, int Remove, int? From, ChartValue? Item, bool Rename)
{
    internal const int Limit = 4096;

    // The public Options DP must remain an immutable snapshot. Reuse all unchanged UTF-8
    // tokens, including category labels, instead of serializing the collection again.
    internal static JsonElement? ReplaceNumbers(JsonElement previous, ValueEdit[] edits)
    {
        if (edits.Any(e => e.Rename)) return null;
        var data = previous.GetProperty("series")[0].GetProperty("data");
        var source = JsonMarshal.GetRawUtf8Value(previous);
        var bytes = ArrayPool<byte>.Shared.Rent(checked(source.Length + 32 * edits.Length));
        try
        {
            int read = 0, written = 0;
            foreach (var edit in edits.Reverse().DistinctBy(e => e.Index).OrderBy(e => e.Index))
            {
                if (edit.Index >= data.GetArrayLength()) return null;
                var point = data[edit.Index];
                var token = JsonMarshal.GetRawUtf8Value(point.ValueKind == JsonValueKind.Object
                    ? point.GetProperty("value") : point);
                if (!source.Overlaps(token, out int offset) || offset < read) return null;
                source[read..offset].CopyTo(bytes.AsSpan(written));
                written += offset - read;
                var value = edit.Item!.Value;
                if (!double.IsFinite(value) ||
                    !value.TryFormat(bytes.AsSpan(written), out int length, provider: CultureInfo.InvariantCulture))
                    return null;
                written += length;
                read = offset + token.Length;
            }
            source[read..].CopyTo(bytes.AsSpan(written));
            return JsonElement.Parse(bytes.AsSpan(0, written + source.Length - read));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bytes);
        }
    }

    internal static ValueEdit? Create(NotifyCollectionChangedEventArgs args)
    {
        int index = args.NewStartingIndex;
        int old = args.OldStartingIndex;
        var item = args.NewItems is { Count: 1 } added ? added[0] as ChartValue : null;
        var previous = args.OldItems is { Count: 1 } removed ? removed[0] as ChartValue : null;
        return args.Action switch
        {
            NotifyCollectionChangedAction.Replace when index >= 0 && index == old &&
                item != null && previous != null => new(index, 1, null, item, item.Name != previous.Name),
            NotifyCollectionChangedAction.Add when index >= 0 && item != null => new(index, 0, null, item, true),
            NotifyCollectionChangedAction.Remove when old >= 0 && previous != null => new(old, 1, null, null, true),
            NotifyCollectionChangedAction.Move when index >= 0 && old >= 0 && previous != null =>
                new(index, 0, old, null, true),
            _ => null
        };
    }
}
