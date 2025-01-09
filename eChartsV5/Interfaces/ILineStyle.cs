using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface ILineStyle
    {
        [JsonPropertyName("width")]
        int Width { get; set; }
    }
}
