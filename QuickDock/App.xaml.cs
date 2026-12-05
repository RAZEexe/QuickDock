using System.IO;
using System.Threading;
using System.Windows;
using QuickDock.Models;
using QuickDock.Services;
using QuickDock.Tray;
using QuickDock.Views;

namespace QuickDock;

public partial class App : Application
{
    private const string MutexName = @"Local\QuickDock.SingleInstance";
    private const string ShowEventName = @"Local\QuickDock.ShowPanel";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private RegisteredWaitHandle? _showWait;
    private TrayIconHost? _tray;
    private HotkeyService? _hotkey;
    private SettingsWindow? _settings;

    public static AppSettings Settings { get; private set; } = new();

    public static PanelWindow Panel { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            SignalRunningInstance();
            Shutdown();
            return;
        }

        Settings = StorageService.Load();
        ThemeService.Apply(Settings.Theme, Settings.GlassEffectEnabled, Settings.GlassTint);

        // Create the config file on first run so it is easy to find and edit.
        if (!File.Exists(StorageService.ConfigFile))
            StorageService.Save(Settings);

        DispatcherUnhandledException += (_, args) =>
        {
            LogError(args.Exception);
            args.Handled = true;
        };

        Panel = new PanelWindow();

        _tray = new TrayIconHost();
        _tray.ApplyTheme(ThemeService.IsLight);
        _tray.ToggleRequested += () => Dispatcher.BeginInvoke(new Action(TogglePanel));
        _tray.SettingsRequested += () => Dispatcher.BeginInvoke(new Action(OpenSettings));
        _tray.OpenConfigRequested += () => Dispatcher.BeginInvoke(new Action(OpenConfigFolder));
        _tray.StartupToggled += enabled => Dispatcher.BeginInvoke(new Action(() =>
        {
            Settings.StartWithWindows = enabled;
            StartupService.Apply(enabled);
            SaveSettings();
        }));
        _tray.ExitRequested += () => Dispatcher.BeginInvoke(new Action(ExitApp));

        _hotkey = new HotkeyService();
        _hotkey.Pressed += () => Dispatcher.BeginInvoke(new Action(TogglePanel));
        _hotkey.Apply(Settings.HotkeyEnabled);

        StartupService.Apply(Settings.StartWithWindows);

        // Allow a second launch to bring the panel up.
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        _showWait = ThreadPool.RegisterWaitForSingleObject(
            _showEvent,
            (_, _) => Dispatcher.BeginInvoke(new Action(TogglePanel)),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);

        if (e.Args.Any(a => a is "--show" or "-s"))
            TogglePanel();
        else if (e.Args.Any(a => a is "--settings"))
            OpenSettings();
    }

    public static void TogglePanel()
    {
        if (Panel.IsVisible)
        {
            Panel.HidePanel();
            return;
        }

        if (Panel.WasJustHidden)
            return;

        Panel.ShowPanel();
    }

    public static void SaveSettings() => StorageService.Save(Settings);

    /// <summary>Re-applies the palette and every dependent visual (panel backdrop, tray menu).</summary>
    public static void ApplyTheme()
    {
        ThemeService.Apply(Settings.Theme, Settings.GlassEffectEnabled, Settings.GlassTint);

        if (Current is not App app)
            return;

        app._tray?.ApplyTheme(ThemeService.IsLight);
        Panel?.ApplyThemeVisuals();
    }

    /// <summary>Re-applies hotkey registration and tray checkbox state after the settings window is saved.</summary>
    public static void ApplyRuntimeSettings()
    {
        if (Current is not App app)
            return;

        app._hotkey?.Apply(Settings.HotkeyEnabled);
        app._tray?.RefreshStartupState(Settings.StartWithWindows);
        ApplyTheme();
    }

    public static void OpenSettings()
    {
        if (Panel is not null)
            Panel.HidePanel();

        if (App.Current is not App app || app._settings is not null)
            return;

        var window = new SettingsWindow();
        app._settings = window;
        window.Closed += (_, _) => app._settings = null;
        window.Show();
        window.Activate();
    }

    public static void OpenConfigFolder()
    {
        try
        {
            Directory.CreateDirectory(StorageService.ConfigFolder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "\"" + StorageService.ConfigFolder + "\"",
                UseShellExecute = true
            });
        }
        catch
        {
            // ignored
        }
    }

    public static void ExitApp()
    {
        if (App.Current is App app)
        {
            app._tray?.Dispose();
            app._tray = null;
            app._hotkey?.Dispose();
            app._hotkey = null;
        }

        App.Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _hotkey?.Dispose();
        _showWait?.Unregister(null);
        _showEvent?.Dispose();

        try
        {
            _mutex?.ReleaseMutex();
        }
        catch
        {
            // not owned — ignore
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }

    private static void SignalRunningInstance()
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var handle))
            {
                using (handle)
                    handle.Set();
            }
        }
        catch
        {
            // ignored
        }
    }

    private static void LogError(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(StorageService.ConfigFolder);
            File.AppendAllText(
                Path.Combine(StorageService.ConfigFolder, "error.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {exception}\r\n\r\n");
        }
        catch
        {
            // ignored
        }
    }
}
