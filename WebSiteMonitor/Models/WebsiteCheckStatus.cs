namespace WebSiteMonitor.Models;

public enum WebsiteCheckState
{
    NotChecked,
    Success,
    Warning,
    Failure
}

public sealed record WebsiteCheckStatus(string Website, WebsiteCheckState State, DateTimeOffset? LastCheckedAt);