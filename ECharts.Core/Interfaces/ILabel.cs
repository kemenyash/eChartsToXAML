using System.Text.Json.Serialization;

namespace eChartsV5.Interfaces
{
    public interface ILabel
    {
        [JsonPropertyName("show")]
        public bool Show { get; set; }
        [JsonPropertyName("position")]
        public string Position { get; set; }

    }
}
