using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using QuickDock.Models;
using QuickDock.Services;
using QuickDock.ViewModels;
using WinForms = System.Windows.Forms;

namespace QuickDock.Views;

public partial class PanelWindow : Window
{
    private const string ItemFormat = "QuickDock.Item";
    private readonly ObservableCollection<LauncherItemVm> _items = new();
    private readonly ICollectionView _view;
    private readonly DispatcherTimer _statusTimer;
    private readonly ContextMenu _itemMenu;
    private readonly ContextMenu _addMenu;

    private bool _suppressAutoHide;
    private bool _contextMenuOpen;
    private Point _dragStart;
    private LauncherItemVm? _dragCandidate;
    private DateTime _dragEndedAt = DateTime.MinValue;
    private DateTime _hiddenAt = DateTime.MinValue;
    private DateTime _shownAt = DateTime.MinValue;
    private Point _animationOrigin = new(1, 1);
    private double _targetScale = 1.0;
    private readonly DispatcherTimer _reActivateTimer;

    public PanelWindow()
    {
        InitializeComponent();

        _reActivateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) };
        _reActivateTimer.Tick += (_, _) =>
        {
            _reActivateTimer.Stop();
            if (!IsVisible || _contextMenuOpen)
                return;

            Activate();
            SearchBox.Focus();
            Keyboard.Focus(SearchBox);
        };

        _view = CollectionViewSource.GetDefaultView(_items);
        _view.Filter = FilterItem;
        ItemsList.ItemsSource = _view;

        _itemMenu = (ContextMenu)FindResource("ItemMenu");
        _itemMenu.Opened += (_, _) => _contextMenuOpen = true;
        _itemMenu.Closed += (_, _) => _contextMenuOpen = false;
        ItemsList.ContextMenu = _itemMenu;

        _addMenu = (ContextMenu)FindResource("AddMenu");
        _addMenu.Opened += (_, _) => _contextMenuOpen = true;
        _addMenu.Closed += (_, _) => _contextMenuOpen = false;

        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            SetHint(LocalizationService.Get("DefaultHint"), false);
        };

        ApplyLocalization();
        SetHint(LocalizationService.Get("DefaultHint"), false);
        ReloadItems();

        Loaded += (_, _) =>
        {
            if (App.Updater is not null)
            {
                App.Updater.StateChanged -= OnUpdaterStateChanged;
                App.Updater.StateChanged += OnUpdaterStateChanged;
                RefreshUpdateBanner();
            }
        };
    }

    private void OnUpdaterStateChanged() => Dispatcher.BeginInvoke(new Action(RefreshUpdateBanner));

    private void RefreshUpdateBanner()
    {
        var updater = App.Updater;
        if (updater is null || string.IsNullOrEmpty(updater.AvailableVersion))
        {
            UpdateBar.Visibility = Visibility.Collapsed;
            return;
        }

        UpdateBar.Visibility = Visibility.Visible;

        if (updater.IsUpdateDownloaded)
        {
            UpdateStatusText.Text = LocalizationService.Get("UpdateReady", updater.AvailableVersion);
            DownloadUpdateButton.Visibility = Visibility.Collapsed;
            RestartUpdateButton.Content = LocalizationService.Get("RestartToUpdate");
            RestartUpdateButton.Visibility = Visibility.Visible;
        }
        else if (updater.IsDownloading)
        {
            UpdateStatusText.Text = LocalizationService.Get("DownloadingUpdate", updater.DownloadProgress);
            DownloadUpdateButton.Content = LocalizationService.Get("DownloadingUpdate", updater.DownloadProgress);
            DownloadUpdateButton.IsEnabled = false;
            DownloadUpdateButton.Visibility = Visibility.Visible;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            UpdateStatusText.Text = LocalizationService.Get("UpdateAvailable", updater.AvailableVersion);
            DownloadUpdateButton.Content = LocalizationService.Get("DownloadUpdate");
            DownloadUpdateButton.IsEnabled = true;
            DownloadUpdateButton.Visibility = Visibility.Visible;
            RestartUpdateButton.Visibility = Visibility.Collapsed;
        }
    }

    private async void OnDownloadUpdateClick(object sender, RoutedEventArgs e)
    {
        if (App.Updater is not null)
            await App.Updater.DownloadUpdateAsync();
    }

    private void OnRestartToUpdateClick(object sender, RoutedEventArgs e)
    {
        App.Updater?.RestartToUpdate();
    }

    /// <summary>True when the panel was hidden a moment ago (used to avoid the tray-click re-open race).</summary>
    public bool WasJustHidden => (DateTime.Now - _hiddenAt).TotalMilliseconds < 250;

    public bool SuppressAutoHide
    {
        get => _suppressAutoHide;
        set => _suppressAutoHide = value;
    }

    public void ReloadItems()
    {
        _items.Clear();
        foreach (var model in App.Settings.Items)
            _items.Add(new LauncherItemVm(model));

        UpdateEmptyState();
    }

    public void ApplyLocalization()
    {
        foreach (var item in _items)
            item.RefreshLocalization();

        AddButton.ToolTip = LocalizationService.Get("AddTooltip");
        SettingsButton.ToolTip = LocalizationService.Get("SettingsTooltip");
        CloseButton.ToolTip = LocalizationService.Get("CloseTooltip");
        SearchPlaceholder.Text = LocalizationService.Get("Search");
        EmptyTitleText.Text = LocalizationService.Get("Empty");
        EmptyDragText.Text = LocalizationService.Get("DragFiles");
        EmptyAddText.Text = LocalizationService.Get("OrPressAdd");
        DropTitleText.Text = LocalizationService.Get("DropHere");
        DropDescriptionText.Text = LocalizationService.Get("DropWillAdd");

        if (_addMenu.Items.Count >= 2)
        {
            ((MenuItem)_addMenu.Items[0]).Header = LocalizationService.Get("AddFile");
            ((MenuItem)_addMenu.Items[1]).Header = LocalizationService.Get("AddFolder");
        }

        SetHint(LocalizationService.Get("DefaultHint"), false);
        RefreshUpdateBanner();
    }

    public void ShowPanel()
    {
        SearchBox.Text = string.Empty;
        _view.Refresh();
        UpdateEmptyState();
        PositionNearTray();

        ApplyThemeVisuals();

        PrepareOpenAnimation();
        Show();
        _shownAt = DateTime.Now;
        Activate();
        PlayOpenAnimation();

        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
        ItemsList.SelectedIndex = _view.IsEmpty ? -1 : 0;

        // Re-claim focus once the tray overflow flyout has finished closing.
        _reActivateTimer.Stop();
        _reActivateTimer.Start();
    }

    public void HidePanel()
    {
        _hiddenAt = DateTime.Now;
        _reActivateTimer.Stop();
        ResetOpenAnimation();
        Hide();
    }

    /// <summary>Shows or hides the blurred backdrop after the palette changed.</summary>
    public void ApplyThemeVisuals()
    {
        if (!ThemeService.IsGlassActive)
        {
            BackdropLayer.Visibility = Visibility.Collapsed;
            BackdropImage.Source = null;
            return;
        }

        BackdropLayer.Visibility = Visibility.Visible;
        CaptureBackdrop();
    }

    private void CaptureBackdrop()
    {
        // Capture before the window is visible so the panel itself is not in the shot.
        // The backdrop lives inside the border, so capture exactly that rect.
        var margin = RootBorder.Margin;
        BackdropImage.Source = BackdropService.Capture(
            Left + margin.Left,
            Top + margin.Top,
            Width - margin.Left - margin.Right,
            Height - margin.Top - margin.Bottom,
            _targetScale);
    }

    private void OnBackdropSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (BackdropLayer.ActualWidth <= 0 || BackdropLayer.ActualHeight <= 0)
            return;

        BackdropLayer.Clip = new RectangleGeometry(
            new Rect(0, 0, BackdropLayer.ActualWidth, BackdropLayer.ActualHeight), 15, 15);
    }

    private void PrepareOpenAnimation()
    {
        ResetOpenAnimation();
        RootBorder.RenderTransformOrigin = _animationOrigin;
        RootBorder.Opacity = 0;
        RootScale.ScaleX = 0.92;
        RootScale.ScaleY = 0.92;
        RootTranslate.X = 0;
        RootTranslate.Y = _animationOrigin.Y < 0.5 ? -8 : 8;
    }

    private void PlayOpenAnimation()
    {
        // Origin-aware, composite-only motion: one scale + one fade + a tiny slide.
        // No layout work and no effect re-render, so it stays inside the frame budget.
        var scaleEase = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fadeEase = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        var scaleDuration = TimeSpan.FromMilliseconds(200);
        var fadeDuration = TimeSpan.FromMilliseconds(140);

        var fadeIn = new DoubleAnimation(0, 1, fadeDuration) { EasingFunction = fadeEase };
        var scaleX = new DoubleAnimation(0.92, 1.0, scaleDuration) { EasingFunction = scaleEase };
        var scaleY = new DoubleAnimation(0.92, 1.0, scaleDuration) { EasingFunction = scaleEase };
        var translateY = new DoubleAnimation(RootTranslate.Y, 0, scaleDuration) { EasingFunction = scaleEase };

        RootBorder.BeginAnimation(OpacityProperty, fadeIn);
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        RootTranslate.BeginAnimation(TranslateTransform.YProperty, translateY);
    }

    private void ResetOpenAnimation()
    {
        RootBorder.BeginAnimation(OpacityProperty, null);
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        RootTranslate.BeginAnimation(TranslateTransform.XProperty, null);
        RootTranslate.BeginAnimation(TranslateTransform.YProperty, null);
    }

    public int AddPaths(IEnumerable<string> paths)
    {
        var added = 0;

        foreach (var raw in paths)
        {
            var path = (raw ?? string.Empty).Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(path))
                continue;

            var isFolder = Directory.Exists(path);
            if (!isFolder && !File.Exists(path))
                continue;

            if (App.Settings.Items.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase)))
                continue;

            var item = new LauncherItem
            {
                Path = path,
                Name = StorageService.SuggestName(path),
                Kind = isFolder ? LaunchKind.Folder : LaunchKind.File
            };

            App.Settings.Items.Add(item);
            _items.Add(new LauncherItemVm(item));
            added++;
        }

        if (added > 0)
        {
            App.SaveSettings();
            SetHint(LocalizationService.Get("AddedItems", added), false);
        }
        else
        {
            SetHint(LocalizationService.Get("AlreadyAdded"), true);
        }

        UpdateEmptyState();
        return added;
    }

    // ---------- layout ----------

    private void PositionNearTray()
    {
        // Open like a Windows flyout: flush with the notification area (bottom-right by default),
        // so clicking the tray icon needs no extra mouse movement.
        var cursor = WinForms.Cursor.Position;
        var screen = WinForms.Screen.FromPoint(cursor);
        var area = screen.WorkingArea;
        var bounds = screen.Bounds;

        var scale = DpiHelper.GetScale(screen);
        _targetScale = scale;
        var widthPx = Width * scale;
        var heightPx = Height * scale;

        const double gap = 0;

        var taskbarAtBottom = area.Bottom < bounds.Bottom;
        var taskbarAtTop = area.Top > bounds.Top;
        var taskbarAtLeft = area.Left > bounds.Left;

        double x;
        double y;

        if (taskbarAtTop)
        {
            x = area.Right - widthPx - gap;
            y = area.Top + gap;
        }
        else if (taskbarAtLeft)
        {
            x = area.Left + gap;
            y = area.Bottom - heightPx - gap;
        }
        else
        {
            // bottom (normal) or right taskbar
            x = area.Right - widthPx - gap;
            y = area.Bottom - heightPx - gap;
        }

        x = Math.Max(area.Left, Math.Min(x, area.Right - widthPx));
        y = Math.Max(area.Top, Math.Min(y, area.Bottom - heightPx));

        Left = x / scale;
        Top = y / scale;

        // Origin-aware animation anchor: use the cursor point when opened near the tray/panel,
        // otherwise fall back to the corner nearest the taskbar/tray.
        var fallbackOrigin = taskbarAtTop
            ? new Point(1.0, 0.0)
            : taskbarAtLeft
                ? new Point(0.0, 1.0)
                : new Point(1.0, 1.0);

        var nearPanel = cursor.X >= x - 120 * scale && cursor.X <= x + widthPx + 120 * scale
                     && cursor.Y >= y - 120 * scale && cursor.Y <= y + heightPx + 120 * scale;

        if (nearPanel && widthPx > 0 && heightPx > 0)
        {
            var ox = Math.Clamp((cursor.X - x) / widthPx, 0.0, 1.0);
            var oy = Math.Clamp((cursor.Y - y) / heightPx, 0.0, 1.0);
            _animationOrigin = new Point(ox, oy);
        }
        else
        {
            _animationOrigin = fallbackOrigin;
        }
    }

    private void UpdateEmptyState()
    {
        var empty = _view.IsEmpty;
        EmptyHint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        CountText.Text = _items.Count.ToString();

        if (empty)
            ItemsList.SelectedIndex = -1;
    }

    private void SetHint(string text, bool isError)
    {
        StatusText.Text = text;
        StatusText.SetResourceReference(TextBlock.ForegroundProperty, isError ? "DangerBrush" : "MutedBrush");

        _statusTimer.Stop();
        if (isError)
            _statusTimer.Start();
    }

    // ---------- filtering / keyboard ----------

    private bool FilterItem(object obj)
    {
        if (obj is not LauncherItemVm vm)
            return false;

        var query = SearchBox.Text?.Trim();
        if (string.IsNullOrEmpty(query))
            return true;

        return vm.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
               || vm.Path.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

        _view.Refresh();
        UpdateEmptyState();

        if (!_view.IsEmpty)
            ItemsList.SelectedIndex = 0;
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down:
                MoveSelection(1);
                e.Handled = true;
                break;
            case Key.Up:
                MoveSelection(-1);
                e.Handled = true;
                break;
            case Key.Enter:
                OpenSelected();
                e.Handled = true;
                break;
            case Key.Escape:
                HidePanel();
                e.Handled = true;
                break;
        }
    }

    private void MoveSelection(int delta)
    {
        var count = ItemsList.Items.Count;
        if (count == 0)
            return;

        var index = ItemsList.SelectedIndex + delta;
        index = Math.Max(0, Math.Min(index, count - 1));
        ItemsList.SelectedIndex = index;
        ItemsList.ScrollIntoView(ItemsList.SelectedItem);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            HidePanel();
            e.Handled = true;
        }
    }

    // ---------- opening ----------

    private void OpenSelected()
    {
        var vm = ItemsList.SelectedItem as LauncherItemVm
                 ?? ItemsList.Items.Cast<LauncherItemVm>().FirstOrDefault();

        if (vm is not null)
            Open(vm);
    }

    private void Open(LauncherItemVm vm)
    {
        if (vm.IsMissing)
        {
            SetHint(LocalizationService.Get("FileNotFound", vm.Path), true);
            return;
        }

        var error = LaunchService.Launch(vm.Model, App.Settings);
        if (error is not null)
        {
            SetHint(error, true);
            return;
        }

        HidePanel();
    }

    // ---------- window events ----------

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_suppressAutoHide || _contextMenuOpen)
            return;

        // When the panel is opened from the tray overflow flyout, the flyout closes right
        // after the click and briefly takes activation with it. Ignoring that deactivation
        // prevents the "panel flashes open, disappears, opens again" effect.
        if ((DateTime.Now - _shownAt).TotalMilliseconds < 320)
            return;

        HidePanel();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => HidePanel();

    private void OnSettingsClick(object sender, RoutedEventArgs e) => App.OpenSettings();

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        _addMenu.PlacementTarget = AddButton;
        _addMenu.Placement = PlacementMode.Bottom;
        _addMenu.IsOpen = true;
    }

    // ---------- add ----------

    private void OnAddFile(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = LocalizationService.Get("SelectFiles"),
            Multiselect = true,
            Filter = LocalizationService.Get("AllFiles") + "|*.*"
        };

        _suppressAutoHide = true;
        try
        {
            if (dialog.ShowDialog(this) == true)
                AddPaths(dialog.FileNames);
        }
        finally
        {
            _suppressAutoHide = false;
            SearchBox.Focus();
        }
    }

    private void OnAddFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = LocalizationService.Get("SelectFolders"),
            Multiselect = true
        };

        _suppressAutoHide = true;
        try
        {
            if (dialog.ShowDialog(this) == true)
                AddPaths(dialog.FolderNames);
        }
        finally
        {
            _suppressAutoHide = false;
            SearchBox.Focus();
        }
    }

    // ---------- item context menu ----------

    private LauncherItemVm? SelectedVm => ItemsList.SelectedItem as LauncherItemVm;

    private void OnMenuOpen(object sender, RoutedEventArgs e)
    {
        if (SelectedVm is { } vm)
            Open(vm);
    }

    private void OpenInSpecificIde(LauncherItemVm vm, string command)
    {
        var error = LaunchService.OpenInIde(vm.Model.Path, command);
        if (error is not null)
        {
            SetHint(error, true);
            return;
        }

        HidePanel();
    }

    private void SetDefaultIdeForItem(LauncherItemVm vm, string ideName, string command)
    {
        vm.Model.Kind = LaunchKind.Ide;
        vm.Model.IdeCommand = command;
        vm.Refresh();
        App.SaveSettings();
        SetHint(LocalizationService.Get("NowOpenInIde", ideName, vm.Name), false);
    }

    private void ClearDefaultIdeForItem(LauncherItemVm vm)
    {
        vm.Model.Kind = Directory.Exists(vm.Model.Path) ? LaunchKind.Folder : LaunchKind.File;
        vm.Model.IdeCommand = null;
        vm.Refresh();
        App.SaveSettings();
        SetHint(LocalizationService.Get("NowOpenNormally", vm.Name), false);
    }

    private void RebuildItemMenu(LauncherItemVm vm)
    {
        _itemMenu.Items.Clear();

        var openItem = new MenuItem { Header = LocalizationService.Get("Open") };
        openItem.Click += OnMenuOpen;
        _itemMenu.Items.Add(openItem);

        var ides = IdeDetectorService.GetInstalledIdes();
        _itemMenu.Items.Add(new Separator());

        if (ides.Count > 0)
        {
            foreach (var ide in ides)
            {
                var captured = ide;
                var item = new MenuItem
                {
                    Header = LocalizationService.Get("OpenWithIde", ide.Name),
                    Icon = CreateMenuIcon(ide.Icon)
                };
                item.Click += (_, _) => OpenInSpecificIde(vm, captured.Command);
                _itemMenu.Items.Add(item);
            }

            var defaultMenu = new MenuItem { Header = LocalizationService.Get("SetDefaultIde") };
            var activeCmd = vm.Model.IdeCommand ?? App.Settings.DefaultIdeCommand;

            foreach (var ide in ides)
            {
                var captured = ide;
                var isCurrent = vm.IsIde && string.Equals(activeCmd, ide.Command, StringComparison.OrdinalIgnoreCase);
                var sub = new MenuItem
                {
                    Header = ide.Name,
                    Icon = CreateMenuIcon(ide.Icon),
                    IsChecked = isCurrent
                };
                sub.Click += (_, _) => SetDefaultIdeForItem(vm, captured.Name, captured.Command);
                defaultMenu.Items.Add(sub);
            }

            if (vm.IsIde)
            {
                defaultMenu.Items.Add(new Separator());
                var clearItem = new MenuItem { Header = LocalizationService.Get("NormalOpenRemoveIde") };
                clearItem.Click += (_, _) => ClearDefaultIdeForItem(vm);
                defaultMenu.Items.Add(clearItem);
            }

            _itemMenu.Items.Add(defaultMenu);
        }
        else
        {
            var fallback = new MenuItem { Header = LocalizationService.Get("OpenInIde") };
            fallback.Click += (_, _) => OpenInSpecificIde(vm, vm.Model.IdeCommand ?? App.Settings.DefaultIdeCommand);
            _itemMenu.Items.Add(fallback);

            var toggle = new MenuItem
            {
                Header = vm.IsIde ? LocalizationService.Get("NormalOpenRemoveIde") : LocalizationService.Get("OpenInIdeDefault")
            };
            toggle.Click += (_, _) =>
            {
                if (vm.IsIde)
                    ClearDefaultIdeForItem(vm);
                else
                    SetDefaultIdeForItem(vm, IdeDetectorService.GetDisplayName(App.Settings.DefaultIdeCommand), App.Settings.DefaultIdeCommand);
            };
            _itemMenu.Items.Add(toggle);
        }

        _itemMenu.Items.Add(new Separator());

        var revealItem = new MenuItem { Header = LocalizationService.Get("Reveal") };
        revealItem.Click += OnMenuReveal;
        _itemMenu.Items.Add(revealItem);

        _itemMenu.Items.Add(new Separator());

        var renameItem = new MenuItem { Header = LocalizationService.Get("Rename") };
        renameItem.Click += OnMenuRename;
        _itemMenu.Items.Add(renameItem);

        var removeItem = new MenuItem { Header = LocalizationService.Get("Remove") };
        removeItem.Click += OnMenuRemove;
        _itemMenu.Items.Add(removeItem);
    }

    private static Image? CreateMenuIcon(ImageSource? source)
    {
        if (source is null)
            return null;

        var img = new Image
        {
            Source = source,
            Width = 16,
            Height = 16
        };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        return img;
    }

    private void OnMenuReveal(object sender, RoutedEventArgs e)
    {
        if (SelectedVm is not { } vm)
            return;

        var error = LaunchService.RevealInExplorer(vm.Model.Path);
        if (error is not null)
        {
            SetHint(error, true);
            return;
        }

        HidePanel();
    }

    private void OnMenuRename(object sender, RoutedEventArgs e)
    {
        if (SelectedVm is not { } vm)
            return;

        _suppressAutoHide = true;
        try
        {
            var newName = PromptWindow.Show(this, LocalizationService.Get("PromptName"), vm.Name);
            if (!string.IsNullOrWhiteSpace(newName))
            {
                vm.Name = newName.Trim();
                App.SaveSettings();
            }
        }
        finally
        {
            _suppressAutoHide = false;
            SearchBox.Focus();
        }
    }

    private void OnMenuRemove(object sender, RoutedEventArgs e)
    {
        if (SelectedVm is not { } vm)
            return;

        _items.Remove(vm);
        App.Settings.Items.Remove(vm.Model);
        App.SaveSettings();
        UpdateEmptyState();
        SetHint(LocalizationService.Get("Deleted", vm.Name), false);
    }

    // ---------- drag & drop ----------

    private void OnDragEnter(object sender, DragEventArgs e) => OnDragOver(sender, e);

    private void OnDragOver(object sender, DragEventArgs e)
    {
        var isItem = e.Data.GetDataPresent(ItemFormat);
        var isFiles = e.Data.GetDataPresent(DataFormats.FileDrop);

        if (!isItem && !isFiles)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = isItem ? DragDropEffects.Move : DragDropEffects.Copy;
        DropOverlay.Visibility = isItem ? Visibility.Collapsed : Visibility.Visible;
        e.Handled = true;
    }

    private void OnDragLeave(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;

        if (e.Data.GetDataPresent(ItemFormat) && e.Data.GetData(ItemFormat) is LauncherItemVm source)
        {
            var target = HitTestItem(e.GetPosition(ItemsList));
            if (target is not null && !ReferenceEquals(target, source))
            {
                var from = _items.IndexOf(source);
                var to = _items.IndexOf(target);
                if (from >= 0 && to >= 0)
                {
                    _items.Move(from, to);
                    PersistOrder();
                }
            }

            e.Handled = true;
            return;
        }

        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            AddPaths(paths);
            e.Handled = true;
        }
    }

    private void PersistOrder()
    {
        App.Settings.Items = _items.Select(v => v.Model).ToList();
        App.SaveSettings();
    }

    // ---------- list mouse ----------

    private void OnListMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(ItemsList);
        _dragCandidate = HitTestItem(_dragStart);
    }

    private void OnListMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragCandidate is null)
            return;

        var position = e.GetPosition(ItemsList);
        if (Math.Abs(position.X - _dragStart.X) < 6 && Math.Abs(position.Y - _dragStart.Y) < 6)
            return;

        var item = _dragCandidate;
        _dragCandidate = null;

        try
        {
            DragDrop.DoDragDrop(ItemsList, new DataObject(ItemFormat, item), DragDropEffects.Move);
        }
        finally
        {
            _dragEndedAt = DateTime.Now;
        }
    }

    private void OnListMouseUp(object sender, MouseButtonEventArgs e)
    {
        _dragCandidate = null;

        if ((DateTime.Now - _dragEndedAt).TotalMilliseconds < 300)
            return;

        var vm = HitTestItem(e.GetPosition(ItemsList));
        if (vm is not null)
            Open(vm);
    }

    private void OnListRightDown(object sender, MouseButtonEventArgs e)
    {
        var vm = HitTestItem(e.GetPosition(ItemsList));
        if (vm is null)
        {
            e.Handled = true;
            return;
        }

        ItemsList.SelectedItem = vm;
        RebuildItemMenu(vm);
    }

    private LauncherItemVm? HitTestItem(Point point)
    {
        var element = ItemsList.InputHitTest(point) as DependencyObject;
        while (element is not null && element is not ListBoxItem)
            element = VisualTreeHelper.GetParent(element);

        return (element as ListBoxItem)?.DataContext as LauncherItemVm;
    }
}
