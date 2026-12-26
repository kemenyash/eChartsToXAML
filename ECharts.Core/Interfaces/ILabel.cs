using System.Text.Json.Serialization;

namespace ECharts.Core.Interfaces
{
    public interface ILabel
    {
        [JsonPropertyName("show")]
        public bool Show { get; set; }
        [JsonPropertyName("position")]
        public string Position { get; set; }

    }
}
