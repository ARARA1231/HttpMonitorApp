
using System;

namespace HttpMonitorApp.Models
{
    public class ReceivedMessage
    {
        public Guid Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime ReceivedAt { get; set; }
    }
}
