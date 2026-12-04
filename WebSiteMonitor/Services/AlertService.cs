using System.Net;
using System.Net.Mail;
using WebSiteMonitor.Models;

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

    public async Task NotifyAsync(string website, CancellationToken cancellationToken)
    {
        ShowBalloon(website);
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

    private void ShowBalloon(string website)
    {
        void Show()
        {
            if (!_notifyIcon.Visible)
            {
                return;
            }

            _notifyIcon.BalloonTipTitle = "Website unavailable";
            _notifyIcon.BalloonTipText = $"{website} failed twice and cannot be reached.";
            _notifyIcon.BalloonTipIcon = ToolTipIcon.Warning;
            _notifyIcon.ShowBalloonTip(10000);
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