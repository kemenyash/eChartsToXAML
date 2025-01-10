using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class Series : ISeries
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string StackValue { get; set; }
        public IEnumerable<int> Data { get; set; }
        public IEmphasis Emphasis { get; set; }
        public ILabel Label { get; set; }
        public object AreaStyle { get; set; }
        public IAreaGradientStyle AreaGradientStyle { get; set; }
        public bool Smooth { get; set; }
        public bool ShowSymbol { get; set; }
        public int SymbolSize { get; set; }
        public IProperties EndLabel { get; set; }
        public IProperties LineStyle { get; set; }
        public IProperties MarkPoint { get; set; }
        public IProperties MarkLine { get; set; }
    }
}
