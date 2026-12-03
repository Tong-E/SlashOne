namespace SlashOne;

internal static class Ui
{
    public static bool English { get; private set; }
    public static string T(string chinese, string english) => English ? english : chinese;
    public static readonly Icon AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
    public static readonly Color Ink = Color.FromArgb(35, 76, 132);

    public static void Style(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Color.White;
        button.ForeColor = Ink;
        button.FlatAppearance.BorderColor = Color.FromArgb(200, 213, 228);
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(225, 238, 248);
        button.Cursor = Cursors.Hand;
    }

    public static bool ChooseLanguage(IWin32Window? owner = null)
    {
        using var picker = new Form
        {
            Text = "SlashOne", Icon = AppIcon, FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent,
            ClientSize = new Size(382, 194), MaximizeBox = false, MinimizeBox = false,
            AutoScaleMode = AutoScaleMode.Dpi, BackColor = Color.White
        };
        using var titleFont = new Font("Segoe UI", 19, FontStyle.Bold);
        using var labelFont = new Font("Microsoft YaHei UI", 11);
        picker.Font = labelFont;
        var title = new Label { Text = "SlashOne", AutoSize = true, Location = new Point(24, 16), Font = titleFont, ForeColor = Ink };
        var prompt = new Label { Text = "选择语言  /  Choose a language", AutoSize = true, Location = new Point(24, 70) };
        picker.Controls.AddRange([title, prompt]);
        foreach (bool english in new[] { false, true })
        {
            var button = new Button { Text = english ? "English" : "简体中文",
                Bounds = new Rectangle(english ? 198 : 24, 119, 158, 43) };
            Style(button);
            button.Click += (_, _) =>
            {
                English = english;
                picker.DialogResult = DialogResult.OK;
            };
            picker.Controls.Add(button);
        }
        return picker.ShowDialog(owner) == DialogResult.OK;
    }
}
