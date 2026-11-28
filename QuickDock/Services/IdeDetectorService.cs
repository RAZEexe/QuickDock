using System.IO;
using System.Windows.Media;

namespace QuickDock.Services;

/// <summary>Represents an IDE or code editor detected on this machine.</summary>
public sealed record DetectedIde(string Name, string Command, ImageSource? Icon);

/// <summary>Discovers installed IDEs and editors (Antigravity, VS Code, Cursor, PyCharm, Visual Studio, etc.).</summary>
public static class IdeDetectorService
{
    private static List<DetectedIde>? _cached;

    public static IReadOnlyList<DetectedIde> GetInstalledIdes(bool refresh = false)
    {
        if (_cached is not null && !refresh)
            return _cached;

        var results = new List<DetectedIde>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(string name, string? exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath))
                return;

            var clean = exePath.Trim().Trim('"');
            if (!File.Exists(clean))
                return;

            if (!seenNames.Add(name) || !seenPaths.Add(clean))
                return;

            var icon = IconService.GetIcon(clean, isFolder: false);
            results.Add(new DetectedIde(name, clean, icon));
        }

        var localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        // 1. Antigravity
        TryAdd("Antigravity", FirstExisting(
            Path.Combine(localApp, @"Programs\antigravity\Antigravity.exe"),
            Path.Combine(localApp, @"Programs\Antigravity IDE\Antigravity IDE.exe"),
            Path.Combine(programFiles, @"Antigravity\Antigravity.exe"),
            FindInPath("antigravity.exe", "antigravity.cmd")));

        // 2. VS Code
        TryAdd("VS Code", FirstExisting(
            Path.Combine(localApp, @"Programs\Microsoft VS Code\Code.exe"),
            Path.Combine(programFiles, @"Microsoft VS Code\Code.exe"),
            FindInPath("code.exe", "code.cmd")));

        // 3. VS Code Insiders
        TryAdd("VS Code Insiders", FirstExisting(
            Path.Combine(localApp, @"Programs\Microsoft VS Code Insiders\Code - Insiders.exe"),
            Path.Combine(programFiles, @"Microsoft VS Code Insiders\Code - Insiders.exe"),
            FindInPath("code-insiders.exe", "code-insiders.cmd")));

        // 4. Cursor
        TryAdd("Cursor", FirstExisting(
            Path.Combine(localApp, @"Programs\cursor\Cursor.exe"),
            Path.Combine(localApp, @"Programs\Cursor\Cursor.exe"),
            Path.Combine(programFiles, @"Cursor\Cursor.exe"),
            FindInPath("cursor.exe", "cursor.cmd")));

        // 5. Windsurf
        TryAdd("Windsurf", FirstExisting(
            Path.Combine(localApp, @"Programs\windsurf\Windsurf.exe"),
            Path.Combine(localApp, @"Programs\Windsurf\Windsurf.exe"),
            FindInPath("windsurf.exe", "windsurf.cmd")));

        // 6. Visual Studio
        TryAdd("Visual Studio", FindVisualStudio(programFiles, programFilesX86) ?? FindInPath("devenv.exe"));

        // 7. JetBrains IDEs
        TryAdd("PyCharm", FindJetBrains(localApp, programFiles, "PyCharm*", "pycharm64.exe", "pycharm.exe")
                          ?? FindInPath("pycharm64.exe", "pycharm.exe"));
        TryAdd("IntelliJ IDEA", FindJetBrains(localApp, programFiles, "IntelliJ IDEA*", "idea64.exe", "idea.exe")
                                ?? FindInPath("idea64.exe", "idea.exe"));
        TryAdd("WebStorm", FindJetBrains(localApp, programFiles, "WebStorm*", "webstorm64.exe", "webstorm.exe")
                           ?? FindInPath("webstorm64.exe", "webstorm.exe"));
        TryAdd("Rider", FindJetBrains(localApp, programFiles, "JetBrains Rider*", "rider64.exe", "rider.exe")
                        ?? FindJetBrains(localApp, programFiles, "Rider*", "rider64.exe", "rider.exe")
                        ?? FindInPath("rider64.exe", "rider.exe"));
        TryAdd("CLion", FindJetBrains(localApp, programFiles, "CLion*", "clion64.exe", "clion.exe")
                        ?? FindInPath("clion64.exe", "clion.exe"));
        TryAdd("GoLand", FindJetBrains(localApp, programFiles, "GoLand*", "goland64.exe", "goland.exe")
                         ?? FindInPath("goland64.exe", "goland.exe"));
        TryAdd("PhpStorm", FindJetBrains(localApp, programFiles, "PhpStorm*", "phpstorm64.exe", "phpstorm.exe")
                           ?? FindInPath("phpstorm64.exe", "phpstorm.exe"));

        // 8. Android Studio
        TryAdd("Android Studio", FirstExisting(
            Path.Combine(programFiles, @"Android\Android Studio\bin\studio64.exe"),
            Path.Combine(localApp, @"Programs\Android Studio\bin\studio64.exe")));

        // 9. Zed
        TryAdd("Zed", FirstExisting(
            Path.Combine(localApp, @"Programs\Zed\Zed.exe"),
            FindInPath("zed.exe")));

        // 10. Sublime Text
        TryAdd("Sublime Text", FirstExisting(
            Path.Combine(programFiles, @"Sublime Text\sublime_text.exe"),
            Path.Combine(programFiles, @"Sublime Text 3\sublime_text.exe"),
            FindInPath("sublime_text.exe", "subl.exe")));

        // 11. Notepad++
        TryAdd("Notepad++", FirstExisting(
            Path.Combine(programFiles, @"Notepad++\notepad++.exe"),
            Path.Combine(programFilesX86, @"Notepad++\notepad++.exe")));

        _cached = results;
        return _cached;
    }

    /// <summary>Returns a friendly name for a command/path if it matches a known IDE, otherwise its filename.</summary>
    public static string GetDisplayName(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return "IDE";

        var clean = command.Trim().Trim('"');
        var match = GetInstalledIdes().FirstOrDefault(i =>
            string.Equals(i.Command, clean, StringComparison.OrdinalIgnoreCase));

        if (match is not null)
            return match.Name;

        var file = Path.GetFileNameWithoutExtension(clean);
        return string.IsNullOrWhiteSpace(file) ? clean : file;
    }

    private static string? FirstExisting(params string?[] candidates)
    {
        foreach (var path in candidates)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                return path;
        }
        return null;
    }

    private static string? FindInPath(params string[] executables)
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv))
            return null;

        var dirs = pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        foreach (var exe in executables)
        {
            foreach (var dir in dirs)
            {
                try
                {
                    var full = Path.Combine(dir.Trim().Trim('"'), exe);
                    if (File.Exists(full))
                        return full;
                }
                catch
                {
                    // Ignore malformed PATH entries.
                }
            }
        }
        return null;
    }

    private static string? FindVisualStudio(params string[] roots)
    {
        foreach (var root in roots)
        {
            if (string.IsNullOrWhiteSpace(root))
                continue;

            var vsBase = Path.Combine(root, "Microsoft Visual Studio");
            if (!Directory.Exists(vsBase))
                continue;

            try
            {
                foreach (var yearDir in Directory.EnumerateDirectories(vsBase).OrderByDescending(d => d))
                {
                    foreach (var editionDir in Directory.EnumerateDirectories(yearDir))
                    {
                        var devenv = Path.Combine(editionDir, "Common7", "IDE", "devenv.exe");
                        if (File.Exists(devenv))
                            return devenv;
                    }
                }
            }
            catch
            {
                // Ignore inaccessible directories.
            }
        }
        return null;
    }

    private static string? FindJetBrains(string localApp, string programFiles, string folderPattern, params string[] exeNames)
    {
        var searchRoots = new[]
        {
            Path.Combine(localApp, "Programs"),
            Path.Combine(localApp, @"Programs\JetBrains"),
            Path.Combine(programFiles, "JetBrains")
        };

        foreach (var root in searchRoots)
        {
            if (!Directory.Exists(root))
                continue;

            try
            {
                foreach (var dir in Directory.EnumerateDirectories(root, folderPattern).OrderByDescending(d => d))
                {
                    foreach (var exe in exeNames)
                    {
                        var candidate = Path.Combine(dir, "bin", exe);
                        if (File.Exists(candidate))
                            return candidate;
                    }
                }
            }
            catch
            {
                // Ignore inaccessible directories.
            }
        }

        // JetBrains Toolbox apps: %LOCALAPPDATA%\JetBrains\Toolbox\apps\<Product>\ch-0\<version>\bin\<exe>
        var toolboxRoot = Path.Combine(localApp, @"JetBrains\Toolbox\apps");
        if (Directory.Exists(toolboxRoot))
        {
            try
            {
                var productPrefix = folderPattern.TrimEnd('*').Split(' ')[0];
                foreach (var appDir in Directory.EnumerateDirectories(toolboxRoot, productPrefix + "*"))
                {
                    var ch0 = Path.Combine(appDir, "ch-0");
                    if (!Directory.Exists(ch0))
                        continue;

                    foreach (var verDir in Directory.EnumerateDirectories(ch0).OrderByDescending(d => d))
                    {
                        foreach (var exe in exeNames)
                        {
                            var candidate = Path.Combine(verDir, "bin", exe);
                            if (File.Exists(candidate))
                                return candidate;
                        }
                    }
                }
            }
            catch
            {
                // Ignore inaccessible directories.
            }
        }

        return null;
    }
}
