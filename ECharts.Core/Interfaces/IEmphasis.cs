using System.Text.Json.Serialization;

namespace eChartsV5.Interfaces
{
    public interface IEmphasis
    {
        [JsonPropertyName("focus")]
        string Focus { get; set; }
    }
}
