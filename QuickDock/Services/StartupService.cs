using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace QuickDock.Services;

/// <summary>Adds / removes the HKCU Run registry value so the app starts silently with Windows.</summary>
public static class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "QuickDock";

    /// <summary>The command line that should be registered for autostart.</summary>
    public static string Command
    {
        get
        {
            var processPath = Environment.ProcessPath ?? string.Empty;
            var fileName = Path.GetFileName(processPath);

            // When started via "dotnet run", register the dll instead of dotnet.exe alone.
            if (fileName.Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            {
                var assembly = Path.Combine(AppContext.BaseDirectory, "QuickDock.dll");
                if (File.Exists(assembly))
                    return $"\"{processPath}\" \"{assembly}\"";
            }

            if (!string.IsNullOrEmpty(processPath))
                return $"\"{processPath}\"";

            var fallback = Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
            return string.IsNullOrEmpty(fallback) ? string.Empty : $"\"{fallback}\"";
        }
    }

    public static bool IsEnabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
                return key?.GetValue(ValueName) is string value && value.Length > 0;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>Writes or removes the Run value only when it differs from the desired state.</summary>
    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);
            if (key is null)
                return;

            var current = key.GetValue(ValueName) as string;

            if (enabled)
            {
                var expected = Command;
                if (string.IsNullOrEmpty(expected))
                    return;

                if (!string.Equals(current, expected, StringComparison.OrdinalIgnoreCase))
                    key.SetValue(ValueName, expected);
            }
            else if (current is not null)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Autostart is a convenience — never fail the app because of it.
        }
    }
}
