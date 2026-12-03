namespace SlashOne;

internal enum Category { Documents, Images, Archives, Shortcuts, Folders, Media, Other, SystemIcon }

internal sealed record Zone(string Display, int Cell);
internal sealed record Arrangement(bool? Columns = null, bool? Right = null)
{
    public static Arrangement Automatic { get; } = new();
    public (bool Columns, bool Right) Resolve(bool shortcut, bool rightEdge) =>
        (Columns ?? shortcut, Right ?? (shortcut && rightEdge));
}

internal sealed record Profile(string Name, Dictionary<Category, Zone> Zones)
{
    public Dictionary<int, Arrangement> Arrangements { get; init; } = [];
    public Arrangement ArrangementFor(int cell) => Arrangements.GetValueOrDefault(cell, Arrangement.Automatic);
    public int AreaCount { get; init; } = 9;
    public Dictionary<string, Zone> Extensions { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public bool MirrorShortcuts { get; init; }
}
internal sealed record Display(string Id, Rectangle WorkArea, bool Primary)
{
    public override string ToString() => Primary ? Ui.T($"{Id}（主显示器）", $"{Id} (primary)") : Id;
}

internal static class Layout
{
    public static readonly Category[] EditableCategories = Enum.GetValues<Category>().Where(c => c != Category.SystemIcon).ToArray();

    public static readonly string[] Cells =
        ["左上", "中上", "右上", "左中", "中央", "右中", "左下", "中下", "右下"];

    public static string Label(Category category) => category switch
    {
        Category.SystemIcon => Ui.T("系统图标", "System icons"),
        Category.Documents => Ui.T("文档", "Documents"),
        Category.Images => Ui.T("图片", "Photos"),
        Category.Archives => Ui.T("压缩包", "Archives"),
        Category.Shortcuts => Ui.T("快捷方式", "Shortcuts"),
        Category.Folders => Ui.T("文件夹", "Folders"),
        Category.Media => Ui.T("音视频", "Audio & video"),
        _ => Ui.T("其他", "Other")
    };

    public static Category Classify(string parsingName)
    {
        if (Directory.Exists(parsingName))
            return Category.Folders;

        return Path.GetExtension(parsingName).ToLowerInvariant() switch
        {
            ".txt" or ".md" or ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx"
                or ".ppt" or ".pptx" or ".csv" or ".rtf" or ".odt" or ".ods" or ".odp" => Category.Documents,
            ".png" or ".jpg" or ".jpeg" or ".webp" or ".heic" or ".bmp" or ".gif"
                or ".tif" or ".tiff" or ".svg" or ".ico" or ".avif" => Category.Images,
            ".zip" or ".7z" or ".rar" or ".tar" or ".gz" or ".bz2" or ".xz" => Category.Archives,
            ".lnk" or ".url" or ".website" or ".appref-ms" => Category.Shortcuts,
            ".mp3" or ".wav" or ".flac" or ".m4a" or ".aac" or ".mp4" or ".mov"
                or ".mkv" or ".avi" or ".webm" or ".wmv" => Category.Media,
            _ => Category.Other
        };
    }

    public static Profile Default() => Preset("默认方案", 6);

    public static Profile Preset(string name, int count)
    {
        int[] cells = count switch
        {
            3 => [2, 2, 2, 0, 1, 2, 2],
            5 => [2, 3, 2, 0, 1, 4, 4],
            _ => [5, 3, 2, 0, 1, 4, 5]
        };
        return new Profile(name, EditableCategories.ToDictionary(c => c, c => new Zone("", cells[(int)c])))
            { AreaCount = count };
    }

    public static void ReplaceRegionType(Profile profile, Zone target, Category replacement)
    {
        Zone previous = profile.Zones[replacement];
        var displaced = profile.Zones.Where(p => p.Value.Cell == target.Cell && p.Key != replacement)
            .Select(p => p.Key).ToArray();
        if (previous.Cell == target.Cell && displaced.Length > 0)
        {
            int next = (target.Cell + 1) % profile.AreaCount;
            previous = profile.Zones.Values.FirstOrDefault(z => z.Cell == next) ?? target with { Cell = next };
        }
        foreach (Category category in displaced)
            profile.Zones[category] = previous;
        profile.Zones[replacement] = target;
    }

    // All boundaries are integer fractions of the same grid used by the preview.
    public static Rectangle Region(Profile profile, int id, int width, int height)
    {
        int columns = profile.AreaCount == 3 ? 2 : 3;
        int column, row, rows;
        if (profile.AreaCount == 9)
            (column, row, rows) = (id % 3, id / 3, 3);
        else if (id == 0)
            (column, row, rows) = (0, 0, 1);
        else if (id <= 2)
            (column, row, rows) = (1, id - 1, 2);
        else
            (column, row, rows) = (2, id - 3, profile.AreaCount - 3);
        int left = column * width / columns, right = (column + 1) * width / columns;
        if (profile.MirrorShortcuts)
            (left, right) = (width - right, width - left);
        return Rectangle.FromLTRB(left, row * height / rows, right, (row + 1) * height / rows);
    }

