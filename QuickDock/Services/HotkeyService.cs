using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace QuickDock.Services;

/// <summary>Registers the global Ctrl+Alt+Space hotkey on a hidden message-only window.</summary>
public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x5150;

    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkSpace = 0x20;

    private HwndSource? _source;
    private bool _registered;

    public event Action? Pressed;

    public bool IsRegistered => _registered;

    public void Apply(bool enabled)
    {
        if (enabled)
            Register();
        else
            Unregister();
    }

    private void Register()
    {
        if (_registered)
            return;

        try
        {
            if (_source is null)
            {
                var parameters = new HwndSourceParameters("QuickDockHotkey")
                {
                    Width = 0,
                    Height = 0,
                    WindowStyle = 0,
                    ParentWindow = new IntPtr(-3) // HWND_MESSAGE
                };

                _source = new HwndSource(parameters);
                _source.AddHook(Hook);
            }

            _registered = RegisterHotKey(_source.Handle, HotkeyId, ModControl | ModAlt | ModNoRepeat, VkSpace);
        }
        catch
        {
            _registered = false;
        }
    }

    private void Unregister()
    {
        try
        {
            if (_registered && _source is not null)
                UnregisterHotKey(_source.Handle, HotkeyId);
        }
        catch
        {
            // ignored
        }
        finally
        {
            _registered = false;
        }
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            Pressed?.Invoke();
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Unregister();
        _source?.RemoveHook(Hook);
        _source?.Dispose();
        _source = null;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
