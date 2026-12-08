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
        var isLegacyGlass = App.Settings.Theme == AppTheme.Glass;
        ThemeLightOption.IsChecked = isLegacyGlass
            ? App.Settings.GlassTint == GlassTint.Light
            : App.Settings.Theme == AppTheme.Light;
        ThemeDarkOption.IsChecked = !ThemeLightOption.IsChecked;
        GlassOption.IsChecked = isLegacyGlass && App.Settings.GlassEffectEnabled;
        LanguageUzOption.IsChecked = App.Settings.Language == "uz";
        LanguageRuOption.IsChecked = App.Settings.Language == "ru";
        LanguageEnOption.IsChecked = App.Settings.Language == "en";
        _loading = false;

        ApplyLocalization();

        IdeBox.Text = App.Settings.DefaultIdeCommand;
        StartupCheck.IsChecked = App.Settings.StartWithWindows;
        HotkeyCheck.IsChecked = App.Settings.HotkeyEnabled;
        PathText.Text = StorageService.ConfigFile;

        PopulateIdeSuggestions();

        if (App.Updater is not null)
        {
            App.Updater.StateChanged += OnUpdaterStateChanged;
            Closed += (_, _) => App.Updater.StateChanged -= OnUpdaterStateChanged;
        }

        RefreshUpdateUi();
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

    private void OnGlassOptionChanged(object sender, RoutedEventArgs e) => PreviewTheme();

    private void OnLanguageChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
            return;

        App.ApplyLanguage(SelectedLanguage());
        ApplyLocalization();
    }

    private void PreviewTheme()
    {
        if (_loading)
            return;

        ThemeService.Apply(SelectedTheme(), GlassOption.IsChecked == true, SelectedTint());
    }

    private AppTheme SelectedTheme() =>
        GlassOption.IsChecked == true ? AppTheme.Glass
        : ThemeLightOption.IsChecked == true ? AppTheme.Light
        : AppTheme.Dark;

    private GlassTint SelectedTint() =>
        ThemeLightOption.IsChecked == true ? GlassTint.Light : GlassTint.Dark;

    private string SelectedLanguage() =>
        LanguageRuOption.IsChecked == true ? "ru"
        : LanguageEnOption.IsChecked == true ? "en"
        : "uz";

    private void ApplyLocalization()
    {
        Title = "QuickDock — " + LocalizationService.Get("Settings");
        SettingsTitleText.Text = LocalizationService.Get("Settings");
        CloseButton.ToolTip = LocalizationService.Get("Close");
        AppearanceText.Text = LocalizationService.Get("Appearance");
        ThemeLabelText.Text = LocalizationService.Get("Theme");
        ThemeLightOption.Content = LocalizationService.Get("Light");
        ThemeDarkOption.Content = LocalizationService.Get("Dark");
        GlassOption.Content = LocalizationService.Get("Glass");
        LanguageLabelText.Text = LocalizationService.Get("Language");
        IdeHeadingText.Text = LocalizationService.Get("StandardIde");
        IdeDescriptionText.Text = LocalizationService.Get("IdeExample");
        BrowseButton.Content = LocalizationService.Get("Browse");
        StartupCheck.Content = LocalizationService.Get("Startup");
        HotkeyCheck.Content = LocalizationService.Get("Hotkey");
        ConfigFileLabelText.Text = LocalizationService.Get("ConfigFile");
        ShortcutNoteText.Text = LocalizationService.Get("NoShortcut");
        CancelButton.Content = LocalizationService.Get("Cancel");
        SaveButton.Content = LocalizationService.Get("Save");
        RefreshUpdateUi();
    }

    private void OnUpdaterStateChanged() => Dispatcher.BeginInvoke(new Action(RefreshUpdateUi));

    private void RefreshUpdateUi()
    {
        var updater = App.Updater;
        if (updater is null)
            return;

        VersionText.Text = LocalizationService.Get("VersionLabel", updater.CurrentVersion);

        if (!updater.IsInstalled)
        {
            UpdateNoteText.Text = LocalizationService.Get("UpdateDevNote");
            CheckUpdateButton.Visibility = Visibility.Collapsed;
            DownloadUpdateButton.Visibility = Visibility.Collapsed;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
            return;
        }

        if (updater.IsUpdateDownloaded && updater.AvailableVersion is not null)
        {
            UpdateNoteText.Text = LocalizationService.Get("UpdateReady", updater.AvailableVersion);
            CheckUpdateButton.Visibility = Visibility.Collapsed;
            DownloadUpdateButton.Visibility = Visibility.Collapsed;
            RestartUpdateButton.Content = LocalizationService.Get("RestartToUpdate");
            RestartUpdateButton.Visibility = Visibility.Visible;
        }
        else if (updater.IsDownloading)
        {
            UpdateNoteText.Text = LocalizationService.Get("DownloadingUpdate", updater.DownloadProgress);
            CheckUpdateButton.Visibility = Visibility.Collapsed;
            DownloadUpdateButton.Content = LocalizationService.Get("DownloadingUpdate", updater.DownloadProgress);
            DownloadUpdateButton.IsEnabled = false;
            DownloadUpdateButton.Visibility = Visibility.Visible;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
        }
        else if (updater.AvailableVersion is not null)
        {
            UpdateNoteText.Text = LocalizationService.Get("UpdateAvailable", updater.AvailableVersion);
            CheckUpdateButton.Visibility = Visibility.Collapsed;
            DownloadUpdateButton.Content = LocalizationService.Get("DownloadUpdate");
            DownloadUpdateButton.IsEnabled = true;
            DownloadUpdateButton.Visibility = Visibility.Visible;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
        }
        else if (updater.IsChecking)
        {
            UpdateNoteText.Text = LocalizationService.Get("CheckingUpdates");
            CheckUpdateButton.Content = LocalizationService.Get("CheckingUpdates");
            CheckUpdateButton.IsEnabled = false;
            CheckUpdateButton.Visibility = Visibility.Visible;
            DownloadUpdateButton.Visibility = Visibility.Collapsed;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            UpdateNoteText.Text = updater.LastError ?? LocalizationService.Get("UpToDate");
            CheckUpdateButton.Content = LocalizationService.Get("CheckUpdates");
            CheckUpdateButton.IsEnabled = true;
            CheckUpdateButton.Visibility = Visibility.Visible;
            DownloadUpdateButton.Visibility = Visibility.Collapsed;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
        }
    }

    private async void OnCheckUpdates(object sender, RoutedEventArgs e)
    {
        if (App.Updater is not null)
            await App.Updater.CheckForUpdateAsync();
    }

    private async void OnDownloadUpdate(object sender, RoutedEventArgs e)
    {
        if (App.Updater is not null)
            await App.Updater.DownloadUpdateAsync();
    }

    private void OnRestartToUpdate(object sender, RoutedEventArgs e)
    {
        App.Updater?.RestartToUpdate();
    }

    // ---------- actions ----------

    private void OnBrowseIde(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = LocalizationService.Get("SelectIde"),
            Filter = $"{LocalizationService.Get("Applications")}|*.exe|{LocalizationService.Get("AllFiles")}|*.*"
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
        App.Settings.GlassEffectEnabled = GlassOption.IsChecked == true;
        App.Settings.GlassTint = SelectedTint();
        App.Settings.Language = SelectedLanguage();

        _saved = true;
        App.SaveSettings();
        StartupService.Apply(App.Settings.StartWithWindows);
        App.ApplyLocalization();
        App.ApplyRuntimeSettings();

        Close();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        // Cancel (or close with ✕ / Esc) reverts the live preview back to the saved palette.
        if (!_saved)
        {
            App.ApplyLocalization();
            App.ApplyTheme();
        }

        base.OnClosed(e);
    }
}
