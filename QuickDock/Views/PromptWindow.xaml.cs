using System.Windows;
using System.Windows.Input;
using QuickDock.Services;

namespace QuickDock.Views;

public partial class PromptWindow : Window
{
    public PromptWindow(string title, string initialValue)
    {
        InitializeComponent();

        CancelButton.Content = LocalizationService.Get("Cancel");
        SaveButton.Content = LocalizationService.Get("Save");
        TitleText.Text = title;
        ValueBox.Text = initialValue;

        Loaded += (_, _) =>
        {
            ValueBox.Focus();
            ValueBox.SelectAll();
        };
    }

    public string? Result { get; private set; }

    public static string? Show(Window owner, string title, string initialValue)
    {
        var window = new PromptWindow(title, initialValue) { Owner = owner };
        return window.ShowDialog() == true ? window.Result : null;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        Result = ValueBox.Text;
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            e.Handled = true;
        }
    }
}
