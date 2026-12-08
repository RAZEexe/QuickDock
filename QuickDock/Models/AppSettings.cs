namespace QuickDock.Models;

public enum AppTheme
{
    Light,
    Dark,
    Glass
}

public enum GlassTint
{
    Dark,
    Light
}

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

    /// <summary>Interface language: uz, ru or en.</summary>
    public string Language { get; set; } = "uz";

    /// <summary>Light, Dark or Glass.</summary>
    public AppTheme Theme { get; set; } = AppTheme.Glass;

    /// <summary>Glass mode only: turn the blurred backdrop on/off. Off falls back to the solid tint.</summary>
    public bool GlassEffectEnabled { get; set; } = true;

    /// <summary>Glass mode only: dark or light glass.</summary>
    public GlassTint GlassTint { get; set; } = GlassTint.Dark;
}
