using System.Windows;
using System.Windows.Controls;
using QuickDock.Models;
using QuickDock.Services;

namespace QuickDock.Views;

public partial class SettingsWindow : Window
{
    private bool _loading;
    private bool _saved;

    public SettingsWindow()
    {
        InitializeComponent();

        _loading = true;
        ThemeLightOption.IsChecked = App.Settings.Theme == AppTheme.Light;
        ThemeDarkOption.IsChecked = App.Settings.Theme == AppTheme.Dark;
        ThemeGlassOption.IsChecked = App.Settings.Theme == AppTheme.Glass;
        GlassEffectCheck.IsChecked = App.Settings.GlassEffectEnabled;
        TintDarkOption.IsChecked = App.Settings.GlassTint == GlassTint.Dark;
        TintLightOption.IsChecked = App.Settings.GlassTint == GlassTint.Light;
        _loading = false;

        UpdateGlassPanelState();

        IdeBox.Text = App.Settings.DefaultIdeCommand;
        StartupCheck.IsChecked = App.Settings.StartWithWindows;
        HotkeyCheck.IsChecked = App.Settings.HotkeyEnabled;
        PathText.Text = StorageService.ConfigFile;

        PopulateIdeSuggestions();
    }

    private void PopulateIdeSuggestions()
    {
        foreach (var ide in IdeDetectorService.GetInstalledIdes())
        {
            var captured = ide;
            var btn = new Button
            {
                Content = ide.Name,
                Style = (Style)FindResource("GhostButton"),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 6, 6),
                FontSize = 11.5
            };
            btn.Click += (_, _) => IdeBox.Text = captured.Command;
            IdeSuggestions.Children.Add(btn);
        }
    }

    // ---------- theme preview ----------

    private void OnThemeOptionChanged(object sender, RoutedEventArgs e) => PreviewTheme();

    private void OnGlassEffectChanged(object sender, RoutedEventArgs e) => PreviewTheme();

    private void OnGlassTintChanged(object sender, RoutedEventArgs e) => PreviewTheme();

    private void PreviewTheme()
    {
        if (_loading)
            return;

        UpdateGlassPanelState();
        ThemeService.Apply(SelectedTheme(), GlassEffectCheck.IsChecked == true, SelectedTint());
    }

    private void UpdateGlassPanelState()
    {
        var isGlass = ThemeGlassOption.IsChecked == true;
        GlassPanel.IsEnabled = isGlass;
        GlassPanel.Opacity = isGlass ? 1.0 : 0.4;
    }

    private AppTheme SelectedTheme() =>
        ThemeLightOption.IsChecked == true ? AppTheme.Light
        : ThemeDarkOption.IsChecked == true ? AppTheme.Dark
        : AppTheme.Glass;

    private GlassTint SelectedTint() =>
        TintLightOption.IsChecked == true ? GlassTint.Light : GlassTint.Dark;

    // ---------- actions ----------

    private void OnBrowseIde(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "IDE dasturini tanlang",
            Filter = "Dasturlar|*.exe|Barcha fayllar|*.*"
        };

        if (dialog.ShowDialog(this) == true)
            IdeBox.Text = "\"" + dialog.FileName + "\"";
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        App.Settings.DefaultIdeCommand = string.IsNullOrWhiteSpace(IdeBox.Text)
            ? "code"
            : IdeBox.Text.Trim();

        App.Settings.StartWithWindows = StartupCheck.IsChecked == true;
        App.Settings.HotkeyEnabled = HotkeyCheck.IsChecked == true;

        App.Settings.Theme = SelectedTheme();
        App.Settings.GlassEffectEnabled = GlassEffectCheck.IsChecked == true;
        App.Settings.GlassTint = SelectedTint();

        _saved = true;
        App.SaveSettings();
        StartupService.Apply(App.Settings.StartWithWindows);
        App.ApplyRuntimeSettings();

        Close();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        // Cancel (or close with ✕ / Esc) reverts the live preview back to the saved palette.
        if (!_saved)
            App.ApplyTheme();

        base.OnClosed(e);
    }
}
