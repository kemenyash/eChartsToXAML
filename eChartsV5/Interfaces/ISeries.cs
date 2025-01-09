using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface ISeries
    {
        [JsonPropertyName("name")]
        string Name { get; set; }
        [JsonPropertyName("type")]
        string Type { get; set; }
        [JsonPropertyName("stack")]
        string StackValue { get; set; }
        [JsonPropertyName("emphasis")]
        public IEmphasis Emphasis { get; set; }
        [JsonPropertyName("data")]
        IEnumerable<int> Data {  get; set; }
        [JsonPropertyName("areaStyle")]
        object AreaStyle {  get; set; }
        [JsonPropertyName("label")]
        public ILabel Label { get; set; }
        [JsonPropertyName("smooth")]
        public bool Smooth { get; set; }
        [JsonPropertyName("lineStyle")]
        public ILineStyle LineStyle { get; set; }
        [JsonPropertyName("showSymbol")]
        public bool ShowSymbol { get; set; }
    }
}
