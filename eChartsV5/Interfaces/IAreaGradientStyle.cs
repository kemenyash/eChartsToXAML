using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface IAreaGradientStyle
    {
        int X0 { get; set; }
        int Y0 { get; set; }
        int X1 { get; set; }
        int Y1 { get; set; }
        double Opacity { get; set; }
        IGradientPropeties[] GradientProps { get; set; }

    }
}
