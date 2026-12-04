using System.Drawing.Drawing2D;
using WebSiteMonitor.Models;
using WebSiteMonitor.Services;

namespace WebSiteMonitor.UI;

public sealed class StatusForm : Form
{
    private readonly WebsiteStatusTracker _statusTracker;
    private readonly ListView _websiteList = new();
    private readonly ImageList _statusIcons = new();
    private readonly List<Bitmap> _statusIconBitmaps = [];
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 1000 };

    public StatusForm(WebsiteStatusTracker statusTracker)
    {
        _statusTracker = statusTracker;
        Text = "Website Monitor Status";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(820, 380);
        MinimumSize = new Size(620, 280);

        _statusIcons.ImageSize = new Size(16, 16);
        _statusIcons.ColorDepth = ColorDepth.Depth32Bit;
        AddStatusIcons();

        _websiteList.Dock = DockStyle.Fill;
        _websiteList.View = View.Details;
        _websiteList.FullRowSelect = true;
        _websiteList.GridLines = true;
        _websiteList.HideSelection = false;
        _websiteList.SmallImageList = _statusIcons;
        _websiteList.Columns.Add("Website", 450);
        _websiteList.Columns.Add("Last checked", 170);
        _websiteList.Columns.Add("Status", 160);
        Controls.Add(_websiteList);

        _refreshTimer.Tick += (_, _) => RefreshWebsites();
        _refreshTimer.Start();
        FormClosed += (_, _) =>
        {
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
            _statusIcons.Dispose();
            foreach (var bitmap in _statusIconBitmaps)
            {
                bitmap.Dispose();
            }
        };

        RefreshWebsites();
    }

    private void AddStatusIcons()
    {
        var successIcon = CreateSuccessIcon();
        var warningIcon = CreateWarningIcon();
        var failureIcon = CreateFailureIcon();
        _statusIconBitmaps.AddRange([successIcon, warningIcon, failureIcon]);
        _statusIcons.Images.Add("success", successIcon);
        _statusIcons.Images.Add("warning", warningIcon);
        _statusIcons.Images.Add("failure", failureIcon);
    }

    private void RefreshWebsites()
    {
        _websiteList.BeginUpdate();
        _websiteList.Items.Clear();
        foreach (var status in _statusTracker.GetSnapshot())
        {
            var item = new ListViewItem(status.Website)
            {
                ImageKey = GetImageKey(status.State)
            };
            item.SubItems.Add(status.LastCheckedAt?.ToLocalTime().ToString("g") ?? "Not checked yet");
            item.SubItems.Add(GetStateText(status.State));
            _websiteList.Items.Add(item);
        }

        _websiteList.EndUpdate();
    }

    private static string GetStateText(WebsiteCheckState state)
    {
        return state switch
        {
            WebsiteCheckState.Success => "Reachable",
            WebsiteCheckState.Warning => "Retrying",
            WebsiteCheckState.Failure => "Unavailable",
            _ => "Not checked"
        };
    }

    private static string GetImageKey(WebsiteCheckState state)
    {
        return state switch
        {
            WebsiteCheckState.Success => "success",
            WebsiteCheckState.Warning => "warning",
            WebsiteCheckState.Failure => "failure",
            _ => string.Empty
        };
    }

    private static Bitmap CreateSuccessIcon()
    {
        var bitmap = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        using var pen = new Pen(Color.ForestGreen, 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawLines(pen, [new Point(2, 8), new Point(6, 12), new Point(14, 3)]);
        return bitmap;
    }

    private static Bitmap CreateWarningIcon()
    {
        var bitmap = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        Point[] triangle = [new(8, 1), new(15, 14), new(1, 14)];
        using var fill = new SolidBrush(Color.Orange);
        using var outline = new Pen(Color.DarkOrange, 1.2f);
        graphics.FillPolygon(fill, triangle);
        graphics.DrawPolygon(outline, triangle);
        using var mark = new Pen(Color.White, 1.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawLine(mark, 8, 5, 8, 9);
        using var dot = new SolidBrush(Color.White);
        graphics.FillEllipse(dot, 7, 10, 2, 2);
        return bitmap;
    }

    private static Bitmap CreateFailureIcon()
    {
        var bitmap = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        Point[] stopSign =
        [
            new(5, 1), new(11, 1), new(15, 5), new(15, 11),
            new(11, 15), new(5, 15), new(1, 11), new(1, 5)
        ];
        using var fill = new SolidBrush(Color.Firebrick);
        using var outline = new Pen(Color.White, 1.2f);
        graphics.FillPolygon(fill, stopSign);
        graphics.DrawPolygon(outline, stopSign);
        using var font = new Font(FontFamily.GenericSansSerif, 3.4f, FontStyle.Bold, GraphicsUnit.Point);
        using var text = new SolidBrush(Color.White);
        var size = graphics.MeasureString("STOP", font);
        graphics.DrawString("STOP", font, text, (16 - size.Width) / 2, (16 - size.Height) / 2);
        return bitmap;
    }
}