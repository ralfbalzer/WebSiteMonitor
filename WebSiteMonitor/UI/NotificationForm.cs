namespace WebSiteMonitor.UI;

public sealed class NotificationForm : Form
{
    private const int NotificationLifetimeMilliseconds = 10000;
    private const int NotificationSpacing = 12;
    private const int ExtendedStyleNoActivate = 0x08000000;
    private const int ExtendedStyleToolWindow = 0x00000080;
    private static readonly List<NotificationForm> ActiveNotifications = [];

    private readonly System.Windows.Forms.Timer _closeTimer = new() { Interval = NotificationLifetimeMilliseconds };
    private readonly Bitmap _applicationIcon;
    private Screen _screen = Screen.FromPoint(Cursor.Position);

    public NotificationForm(string title, string message, ToolTipIcon severity)
    {
        NotificationTitle = title;
        NotificationMessage = message;

        var accentColor = severity == ToolTipIcon.Warning ? Color.DarkOrange : Color.ForestGreen;
        BackColor = severity == ToolTipIcon.Warning ? Color.FromArgb(255, 247, 235) : Color.FromArgb(239, 248, 239);
        ForeColor = Color.FromArgb(35, 35, 35);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ClientSize = new Size(380, 116);
        Text = title;

        _applicationIcon = LoadApplicationIcon();
        Controls.Add(new PictureBox
        {
            Image = _applicationIcon,
            Location = new Point(18, 22),
            Size = new Size(40, 40),
            SizeMode = PictureBoxSizeMode.Zoom
        });
        Controls.Add(new Label
        {
            AutoEllipsis = true,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = accentColor,
            Location = new Point(72, 17),
            Size = new Size(288, 25),
            Text = title
        });
        Controls.Add(new Label
        {
            AutoEllipsis = true,
            Location = new Point(72, 43),
            Size = new Size(288, 58),
            Text = message
        });
        Paint += (_, eventArgs) =>
        {
            using var pen = new Pen(accentColor, 2);
            eventArgs.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 3, ClientSize.Height - 3);
        };

        _closeTimer.Tick += (_, _) => Close();
        Shown += OnNotificationShown;
        FormClosed += OnNotificationClosed;
    }

    public string NotificationTitle { get; }
    public string NotificationMessage { get; }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var createParams = base.CreateParams;
            createParams.ExStyle |= ExtendedStyleNoActivate | ExtendedStyleToolWindow;
            return createParams;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _closeTimer.Dispose();
            _applicationIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    private static Bitmap LoadApplicationIcon()
    {
        try
        {
            using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            return (icon ?? SystemIcons.Application).ToBitmap();
        }
        catch
        {
            return SystemIcons.Application.ToBitmap();
        }
    }

    private void OnNotificationShown(object? sender, EventArgs eventArgs)
    {
        _screen = Screen.FromPoint(Cursor.Position);
        ActiveNotifications.Add(this);
        PositionActiveNotifications();
        _closeTimer.Start();
    }

    private void OnNotificationClosed(object? sender, FormClosedEventArgs eventArgs)
    {
        ActiveNotifications.Remove(this);
        PositionActiveNotifications();
    }

    private static void PositionActiveNotifications()
    {
        foreach (var screenGroup in ActiveNotifications.GroupBy(notification => notification._screen))
        {
            var notifications = screenGroup.ToList();
            var workingArea = screenGroup.Key.WorkingArea;
            for (var index = 0; index < notifications.Count; index++)
            {
                var notification = notifications[index];
                var x = workingArea.Right - notification.Width - NotificationSpacing;
                var y = workingArea.Bottom - NotificationSpacing - (index + 1) * (notification.Height + NotificationSpacing);
                notification.Location = new Point(Math.Max(workingArea.Left, x), Math.Max(workingArea.Top, y));
            }
        }
    }
}