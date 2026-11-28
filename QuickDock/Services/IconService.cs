using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace QuickDock.Services;

/// <summary>Extracts the real Windows shell icon for a file or folder.</summary>
public static class IconService
{
    private const uint SHGFI_ICON = 0x000000100;
    private const uint SHGFI_LARGEICON = 0x000000000;
    private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
    private const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;
    private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static ImageSource? GetIcon(string path, bool isFolder)
    {
        var key = path + "|" + isFolder;
        if (Cache.TryGetValue(key, out var cached))
            return cached;

        ImageSource? result = null;
        try
        {
            var exists = isFolder ? Directory.Exists(path) : File.Exists(path);

            // For missing files we ask the shell about the extension only.
            var probe = path;
            if (!exists)
                probe = isFolder ? "folder" : "file" + (Path.GetExtension(path) ?? string.Empty);

            var info = new SHFILEINFO();
            var flags = SHGFI_ICON | SHGFI_LARGEICON | (exists ? 0u : SHGFI_USEFILEATTRIBUTES);
            var attrs = isFolder ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;

            var handle = SHGetFileInfo(probe, attrs, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), flags);
            if (handle != IntPtr.Zero && info.hIcon != IntPtr.Zero)
            {
                try
                {
                    var bitmap = Imaging.CreateBitmapSourceFromHIcon(
                        info.hIcon,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    bitmap.Freeze();
                    result = bitmap;
                }
                finally
                {
                    DestroyIcon(info.hIcon);
                }
            }
        }
        catch
        {
            result = null;
        }

        Cache[key] = result;
        return result;
    }

    public static void ClearCache() => Cache.Clear();
}
