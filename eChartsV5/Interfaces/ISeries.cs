using System;
using System.Collections.Generic;
using System.Linq;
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
    }
}
