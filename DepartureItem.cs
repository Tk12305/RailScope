using System;
using System.Collections.Generic;
using System.Text;

namespace RailScope
{
    public class DepartureItem
    {
        public string Destination { get; set; }
        public string Platform { get; set; }
        // This property is the string displayed in the UI
        public string ScheduledTime { get; set; }

        // NEW: This property holds the parsed DateTime for accurate sorting.
        // We initialize it to a minimal/safe date (Year 1) if parsing fails.
        public DateTime ScheduledDateTime { get; set; } = new DateTime(1, 1, 1);

        public string TrainHeadcode { get; set; }
        public string Status { get; set; }
        public string EstimatedTime { get; set; }
        public string TrainOperator { get; set; }
    }
}