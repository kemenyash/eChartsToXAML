using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class GradientProperties : IGradientPropeties
    {
        public int Offset { get; set; }
        public string Color { get; set; }
    }
}
