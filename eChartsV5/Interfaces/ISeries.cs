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
        [JsonPropertyName("stack")]
        string Stack { get; set; }
        [JsonPropertyName("data")]
        IEnumerable<int> Data {  get; set; }
    }
}
