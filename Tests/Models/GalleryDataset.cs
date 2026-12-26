using ECharts.Core.Interfaces;
using ECharts.Wpf;

namespace Tests.Models;

public sealed record DatasetProfile(string Name, int VariationPercent, int TrendPercent);

public sealed record GalleryDataset(
    IReadOnlyList<string> Categories,
    IReadOnlyList<int> Line,
    IReadOnlyList<int> SmoothLine,
    IReadOnlyList<int> Area,
    IReadOnlyList<int[]> StackedLines,
    IReadOnlyList<int[]> StackedAreas,
    IReadOnlyList<int[]> GradientAreas,
    IReadOnlyList<int> Highs,
    IReadOnlyList<int> Lows,
    IReadOnlyList<IBumpRanking> Rankings,
    IReadOnlyList<ChartValue> Orders,
    IReadOnlyList<int> Conversion);
