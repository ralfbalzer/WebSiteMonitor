using System.Collections.Concurrent;
using WebSiteMonitor.Models;

namespace WebSiteMonitor.Services;

public interface IAlertService
{
    Task NotifyAsync(string website, CancellationToken cancellationToken);
}
public sealed class WebsiteMonitor
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);
    private readonly HttpClient _httpClient;
    private readonly IAlertService _alertService;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly WebsiteStatusTracker _statusTracker;
    private readonly ConcurrentDictionary<string, byte> _alertedWebsites = new(StringComparer.OrdinalIgnoreCase);

    public WebsiteMonitor(HttpClient httpClient, IAlertService alertService, Func<TimeSpan, CancellationToken, Task>? delayAsync = null, WebsiteStatusTracker? statusTracker = null)
    {
        _httpClient = httpClient;
        _alertService = alertService;
        _delayAsync = delayAsync ?? Task.Delay;
        _statusTracker = statusTracker ?? new WebsiteStatusTracker();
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
        if (await IsReachableAsync(website, cancellationToken))
        {
            _statusTracker.RecordCheck(website, WebsiteCheckState.Success, DateTimeOffset.Now);
            _alertedWebsites.TryRemove(website, out _);
            return;
        }

        _statusTracker.RecordCheck(website, WebsiteCheckState.Warning, DateTimeOffset.Now);
        await _delayAsync(RetryDelay, cancellationToken);
        if (await IsReachableAsync(website, cancellationToken))
        {
            _statusTracker.RecordCheck(website, WebsiteCheckState.Success, DateTimeOffset.Now);
            _alertedWebsites.TryRemove(website, out _);
            return;
        }

        _statusTracker.RecordCheck(website, WebsiteCheckState.Failure, DateTimeOffset.Now);
        if (_alertedWebsites.TryAdd(website, 0))
        {
            try
            {
                await _alertService.NotifyAsync(website, cancellationToken);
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