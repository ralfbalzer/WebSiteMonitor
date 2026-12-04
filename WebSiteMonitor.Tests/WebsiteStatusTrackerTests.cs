using WebSiteMonitor.Models;
using WebSiteMonitor.Services;
using Xunit;

namespace WebSiteMonitor.Tests;

public sealed class WebsiteStatusTrackerTests
{
    [Fact]
    public void ConfiguredWebsitesStartAsNotChecked()
    {
        var tracker = new WebsiteStatusTracker();
        tracker.SetWebsites(["https://one.example/", "https://two.example/"]);

        var statuses = tracker.GetSnapshot();

        Assert.Collection(statuses,
            status =>
            {
                Assert.Equal("https://one.example/", status.Website);
                Assert.Equal(WebsiteCheckState.NotChecked, status.State);
                Assert.Null(status.LastCheckedAt);
            },
            status =>
            {
                Assert.Equal("https://two.example/", status.Website);
                Assert.Equal(WebsiteCheckState.NotChecked, status.State);
                Assert.Null(status.LastCheckedAt);
            });
    }

    [Fact]
    public void ReconcileRemovesOldWebsitesAndKeepsStatusForRetainedWebsites()
    {
        var checkedAt = DateTimeOffset.UtcNow;
        var tracker = new WebsiteStatusTracker();
        tracker.SetWebsites(["https://one.example/", "https://removed.example/"]);
        tracker.RecordCheck("https://one.example/", WebsiteCheckState.Success, checkedAt);

        tracker.SetWebsites(["https://one.example/", "https://added.example/"]);

        Assert.Collection(tracker.GetSnapshot(),
            status =>
            {
                Assert.Equal("https://one.example/", status.Website);
                Assert.Equal(WebsiteCheckState.Success, status.State);
                Assert.Equal(checkedAt, status.LastCheckedAt);
            },
            status =>
            {
                Assert.Equal("https://added.example/", status.Website);
                Assert.Equal(WebsiteCheckState.NotChecked, status.State);
                Assert.Null(status.LastCheckedAt);
            });
    }
}