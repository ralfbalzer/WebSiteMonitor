using WebSiteMonitor.Models;

namespace WebSiteMonitor.Services;

public sealed class WebsiteStatusTracker
{
    private readonly object _lock = new();
    private readonly Dictionary<string, WebsiteCheckStatus> _statuses = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _websiteOrder = [];

    public void SetWebsites(IEnumerable<string> websites)
    {
        var websiteList = websites.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var websiteSet = new HashSet<string>(websiteList, StringComparer.OrdinalIgnoreCase);

        lock (_lock)
        {
            foreach (var website in _websiteOrder.Where(website => !websiteSet.Contains(website)).ToArray())
            {
                _websiteOrder.Remove(website);
                _statuses.Remove(website);
            }

            foreach (var website in websiteList)
            {
                if (_statuses.TryGetValue(website, out var existingStatus))
                {
                    _statuses[website] = existingStatus with { Website = website };
                    continue;
                }

                _statuses.Add(website, new WebsiteCheckStatus(website, WebsiteCheckState.NotChecked, null));
            }

            _websiteOrder.Clear();
            _websiteOrder.AddRange(websiteList);
        }
    }

    public void RecordCheck(string website, WebsiteCheckState state, DateTimeOffset checkedAt)
    {
        lock (_lock)
        {
            if (!_statuses.ContainsKey(website))
            {
                _websiteOrder.Add(website);
            }

            _statuses[website] = new WebsiteCheckStatus(website, state, checkedAt);
        }
    }

    public IReadOnlyList<WebsiteCheckStatus> GetSnapshot()
    {
        lock (_lock)
        {
            return _websiteOrder.Select(website => _statuses[website]).ToArray();
        }
    }
}