using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eChartsV5.Interfaces
{
    public interface ISeries
    {
        string Name { get; set; }
        string Stack { get; set; }
        IEnumerable<int> Data {  get; set; }
    }
}
