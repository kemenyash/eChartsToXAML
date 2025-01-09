using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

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
