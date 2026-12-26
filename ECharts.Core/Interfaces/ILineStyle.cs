using System.Text.Json.Serialization;

namespace eChartsV5.Interfaces
{
    public interface ILineStyle
    {
        [JsonPropertyName("width")]
        int Width { get; set; }
    }
}
