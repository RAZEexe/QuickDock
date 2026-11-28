using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using QuickDock.Models;

namespace QuickDock.Services;

/// <summary>Loads and saves the settings JSON file in %APPDATA%\QuickDock.</summary>
public static class StorageService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string ConfigFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QuickDock");

    public static string ConfigFile => Path.Combine(ConfigFolder, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(ConfigFile))
                return new AppSettings();

            var json = File.ReadAllText(ConfigFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();

            settings.Items ??= new List<LauncherItem>();
            foreach (var item in settings.Items)
            {
                if (string.IsNullOrWhiteSpace(item.Name))
                    item.Name = SuggestName(item.Path);
            }

            if (string.IsNullOrWhiteSpace(settings.DefaultIdeCommand))
                settings.DefaultIdeCommand = "code";

            return settings;
        }
        catch
        {
            TryBackupCorruptFile();
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(ConfigFolder);
            var json = JsonSerializer.Serialize(settings, Options);
            var temp = ConfigFile + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, ConfigFile, overwrite: true);
        }
        catch
        {
            // Saving must never crash the tray app; the previous file stays untouched.
        }
    }

    public static string SuggestName(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
                return "(nomsiz)";

            var trimmed = path.TrimEnd('\\', '/');
            var name = Path.GetFileName(trimmed);
            return string.IsNullOrWhiteSpace(name) ? trimmed : name;
        }
        catch
        {
            return path;
        }
    }

    private static void TryBackupCorruptFile()
    {
        try
        {
            if (File.Exists(ConfigFile))
                File.Copy(ConfigFile, ConfigFile + ".broken", overwrite: true);
        }
        catch
        {
            // ignored
        }
    }
}
