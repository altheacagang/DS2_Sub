using System;
using System.Collections.Generic;
using System.Text;

namespace Smart_Lost_and_Found_Matching_System.Models
{
    public class LostReport
    {
        public string Category { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string Date { get; set; } = string.Empty;
        public int WindowDays { get; set; }
    }
}
