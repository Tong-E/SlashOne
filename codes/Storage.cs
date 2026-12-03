using System.Text.Json;

namespace SlashOne;

internal sealed record SavedIcon(string Id, int X, int Y);
internal sealed record Snapshot(string DisplayConfiguration, List<SavedIcon> Icons);
internal sealed record Settings(string Selected, List<Profile> Profiles);

internal static class Storage
{
    private static readonly string DirectoryPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SlashOne");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static Settings LoadSettings()
    {
        Profile initial = Layout.Default();
        Settings? settings = Load<Settings>("profiles.json");
        if (settings is null)
            return new Settings(initial.Name, [initial]);

        if (settings.Profiles is not { Count: > 0 } ||
            settings.Profiles.Any(profile => profile is null || string.IsNullOrWhiteSpace(profile.Name) ||
                profile.Zones is null || Layout.EditableCategories.Any(category =>
                    !profile.Zones.TryGetValue(category, out Zone? zone) ||
                    zone is null || zone.Display is null || zone.Cell is < 0 or > 8)) ||
            settings.Profiles.Select(profile => profile.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                != settings.Profiles.Count)
            throw new InvalidDataException(Ui.T("布局方案文件格式有误。", "Invalid layout profile file."));

        return settings;
    }

    public static void SaveSettings(Settings settings) => Save("profiles.json", settings);
    public static Snapshot? LoadSnapshot() => Load<Snapshot>("undo.json");
    public static void SaveSnapshot(Snapshot snapshot) => Save("undo.json", snapshot);
    public static bool HasSnapshot => File.Exists(Path.Combine(DirectoryPath, "undo.json"));
    public static void ClearSnapshot() => File.Delete(Path.Combine(DirectoryPath, "undo.json"));

    private static T? Load<T>(string name) where T : class
    {
        string path = Path.Combine(DirectoryPath, name);
        if (!File.Exists(path))
            return null;
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidDataException(Ui.T($"无法读取 {name}。", $"Could not read {name}."));
    }

    private static void Save<T>(string name, T value)
    {
        Directory.CreateDirectory(DirectoryPath);
        string path = Path.Combine(DirectoryPath, name);
        string temporary = path + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, value, JsonOptions);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, path, overwrite: true);
    }
}
