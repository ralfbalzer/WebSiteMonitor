namespace WebSiteMonitor.Models;

public sealed class MonitorSettings
{
    public List<string> Websites { get; set; } = [];

    public int IntervalSeconds { get; set; } = 60;

    public bool StartMonitoringOnStartup { get; set; }

    public string SmtpServer { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public bool SmtpUseSsl { get; set; } = true;

    public string SmtpUsername { get; set; } = string.Empty;

    public string SmtpPassword { get; set; } = string.Empty;

    public string EmailRecipient { get; set; } = string.Empty;

    public MonitorSettings NormalizeAndValidate()
    {
        if (IntervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(IntervalSeconds), "The monitoring interval must be greater than zero.");
        }

        if (SmtpPort is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(SmtpPort), "The SMTP port must be between 1 and 65535.");
        }

        var websites = new List<string>();
        var uniqueWebsites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in Websites)
        {
            var website = value.Trim();
            if (website.Length == 0)
            {
                continue;
            }

            if (!Uri.TryCreate(website, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException($"'{website}' is not a valid HTTP or HTTPS website.", nameof(Websites));
            }

            var normalizedWebsite = uri.AbsoluteUri;
            if (uniqueWebsites.Add(normalizedWebsite))
            {
                websites.Add(normalizedWebsite);
            }
        }

        return new MonitorSettings
        {
            Websites = websites,
            IntervalSeconds = IntervalSeconds,
            StartMonitoringOnStartup = StartMonitoringOnStartup,
            SmtpServer = SmtpServer.Trim(),
            SmtpPort = SmtpPort,
            SmtpUseSsl = SmtpUseSsl,
            SmtpUsername = SmtpUsername.Trim(),
            SmtpPassword = SmtpPassword,
            EmailRecipient = EmailRecipient.Trim()
        };
    }
}