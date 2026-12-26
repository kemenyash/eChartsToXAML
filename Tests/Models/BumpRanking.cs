using ECharts.Core.Interfaces;

namespace Tests.Models
{
    public class BumpRanking : IBumpRanking
    {
        public string Name { get; set; }
        public int Year { get; set; }
        public int[] Ranking { get; set; }
    }
}
