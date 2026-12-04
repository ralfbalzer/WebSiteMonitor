using Microsoft.Win32;
using WebSiteMonitor.Services;
using Xunit;

namespace WebSiteMonitor.Tests;

public sealed class StartupRegistrationTests
{
    [Fact]
    public void EnablingStartupCreatesQuotedRunValue()
    {
        var (testKeyPath, runKeyPath) = CreateTestKeyPath();
        const string executablePath = @"C:\Program Files\WebSite Monitor\WebSiteMonitor.exe";

        try
        {
            new StartupRegistration(runKeyPath).Synchronize(true, executablePath);

            using var runKey = Registry.CurrentUser.OpenSubKey(runKeyPath);
            Assert.Equal($"\"{executablePath}\"", runKey?.GetValue("WebSiteMonitor"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(testKeyPath, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void EnablingStartupAgainReplacesStaleExecutablePath()
    {
        var (testKeyPath, runKeyPath) = CreateTestKeyPath();
        const string oldExecutablePath = @"C:\Old Location\WebSiteMonitor.exe";
        const string newExecutablePath = @"C:\New Location\WebSiteMonitor.exe";

        try
        {
            var registration = new StartupRegistration(runKeyPath);
            registration.Synchronize(true, oldExecutablePath);
            registration.Synchronize(true, newExecutablePath);

            using var runKey = Registry.CurrentUser.OpenSubKey(runKeyPath);
            Assert.Equal($"\"{newExecutablePath}\"", runKey?.GetValue("WebSiteMonitor"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(testKeyPath, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void DisablingStartupRemovesRunValueAndCanBeRepeated()
    {
        var (testKeyPath, runKeyPath) = CreateTestKeyPath();
        const string executablePath = @"C:\WebSiteMonitor.exe";

        try
        {
            var registration = new StartupRegistration(runKeyPath);
            registration.Synchronize(true, executablePath);

            registration.Synchronize(false, executablePath);
            registration.Synchronize(false, executablePath);

            using var runKey = Registry.CurrentUser.OpenSubKey(runKeyPath);
            Assert.Null(runKey?.GetValue("WebSiteMonitor"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(testKeyPath, throwOnMissingSubKey: false);
        }
    }

    private static (string TestKeyPath, string RunKeyPath) CreateTestKeyPath()
    {
        var testKeyPath = $@"Software\WebSiteMonitor.Tests\{Guid.NewGuid():N}";
        return (testKeyPath, $@"{testKeyPath}\Run");
    }
}