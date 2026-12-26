using System.Text.Json.Serialization;

namespace ECharts.Core.Interfaces
{
    public interface IEmphasis
    {
        [JsonPropertyName("focus")]
        string Focus { get; set; }
    }
}
