using eChartsV5.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Models
{
    public class Label : ILabel
    {
        public bool Show { get; set; }
        public string Position { get; set; }
    }
}
