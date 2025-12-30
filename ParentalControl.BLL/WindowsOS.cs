using ParentalControl.Interfaces;
using System.Diagnostics;
using System.Drawing;
using System.Management;
using System.Windows.Forms;

namespace ParentalControl.BLL
{
    public class WindowsOS : IOperatingSystem
    {
        private ManagementEventWatcher _watcher;

        public event EventHandler OnProcessStarted;

        CancellationToken _cancellationToken;

        public void Start(CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;

            if (_watcher == null)
            {
                // Создаем запрос WMI для отслеживания создания новых процессов.
                string query = @"SELECT * FROM __InstanceCreationEvent WITHIN 1 WHERE TargetInstance ISA 'Win32_Process'";

                // Создаем экземпляр Watcher.
                _watcher = new ManagementEventWatcher(new WqlEventQuery(query));

                // Подписываемся на событие.
                _watcher.EventArrived += ProcessStartedEvent;

                // Начинаем наблюдение.
                _watcher.Start();
            }
        }

        public void Stop()
        {
            if (_watcher != null)
            {
                _watcher.Stop();
                _watcher.EventArrived -= ProcessStartedEvent;
                _watcher = null;
            }
        }

        private void ProcessStartedEvent(object sender, EventArrivedEventArgs e)
        {
            OnProcessStarted?.Invoke(this, e);
        }

        public async Task<string> GetHostName()
        {
            string hostName = Environment.MachineName;
            return hostName;
        }

        public async Task<string[]> GetProcesses()
        {
            Process[] processes = Process.GetProcesses();

            return processes
                .Select(p => p.ProcessName)
                .ToArray();
        }

        public async Task<Bitmap[]> GetScreenshot()
        {
            //Screen? primaryScreen = Screen.PrimaryScreen;
            Screen[] allScreens = Screen.AllScreens;

            var screenshotList = new List<Bitmap>();

            foreach (Screen screen in allScreens)
            {
                var screenshot = new Bitmap(screen.Bounds.Width, screen.Bounds.Height);
                
                using (Graphics graphics = Graphics.FromImage(screenshot))
                {
                    graphics.CopyFromScreen(
                        screen.Bounds.Left,
                        screen.Bounds.Top,
                        0,
                        0,
                        screen.Bounds.Size);

                    //bmp.Save("screenshot.png");  // saves the image
                    screenshotList.Add(screenshot);
                }
            }

            return screenshotList.ToArray();
        }
    }
}
