using System.ComponentModel;
using System.IO;
using System.Windows.Media;
using QuickDock.Models;
using QuickDock.Services;

namespace QuickDock.ViewModels;

/// <summary>Display wrapper around <see cref="LauncherItem"/>.</summary>
public sealed class LauncherItemVm : INotifyPropertyChanged
{
    private ImageSource? _icon;
    private bool _iconLoaded;

    public LauncherItemVm(LauncherItem model)
    {
        Model = model;
    }

    public LauncherItem Model { get; }

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name == value)
                return;

            Model.Name = value;
            OnPropertyChanged(nameof(Name));
        }
    }

    public string Path => Model.Path;

    public bool IsFolder => Model.Kind is LaunchKind.Folder or LaunchKind.Ide;

    public bool IsIde => Model.Kind == LaunchKind.Ide;

    public bool IsMissing => !File.Exists(Model.Path) && !Directory.Exists(Model.Path);

    public string DisplayBadge => IsMissing ? LocalizationService.Get("Missing") : Badge;

    public string Subtitle => Model.Path;

    public string Badge
    {
        get
        {
            if (Model.Kind == LaunchKind.Folder) return LocalizationService.Get("FolderBadge");
            if (Model.Kind == LaunchKind.Ide) return "IDE";

            var extension = System.IO.Path.GetExtension(Model.Path).TrimStart('.');
            if (string.IsNullOrEmpty(extension)) return LocalizationService.Get("FileBadge");

            extension = extension.ToUpperInvariant();
            return extension.Length > 5 ? extension[..5] : extension;
        }
    }

    public string ToolTip => Model.Path;

    public ImageSource? Icon
    {
        get
        {
            if (!_iconLoaded)
            {
                _iconLoaded = true;
                _icon = IconService.GetIcon(Model.Path, IsFolder);
            }

            return _icon;
        }
    }

    public void Refresh()
    {
        _iconLoaded = false;
        _icon = null;

        OnPropertyChanged(nameof(Badge));
        OnPropertyChanged(nameof(DisplayBadge));
        OnPropertyChanged(nameof(IsFolder));
        OnPropertyChanged(nameof(IsIde));
        OnPropertyChanged(nameof(Icon));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(Badge));
        OnPropertyChanged(nameof(DisplayBadge));
    }

    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
