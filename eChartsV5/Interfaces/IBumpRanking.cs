using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface IBumpRanking
    {
        string Name { get; set; }
        int Year { get; set; }
        int[] Ranking { get; set; }
    }
}
