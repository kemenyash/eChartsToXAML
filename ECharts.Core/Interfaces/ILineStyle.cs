using System.Text.Json.Serialization;

namespace ECharts.Core.Interfaces
{
    public interface ILineStyle
    {
        [JsonPropertyName("width")]
        int Width { get; set; }
    }
}
