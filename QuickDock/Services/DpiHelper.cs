using System.Runtime.InteropServices;
using WinForms = System.Windows.Forms;

namespace QuickDock.Services;

/// <summary>Per-monitor DPI scale for a given screen (needed to place the window in pixels).</summary>
internal static class DpiHelper
{
    private const int MonitorDefaultToNearest = 2;
    private const int MdtEffectiveDpi = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    public static double GetScale(WinForms.Screen screen)
    {
        try
        {
            var area = screen.WorkingArea;
            var point = new POINT
            {
                X = area.Left + area.Width / 2,
                Y = area.Top + area.Height / 2
            };

            var monitor = MonitorFromPoint(point, MonitorDefaultToNearest);
            if (monitor != IntPtr.Zero &&
                GetDpiForMonitor(monitor, MdtEffectiveDpi, out var dpiX, out _) == 0 &&
                dpiX > 0)
            {
                return dpiX / 96.0;
            }
        }
        catch
        {
            // fall through
        }

        return 1.0;
    }
}
