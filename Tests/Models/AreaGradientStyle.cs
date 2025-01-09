using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class AreaGradientStyle : IAreaGradientStyle
    {
        public int X0 { get; set; }
        public int Y0 { get; set; }
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public double Opacity { get; set; }
        public IGradientPropeties[] GradientProps { get; set; }
    }
}
