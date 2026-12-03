namespace SlashOne;

internal sealed partial class MainForm
{
    private readonly NotifyIcon tray = new();
    private readonly ContextMenuStrip quickMenu = new() { ShowImageMargin = false };
    private readonly System.Windows.Forms.Timer hoverTimer = new() { Interval = 350 };
    private Point hoverPoint;
    private bool exiting, trayBusy;
    public bool LanguageChanged { get; private set; }

    private void InitializeTray()
    {
        tray.Icon = Ui.AppIcon;
        tray.Text = "SlashOne";
        quickMenu.Items.Add("整理 / tidy my desktop", null, (_, _) => TrayAction(Arrange));
        var restore = quickMenu.Items.Add("还原 / reverse", null, (_, _) => TrayAction(Undo));
        quickMenu.Items.Add(new ToolStripSeparator());
        quickMenu.Items.Add(Ui.T("打开主窗口", "Open SlashOne"), null, (_, _) =>
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        });
        quickMenu.Items.Add(Ui.T("退出", "Quit SlashOne"), null, (_, _) => { exiting = true; Close(); });
        quickMenu.Opening += (_, e) =>
        {
            e.Cancel = trayBusy || !Enabled;
            restore.Enabled = Storage.HasSnapshot;
        };
        tray.MouseMove += (_, _) =>
        {
            if (quickMenu.Visible || trayBusy || !Enabled) return;
            hoverPoint = Cursor.Position;
            hoverTimer.Start();
        };
        tray.MouseClick += (_, _) => OpenQuickMenu(Cursor.Position);
        hoverTimer.Tick += (_, _) =>
        {
            Point cursor = Cursor.Position;
            if (quickMenu.Visible)
            {
                if (!Rectangle.Inflate(quickMenu.Bounds, 12, 12).Contains(cursor) &&
                    !NearAnchor(cursor)) quickMenu.Close();
                return;
            }
            hoverTimer.Stop();
            if (NearAnchor(cursor)) OpenQuickMenu(cursor);
        };
        quickMenu.Closed += (_, _) => hoverTimer.Stop();
        tray.Visible = true;
    }

    private bool NearAnchor(Point p) =>
        Math.Abs(p.X - hoverPoint.X) <= 12 && Math.Abs(p.Y - hoverPoint.Y) <= 12;

    private void OpenQuickMenu(Point cursor)
    {
        if (quickMenu.Visible || trayBusy || !Enabled) return;
        hoverPoint = cursor;
        quickMenu.Show(cursor, ToolStripDropDownDirection.AboveLeft);
        if (quickMenu.Visible) hoverTimer.Start();
    }

    private void TrayAction(Action action)
    {
        trayBusy = true;
        try
        {
            quickMenu.Close();
            Run(action);
            tray.ShowBalloonTip(2500, "SlashOne", status.Text, ToolTipIcon.Info);
        }
        finally { trayBusy = false; }
    }

    private void ChangeLanguage()
    {
        bool previous = Ui.English;
        if (!Ui.ChooseLanguage(this) || previous == Ui.English) return;
        LanguageChanged = true;
        exiting = true;
        Close();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized) Hide();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !exiting)
        {
            e.Cancel = true;
            Hide();
            tray.ShowBalloonTip(2000, "SlashOne", Ui.T("已收起到通知区域。悬停图标即可整理或还原。",
                "Running in the notification area. Hover over the icon to tidy or restore."), ToolTipIcon.Info);
        }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            hoverTimer.Stop();
            tray.Visible = false;
            tray.Dispose();
            quickMenu.Dispose();
            hoverTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
