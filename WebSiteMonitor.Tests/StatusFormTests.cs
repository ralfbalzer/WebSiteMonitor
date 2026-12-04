using WebSiteMonitor.Models;
using WebSiteMonitor.Services;
using WebSiteMonitor.UI;
using Xunit;

namespace WebSiteMonitor.Tests;

public sealed class StatusFormTests
{
    [Fact]
    public void CreatingListViewHandleKeepsGeneratedStatusIconsValid()
    {
        Exception? creationException = null;
        var thread = new Thread(() =>
        {
            try
            {
                var statusTracker = new WebsiteStatusTracker();
                statusTracker.SetWebsites(["https://success.example/", "https://warning.example/", "https://failure.example/"]);
                statusTracker.RecordCheck("https://success.example/", WebsiteCheckState.Success, DateTimeOffset.Now);
                statusTracker.RecordCheck("https://warning.example/", WebsiteCheckState.Warning, DateTimeOffset.Now);
                statusTracker.RecordCheck("https://failure.example/", WebsiteCheckState.Failure, DateTimeOffset.Now);

                using var form = new StatusForm(statusTracker);
                form.Show();
                _ = form.Controls[0].Handle;
                form.Close();
            }
            catch (Exception exception)
            {
                creationException = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "Status form handle creation timed out.");
        Assert.Null(creationException);
    }
}