

namespace HttpMonitorApp.Models
{
    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Method { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public string Headers { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public double ProcessingTimeMs { get; set; }
        public string RequestType { get; set; } = string.Empty;
    }
}
