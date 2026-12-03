using System.Runtime.InteropServices;

namespace SlashOne;

internal sealed class DesktopView : IDisposable
{
    internal sealed record Icon(nint Pidl, string Id, Point Position, Category Category);

    private readonly List<nint> pidls = [];
    private readonly object shellWindows;
    private object? dispatch;
    private IShellBrowser? browser;
    private IShellView? shellView;
    private IFolderView view = null!;

    public DesktopView()
    {
        var clsid = new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39");
        shellWindows = Activator.CreateInstance(Type.GetTypeFromCLSID(clsid, true)!)!;
        try
        {
            object location = 0;
            object root = Type.Missing;
            dispatch = ((dynamic)shellWindows).FindWindowSW(ref location, ref root, 8, out int hwnd, 1);
            if (dispatch is null || hwnd == 0)
                throw new InvalidOperationException(Ui.T("找不到 Explorer 的桌面视图。", "Windows Explorer's desktop view is unavailable."));

            Guid service = new("4C96BE40-915C-11CF-99D3-00AA004AE837");
            Guid iid = typeof(IShellBrowser).GUID;
            Check(((IServiceProvider)dispatch).QueryService(ref service, ref iid, out browser));
            Check(browser.QueryActiveShellView(out shellView));
            view = (IFolderView)shellView;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public Point Origin
    {
        get
        {
            Check(shellView!.GetWindow(out nint window));
            nint list = FindWindowEx(window, 0, "SysListView32", null);
            Point origin = Point.Empty;
            if (!ClientToScreen(list == 0 ? window : list, ref origin))
                throw new InvalidOperationException(Ui.T("无法读取桌面坐标原点。", "Could not read the desktop origin."));
            return origin;
        }
    }

    public Size Spacing
    {
        get
        {
            Check(view.GetSpacing(out Point point));
            if (point.X <= 0 || point.Y <= 0)
                throw new InvalidOperationException(Ui.T("无法读取桌面图标间距。", "Could not read desktop icon spacing."));
            return new Size(point);
        }
    }

    public void RequireManualArrangement()
    {
        int result = view.GetAutoArrange();
        Check(result);
        if (result == 0)
            throw new InvalidOperationException(Ui.T("请在桌面右键 → 查看中取消「自动排列图标」，然后重试。", "Right-click the desktop, choose View, turn off Auto arrange icons, then try again."));
    }

    public List<Icon> ReadIcons()
    {
        Check(view.ItemCount(2, out int count)); // SVGIO_ALLVIEW
        var icons = new List<Icon>(count);
        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < count; index++)
        {
            Check(view.Item(index, out nint pidl));
            pidls.Add(pidl);
            Check(view.GetItemPosition(pidl, out Point position));
            // A child PIDL of the desktop is relative to the empty desktop PIDL.
            Check(SHGetNameFromIDList(pidl, 0x80028000, out nint name)); // SIGDN_DESKTOPABSOLUTEPARSING
            try
            {
                string id = Marshal.PtrToStringUni(name) ?? "";
                if (id.Length == 0 || !identities.Add(id))
                    throw new InvalidOperationException(Ui.T("桌面图标的标识不唯一，无法可靠回退。", "Some icons share an identifier. Their positions cannot be restored reliably."));
                icons.Add(new Icon(pidl, id, position, ClassifyItem(pidl, id)));
            }
            finally
            {
                Marshal.FreeCoTaskMem(name);
            }
        }
        return icons;
    }

    private static Category ClassifyItem(nint pidl, string parsingName)
    {
        // Namespace roots can expose a filesystem path too (for example the user's files).
        if (parsingName.StartsWith("::", StringComparison.Ordinal) ||
            parsingName.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            return Category.SystemIcon;
        int result = SHGetNameFromIDList(pidl, 0x80058000, out nint path); // SIGDN_FILESYSPATH
        try
        {
            string? file = Marshal.PtrToStringUni(path);
            if (result < 0 || string.IsNullOrEmpty(file) ||
                string.Equals(file, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    StringComparison.OrdinalIgnoreCase))
                return Category.SystemIcon;
            return Layout.Classify(file);
        }
        finally { Marshal.FreeCoTaskMem(path); }
    }

    public void Position(IReadOnlyList<(Icon Icon, Point Point)> moves, bool exact = false)
    {
        if (moves.Count == 0)
            return;
        var items = moves.Select(move => move.Icon.Pidl).ToArray();
        var points = moves.Select(move => move.Point).ToArray();
        Check(view.SelectAndPositionItems((uint)items.Length, items, points, 0x80)); // SVSI_POSITIONITEM
        foreach (var move in moves)
        {
            Check(view.GetItemPosition(move.Icon.Pidl, out Point actual));
            if (exact && actual != move.Point)
                throw new InvalidOperationException(Ui.T("Explorer 未能恢复部分图标的原始坐标。", "Explorer could not restore some icon positions."));
            if (!exact && actual == move.Icon.Position && actual != move.Point)
                throw new InvalidOperationException(Ui.T("Explorer 拒绝移动部分图标。", "Explorer could not move some icons."));
        }
    }

    public void Dispose()
    {
        foreach (nint pidl in pidls)
            Marshal.FreeCoTaskMem(pidl);
        pidls.Clear();
        if (shellView is not null)
            Marshal.ReleaseComObject(shellView);
        if (browser is not null)
            Marshal.ReleaseComObject(browser);
        if (dispatch is not null)
            Marshal.ReleaseComObject(dispatch);
        Marshal.ReleaseComObject(shellWindows);
    }

    private static void Check(int result) => Marshal.ThrowExceptionForHR(result);

    [DllImport("shell32.dll")]
    private static extern int SHGetNameFromIDList(nint pidl, uint format, out nint name);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint after, string className, string? title);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(nint window, ref Point point);

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellBrowser browser);
    }

    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellBrowser
    {
        // Unused methods reserve the slots defined by IShellBrowser and IOleWindow.
        void GetWindow();
        void ContextSensitiveHelp();
        void InsertMenusSB();
        void SetMenuSB();
        void RemoveMenusSB();
        void SetStatusTextSB();
        void EnableModelessSB();
        void TranslateAcceleratorSB();
        void BrowseObject();
        void GetViewStateStream();
        void GetControlWindow();
        void SendControlMsg();
        [PreserveSig] int QueryActiveShellView(out IShellView view);
    }

    [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellView
    {
        [PreserveSig] int GetWindow(out nint window);
    }

    [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFolderView
    {
        void GetCurrentViewMode();
        void SetCurrentViewMode();
        void GetFolder();
        [PreserveSig] int Item(int index, out nint pidl);
        [PreserveSig] int ItemCount(uint flags, out int count);
        void Items();
        void GetSelectionMarkedItem();
        void GetFocusedItem();
        [PreserveSig] int GetItemPosition(nint pidl, out Point point);
        [PreserveSig] int GetSpacing(out Point point);
        void GetDefaultSpacing();
        [PreserveSig] int GetAutoArrange();
        void SelectItem();
        [PreserveSig] int SelectAndPositionItems(uint count,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] nint[] items,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] Point[] points, uint flags);
    }
}
