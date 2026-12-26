using System.IO;

namespace ECharts.Wpf;

internal static class BrowserLibrary
{
    private static readonly Lazy<string> script = new(() =>
    {
        using var stream = typeof(BrowserLibrary).Assembly.GetManifestResourceStream("ECharts.Wpf.Static.js.eCharts.js")
            ?? throw new InvalidOperationException("The embedded ECharts browser bundle is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    internal static string Script => script.Value;
}
