using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WebSiteMonitor.Models;

namespace WebSiteMonitor.Services;

public sealed class SettingsStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("WebSiteMonitor SMTP credentials v1");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _settingsPath;

    public SettingsStore(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WebSiteMonitor", "settings.json");
    }

    public MonitorSettings Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return new MonitorSettings();
        }

        try
        {
            var stored = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(_settingsPath));
            if (stored is null)
            {
                return new MonitorSettings();
            }

            var settings = new MonitorSettings
            {
                Websites = stored.Websites ?? [],
                IntervalSeconds = stored.IntervalSeconds,
                StartMonitoringOnStartup = stored.StartMonitoringOnStartup,
                SmtpServer = stored.SmtpServer ?? string.Empty,
                SmtpPort = stored.SmtpPort,
                SmtpUseSsl = stored.SmtpUseSsl,
                EmailRecipient = stored.EmailRecipient ?? string.Empty
            };

            if (!string.IsNullOrWhiteSpace(stored.ProtectedCredentials))
            {
                try
                {
                    var protectedBytes = Convert.FromBase64String(stored.ProtectedCredentials);
                    var credentialsBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
                    try
                    {
                        var credentials = JsonSerializer.Deserialize<StoredCredentials>(credentialsBytes);
                        settings.SmtpUsername = credentials?.Username ?? string.Empty;
                        settings.SmtpPassword = credentials?.Password ?? string.Empty;
                    }
                    finally
                    {
                        CryptographicOperations.ZeroMemory(credentialsBytes);
                    }
                }
                catch (CryptographicException)
                {
                    // Credentials protected for another Windows user are intentionally unavailable.
                }
                catch (FormatException)
                {
                    // Ignore invalid credential ciphertext and let the user re-enter credentials.
                }
                catch (JsonException)
                {
                    // Ignore invalid credential payloads and let the user re-enter credentials.
                }
            }

            return settings.NormalizeAndValidate();
        }
        catch (JsonException)
        {
            return new MonitorSettings();
        }
        catch (ArgumentException)
        {
            return new MonitorSettings();
        }
    }

    public void Save(MonitorSettings settings)
    {
        var normalizedSettings = settings.NormalizeAndValidate();
        var credentials = JsonSerializer.SerializeToUtf8Bytes(new StoredCredentials
        {
            Username = normalizedSettings.SmtpUsername,
            Password = normalizedSettings.SmtpPassword
        });

        string protectedCredentials;
        try
        {
            protectedCredentials = Convert.ToBase64String(ProtectedData.Protect(credentials, Entropy, DataProtectionScope.CurrentUser));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(credentials);
        }

        var stored = new StoredSettings
        {
            Websites = normalizedSettings.Websites,
            IntervalSeconds = normalizedSettings.IntervalSeconds,
            StartMonitoringOnStartup = normalizedSettings.StartMonitoringOnStartup,
            SmtpServer = normalizedSettings.SmtpServer,
            SmtpPort = normalizedSettings.SmtpPort,
            SmtpUseSsl = normalizedSettings.SmtpUseSsl,
            EmailRecipient = normalizedSettings.EmailRecipient,
            ProtectedCredentials = protectedCredentials
        };

        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = _settingsPath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(stored, JsonOptions));
        File.Move(temporaryPath, _settingsPath, true);
    }

    private sealed class StoredSettings
    {
        public List<string>? Websites { get; set; }
        public int IntervalSeconds { get; set; } = 60;
        public bool StartMonitoringOnStartup { get; set; }
        public string? SmtpServer { get; set; }
        public int SmtpPort { get; set; } = 587;
        public bool SmtpUseSsl { get; set; } = true;
        public string? EmailRecipient { get; set; }
        public string? ProtectedCredentials { get; set; }
    }

    private sealed class StoredCredentials
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}