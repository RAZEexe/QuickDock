using System.Drawing;
using System.Windows.Forms;

namespace QuickDock.Tray;

/// <summary>System tray icon + right-click menu. Uses WinForms NotifyIcon (light and reliable).</summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _openItem;
    private readonly ToolStripMenuItem _settingsMenuItem;
    private readonly ToolStripMenuItem _configItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly ToolStripMenuItem _exitItem;
    private readonly Icon _icon;

    public event Action? ToggleRequested;
    public event Action? SettingsRequested;
    public event Action? OpenConfigRequested;
    public event Action? ExitRequested;
    public event Action<bool>? StartupToggled;

    public TrayIconHost()
    {
        _icon = LoadIcon();

        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = Services.LocalizationService.Get("TrayTooltip"),
            Visible = true
        };

        _menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            Font = new Font("Segoe UI", 9.5f),
            Padding = new Padding(4)
        };

        _openItem = new ToolStripMenuItem { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        _openItem.Click += (_, _) => ToggleRequested?.Invoke();

        _settingsMenuItem = new ToolStripMenuItem();
        _settingsMenuItem.Click += (_, _) => SettingsRequested?.Invoke();

        _configItem = new ToolStripMenuItem();
        _configItem.Click += (_, _) => OpenConfigRequested?.Invoke();

        _startupItem = new ToolStripMenuItem
        {
            CheckOnClick = false,
            Checked = Services.StartupService.IsEnabled
        };
        _startupItem.Click += (_, _) =>
        {
            var newState = !_startupItem.Checked;
            _startupItem.Checked = newState;
            StartupToggled?.Invoke(newState);
        };

        _exitItem = new ToolStripMenuItem();
        _exitItem.Click += (_, _) => ExitRequested?.Invoke();

        _menu.Items.Add(_openItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_settingsMenuItem);
        _menu.Items.Add(_configItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_startupItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_exitItem);

        _notifyIcon.ContextMenuStrip = _menu;
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ToggleRequested?.Invoke();
        };

        ApplyLocalization();
        ApplyTheme(light: false);
    }

    public void RefreshStartupState(bool enabled) => _startupItem.Checked = enabled;

    public void ApplyLocalization()
    {
        _notifyIcon.Text = Services.LocalizationService.Get("TrayTooltip");
        _openItem.Text = Services.LocalizationService.Get("TrayOpen");
        _settingsMenuItem.Text = Services.LocalizationService.Get("TraySettings");
        _configItem.Text = Services.LocalizationService.Get("TrayFolder");
        _startupItem.Text = Services.LocalizationService.Get("TrayStartup");
        _exitItem.Text = Services.LocalizationService.Get("TrayExit");
    }

    /// <summary>Matches the tray menu to the active Light / Dark / Glass palette.</summary>
    public void ApplyTheme(bool light)
    {
        var background = light ? Color.FromArgb(250, 251, 253) : Color.FromArgb(26, 28, 33);
        var foreground = light ? Color.FromArgb(23, 26, 31) : Color.FromArgb(240, 242, 246);
        var border = light ? Color.FromArgb(214, 220, 229) : Color.FromArgb(58, 63, 74);
        var hover = light ? Color.FromArgb(233, 237, 244) : Color.FromArgb(44, 48, 58);

        _menu.BackColor = background;
        _menu.ForeColor = foreground;
        _menu.Renderer = new ToolStripProfessionalRenderer(new ThemedColorTable(background, border, hover))
        {
            RoundedEdges = false
        };

        foreach (ToolStripItem item in _menu.Items)
        {
            item.BackColor = background;
            item.ForeColor = foreground;
        }
    }

    private static Icon LoadIcon()
    {
        try
        {
            var resource = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/Assets/app.ico"));
            if (resource is not null)
                return new Icon(resource.Stream, SystemInformation.SmallIconSize);
        }
        catch
        {
            // fall through to the default icon
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
    }

    private sealed class ThemedColorTable : ProfessionalColorTable
    {
        private readonly Color _background;
        private readonly Color _border;
        private readonly Color _hover;

        public ThemedColorTable(Color background, Color border, Color hover)
        {
            _background = background;
            _border = border;
            _hover = hover;
        }

        public override Color ToolStripDropDownBackground => _background;
        public override Color ImageMarginGradientBegin => _background;
        public override Color ImageMarginGradientMiddle => _background;
        public override Color ImageMarginGradientEnd => _background;
        public override Color MenuBorder => _border;
        public override Color MenuItemBorder => _hover;
        public override Color MenuItemSelected => _hover;
        public override Color MenuItemSelectedGradientBegin => _hover;
        public override Color MenuItemSelectedGradientEnd => _hover;
        public override Color SeparatorDark => _border;
        public override Color SeparatorLight => _background;
    }
}
