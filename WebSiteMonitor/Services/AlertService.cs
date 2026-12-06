using System.Net;
using System.Net.Mail;
using WebSiteMonitor.Models;
using WebSiteMonitor.UI;

namespace WebSiteMonitor.Services;

public sealed class AlertService : IAlertService
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Control _uiDispatcher;
    private readonly MonitorSettings _settings;

    public AlertService(NotifyIcon notifyIcon, Control uiDispatcher, MonitorSettings settings)
    {
        _notifyIcon = notifyIcon;
        _uiDispatcher = uiDispatcher;
        _settings = settings;
    }

    public async Task NotifyUnreachableAsync(string website, CancellationToken cancellationToken)
    {
        ShowNotification("Website unavailable", $"{website} failed twice and cannot be reached.", ToolTipIcon.Warning);
        if (string.IsNullOrWhiteSpace(_settings.SmtpServer) || string.IsNullOrWhiteSpace(_settings.SmtpUsername) || string.IsNullOrWhiteSpace(_settings.SmtpPassword) || string.IsNullOrWhiteSpace(_settings.EmailRecipient))
        {
            return;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(GetFromAddress(_settings.SmtpUsername, _settings.EmailRecipient)),
                Subject = $"Website unreachable: {website}",
                Body = $"The website {website} could not be reached after the retry."
            };
            message.To.Add(new MailAddress(_settings.EmailRecipient));

            using var client = new SmtpClient(_settings.SmtpServer, _settings.SmtpPort)
            {
                EnableSsl = _settings.SmtpUseSsl,
                Credentials = new NetworkCredential(_settings.SmtpUsername, _settings.SmtpPassword)
            };

            await client.SendMailAsync(message, cancellationToken);
        }
        catch
        {
            // Email delivery is independent from the balloon notification and monitoring loop.
        }
    }

    public async Task NotifyRecoveredAsync(string website, TimeSpan downtime, CancellationToken cancellationToken)
    {
        var formattedDowntime = FormatDowntime(downtime);
        ShowNotification("Website reachable again", $"{website} is reachable again after being unavailable for {formattedDowntime}.", ToolTipIcon.Info);
        if (string.IsNullOrWhiteSpace(_settings.SmtpServer) || string.IsNullOrWhiteSpace(_settings.SmtpUsername) || string.IsNullOrWhiteSpace(_settings.SmtpPassword) || string.IsNullOrWhiteSpace(_settings.EmailRecipient))
        {
            return;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(GetFromAddress(_settings.SmtpUsername, _settings.EmailRecipient)),
                Subject = $"Website reachable again: {website}",
                Body = $"The website {website} can be successfully reached again. It was unavailable for {formattedDowntime}."
            };
            message.To.Add(new MailAddress(_settings.EmailRecipient));

            using var client = new SmtpClient(_settings.SmtpServer, _settings.SmtpPort)
            {
                EnableSsl = _settings.SmtpUseSsl,
                Credentials = new NetworkCredential(_settings.SmtpUsername, _settings.SmtpPassword)
            };

            await client.SendMailAsync(message, cancellationToken);
        }
        catch
        {
            // Email delivery is independent from the balloon notification and monitoring loop.
        }
    }

    private void ShowNotification(string title, string text, ToolTipIcon icon)
    {
        void Show()
        {
            if (!_notifyIcon.Visible)
            {
                return;
            }

            new NotificationForm(title, text, icon).Show();
        }

        try
        {
            if (_uiDispatcher.IsDisposed)
            {
                return;
            }

            if (_uiDispatcher.InvokeRequired)
            {
                _uiDispatcher.BeginInvoke((Action)Show);
            }
            else
            {
                Show();
            }
        }
        catch (InvalidOperationException)
        {
            // The UI may be closing while an in-flight monitor check completes.
        }
    }

    private static string FormatDowntime(TimeSpan downtime)
    {
        if (downtime.TotalDays >= 1)
        {
            return $"{(int)downtime.TotalDays}d {downtime.Hours}h {downtime.Minutes}m {downtime.Seconds}s";
        }

        if (downtime.TotalHours >= 1)
        {
            return $"{(int)downtime.TotalHours}h {downtime.Minutes}m {downtime.Seconds}s";
        }

        if (downtime.TotalMinutes >= 1)
        {
            return $"{(int)downtime.TotalMinutes}m {downtime.Seconds}s";
        }

        return $"{Math.Max(0, (int)downtime.TotalSeconds)}s";
    }

    private static string GetFromAddress(string username, string recipient)
    {
        try
        {
            return new MailAddress(username).Address;
        }
        catch (FormatException)
        {
            return new MailAddress(recipient).Address;
        }
    }
}