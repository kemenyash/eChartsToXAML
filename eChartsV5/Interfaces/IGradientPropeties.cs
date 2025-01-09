using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface IGradientPropeties
    {
        [JsonPropertyName("offset")]
        int Offset { get; set; }
        [JsonPropertyName("color")]
        string Color { get; set; }
    }
}
