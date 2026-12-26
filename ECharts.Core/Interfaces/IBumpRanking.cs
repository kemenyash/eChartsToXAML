namespace eChartsV5.Interfaces
{
    public interface IBumpRanking
    {
        string Name { get; set; }
        int Year { get; set; }
        int[] Ranking { get; set; }
    }
}
