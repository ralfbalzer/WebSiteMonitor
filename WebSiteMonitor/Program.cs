using WebSiteMonitor.Services;
using WebSiteMonitor.UI;

using var singleInstanceLock = SingleInstanceLock.TryAcquire(SingleInstanceLock.ApplicationMutexName);
if (singleInstanceLock is null)
{
    MessageBox.Show(
        "WebSiteMonitor is already running.",
        "WebSiteMonitor",
        MessageBoxButtons.OK,
        MessageBoxIcon.Information);
    return;
}

ApplicationConfiguration.Initialize();

Application.Run(new TrayApplicationContext());