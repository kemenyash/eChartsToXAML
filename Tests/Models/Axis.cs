using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class Axis : IAxis
    {
        public string Type { get; set; }
        public IProperties SplitLine { get; set; }
        public IProperties AxisLabel { get; set; }
        public bool BoundaryGap { get; set; }
        public object Data { get; set; }
        public bool Inverse { get; set; }
        public int Interval { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
    }
}
