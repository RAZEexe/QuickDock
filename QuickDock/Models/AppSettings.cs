namespace QuickDock.Models;

/// <summary>Everything that is persisted in %APPDATA%\QuickDock\settings.json.</summary>
public sealed class AppSettings
{
    public List<LauncherItem> Items { get; set; } = new();

    /// <summary>IDE command used for "Open in IDE" (e.g. "code", "cursor" or a full .exe path).</summary>
    public string DefaultIdeCommand { get; set; } = "code";

    /// <summary>Register the app in HKCU\...\Run so it starts silently with Windows.</summary>
    public bool StartWithWindows { get; set; } = true;

    /// <summary>Ctrl+Alt+Space toggles the panel.</summary>
    public bool HotkeyEnabled { get; set; } = true;
}
