using System.Net;
using WebSiteMonitor.Models;
using WebSiteMonitor.Services;
using Xunit;

namespace WebSiteMonitor.Tests;

public sealed class WebsiteMonitorTests
{
    private const string Website = "https://example.com/";

    [Fact]
    public async Task FirstFailureFollowedBySuccessDoesNotAlert()
    {
        var alerts = new RecordingAlertService();
        var delays = new List<TimeSpan>();
        var statusTracker = new WebsiteStatusTracker();
        using var client = CreateClient(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
        var monitor = CreateMonitor(client, alerts, delays, statusTracker);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        Assert.Empty(alerts.UnreachableWebsites);
        Assert.Empty(alerts.Recoveries);
        Assert.Equal([TimeSpan.FromSeconds(30)], delays);
        var status = Assert.Single(statusTracker.GetSnapshot());
        Assert.Equal(WebsiteCheckState.Success, status.State);
        Assert.NotNull(status.LastCheckedAt);
    }

    [Fact]
    public async Task SuccessfulFirstCheckRecordsGreenStatusAndTimestamp()
    {
        var statusTracker = new WebsiteStatusTracker();
        using var client = CreateClient(HttpStatusCode.OK);
        var monitor = new WebsiteMonitor(client, new RecordingAlertService(), statusTracker: statusTracker);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        var status = Assert.Single(statusTracker.GetSnapshot());
        Assert.Equal(WebsiteCheckState.Success, status.State);
        Assert.NotNull(status.LastCheckedAt);
    }

    [Fact]
    public async Task FirstFailureRecordsWarningBeforeRetryAndRetrySuccessRecordsGreen()
    {
        var alerts = new RecordingAlertService();
        var statusTracker = new WebsiteStatusTracker();
        using var client = CreateClient(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
        var monitor = new WebsiteMonitor(client, alerts, (_, _) =>
        {
            var statusDuringRetry = Assert.Single(statusTracker.GetSnapshot());
            Assert.Equal(WebsiteCheckState.Warning, statusDuringRetry.State);
            Assert.NotNull(statusDuringRetry.LastCheckedAt);
            return Task.CompletedTask;
        }, statusTracker);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        var finalStatus = Assert.Single(statusTracker.GetSnapshot());
        Assert.Equal(WebsiteCheckState.Success, finalStatus.State);
        Assert.NotNull(finalStatus.LastCheckedAt);
    }

    [Fact]
    public async Task TwoFailuresAlertOnceAndContinuedFailureIsSuppressed()
    {
        var alerts = new RecordingAlertService();
        var delays = new List<TimeSpan>();
        var statusTracker = new WebsiteStatusTracker();
        using var client = CreateClient(HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError, HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError);
        var monitor = CreateMonitor(client, alerts, delays, statusTracker);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);
        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        Assert.Equal([Website], alerts.UnreachableWebsites);
        Assert.Equal(2, delays.Count);
        Assert.All(delays, delay => Assert.Equal(TimeSpan.FromSeconds(30), delay));
        var status = Assert.Single(statusTracker.GetSnapshot());
        Assert.Equal(WebsiteCheckState.Failure, status.State);
        Assert.NotNull(status.LastCheckedAt);
    }

    [Fact]
    public async Task RecoveryResetsOutageStateAndAllowsAnotherAlert()
    {
        var alerts = new RecordingAlertService();
        var delays = new List<TimeSpan>();
        using var client = CreateClient(HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError, HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError);
        var monitor = CreateMonitor(client, alerts, delays);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);
        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);
        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        Assert.Equal([Website, Website], alerts.UnreachableWebsites);
        Assert.Equal(2, delays.Count);
    }

    [Fact]
    public async Task RecoveryAfterConfirmedOutageAlertsOnceWithDowntime()
    {
        var alerts = new RecordingAlertService();
        var now = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        using var client = CreateClient(HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError, HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError, HttpStatusCode.OK, HttpStatusCode.OK);
        var monitor = new WebsiteMonitor(client, alerts, (_, _) => Task.CompletedTask, utcNow: () => now);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);
        now = now.AddMinutes(4).AddSeconds(12);
        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);
        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);
        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        var recovery = Assert.Single(alerts.Recoveries);
        Assert.Equal(Website, recovery.Website);
        Assert.Equal(TimeSpan.FromMinutes(4).Add(TimeSpan.FromSeconds(12)), recovery.Downtime);
    }

    [Fact]
    public async Task CancellationDuringRetryDoesNotAlert()
    {
        var alerts = new RecordingAlertService();
        using var client = CreateClient(HttpStatusCode.ServiceUnavailable);
        using var cancellation = new CancellationTokenSource();
        var monitor = new WebsiteMonitor(client, alerts, (_, cancellationToken) =>
        {
            cancellation.Cancel();
            return Task.FromCanceled(cancellationToken);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => monitor.CheckWebsiteAsync(Website, cancellation.Token));

        Assert.Empty(alerts.UnreachableWebsites);
    }

    [Fact]
    public async Task FailedResponseBodyIsRetriedAndAlerted()
    {
        var alerts = new RecordingAlertService();
        var delays = new List<TimeSpan>();
        using var client = new HttpClient(new BodyFailureResponseHandler());
        var monitor = CreateMonitor(client, alerts, delays);

        await monitor.CheckWebsiteAsync(Website, CancellationToken.None);

        Assert.Equal([Website], alerts.UnreachableWebsites);
        Assert.Equal([TimeSpan.FromSeconds(30)], delays);
    }

    private static HttpClient CreateClient(params HttpStatusCode[] statuses)
    {
        var responses = new Queue<HttpStatusCode>(statuses);
        return new HttpClient(new QueueResponseHandler(() => responses.Dequeue()));
    }

    private static WebsiteMonitor CreateMonitor(HttpClient client, RecordingAlertService alerts, List<TimeSpan> delays, WebsiteStatusTracker? statusTracker = null)
    {
        return new WebsiteMonitor(client, alerts, (delay, _) =>
        {
            delays.Add(delay);
            return Task.CompletedTask;
        }, statusTracker);
    }

    private sealed class QueueResponseHandler(Func<HttpStatusCode> nextStatus) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(nextStatus()));
        }
    }

    private sealed class BodyFailureResponseHandler : HttpMessageHandler
    {
        private int _requestCount;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _requestCount) == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new FailingHttpContent()
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }

    private sealed class FailingHttpContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            return Task.FromException(new IOException("The response body could not be read."));
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return true;
        }
    }

    private sealed class RecordingAlertService : IAlertService
    {
        public List<string> UnreachableWebsites { get; } = [];
        public List<(string Website, TimeSpan Downtime)> Recoveries { get; } = [];

        public Task NotifyUnreachableAsync(string website, CancellationToken cancellationToken)
        {
            UnreachableWebsites.Add(website);
            return Task.CompletedTask;
        }

        public Task NotifyRecoveredAsync(string website, TimeSpan downtime, CancellationToken cancellationToken)
        {
            Recoveries.Add((website, downtime));
            return Task.CompletedTask;
        }
    }
}