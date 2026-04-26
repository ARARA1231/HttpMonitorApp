using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HttpMonitorApp.Models;

namespace HttpMonitorApp.Services
{
    public class HttpServerService
    {
        private HttpListener? _listener;
        private readonly LoggingService _loggingService;
        private readonly List<ReceivedMessage> _messages = new();
        private readonly object _statsLock = new();
        private CancellationTokenSource? _cts;
        
        private int _totalRequests = 0;
        private int _getCount = 0;
        private int _postCount = 0;
        private double _totalProcessingTime = 0;
        
        public bool IsRunning { get; private set; }
        public event Action<RequestStats>? OnStatsUpdated;

        public HttpServerService(LoggingService loggingService)
        {
            _loggingService = loggingService;
        }

        public void Start(int port)
        {
            if (IsRunning) return;
            
            _cts = new CancellationTokenSource();
            _listener = new HttpListener();
            _listener.Prefixes.Add($"http://+:{port}/");
            _listener.Start();
            IsRunning = true;
            
            Task.Run(() => ListenLoop(_cts.Token));
        }

        public void Stop()
        {
            IsRunning = false;
            _cts?.Cancel();
            _listener?.Stop();
            _listener?.Close();
        }

        private async Task ListenLoop(CancellationToken token)
        {
            while (IsRunning && !token.IsCancellationRequested)
            {
                try
                {
                    var context = await _listener!.GetContextAsync();
                    _ = Task.Run(() => ProcessRequestAsync(context));
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task ProcessRequestAsync(HttpListenerContext context)
        {
            var start = DateTime.UtcNow;
            var request = context.Request;
            var response = context.Response;

            string body = "";
            if (request.HasEntityBody)
            {
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                    body = await reader.ReadToEndAsync();
            }

            string responseString = "";
            int statusCode = 200;

            try
            {
                if (request.HttpMethod == "GET")
                {
                    var stats = GetStats();
                    responseString = JsonSerializer.Serialize(new
                    {
                        stats.TotalRequests,
                        stats.GetCount,
                        stats.PostCount,
                        stats.AvgProcessingTimeMs,
                        Uptime = DateTime.Now - start
                    });
                }
                else if (request.HttpMethod == "POST")
                {
                    if (!string.IsNullOrEmpty(body))
                    {
                        try
                        {
                            var json = JsonDocument.Parse(body);
                            if (json.RootElement.TryGetProperty("message", out var msgProp))
                            {
                                var msg = new ReceivedMessage
                                {
                                    Id = Guid.NewGuid(),
                                    Message = msgProp.GetString() ?? string.Empty,
                                    ReceivedAt = DateTime.Now
                                };
                                _messages.Add(msg);
                                responseString = JsonSerializer.Serialize(new { id = msg.Id, receivedAt = msg.ReceivedAt });
                            }
                            else
                            {
                                statusCode = 400;
                                responseString = "{\"error\":\"Missing 'message' field\"}";
                            }
                        }
                        catch (JsonException)
                        {
                            statusCode = 400;
                            responseString = "{\"error\":\"Invalid JSON\"}";
                        }
                    }
                    else
                    {
                        statusCode = 400;
                        responseString = "{\"error\":\"Empty body\"}";
                    }
                }
                else
                {
                    statusCode = 405;
                    responseString = "{\"error\":\"Method not allowed\"}";
                }
            }
            catch (Exception ex)
            {
                statusCode = 500;
                responseString = $"{{\"error\":\"Internal server error: {ex.Message}\"}}";
            }

            var buffer = Encoding.UTF8.GetBytes(responseString);
            response.StatusCode = statusCode;
            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            response.OutputStream.Close();

            var processingTime = (DateTime.UtcNow - start).TotalMilliseconds;
            var logEntry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Method = request.HttpMethod,
                Url = request.RawUrl ?? string.Empty,
                StatusCode = statusCode,
                Headers = string.Join("; ", request.Headers.AllKeys.Select(k => $"{k}={request.Headers[k]}")),
                Body = body.Length > 100 ? body[..100] + "..." : body,
                ProcessingTimeMs = processingTime,
                RequestType = "Incoming"
            };
            await _loggingService.AddLogAsync(logEntry);

            lock (_statsLock)
            {
                _totalRequests++;
                if (request.HttpMethod == "GET") _getCount++;
                if (request.HttpMethod == "POST") _postCount++;
                _totalProcessingTime += processingTime;
            }
            
            OnStatsUpdated?.Invoke(GetStats());
        }

        public RequestStats GetStats()
        {
            lock (_statsLock)
            {
                return new RequestStats
                {
                    TotalRequests = _totalRequests,
                    GetCount = _getCount,
                    PostCount = _postCount,
                    AvgProcessingTimeMs = _totalRequests > 0 ? _totalProcessingTime / _totalRequests : 0,
                    LastHour = DateTime.Now
                };
            }
        }
    }
}
