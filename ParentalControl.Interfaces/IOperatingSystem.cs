using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParentalControl.Interfaces
{
    public interface IOperatingSystem
    {
        event EventHandler OnProcessStarted;

        Task<string> GetHostName();

        Task<string[]> GetProcesses();

        Task<Bitmap[]> GetScreenshot();

        void Start(CancellationToken cancellationToken);
        void Stop();
    }
}
