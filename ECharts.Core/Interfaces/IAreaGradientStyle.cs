namespace ECharts.Core.Interfaces
{
    public interface IAreaGradientStyle
    {
        int X0 { get; set; }
        int Y0 { get; set; }
        int X1 { get; set; }
        int Y1 { get; set; }
        double Opacity { get; set; }
        IProperties[] GradientProps { get; set; }

    }
}
