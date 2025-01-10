using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface IAxis
    {
        [JsonPropertyName("type")]
        string Type { get; set; }
        [JsonPropertyName("splitLine")]
        IProperties SplitLine {  get; set; }
        [JsonPropertyName("axisLabel")]
        IProperties AxisLabel { get; set; }
        [JsonPropertyName("boundaryGap")]
        bool BoundaryGap { get; set; }
        [JsonPropertyName("data")]
        object Data { get; set; }
        [JsonPropertyName("inverse")]
        bool Inverse { get; set; }
        [JsonPropertyName("interval")]
        int Interval { get; set; }
        [JsonPropertyName("min")]
        int Min { get; set; }
        [JsonPropertyName("max")]
        int Max { get; set; }
    }
}
