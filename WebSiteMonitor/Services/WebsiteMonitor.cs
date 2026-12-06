using System.Collections.Concurrent;
using WebSiteMonitor.Models;

namespace WebSiteMonitor.Services;

public interface IAlertService
{
    Task NotifyUnreachableAsync(string website, CancellationToken cancellationToken);
    Task NotifyRecoveredAsync(string website, TimeSpan downtime, CancellationToken cancellationToken);
}
public sealed class WebsiteMonitor
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);
    private readonly HttpClient _httpClient;
    private readonly IAlertService _alertService;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly WebsiteStatusTracker _statusTracker;
    private readonly Func<DateTimeOffset> _utcNow;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _outages = new(StringComparer.OrdinalIgnoreCase);

    public WebsiteMonitor(HttpClient httpClient, IAlertService alertService, Func<TimeSpan, CancellationToken, Task>? delayAsync = null, WebsiteStatusTracker? statusTracker = null, Func<DateTimeOffset>? utcNow = null)
    {
        _httpClient = httpClient;
        _alertService = alertService;
        _delayAsync = delayAsync ?? Task.Delay;
        _statusTracker = statusTracker ?? new WebsiteStatusTracker();
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
    }

    public async Task RunAsync(MonitorSettings settings, CancellationToken cancellationToken)
    {
        var normalizedSettings = settings.NormalizeAndValidate();
        var interval = TimeSpan.FromSeconds(normalizedSettings.IntervalSeconds);
        _statusTracker.SetWebsites(normalizedSettings.Websites);

        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.WhenAll(normalizedSettings.Websites.Select(website => CheckWebsiteAsync(website, cancellationToken)));
            await _delayAsync(interval, cancellationToken);
        }
    }

    public async Task CheckWebsiteAsync(string website, CancellationToken cancellationToken)
    {
        var firstFailureAt = _utcNow();
        if (await IsReachableAsync(website, cancellationToken))
        {
            _statusTracker.RecordCheck(website, WebsiteCheckState.Success, _utcNow());
            await NotifyRecoveryIfNeededAsync(website, cancellationToken);
            return;
        }

        _statusTracker.RecordCheck(website, WebsiteCheckState.Warning, firstFailureAt);
        await _delayAsync(RetryDelay, cancellationToken);
        if (await IsReachableAsync(website, cancellationToken))
        {
            _statusTracker.RecordCheck(website, WebsiteCheckState.Success, _utcNow());
            await NotifyRecoveryIfNeededAsync(website, cancellationToken);
            return;
        }

        _statusTracker.RecordCheck(website, WebsiteCheckState.Failure, _utcNow());
        if (_outages.TryAdd(website, firstFailureAt))
        {
            try
            {
                await _alertService.NotifyUnreachableAsync(website, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                // Alert delivery must not terminate monitoring or repeat the same outage alert.
            }
        }
    }

    private async Task NotifyRecoveryIfNeededAsync(string website, CancellationToken cancellationToken)
    {
        if (!_outages.TryRemove(website, out var outageStartedAt))
        {
            return;
        }

        var downtime = _utcNow() - outageStartedAt;
        if (downtime < TimeSpan.Zero)
        {
            downtime = TimeSpan.Zero;
        }

        try
        {
            await _alertService.NotifyRecoveredAsync(website, downtime, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // Recovery alert delivery must not terminate monitoring or repeat the notification.
        }
    }

    private async Task<bool> IsReachableAsync(string website, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(website, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}