using Microsoft.Win32;

namespace SlashOne;

internal sealed partial class MainForm : Form
{
    private readonly Settings initial = Storage.LoadSettings();
    private readonly ComboBox profiles = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, AccessibleName = Ui.T("布局方案", "Layout profile") };
    private readonly TextBox nameInput = new() { Width = 150, PlaceholderText = Ui.T("新方案名称", "New profile name"), AccessibleName = Ui.T("新方案名称", "New profile name") };
    private readonly RegionBoard board = new();
    private readonly Label status = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Button undo = new() { Text = Ui.T("回退", "Restore layout"), AutoSize = true };
    private Profile current;
    private bool loading;

    public MainForm()
    {
        Icon = Ui.AppIcon;
        current = initial.Profiles.FirstOrDefault(profile => profile.Name == initial.Selected) ?? initial.Profiles[0];
        Text = Ui.T("SlashOne · 桌面图标整理", "SlashOne · Desktop organizer");
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(860, 570);
        MinimumSize = new Size(690, 470);
        Font = new Font("Microsoft YaHei UI", 9F);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        BackColor = Color.FromArgb(247, 249, 252);
        Controls.Add(layout);

        var heading = new Label { Text = Ui.T("桌面图标整理", "Desktop organizer"), Font = new Font(Font.FontFamily, 17F, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 12) };
        heading.ForeColor = Ui.Ink;
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(ActionButton(Ui.T("语言", "Language"), ChangeLanguage), 1, 0);
        layout.Controls.Add(header, 0, 0);
        var toolbar = Toolbar();
        toolbar.Controls.AddRange([profiles, nameInput, ActionButton(Ui.T("另存为", "Save as"), SaveAs), ActionButton(Ui.T("删除方案", "Delete profile"), DeleteProfile),
            ActionButton(Ui.T("自定义桌面设置", "Customize layout"), () => OpenDesigner(0))]);
        layout.Controls.Add(toolbar, 0, 1);

        board.Picked += id => Run(() => OpenDesigner(id));
        layout.Controls.Add(board, 0, 2);

        var actions = Toolbar();
        var arrange = ActionButton(Ui.T("整理桌面", "Tidy desktop"), Arrange);
        arrange.BackColor = Color.FromArgb(23, 75, 155);
        arrange.ForeColor = Color.White;
        arrange.FlatStyle = FlatStyle.Flat;
        Ui.Style(undo);
        undo.Click += (_, _) => Run(Undo);
        actions.Controls.AddRange([arrange, undo]);
        layout.Controls.Add(actions, 0, 3);
        status.Padding = new Padding(0, 4, 0, 0);
        status.Text = Ui.T("点击色块可编辑该区域，或直接整理桌面。", "Select a region to edit it, or tidy your desktop now.");
        layout.Controls.Add(status, 0, 4);

        profiles.SelectionChangeCommitted += (_, _) => Run(SwitchProfile);
        profiles.FormattingEnabled = true;
        profiles.Format += (_, e) => { if (e.ListItem is string name) e.Value = DisplayName(name); };
        InitializeTray();
        RefreshProfiles();
        undo.Enabled = Storage.HasSnapshot;
    }

    private static FlowLayoutPanel Toolbar() => new()
    {
        AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0, 4, 0, 8)
    };

    private Button ActionButton(string caption, Action action)
    {
        var button = new Button { Text = caption, AutoSize = true, Padding = new Padding(6, 2, 6, 2) };
        Ui.Style(button);
        button.Click += (_, _) => Run(action);
        return button;
    }

    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            status.Text = error.Message;
        }
        finally
        {
            undo.Enabled = Storage.HasSnapshot;
        }
    }

    private static Display[] Displays() => Screen.AllScreens.Select(screen =>
        new Display(screen.DeviceName, screen.WorkingArea, screen.Primary)).ToArray();

    private static string DisplayName(string name) => name == "默认方案" ? Ui.T(name, "Default layout") : name;

    private void RefreshProfiles()
    {
        loading = true;
        try
        {
            profiles.Items.Clear();
            profiles.Items.AddRange(initial.Profiles.Select(profile => profile.Name).Cast<object>().ToArray());
            profiles.SelectedItem = current.Name;
            board.ShowProfile(current);
        }
        finally
        {
            loading = false;
        }
    }

    private void SwitchProfile()
    {
        if (loading || profiles.SelectedItem is not string name || name == current.Name)
            return;
        Profile selected = initial.Profiles.First(profile => profile.Name == name);
        List<Profile> updated = [.. initial.Profiles];
        
        try
        {
            Commit(updated, selected);
        }
        catch
        {
            profiles.SelectedItem = current.Name;
            throw;
        }
        status.Text = Ui.T($"已切换到「{DisplayName(current.Name)}」。", $"Switched to “{DisplayName(current.Name)}”.");
    }

    private void OpenDesigner(int selected)
    {
        using var designer = new DesignerForm(current, Displays(), selected);
        if (designer.ShowDialog(this) != DialogResult.OK)
            return;
        Commit([.. initial.Profiles.Select(profile => profile == current ? designer.Result : profile)], designer.Result);
        status.Text = Ui.T($"已保存「{DisplayName(current.Name)}」的图形化设置。", $"Layout saved for “{DisplayName(current.Name)}”.");
    }

    private void SaveAs()
    {
        string name = nameInput.Text.Trim();
        if (name.Length == 0 || initial.Profiles.Any(profile => string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException(Ui.T("请输入一个尚未使用的方案名称。", "Enter a unique profile name."));
        Profile copy = current with { Name = name };
        Commit([.. initial.Profiles, copy], copy);
        nameInput.Clear();
        status.Text = Ui.T($"已创建「{DisplayName(current.Name)}」。", $"Created “{DisplayName(current.Name)}”.");
    }

    private void DeleteProfile()
    {
        if (initial.Profiles.Count == 1)
            throw new InvalidOperationException(Ui.T("至少保留一套布局方案。", "Keep at least one layout profile."));
        var delete = new TaskDialogButton(Ui.T("删除", "Delete"));
        var cancel = new TaskDialogButton(Ui.T("取消", "Cancel"));
        var page = new TaskDialogPage
        {
            Caption = "SlashOne", Heading = Ui.T($"删除「{DisplayName(current.Name)}」？", $"Delete “{DisplayName(current.Name)}”?"),
            Buttons = { delete, cancel }, DefaultButton = cancel, AllowCancel = true
        };
        if (TaskDialog.ShowDialog(this, page) != delete)
            return;
        List<Profile> remaining = initial.Profiles.Where(profile => profile != current).ToList();
        Commit(remaining, remaining[0]);
        status.Text = Ui.T($"已切换到「{DisplayName(current.Name)}」。", $"Switched to “{DisplayName(current.Name)}”.");
    }

    private void Commit(List<Profile> updated, Profile selected)
    {
        Storage.SaveSettings(new Settings(selected.Name, updated));
        initial.Profiles.Clear();
        initial.Profiles.AddRange(updated);
        current = selected;
        RefreshProfiles();
    }

    private static string Configuration(Display[] displays, Point origin, Size spacing) =>
        $"{origin.X},{origin.Y},{spacing.Width},{spacing.Height}|" +
        string.Join("|", displays.OrderBy(display => display.Id).Select(display =>
            $"{display.Id},{display.WorkArea.X},{display.WorkArea.Y},{display.WorkArea.Width},{display.WorkArea.Height},{display.Primary}"));

    private void Arrange()
    {
        using var desktop = new DesktopView();
        desktop.RequireManualArrangement();
        Display[] displays = Displays();
        Point origin = desktop.Origin;
        Size spacing = desktop.Spacing;
        var icons = desktop.ReadIcons();
        var moves = SlashOne.Layout.Plan(icons, current, displays, origin, spacing, out bool overflow);
        if (overflow && !ConfirmOverflow())
        {
            status.Text = Ui.T("已取消整理。", "Desktop tidy canceled.");
            return;
        }
        if (moves.All(move => move.Icon.Position == move.Point))
        {
            status.Text = icons.Count == 0 ? Ui.T("桌面上没有可整理的图标。", "There are no desktop icons to arrange.") : Ui.T("图标已在所选位置。", "Your icons are already in position.");
            return;
        }
        Snapshot? previous = Storage.LoadSnapshot();
        var before = new Snapshot(Configuration(displays, origin, spacing), icons.Select(icon =>
            new SavedIcon(icon.Id, icon.Position.X, icon.Position.Y)).ToList());
        Storage.SaveSnapshot(before);
        try
        {
            desktop.Position(moves, exact: true);
        }
        catch (Exception arrangeError)
        {
            try
            {
                desktop.Position(icons.Select(icon => (icon, icon.Position)).ToList(), exact: true);
                if (previous is null)
                    Storage.ClearSnapshot();
                else
                    Storage.SaveSnapshot(previous);
            }
            catch
            {
                throw new InvalidOperationException(Ui.T("整理中断。已保留整理前的坐标，可使用「回退」重试。", "Arrangement interrupted. Use Restore layout to recover the saved positions."), arrangeError);
            }
            throw new InvalidOperationException(Ui.T($"整理未完成，图标已恢复。{arrangeError.Message}", $"Arrangement failed. Your icons were restored. {arrangeError.Message}"), arrangeError);
        }
        status.Text = Ui.T($"已整理 {moves.Count} 个图标。", $"Desktop icons arranged: {moves.Count}.");
    }

    private bool ConfirmOverflow()
    {
        var proceed = new TaskDialogButton(Ui.T("继续", "Continue"));
        var cancel = new TaskDialogButton(Ui.T("取消", "Cancel"));
        var page = new TaskDialogPage
        {
            Caption = "SlashOne", Heading = Ui.T("注意：图标可能会越界影响美观，确定继续吗？", "Some icons may spill into neighboring regions. Continue?"),
            Text = Ui.T("继续后，多出的图标会依次使用其他区域的空位。", "Extra icons will use available spaces in the next regions."), Icon = TaskDialogIcon.Warning,
            AllowCancel = true, DefaultButton = cancel, Buttons = { proceed, cancel }
        };
        return (Visible ? TaskDialog.ShowDialog(this, page) : TaskDialog.ShowDialog(page)) == proceed;
    }

    private void Undo()
    {
        Snapshot snapshot = Storage.LoadSnapshot() ?? throw new InvalidOperationException(Ui.T("没有可回退的布局。", "There is no saved layout to restore."));
        using var desktop = new DesktopView();
        desktop.RequireManualArrangement();
        if (snapshot.DisplayConfiguration != Configuration(Displays(), desktop.Origin, desktop.Spacing))
            throw new InvalidOperationException(Ui.T("请恢复整理时的显示器布局、工作区域和图标大小，再执行回退。", "Restore the original display arrangement, work area and icon size, then try again."));

        var icons = desktop.ReadIcons().ToDictionary(icon => icon.Id, StringComparer.OrdinalIgnoreCase);
        var moves = new List<(DesktopView.Icon, Point)>();
        foreach (SavedIcon saved in snapshot.Icons)
        {
            if (icons.TryGetValue(saved.Id, out DesktopView.Icon? icon))
                moves.Add((icon, new Point(saved.X, saved.Y)));
        }
        desktop.Position(moves, exact: true);
        Storage.ClearSnapshot();
        int missing = snapshot.Icons.Count - moves.Count;
        status.Text = missing == 0 ? Ui.T($"已恢复 {moves.Count} 个图标。", $"Desktop icons restored: {moves.Count}.") :
            Ui.T($"已恢复 {moves.Count} 个图标，{missing} 个原图标已找不到。", $"Restored: {moves.Count}. Original icons no longer available: {missing}.");
    }
}
