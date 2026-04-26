using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using HttpMonitorApp.Models;

namespace HttpMonitorApp.Services
{
    public class LoggingService
    {
        private readonly string logFilePath = "logs.txt";
        public ObservableCollection<LogEntry> Logs { get; } = new();
        public event Action? OnLogsUpdated;

        public async Task AddLogAsync(LogEntry entry)
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Logs.Insert(0, entry);
            });
            
            var logLine = $"{entry.Timestamp:yyyy-MM-dd HH:mm:ss.fff} | {entry.Method} | {entry.Url} | {entry.StatusCode} | {entry.ProcessingTimeMs:F2}ms | {entry.RequestType}\n";
            await File.AppendAllTextAsync(logFilePath, logLine);
            
            OnLogsUpdated?.Invoke();
        }

        public void FilterByMethod(string method, ObservableCollection<LogEntry> target)
        {
            target.Clear();
            var filtered = string.IsNullOrEmpty(method) 
                ? Logs 
                : Logs.Where(l => l.Method.Equals(method, StringComparison.OrdinalIgnoreCase));
            
            foreach (var log in filtered)
                target.Add(log);
        }

        public async Task ExportToFileAsync(string filePath)
        {
            var lines = Logs.Select(l => $"{l.Timestamp:yyyy-MM-dd HH:mm:ss.fff} | {l.Method} | {l.Url} | {l.StatusCode} | {l.ProcessingTimeMs:F2}ms");
            await File.WriteAllLinesAsync(filePath, lines);
        }
    }
}