    public static List<(DesktopView.Icon Icon, Point Point)> Plan(IReadOnlyList<DesktopView.Icon> icons,
        Profile profile, Display[] displays, Point origin, Size spacing, out bool overflow)
    {
        overflow = false;
        var moves = new List<(DesktopView.Icon, Point)>();
        if (icons.Count == 0) return moves;
        Point grid = icons[0].Position;
        var assigned = icons.Select(icon =>
        {
            var zone = icon.Category == Category.SystemIcon
                ? profile.Zones.Values.Concat(profile.Extensions.Values).FirstOrDefault(z => z.Cell == 0) ?? new Zone("", 0)
                : profile.Zones[icon.Category];
            if (icon.Category is not (Category.Folders or Category.SystemIcon) &&
                profile.Extensions.TryGetValue(Path.GetExtension(icon.Id).ToLowerInvariant(), out var custom))
                zone = custom;
            var display = displays.FirstOrDefault(d => zone.Display == "" ? d.Primary : d.Id == zone.Display)
                ?? throw new InvalidOperationException(Ui.T($"显示器 {zone.Display} 未连接。", $"Display {zone.Display} is disconnected."));
            return (icon, zone.Cell, display);
        });
        foreach (var screen in assigned.GroupBy(item => item.display))
        {
            Rectangle work = screen.Key.WorkArea;
            int x = Align(work.Left - origin.X, grid.X, spacing.Width);
            int y = Align(work.Top - origin.Y, grid.Y, spacing.Height);
            int cols = Math.Max(0, (work.Right - origin.X - x) / spacing.Width);
            int rows = Math.Max(0, (work.Bottom - origin.Y - y) / spacing.Height);
            if (screen.Count() > cols * rows)
                throw new InvalidOperationException(Ui.T($"{screen.Key} 的可用桌面空间不足，请调整显示器分配或缩小图标。", $"There is not enough space on {screen.Key}. Choose another display or reduce the icon size."));
            var free = Enumerable.Range(0, profile.AreaCount).Select(id =>
            {
                var rect = Region(profile, id, cols, rows);
                return (from dy in Enumerable.Range(rect.Top, rect.Height)
                        from dx in Enumerable.Range(rect.Left, rect.Width) select new Point(dx, dy)).ToHashSet();
            }).ToArray();
            foreach (var group in screen.GroupBy(item => (item.Cell, Pinned: item.icon.Category == Category.SystemIcon, Shortcut: item.icon.Category == Category.Shortcuts))
                         .OrderBy(g => g.Key.Cell).ThenByDescending(g => g.Key.Pinned).ThenByDescending(g => g.Key.Shortcut))
            {
                var pending = new Queue<DesktopView.Icon>(group.Select(item => item.icon)
                    .OrderBy(icon => icon.Id, StringComparer.OrdinalIgnoreCase));
                if (group.Key.Pinned && pending.Count > free[0].Count)
                    throw new InvalidOperationException(Ui.T("区域 1 放不下全部系统图标，请缩小图标或更换布局。",
                        "Region 1 cannot fit all system icons. Reduce the icon size or choose another layout."));
                for (int step = 0; pending.Count > 0; step++)
                {
                    int id = (group.Key.Cell + step) % profile.AreaCount;
                    var available = free[id];
                    bool rightEdge = Region(profile, group.Key.Cell, 60, 60).Right == 60;
                    var order = profile.ArrangementFor(group.Key.Cell).Resolve(group.Key.Shortcut || group.Key.Pinned, rightEdge);
                    var ordered = order.Columns
                        ? available.OrderBy(p => order.Right ? -p.X : p.X).ThenBy(p => p.Y)
                        : available.OrderBy(p => p.Y).ThenBy(p => order.Right ? -p.X : p.X);
                    foreach (Point slot in ordered.Take(pending.Count).ToArray())
                    {
                        overflow |= step > 0;
                        available.Remove(slot);
                        moves.Add((pending.Dequeue(), new Point(x + slot.X * spacing.Width, y + slot.Y * spacing.Height)));
                    }
                }
            }
        }
        return moves;
    }

    private static int Align(int minimum, int grid, int spacing)
    {
        int remainder = (grid - minimum) % spacing;
        return minimum + (remainder < 0 ? remainder + spacing : remainder);
    }
}
