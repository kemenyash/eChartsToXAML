using System.Text.Json;
using System.Windows;

namespace ECharts.Wpf;

/// <summary>Bindable chart options and preferred dashboard size.</summary>
public sealed class EChartsChart : Freezable
{
    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
        nameof(Options), typeof(JsonElement), typeof(EChartsChart),
        new PropertyMetadata(JsonSerializer.SerializeToElement(new { })),
        value => value is JsonElement { ValueKind: JsonValueKind.Object });

    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width), typeof(double), typeof(EChartsChart), new PropertyMetadata(900d), IsPositive);

    public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(
        nameof(Height), typeof(double), typeof(EChartsChart), new PropertyMetadata(300d), IsPositive);

    /// <summary>An optional label for identifying this chart. Placement identity belongs to the host.</summary>
    public string? Key { get; init; }

    /// <summary>Replace the JSON object to update each host displaying this chart.</summary>
    public JsonElement Options
    {
        get => (JsonElement)GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value.Clone());
    }

    public double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    public double Height
    {
        get => (double)GetValue(HeightProperty);
        set => SetValue(HeightProperty, value);
    }

    public void SetOptions<T>(T options) => Options = JsonSerializer.SerializeToElement(options);

    protected override Freezable CreateInstanceCore() => new EChartsChart { Key = Key };

    private static bool IsPositive(object value) => value is double number && number > 0 && double.IsFinite(number);
}
