using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ECharts.Wpf;

internal static class WebBackground
{
    internal static (string? Css, string? Image) ToCss(Brush? brush, Size viewport)
    {
        if (brush is null)
            return (null, null);

        if (brush is SolidColorBrush solid)
        {
            var color = solid.Color;
            return (FormattableString.Invariant($"rgba({color.R}, {color.G}, {color.B}, {color.A / 255d * solid.Opacity})"), null);
        }

        if (viewport.Width <= 0 || viewport.Height <= 0)
            return (null, null);

        // Render WPF brush geometry in viewport coordinates, including its transforms and opacity.
        double scale = Math.Min(1, 2048 / Math.Max(viewport.Width, viewport.Height));
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushTransform(new ScaleTransform(scale, scale));
            drawing.DrawRectangle(brush, null, new Rect(viewport));
        }

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(viewport.Width * scale), (int)Math.Ceiling(viewport.Height * scale),
            96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var bytes = new MemoryStream();
        png.Save(bytes);
        var image = $"data:image/png;base64,{Convert.ToBase64String(bytes.ToArray())}";
        return ($"transparent url({image}) center / 100% 100% no-repeat fixed", image);
    }
}
