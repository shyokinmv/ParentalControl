using System.Drawing;

namespace ParentalControl.Interfaces
{
    public interface IUserInterface
    {
        event EventHandler<MyEventArgs> OnGetScreenshotRequest;

        event EventHandler<MyEventArgs> OnGetProcessListRequest;

        Task SendNotification(string message);
        Task SendNotification(Bitmap screenshot, string caption);
        Task Start(CancellationToken cancellationToken);

        Task Stop();
    }
}
