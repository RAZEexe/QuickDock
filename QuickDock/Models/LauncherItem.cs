namespace QuickDock.Models;

/// <summary>How an item should be launched.</summary>
public enum LaunchKind
{
    /// <summary>Open with the Windows default application.</summary>
    File,

    /// <summary>Open in Windows Explorer.</summary>
    Folder,

    /// <summary>Open the file/folder inside the configured IDE.</summary>
    Ide
}

/// <summary>One entry of the launcher list. Only the path is stored — no shortcuts are created.</summary>
public sealed class LauncherItem
{
    public string Path { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public LaunchKind Kind { get; set; } = LaunchKind.File;

    /// <summary>Optional per-item IDE command. When empty the global default is used.</summary>
    public string? IdeCommand { get; set; }
}
