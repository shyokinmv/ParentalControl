using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ParentalControl.Interfaces;
using System.Drawing;
using System.Management;
using System.Text;

namespace ParentalControl.BLL
{
    public class MyApp : IDisposable
    {
        private readonly ILogger<MyApp> _logger;
        private readonly MyAppConfiguration _configuration;
        private int TimerInterval => _configuration.TimerInterval;

        IOperatingSystem _os;

        IUserInterface _ui;

        private CancellationTokenSource? _cancellationTokenSource;

        private Task? _endlessProcess;

        private int _counter = 0;

        public MyApp(
            IOptions<MyAppConfiguration> options,
            IOperatingSystem os,
            IUserInterface ui,
            ILogger<MyApp> logger)
        {
            _logger = logger;

            _configuration = options?.Value
                ?? throw new ArgumentNullException(nameof(options));

            _os = os
                ?? throw new ArgumentNullException(nameof(os));

            _ui = ui
                ?? throw new ArgumentNullException(nameof(ui));
        }

        public async Task Start()
        {
            _logger.LogInformation("Запускаем процесс...");

            if (_endlessProcess == null)
            {
                _cancellationTokenSource = new CancellationTokenSource();
                CancellationToken cancellationToken = _cancellationTokenSource.Token;

                _os.OnProcessStarted += ProcessStarted;
                _os.Start(cancellationToken);

                _ui.OnGetProcessListRequest += GetProcessListRequest;
                _ui.OnGetScreenshotRequest += GetScreenshotRequest;

                await _ui.Start(cancellationToken);

                string computerName = await _os.GetHostName();
                string startMessage = $"служба запущена {computerName}";
                await _ui.SendNotification(startMessage);

                //await ShowProcesses();

                _endlessProcess =
                    Task.Run(
                        () => EndlessProcess(cancellationToken),
                        cancellationToken);

                _logger.LogInformation("Процесс запущен");
            }
            else
            {
                _logger.LogInformation("Процесс уже работает");
            }
        }

        private async void GetProcessListRequest(object? sender, MyEventArgs e)
        {
            var chatId = e.ChatId;
            var logMsg = $"запрошен список процессов {chatId}";
            
            await GetProcesses();

            _logger.LogDebug(logMsg);
        }

        private async void GetScreenshotRequest(object? sender, MyEventArgs e)
        {
            var chatId = e.ChatId;
            var logMsg = $"запрошен скриншот {chatId}";

            await GetScreenshot();

            _logger.LogDebug(logMsg);
        }

        public async Task Stop()
        {
            _logger.LogInformation("Останавливаем процесс...");

            _os.OnProcessStarted -= ProcessStarted;
            _os.Stop();

            _ui.OnGetProcessListRequest -= GetProcessListRequest;
            _ui.OnGetScreenshotRequest -= GetScreenshotRequest;
            await _ui.Stop();

            if (_endlessProcess != null)
            {
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource = null;

                _endlessProcess = null;

                _logger.LogInformation("Процесс остановлен");
            }
            else
            {
                _logger.LogInformation("Процесс уже остановлен");
            }
        }

        private async Task GetProcesses()
        {
            string[] processes = await _os.GetProcesses();

            var stringBuilder = new StringBuilder();

            int index = 0;
            int count = processes.Length;
            foreach (string process in processes)
            {
                string msg = $"{++index}/{count}. {process}";

                stringBuilder.AppendLine(msg);
                
                _logger.LogInformation(msg);
            }

            var message = stringBuilder.ToString();
            await _ui.SendNotification(message);
        }

        private async Task GetScreenshot()
        {
            Bitmap[] screenshots = await _os.GetScreenshot();

            int i = 0;
            int count = screenshots.Length;
            foreach (Bitmap screenshot in screenshots)
            {
                string msg = $"{++i}/{count}";
                
                await _ui.SendNotification(screenshot, msg);
            }
        }

        private async void ProcessStarted(object? sender, EventArgs e)
        {
            var ev = (EventArrivedEventArgs)e;

            // Получаем объект процесса.
            ManagementBaseObject targetInstance = (ManagementBaseObject)ev.NewEvent["TargetInstance"];

            // Выводим информацию о новом процессе.
            var msg = $"Новый процесс: {targetInstance["Name"]}, ID: {targetInstance["ProcessId"]}";

            await _ui.SendNotification(msg);

            _logger.LogInformation(msg);
        }

        private async Task EndlessProcess(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Процесс стартовал");

            while (!cancellationToken.IsCancellationRequested)
            {
                _counter++;

                _logger.LogInformation($"{_counter}");

                await Task.Delay(TimerInterval, cancellationToken);
            }

            _logger.LogInformation("Процесс завершен");
        }

        #region IDisposable

        private bool _disposedValue;

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    // TODO: dispose managed state (managed objects)
                    _cancellationTokenSource?.Dispose();
                    _cancellationTokenSource = null;
                }

                // TODO: free unmanaged resources (unmanaged objects) and override finalizer
                // TODO: set large fields to null
                _disposedValue = true;
            }
        }

        // // TODO: override finalizer only if 'Dispose(bool disposing)' has code to free unmanaged resources
        // ~MyApp()
        // {
        //     // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        //     Dispose(disposing: false);
        // }

        #endregion IDisposable
    }
}