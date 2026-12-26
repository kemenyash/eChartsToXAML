using ECharts.Core.Interfaces;

namespace Tests.Models
{
    public class AreaGradientStyle : IAreaGradientStyle
    {
        public int X0 { get; set; }
        public int Y0 { get; set; }
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public double Opacity { get; set; }
        public IProperties[] GradientProps { get; set; }
    }
}
