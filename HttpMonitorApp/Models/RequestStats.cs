using System.Collections.Generic;

namespace HttpMonitorApp.Models
{
    public class RequestStats
    {
        public int TotalRequests { get; set; }
        public int GetCount { get; set; }
        public int PostCount { get; set; }
        public double AvgProcessingTimeMs { get; set; }
        public DateTime LastHour { get; set; }
        public Dictionary<DateTime, int> RequestsPerMinute { get; set; } = new();
    }
}