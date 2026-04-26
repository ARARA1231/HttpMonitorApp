using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using HttpMonitorApp.Models;
using HttpMonitorApp.Services;

namespace HttpMonitorApp.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly HttpServerService _server;
        private readonly HttpClientService _client;
        private readonly LoggingService _logging;

        public ObservableCollection<LogEntry> Logs { get; set; }
        public ObservableCollection<int> LoadChartData { get; set; }

        private int _serverPort = 8080;
        public int ServerPort 
        { 
            get => _serverPort; 
            set { _serverPort = value; OnPropertyChanged(); } 
        }

        private bool _isServerRunning;
        public bool IsServerRunning
        {
            get => _isServerRunning;
            set { _isServerRunning = value; OnPropertyChanged(); }
        }

        private int _totalRequests;
        public int TotalRequests
        {
            get => _totalRequests;
            set { _totalRequests = value; OnPropertyChanged(); }
        }

        private int _getCount;
        public int GetCount
        {
            get => _getCount;
            set { _getCount = value; OnPropertyChanged(); }
        }

        private int _postCount;
        public int PostCount
        {
            get => _postCount;
            set { _postCount = value; OnPropertyChanged(); }
        }

        private double _avgTime;
        public double AvgTime
        {
            get => _avgTime;
            set { _avgTime = value; OnPropertyChanged(); }
        }

        private string _clientUrl = "https://jsonplaceholder.typicode.com/posts";
        public string ClientUrl
        {
            get => _clientUrl;
            set { _clientUrl = value; OnPropertyChanged(); }
        }

        private string _clientMethod = "GET";
        public string ClientMethod
        {
            get => _clientMethod;
            set { _clientMethod = value; OnPropertyChanged(); }
        }

        private string _requestBody = @"{ ""message"": ""Hello from WPF Client"" }";
        public string RequestBody
        {
            get => _requestBody;
            set { _requestBody = value; OnPropertyChanged(); }
        }

        private string _responseText = "";
        public string ResponseText
        {
            get => _responseText;
            set { _responseText = value; OnPropertyChanged(); }
        }

        private string _filterMethod = "";
        public string FilterMethod
        {
            get => _filterMethod;
            set { _filterMethod = value; FilterLogs(); OnPropertyChanged(); }
        }

        public ICommand StartServerCommand { get; }
        public ICommand StopServerCommand { get; }
        public ICommand SendRequestCommand { get; }
        public ICommand SaveLogsCommand { get; }

        public MainViewModel()
        {
            _logging = new LoggingService();
            _server = new HttpServerService(_logging);
            _client = new HttpClientService(_logging);
            
            Logs = new ObservableCollection<LogEntry>();
            LoadChartData = new ObservableCollection<int>();
            
            foreach (var log in _logging.Logs)
                Logs.Add(log);
            
            _logging.OnLogsUpdated += () =>
            {
                App.Current.Dispatcher.Invoke(() =>
                {
                    Logs.Clear();
                    FilterLogs();
                });
            };

            StartServerCommand = new RelayCommand(_ => StartServer());
            StopServerCommand = new RelayCommand(_ => StopServer());
            SendRequestCommand = new RelayCommand(async _ => await SendRequestAsync());
            SaveLogsCommand = new RelayCommand(async _ => await SaveLogsAsync());

            _server.OnStatsUpdated += UpdateStats;
            UpdateStats(null);
            
            Task.Run(async () =>
            {
                var random = new Random();
                while (true)
                {
                    await Task.Delay(60000);
                    UpdateChart(random);
                }
            });
        }

        private void StartServer()
        {
            _server.Start(ServerPort);
            IsServerRunning = true;
        }

        private void StopServer()
        {
            _server.Stop();
            IsServerRunning = false;
        }

        private async Task SendRequestAsync()
        {
            try
            {
                if (ClientMethod == "GET")
                {
                    ResponseText = await _client.SendGetAsync(ClientUrl);
                }
                else
                {
                    ResponseText = await _client.SendPostAsync(ClientUrl, RequestBody);
                }
            }
            catch (Exception ex)
            {
                ResponseText = $"Error: {ex.Message}";
            }
        }

        private void UpdateStats(RequestStats? stats)
        {
            stats ??= _server.GetStats();
            TotalRequests = stats.TotalRequests;
            GetCount = stats.GetCount;
            PostCount = stats.PostCount;
            AvgTime = Math.Round(stats.AvgProcessingTimeMs, 2);
        }

        private void UpdateChart(Random random)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                LoadChartData.Clear();
                for (int i = 0; i < 60; i++)
                {
                    LoadChartData.Add(random.Next(0, 50));
                }
            });
        }

        private void FilterLogs()
        {
            Logs.Clear();
            _logging.FilterByMethod(FilterMethod, Logs);
        }

        private async Task SaveLogsAsync()
        {
            var fileName = $"logs_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            await _logging.ExportToFileAsync(fileName);
            ResponseText = $"Logs saved to {fileName}";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Predicate<object?>? _canExecute;

        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object? parameter) => _execute(parameter);
        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}
