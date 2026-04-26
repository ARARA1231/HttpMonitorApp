using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using HttpMonitorApp.Models;

namespace HttpMonitorApp.Services
{
    public class HttpClientService
    {
        private readonly HttpClient _httpClient;
        private readonly LoggingService _loggingService;

        public HttpClientService(LoggingService loggingService)
        {
            _loggingService = loggingService;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "HttpMonitorApp/1.0");
        }

        public async Task<string> SendGetAsync(string url)
        {
            var start = DateTime.UtcNow;
            try
            {
                var response = await _httpClient.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();
                var processingTime = (DateTime.UtcNow - start).TotalMilliseconds;
                
                await _loggingService.AddLogAsync(new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Method = "GET",
                    Url = url,
                    StatusCode = (int)response.StatusCode,
                    ProcessingTimeMs = processingTime,
                    RequestType = "Outgoing",
                    Body = content.Length > 100 ? content[..100] + "..." : content
                });
                
                return content;
            }
            catch (Exception ex)
            {
                await _loggingService.AddLogAsync(new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Method = "GET",
                    Url = url,
                    StatusCode = 0,
                    ProcessingTimeMs = (DateTime.UtcNow - start).TotalMilliseconds,
                    RequestType = "Outgoing",
                    Body = $"Error: {ex.Message}"
                });
                throw;
            }
        }

        public async Task<string> SendPostAsync(string url, string jsonBody)
        {
            var start = DateTime.UtcNow;
            try
            {
                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                var processingTime = (DateTime.UtcNow - start).TotalMilliseconds;
                
                await _loggingService.AddLogAsync(new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Method = "POST",
                    Url = url,
                    StatusCode = (int)response.StatusCode,
                    ProcessingTimeMs = processingTime,
                    RequestType = "Outgoing",
                    Body = jsonBody.Length > 100 ? jsonBody[..100] + "..." : jsonBody
                });
                
                return responseContent;
            }
            catch (Exception ex)
            {
                await _loggingService.AddLogAsync(new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Method = "POST",
                    Url = url,
                    StatusCode = 0,
                    ProcessingTimeMs = (DateTime.UtcNow - start).TotalMilliseconds,
                    RequestType = "Outgoing",
                    Body = $"Error: {ex.Message}"
                });
                throw;
            }
        }
    }
}
