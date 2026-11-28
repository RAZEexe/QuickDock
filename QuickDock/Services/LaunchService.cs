using System.Diagnostics;
using System.IO;
using QuickDock.Models;

namespace QuickDock.Services;

/// <summary>Opens files, folders and IDE projects. Never creates shortcuts.</summary>
public static class LaunchService
{
    /// <summary>Opens the item the normal way (default app / Explorer / IDE). Returns an error message or null.</summary>
    public static string? Launch(LauncherItem item, AppSettings settings)
    {
        try
        {
            var isFolder = Directory.Exists(item.Path);
            var isFile = File.Exists(item.Path);

            if (!isFolder && !isFile)
                return "Fayl topilmadi: " + item.Path;

            return item.Kind switch
            {
                LaunchKind.Ide => OpenInIde(item.Path, item.IdeCommand ?? settings.DefaultIdeCommand),
                LaunchKind.Folder => OpenFolder(item.Path),
                _ => OpenWithDefaultApp(item.Path)
            };
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static string? OpenWithDefaultApp(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static string? OpenFolder(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = Quote(path),
                UseShellExecute = true
            });
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static string? RevealInExplorer(string path)
    {
        try
        {
            if (Directory.Exists(path))
                return OpenFolder(path);

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "/select," + Quote(path),
                UseShellExecute = true
            });
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static string? OpenInIde(string path, string? command)
    {
        try
        {
            var exe = string.IsNullOrWhiteSpace(command) ? "code" : command.Trim().Trim('"');

            var workingDir = Directory.Exists(path)
                ? path
                : Path.GetDirectoryName(path) ?? string.Empty;

            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = Quote(path),
                WorkingDirectory = workingDir,
                UseShellExecute = true
            });
            return null;
        }
        catch (Exception ex)
        {
            return "IDE ochilmadi (" + command + "): " + ex.Message;
        }
    }

    private static string Quote(string value) => "\"" + value + "\"";
}
