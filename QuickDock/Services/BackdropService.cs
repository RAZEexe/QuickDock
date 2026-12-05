using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D = System.Drawing;
using PF = System.Drawing.Imaging.PixelFormat;

namespace QuickDock.Services;

/// <summary>
/// Grabs the desktop pixels behind a window and returns them as a small bitmap.
/// Combined with a WPF <c>BlurEffect</c> and a tint layer this produces a real
/// frosted-glass backdrop (the standard Win10-friendly acrylic substitute).
/// </summary>
internal static class BackdropService
{
    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private const double Downscale = 0.25;

    public static ImageSource? Capture(double leftDip, double topDip, double widthDip, double heightDip, double scale)
    {
        try
        {
            var x = (int)Math.Round(leftDip * scale);
            var y = (int)Math.Round(topDip * scale);
            var width = Math.Max(1, (int)Math.Round(widthDip * scale));
            var height = Math.Max(1, (int)Math.Round(heightDip * scale));

            using var full = new D.Bitmap(width, height, PF.Format32bppPArgb);
            using (var graphics = D.Graphics.FromImage(full))
            {
                graphics.CopyFromScreen(x, y, 0, 0, new D.Size(width, height), D.CopyPixelOperation.SourceCopy);
            }

            var smallWidth = Math.Max(24, (int)Math.Round(width * Downscale));
            var smallHeight = Math.Max(24, (int)Math.Round(height * Downscale));

            using var small = new D.Bitmap(smallWidth, smallHeight, PF.Format32bppPArgb);
            using (var graphics = D.Graphics.FromImage(small))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.DrawImage(full, new D.Rectangle(0, 0, smallWidth, smallHeight));
            }

            var handle = small.GetHbitmap();
            try
            {
                var source = Imaging.CreateBitmapSourceFromHBitmap(
                    handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally
            {
                DeleteObject(handle);
            }
        }
        catch
        {
            return null;
        }
    }
}
