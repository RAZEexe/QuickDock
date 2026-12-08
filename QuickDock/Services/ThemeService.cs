using System.Windows;
using QuickDock.Models;

namespace QuickDock.Services;

/// <summary>
/// Swaps the palette resource dictionary at runtime. All control styles use
/// <c>DynamicResource</c>, so windows restyle themselves without being recreated.
/// </summary>
public static class ThemeService
{
    private static ResourceDictionary? _current;

    /// <summary>True when the current palette is a light one (used for the WinForms tray menu).</summary>
    public static bool IsLight { get; private set; }

    /// <summary>True when the panel should draw the blurred desktop backdrop.</summary>
    public static bool IsGlassActive { get; private set; }

    public static void Apply(AppTheme theme, bool glassEffectEnabled, GlassTint tint)
    {
        var isGlassActive = theme == AppTheme.Glass && glassEffectEnabled;
        var isLight = theme == AppTheme.Light || (theme == AppTheme.Glass && tint == GlassTint.Light);
        var name = theme switch
        {
            AppTheme.Light => "Light",
            AppTheme.Dark => "Dark",
            _ when isGlassActive => isLight ? "GlassLight" : "GlassDark",
            _ => isLight ? "Light" : "Dark"
        };

        IsLight = isLight;
        IsGlassActive = isGlassActive;

        var app = Application.Current;
        if (app is null)
            return;

        var merged = app.Resources.MergedDictionaries;
        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Theme/{name}.xaml", UriKind.Absolute)
        };

        if (_current is not null && merged.Contains(_current))
            merged.Remove(_current);

        merged.Insert(0, dictionary);
        _current = dictionary;
    }
}
