using System.Windows;
using System.Windows.Controls;
using QuickDock.Services;

namespace QuickDock.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();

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

        App.SaveSettings();
        StartupService.Apply(App.Settings.StartWithWindows);
        App.ApplyRuntimeSettings();

        Close();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
