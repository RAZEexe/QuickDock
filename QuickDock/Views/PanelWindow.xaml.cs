using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using QuickDock.Models;
using QuickDock.Services;
using QuickDock.ViewModels;
using WinForms = System.Windows.Forms;

namespace QuickDock.Views;

public partial class PanelWindow : Window
{
    private const string ItemFormat = "QuickDock.Item";
    private const string DefaultHint = "Faylni sudrab tashlang  ·  Enter — ochish  ·  Esc — yopish";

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

    public PanelWindow()
    {
        InitializeComponent();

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
            SetHint(DefaultHint, false);
        };

        SetHint(DefaultHint, false);
        ReloadItems();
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

    public void ShowPanel()
    {
        SearchBox.Text = string.Empty;
        _view.Refresh();
        UpdateEmptyState();
        PositionNearTray();

        Show();
        Activate();
        Topmost = true;

        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
        ItemsList.SelectedIndex = _view.IsEmpty ? -1 : 0;
    }

    public void HidePanel()
    {
        _hiddenAt = DateTime.Now;
        Hide();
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
            SetHint($"Qo'shildi: {added} ta element", false);
        }
        else
        {
            SetHint("Bu element allaqachon ro'yxatda", true);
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
        StatusText.Foreground = (Brush)FindResource(isError ? "DangerBrush" : "MutedBrush");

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
            SetHint("Fayl topilmadi: " + vm.Path, true);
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
            Title = "Fayllarni tanlang",
            Multiselect = true,
            Filter = "Barcha fayllar|*.*"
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
            Title = "Papkalarni tanlang",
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
        SetHint($"Endi {ideName}'da ochiladi: {vm.Name}", false);
    }

    private void ClearDefaultIdeForItem(LauncherItemVm vm)
    {
        vm.Model.Kind = Directory.Exists(vm.Model.Path) ? LaunchKind.Folder : LaunchKind.File;
        vm.Model.IdeCommand = null;
        vm.Refresh();
        App.SaveSettings();
        SetHint("Endi oddiy ochiladi: " + vm.Name, false);
    }

    private void RebuildItemMenu(LauncherItemVm vm)
    {
        _itemMenu.Items.Clear();

        var openItem = new MenuItem { Header = "Ochish" };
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
                    Header = $"{ide.Name}'da ochish",
                    Icon = CreateMenuIcon(ide.Icon)
                };
                item.Click += (_, _) => OpenInSpecificIde(vm, captured.Command);
                _itemMenu.Items.Add(item);
            }

            var defaultMenu = new MenuItem { Header = "Asosiy IDE'da ochilsin" };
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
                var clearItem = new MenuItem { Header = "Oddiy ochish (IDE'ni o'chirish)" };
                clearItem.Click += (_, _) => ClearDefaultIdeForItem(vm);
                defaultMenu.Items.Add(clearItem);
            }

            _itemMenu.Items.Add(defaultMenu);
        }
        else
        {
            var fallback = new MenuItem { Header = "IDE'da ochish" };
            fallback.Click += (_, _) => OpenInSpecificIde(vm, vm.Model.IdeCommand ?? App.Settings.DefaultIdeCommand);
            _itemMenu.Items.Add(fallback);

            var toggle = new MenuItem
            {
                Header = vm.IsIde ? "Oddiy ochish (IDE'ni o'chirish)" : "IDE'da ochilsin (asosiy)"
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

        var revealItem = new MenuItem { Header = "Explorer'da ko'rsatish" };
        revealItem.Click += OnMenuReveal;
        _itemMenu.Items.Add(revealItem);

        _itemMenu.Items.Add(new Separator());

        var renameItem = new MenuItem { Header = "Nomini o'zgartirish" };
        renameItem.Click += OnMenuRename;
        _itemMenu.Items.Add(renameItem);

        var removeItem = new MenuItem { Header = "Ro'yxatdan olib tashlash" };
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

    private void OnMenuReveal(object sender, RoutedEventArgs e)    {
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
            var newName = PromptWindow.Show(this, "Nomini o'zgartirish", vm.Name);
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
        SetHint("O'chirildi: " + vm.Name, false);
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
