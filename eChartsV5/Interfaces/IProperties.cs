using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface IProperties
    {
        [JsonPropertyName("width")]
        public int Width { get; set; }
        [JsonPropertyName("offset")]
        int Offset { get; set; }
        [JsonPropertyName("color")]
        string Color { get; set; }
        [JsonPropertyName("margin")]
        int Margin { get; set; }
        [JsonPropertyName("fontSize")]
        int FontSize { get; set; }
        [JsonPropertyName("formatter")]
        string Formatter { get; set; }
        [JsonPropertyName("show")]
        bool Show { get; set; }
        [JsonPropertyName("distance")]
        int Distance { get; set; }
        [JsonPropertyName("data")]
        object Data { get; set; }
        [JsonPropertyName("type")]
        string Type { get; set; }
        [JsonPropertyName("name")]
        string Name { get; set; }
        [JsonPropertyName("value")]
        object Value { get; set; }
        [JsonPropertyName("xAxis")]
        object xAxis { get; set; }
        [JsonPropertyName("yAxis")]
        object yAxis { get; set; }
    }
}
