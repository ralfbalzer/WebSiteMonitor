using WebSiteMonitor.Models;
using WebSiteMonitor.Services;

namespace WebSiteMonitor.UI;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore = new();
    private readonly StartupRegistration _startupRegistration = new();
    private readonly HttpClient _httpClient = new();
    private readonly WebsiteStatusTracker _statusTracker = new();
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon? _ownedNotifyIcon;
    private readonly Control _uiDispatcher = new();
    private readonly ToolStripMenuItem _startMenuItem;
    private readonly ToolStripMenuItem _stopMenuItem;
    private MonitorSettings _settings;
    private StatusForm? _statusForm;
    private CancellationTokenSource? _monitorCancellation;
    private Task? _monitorTask;

    public TrayApplicationContext()
    {
        _settings = _settingsStore.Load();
        _statusTracker.SetWebsites(_settings.Websites);
        _ = _uiDispatcher.Handle;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings...", null, (_, _) => OpenSettings());
        _startMenuItem = new ToolStripMenuItem("Start monitoring", null, (_, _) => StartMonitoring());
        _stopMenuItem = new ToolStripMenuItem("Stop monitoring", null, async (_, _) => await StopMonitoringAsync());
        menu.Items.Add(_startMenuItem);
        menu.Items.Add(_stopMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, async (_, _) => await ExitAsync());

        _ownedNotifyIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        _notifyIcon = new NotifyIcon
        {
            Icon = _ownedNotifyIcon ?? SystemIcons.Application,
            Text = "Website Monitor",
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.MouseClick += OnNotifyIconMouseClick;

        try
        {
            _startupRegistration.Synchronize(_settings.StartMonitoringOnStartup, Application.ExecutablePath);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Unable to update Windows startup registration: {exception.Message}", "Website Monitor", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        if (_settings.StartMonitoringOnStartup)
        {
            StartMonitoring();
        }

        UpdateMenuState();
    }

    private bool IsMonitoring => _monitorTask is { IsCompleted: false } && _monitorCancellation is { IsCancellationRequested: false };

    private void StartMonitoring()
    {
        if (IsMonitoring)
        {
            return;
        }

        if (_settings.Websites.Count == 0)
        {
            MessageBox.Show("Add at least one website in Settings before starting monitoring.", "Website Monitor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _monitorCancellation?.Dispose();
        _monitorCancellation = new CancellationTokenSource();
        var cancellationToken = _monitorCancellation.Token;
        var settings = _settings;
        var monitor = new WebsiteMonitor(_httpClient, new AlertService(_notifyIcon, _uiDispatcher, settings), statusTracker: _statusTracker);
        _monitorTask = Task.Run(() => monitor.RunAsync(settings, cancellationToken));
        UpdateMenuState();
    }

    private async Task StopMonitoringAsync()
    {
        if (_monitorCancellation is null)
        {
            UpdateMenuState();
            return;
        }

        _monitorCancellation.Cancel();
        if (_monitorTask is not null)
        {
            try
            {
                await _monitorTask;
            }
            catch (OperationCanceledException)
            {
                // Expected when stopping the monitor.
            }
        }

        _monitorCancellation.Dispose();
        _monitorCancellation = null;
        _monitorTask = null;
        UpdateMenuState();
    }

    private async void OpenSettings()
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog() != DialogResult.OK || form.SavedSettings is null)
        {
            return;
        }

        try
        {
            _startupRegistration.Synchronize(form.SavedSettings.StartMonitoringOnStartup, Application.ExecutablePath);
            try
            {
                _settingsStore.Save(form.SavedSettings);
            }
            catch
            {
                _startupRegistration.Synchronize(_settings.StartMonitoringOnStartup, Application.ExecutablePath);
                throw;
            }

            var restartMonitoring = IsMonitoring;
            if (restartMonitoring)
            {
                await StopMonitoringAsync();
            }

            _settings = form.SavedSettings;
            _statusTracker.SetWebsites(_settings.Websites);
            if (restartMonitoring)
            {
                StartMonitoring();
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Unable to save settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ExitAsync()
    {
        await StopMonitoringAsync();
        _statusForm?.Close();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _ownedNotifyIcon?.Dispose();
        _uiDispatcher.Dispose();
        _httpClient.Dispose();
        ExitThread();
    }

    private void UpdateMenuState()
    {
        _startMenuItem.Enabled = !IsMonitoring;
        _stopMenuItem.Enabled = IsMonitoring;
    }

    private void OnNotifyIconMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_statusForm is { IsDisposed: false } existingForm)
        {
            if (existingForm.WindowState == FormWindowState.Minimized)
            {
                existingForm.WindowState = FormWindowState.Normal;
            }

            existingForm.Activate();
            return;
        }

        var statusForm = new StatusForm(_statusTracker);
        _statusForm = statusForm;
        statusForm.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_statusForm, statusForm))
            {
                _statusForm = null;
            }
        };
        statusForm.Show();
    }
}