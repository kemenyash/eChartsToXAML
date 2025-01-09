using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class BumpRanking : IBumpRanking
    {
        public string Name { get; set; }
        public int Year { get; set; }
        public int[] Ranking { get; set; }
    }
}
