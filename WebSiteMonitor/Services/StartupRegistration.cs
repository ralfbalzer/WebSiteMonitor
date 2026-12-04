using Microsoft.Win32;

namespace WebSiteMonitor.Services;

public sealed class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "WebSiteMonitor";
    private readonly string _registryKeyPath;

    public StartupRegistration(string? registryKeyPath = null)
    {
        _registryKeyPath = registryKeyPath ?? RunKeyPath;
    }

    public void Synchronize(bool enabled, string executablePath)
    {
        if (enabled)
        {
            using var runKey = Registry.CurrentUser.CreateSubKey(_registryKeyPath);
            runKey.SetValue(ValueName, $"\"{executablePath}\"", RegistryValueKind.String);
            return;
        }

        using var existingRunKey = Registry.CurrentUser.OpenSubKey(_registryKeyPath, writable: true);
        existingRunKey?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}