using System.Windows.Forms;
using WebSiteMonitor.UI;
using Xunit;

namespace WebSiteMonitor.Tests;

public sealed class NotificationFormTests
{
    [Theory]
    [InlineData(ToolTipIcon.Warning, "Website unavailable", "https://unavailable.example/ failed twice.")]
    [InlineData(ToolTipIcon.Info, "Website reachable again", "https://recovered.example/ is reachable again.")]
    public void NotificationFormCreatesHandleAndDisplaysRequestedContent(ToolTipIcon severity, string title, string message)
    {
        Exception? creationException = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new NotificationForm(title, message, severity);
                Assert.Equal(title, form.NotificationTitle);
                Assert.Equal(message, form.NotificationMessage);
                form.Show();
                _ = form.Handle;
                form.Close();
            }
            catch (Exception exception)
            {
                creationException = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "Notification form handle creation timed out.");
        Assert.Null(creationException);
    }
}