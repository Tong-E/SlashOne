namespace SlashOne;

internal sealed class RegionBoard : Panel
{
    private static readonly Color[] Palette = [Color.FromArgb(59, 92, 164), Color.FromArgb(255, 218, 175),
        Color.FromArgb(251, 230, 159), Color.FromArgb(189, 226, 196), Color.FromArgb(245, 202, 210),
        Color.FromArgb(212, 222, 235)];
    private Profile? profile;
    private readonly Font tileFont = new("Microsoft YaHei UI", 12, FontStyle.Bold);
    public event Action<int>? Picked;

    public RegionBoard()
    {
        Dock = DockStyle.Fill;
        DoubleBuffered = true;
        Resize += (_, _) => PositionTiles();
    }

    public void ShowProfile(Profile value, int selected = -1)
    {
        profile = value;
        SuspendLayout();
        while (Controls.Count < value.AreaCount)
        {
            int id = Controls.Count;
            var button = new Button { FlatStyle = FlatStyle.Flat, Font = tileFont, Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false, AutoEllipsis = true };
            button.Click += (_, _) => Picked?.Invoke(id);
            Controls.Add(button);
        }
        for (int i = 0; i < Controls.Count; i++)
        {
            var tile = (Button)Controls[i];
            tile.Visible = i < value.AreaCount;
            if (i >= value.AreaCount) continue;
            var categories = value.Zones.Where(pair => pair.Value.Cell == i).Select(pair => pair.Key).ToList();
            var labels = categories.Select(SlashOne.Layout.Label)
                .Concat(value.Extensions.Where(pair => pair.Value.Cell == i).Select(pair => pair.Key)).ToList();
            bool rightEdge = SlashOne.Layout.Region(value, i, 60, 60).Right == 60;
            var rule = value.ArrangementFor(i);
            string Describe(bool shortcut)
            {
                var order = rule.Resolve(shortcut, rightEdge);
                return (order.Columns ? Ui.T("按列", "Columns") : Ui.T("按行", "Rows")) + " · " + (order.Right ? Ui.T("右对齐", "Align right") : Ui.T("左对齐", "Align left"));
            }
            bool shortcuts = categories.Contains(Category.Shortcuts);
            string direction = Describe(shortcuts);
            if (shortcuts && labels.Count > 1 && direction != Describe(false))
                direction = Ui.T("快捷方式 ", "Shortcuts: ") + direction + Ui.T("\n其他 ", "\nOther: ") + Describe(false);
            tile.Text = (labels.Count == 0 ? Ui.T("空区域", "Empty region") : string.Join(" · ", labels)) + "\n" + direction;
            if (i == 0)
            {
                string pinned = Ui.T("系统图标优先", "System icons first");
                tile.Text = labels.Count == 0 ? pinned : pinned + "\n" + tile.Text;
            }
            tile.BackColor = Palette[i % Palette.Length];
            tile.ForeColor = i % Palette.Length == 0 ? Color.White : Color.FromArgb(36, 47, 65);
            tile.FlatAppearance.BorderSize = i == selected ? 4 : 0;
            tile.FlatAppearance.BorderColor = Color.FromArgb(24, 42, 68);
        }
        PositionTiles();
        ResumeLayout();
    }

    private void PositionTiles()
    {
        if (profile is null) return;
        for (int i = 0; i < Math.Min(profile.AreaCount, Controls.Count); i++)
        {
            var rect = SlashOne.Layout.Region(profile, i, ClientSize.Width, ClientSize.Height);
            rect.Inflate(-3, -3);
            Controls[i].Bounds = rect;
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) tileFont.Dispose();
    }
}
