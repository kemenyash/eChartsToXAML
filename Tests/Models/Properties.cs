using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class Properties : IProperties
    {
        public int Width { get; set; }
        public int Offset { get; set; }
        public string Color { get; set; }
        public int Margin { get; set; }
        public int FontSize { get; set; }
        public string Formatter { get; set; }
        public bool Show { get; set; }
        public int Distance { get; set; }
        public object Data { get; set; }
        public string Type { get; set; }
        public string Name { get; set; }
        public object Value { get; set; }
        public object xAxis { get; set; }
        public object yAxis { get; set; }
    }
}
