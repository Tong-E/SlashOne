namespace SlashOne;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var instance = new Mutex(true, @"Local\SlashOne", out bool first);
        if (!first)
        {
            MessageBox.Show("SlashOne 已在运行。 / SlashOne is already running.", "SlashOne");
            return;
        }

        try
        {
            if (!Ui.ChooseLanguage()) return;
            bool reopen;
            do
            {
                using var window = new MainForm();
                Application.Run(window);
                reopen = window.LanguageChanged;
            } while (reopen);
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "SlashOne", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
