using System;
using System.Reflection;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace QuickDock.Services;

public class UpdateService
{
    private const string RepoUrl = "https://github.com/RAZEexe/QuickDock";

    private readonly UpdateManager _updateManager;
    private readonly Action? _beforeRestart;
    private UpdateInfo? _newVersion;

    public UpdateService(Action? beforeRestart = null)
    {
        _beforeRestart = beforeRestart;
        // GitHub repozitoriyangiz manzili
        var source = new GithubSource(RepoUrl, null, false);
        _updateManager = new UpdateManager(source);
    }

    public event Action? StateChanged;

    public bool IsInstalled => _updateManager.IsInstalled;

    public string CurrentVersion =>
        _updateManager.IsInstalled && _updateManager.CurrentVersion is not null
            ? _updateManager.CurrentVersion.ToString()
            : Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    public string? AvailableVersion { get; private set; }
    public bool IsChecking { get; private set; }
    public bool IsDownloading { get; private set; }
    public bool IsUpdateDownloaded { get; private set; }
    public int DownloadProgress { get; private set; }
    public string? LastError { get; private set; }

    // 1. Ilova ochilganda yangi versiya bor-yo'qligini tekshiradi
    public async Task<string?> CheckForUpdateAsync()
    {
        // Visual Studio'da Debug qilayotganda xato bermasligi uchun tekshiruv
        if (!_updateManager.IsInstalled)
            return null;

        if (IsChecking || IsDownloading)
            return AvailableVersion;

        IsChecking = true;
        LastError = null;
        StateChanged?.Invoke();

        try
        {
            _newVersion = await _updateManager.CheckForUpdatesAsync();
            AvailableVersion = _newVersion?.TargetFullRelease.Version.ToString();
            if (_newVersion is null)
                IsUpdateDownloaded = false;

            return AvailableVersion;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
        finally
        {
            IsChecking = false;
            StateChanged?.Invoke();
        }
    }

    // 2. Foydalanuvchi "Download update" tugmasini bosganda chaqiriladi
    public async Task DownloadUpdateAsync(Action<int>? onProgressChanged = null)
    {
        if (_newVersion == null || IsDownloading)
            return;

        IsDownloading = true;
        DownloadProgress = 0;
        LastError = null;
        StateChanged?.Invoke();

        try
        {
            await _updateManager.DownloadUpdatesAsync(_newVersion, progress =>
            {
                DownloadProgress = progress;
                onProgressChanged?.Invoke(progress); // 0 dan 100 gacha foizni UI ga uzatadi
                StateChanged?.Invoke();
            });

            DownloadProgress = 100;
            IsUpdateDownloaded = true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
        finally
        {
            IsDownloading = false;
            StateChanged?.Invoke();
        }
    }

    // 3. Yuklash tugagach "Restart to update" tugmasini bosganda chaqiriladi
    public void RestartToUpdate()
    {
        if (_newVersion == null)
            return;

        _beforeRestart?.Invoke();
        _updateManager.ApplyUpdatesAndRestart(_newVersion);
    }
}
