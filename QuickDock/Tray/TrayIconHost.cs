using System.Drawing;
using System.Windows.Forms;

namespace QuickDock.Tray;

/// <summary>System tray icon + right-click menu. Uses WinForms NotifyIcon (light and reliable).</summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _startupItem;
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
            Text = "QuickDock — loyihalar va fayllar",
            Visible = true
        };

        var menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            BackColor = Color.FromArgb(30, 32, 36),
            ForeColor = Color.FromArgb(237, 240, 244),
            Font = new Font("Segoe UI", 9.5f),
            Padding = new Padding(4),
            Renderer = new ToolStripProfessionalRenderer(new DarkColorTable()) { RoundedEdges = false }
        };

        var openItem = new ToolStripMenuItem("Panelni ochish") { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        openItem.Click += (_, _) => ToggleRequested?.Invoke();

        var settingsItem = new ToolStripMenuItem("Sozlamalar…");
        settingsItem.Click += (_, _) => SettingsRequested?.Invoke();

        var configItem = new ToolStripMenuItem("Sozlamalar papkasi");
        configItem.Click += (_, _) => OpenConfigRequested?.Invoke();

        _startupItem = new ToolStripMenuItem("Windows bilan ishga tushish")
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

        var exitItem = new ToolStripMenuItem("Chiqish");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(settingsItem);
        menu.Items.Add(configItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ToggleRequested?.Invoke();
        };
    }

    public void RefreshStartupState(bool enabled) => _startupItem.Checked = enabled;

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

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        private static readonly Color Background = Color.FromArgb(30, 32, 36);
        private static readonly Color Border = Color.FromArgb(58, 63, 71);
        private static readonly Color Hover = Color.FromArgb(52, 56, 63);

        public override Color ToolStripDropDownBackground => Background;
        public override Color ImageMarginGradientBegin => Background;
        public override Color ImageMarginGradientMiddle => Background;
        public override Color ImageMarginGradientEnd => Background;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Background;
    }
}
