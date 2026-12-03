namespace SlashOne;

internal sealed class DesignerForm : Form
{
    private readonly RegionBoard board = new();
    private readonly ComboBox direction = Choice();
    private readonly ComboBox alignment = Choice();
    private readonly ComboBox display = Choice();
    private readonly ComboBox category = Choice();
    private readonly TextBox extensions = new() { Width = 190, PlaceholderText = ".psd, .ai" };
    private readonly Label selection = new() { AutoSize = true };
    private readonly Dictionary<int, Profile> drafts = [];
    private int selected;
    public Profile Result { get; private set; }

    public DesignerForm(Profile profile, Display[] displays, int selected)
    {
        Result = profile with { Zones = new(profile.Zones), Extensions = new(profile.Extensions), Arrangements = new(profile.Arrangements) };
        this.selected = selected;
        Icon = Ui.AppIcon;
        Text = Ui.T("自定义桌面设置", "Customize layout");
        Font = new Font("Microsoft YaHei UI", 10);
        BackColor = Color.FromArgb(247, 249, 252);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(760, 480);
        ClientSize = new Size(920, 550);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(20) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);
        var tools = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        var modes = Choice();
        int[] counts = profile.AreaCount == 9 ? [6, 5, 3, 9] : [6, 5, 3];
        modes.Items.AddRange(counts.Select(n => n switch { 6 => Ui.T("默认 · 六区域", "Default · Six regions"), 5 => Ui.T("五区域", "Five regions"), 3 => Ui.T("三区域", "Three regions"), _ => Ui.T("原九宫格", "Classic nine-region grid") }).ToArray());
        modes.SelectedIndex = Array.IndexOf(counts, profile.AreaCount);
        modes.SelectionChangeCommitted += (_, _) =>
        {
            drafts[Result.AreaCount] = Result;
            int count = counts[modes.SelectedIndex];
            if (!drafts.TryGetValue(count, out var next))
            {
                next = SlashOne.Layout.Preset(Result.Name, count);
                foreach (var key in next.Zones.Keys.ToArray())
                    next.Zones[key] = next.Zones[key] with { Display = Result.Zones[key].Display };
                next = next with { Extensions = Result.Extensions.ToDictionary(p => p.Key,
                    p => p.Value with { Cell = Math.Min(p.Value.Cell, count - 1) }) };
            }
            Result = next with { MirrorShortcuts = Result.MirrorShortcuts };
            SelectArea(0);
        };
        tools.Controls.AddRange([modes, ButtonFor(Ui.T("点击镜像", "Mirror layout"), () =>
        {
            Result = Result with { MirrorShortcuts = !Result.MirrorShortcuts };
            SelectArea(this.selected);
        })]);
        root.Controls.Add(tools, 0, 0);
        root.Controls.Add(board, 0, 1);
        board.Picked += SelectArea;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(12, 8, 0, 0) };
        root.Controls.Add(panel, 1, 1);
        display.Items.Add(Ui.T("主显示器（自动）", "Primary display (auto)"));
        display.Items.AddRange(displays.Select(d => d.Id).Concat(profile.Zones.Values.Concat(profile.Extensions.Values)
            .Select(z => z.Display)).Where(id => id.Length > 0).Distinct().ToArray());
        category.Items.AddRange(SlashOne.Layout.EditableCategories.Select(SlashOne.Layout.Label).ToArray());
        category.SelectedIndex = 0;
        direction.AccessibleName = Ui.T("排列方向", "Fill direction");
        direction.Items.AddRange([Ui.T("自动（按图标类型）", "Auto (by icon type)"), Ui.T("按行排列", "Fill by row"), Ui.T("按列排列", "Fill by column")]);
        alignment.AccessibleName = Ui.T("水平对齐", "Horizontal alignment");
        alignment.Items.AddRange([Ui.T("自动（跟随布局）", "Auto (follow layout)"), Ui.T("左对齐", "Align left"), Ui.T("右对齐", "Align right")]);
        direction.SelectionChangeCommitted += (_, _) => UpdateArrangement();
        alignment.SelectionChangeCommitted += (_, _) => UpdateArrangement();
        panel.Controls.AddRange([selection, Caption(Ui.T("排列方向", "Fill direction")), direction, Caption(Ui.T("水平对齐", "Horizontal alignment")), alignment, Caption(Ui.T("目标显示器", "Target display")), display, Caption(Ui.T("更换区域类型", "Change region type")), category,
            Caption(Ui.T("自定义后缀（逗号分隔）", "File extensions (comma-separated)")), extensions, ButtonFor(Ui.T("更新此区后缀", "Apply extensions"), UpdateExtensions)]);
        category.SelectionChangeCommitted += (_, _) =>
        {
            SlashOne.Layout.ReplaceRegionType(Result, Target(), SlashOne.Layout.EditableCategories[category.SelectedIndex]);
            SelectArea(this.selected);
        };
        display.SelectionChangeCommitted += (_, _) =>
        {
            var target = Target();
            foreach (var key in Result.Zones.Where(p => p.Value.Cell == this.selected).Select(p => p.Key).ToArray())
                Result.Zones[key] = target;
            foreach (var key in Result.Extensions.Where(p => p.Value.Cell == this.selected).Select(p => p.Key).ToArray())
                Result.Extensions[key] = target;
        };
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        var save = ButtonFor(Ui.T("保存设置", "Save changes"), () => DialogResult = DialogResult.OK);
        var cancel = ButtonFor(Ui.T("取消", "Cancel"), () => DialogResult = DialogResult.Cancel);
        footer.Controls.AddRange([save, cancel]);
        root.Controls.Add(footer, 0, 2);
        root.SetColumnSpan(footer, 2);
        CancelButton = cancel;
        SelectArea(selected);
    }

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 14, 3, 4) };
    private static ComboBox Choice() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private static Button ButtonFor(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Padding = new Padding(5, 2, 5, 2) };
        Ui.Style(button);
        button.Click += (_, _) => action();
        return button;
    }

    private Zone Target() => new(display.SelectedIndex <= 0 ? "" : (string)display.SelectedItem!, selected);

    private void SelectArea(int id)
    {
        selected = id;
        var order = Result.ArrangementFor(id);
        direction.SelectedIndex = order.Columns switch { null => 0, false => 1, true => 2 };
        alignment.SelectedIndex = order.Right switch { null => 0, false => 1, true => 2 };
        selection.Text = Ui.T($"正在编辑区域 {id + 1}", $"Editing region {id + 1}");
        var zone = Result.Zones.Values.Concat(Result.Extensions.Values).FirstOrDefault(z => z.Cell == id);
        display.SelectedIndex = string.IsNullOrEmpty(zone?.Display) ? 0 : display.Items.IndexOf(zone.Display);
        var categories = Result.Zones.Where(p => p.Value.Cell == id).Select(p => p.Key).ToArray();
        category.SelectedIndex = categories.Length == 1 ? (int)categories[0] : -1;
        extensions.Text = string.Join(", ", Result.Extensions.Where(p => p.Value.Cell == id).Select(p => p.Key));
        board.ShowProfile(Result, selected);
    }

    private void UpdateArrangement()
    {
        var arrangement = new Arrangement(
            direction.SelectedIndex switch { 1 => false, 2 => true, _ => null },
            alignment.SelectedIndex switch { 1 => false, 2 => true, _ => null });
        if (arrangement == Arrangement.Automatic)
            Result.Arrangements.Remove(selected);
        else
            Result.Arrangements[selected] = arrangement;
        board.ShowProfile(Result, selected);
    }

    private void UpdateExtensions()
    {
        string[] keys = extensions.Text.Split([',', '，', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(s => "." + s.TrimStart('.').ToLowerInvariant()).Distinct().ToArray();
        if (keys.Any(key => key.Length < 2 || key.Skip(1).Any(c => !char.IsLetterOrDigit(c) && c != '-' && c != '_')))
        {
            MessageBox.Show(this, Ui.T("请输入文件后缀，例如 .psd, .ai。", "Enter file extensions such as .psd, .ai."));
            return;
        }
        foreach (var key in Result.Extensions.Where(p => p.Value.Cell == selected).Select(p => p.Key).ToArray())
            Result.Extensions.Remove(key);
        foreach (string key in keys) Result.Extensions[key] = Target();
        SelectArea(selected);
    }
}
