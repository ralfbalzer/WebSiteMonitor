using WebSiteMonitor.Models;

namespace WebSiteMonitor.UI;

public sealed class SettingsForm : Form
{
    private readonly TextBox _websitesTextBox = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 110 };
    private readonly NumericUpDown _intervalInput = new() { Minimum = 1, Maximum = 86400, Width = 120 };
    private readonly CheckBox _startMonitoringCheckBox = new() { Text = "Start the app and monitoring when Windows starts", AutoSize = true };
    private readonly TextBox _smtpServerTextBox = new();
    private readonly NumericUpDown _smtpPortInput = new() { Minimum = 1, Maximum = 65535, Width = 120 };
    private readonly CheckBox _smtpUseSslCheckBox = new() { Text = "Use SSL/TLS", AutoSize = true };
    private readonly TextBox _smtpUsernameTextBox = new();
    private readonly TextBox _smtpPasswordTextBox = new() { UseSystemPasswordChar = true };
    private readonly TextBox _recipientTextBox = new();

    public SettingsForm(MonitorSettings settings)
    {
        Text = "Website Monitor Settings";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(620, 650);
        Size = new Size(720, 740);
        ShowInTaskbar = true;

        _websitesTextBox.Text = string.Join(Environment.NewLine, settings.Websites);
        _intervalInput.Value = Math.Clamp(settings.IntervalSeconds, (int)_intervalInput.Minimum, (int)_intervalInput.Maximum);
        _startMonitoringCheckBox.Checked = settings.StartMonitoringOnStartup;
        _smtpServerTextBox.Text = settings.SmtpServer;
        _smtpPortInput.Value = Math.Clamp(settings.SmtpPort, (int)_smtpPortInput.Minimum, (int)_smtpPortInput.Maximum);
        _smtpUseSslCheckBox.Checked = settings.SmtpUseSsl;
        _smtpUsernameTextBox.Text = settings.SmtpUsername;
        _smtpPasswordTextBox.Text = settings.SmtpPassword;
        _recipientTextBox.Text = settings.EmailRecipient;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 1,
            Padding = new Padding(14)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label
        {
            Text = "Websites to monitor (one HTTP or HTTPS URL per line):",
            AutoSize = true,
            Margin = new Padding(3, 3, 3, 6)
        });
        _websitesTextBox.Dock = DockStyle.Top;
        layout.Controls.Add(_websitesTextBox);

        var generalSettings = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Padding = new Padding(0, 12, 0, 8) };
        generalSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        generalSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(generalSettings, "Check interval (seconds):", _intervalInput);
        AddRow(generalSettings, string.Empty, _startMonitoringCheckBox);
        layout.Controls.Add(generalSettings);

        var smtpGroup = new GroupBox { Text = "SMTP alert account", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
        var smtpSettings = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top };
        smtpSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        smtpSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ConfigureInput(_smtpServerTextBox);
        ConfigureInput(_smtpUsernameTextBox);
        ConfigureInput(_smtpPasswordTextBox);
        ConfigureInput(_recipientTextBox);
        AddRow(smtpSettings, "Server:", _smtpServerTextBox);
        AddRow(smtpSettings, "Port:", _smtpPortInput);
        AddRow(smtpSettings, string.Empty, _smtpUseSslCheckBox);
        AddRow(smtpSettings, "Login name:", _smtpUsernameTextBox);
        AddRow(smtpSettings, "Password:", _smtpPasswordTextBox);
        AddRow(smtpSettings, "Alert recipient:", _recipientTextBox);
        smtpGroup.Controls.Add(smtpSettings);
        layout.Controls.Add(smtpGroup);

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, Padding = new Padding(0, 12, 0, 0) };
        var saveButton = new Button { Text = "Save", AutoSize = true };
        var cancelButton = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        saveButton.Click += SaveSettings;
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        layout.Controls.Add(buttons);

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    public MonitorSettings? SavedSettings { get; private set; }

    private static void ConfigureInput(Control control)
    {
        control.Dock = DockStyle.Top;
    }

    private static void AddRow(TableLayoutPanel table, string label, Control control)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var title = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 8, 7) };
        table.Controls.Add(title, 0, row);
        control.Margin = new Padding(3, 4, 3, 4);
        table.Controls.Add(control, 1, row);
    }

    private void SaveSettings(object? sender, EventArgs eventArgs)
    {
        try
        {
            SavedSettings = new MonitorSettings
            {
                Websites = _websitesTextBox.Lines.ToList(),
                IntervalSeconds = (int)_intervalInput.Value,
                StartMonitoringOnStartup = _startMonitoringCheckBox.Checked,
                SmtpServer = _smtpServerTextBox.Text,
                SmtpPort = (int)_smtpPortInput.Value,
                SmtpUseSsl = _smtpUseSslCheckBox.Checked,
                SmtpUsername = _smtpUsernameTextBox.Text,
                SmtpPassword = _smtpPasswordTextBox.Text,
                EmailRecipient = _recipientTextBox.Text
            }.NormalizeAndValidate();

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(this, exception.Message, "Invalid settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}