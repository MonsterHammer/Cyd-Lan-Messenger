using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Windows;
using CydLan.Core;

namespace CydLan.Desktop;

/// <summary>Checks GitHub Releases for newer CydLan builds and applies silent in-place updates.</summary>
public sealed class AppUpdater : INotifyPropertyChanged
{
    public static AppUpdater Shared { get; } = new();

    private static readonly HttpClient Http = CreateClient();

    private AppUpdate.ReleaseInfo? availableUpdate;
    private bool isChecking;
    private bool isDownloading;
    private int downloadProgress;
    private string statusText = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public static Version CurrentVersion =>
        AppUpdate.Normalize(typeof(AppUpdater).Assembly.GetName().Version ?? new Version(0, 1, 0, 0));

    public AppUpdate.ReleaseInfo? AvailableUpdate
    {
        get => availableUpdate;
        private set
        {
            if (availableUpdate == value) return;
            availableUpdate = value;
            Notify();
            Notify(nameof(HasUpdate));
            Notify(nameof(UpdateButtonLabel));
            Notify(nameof(ReleaseNotes));
            Notify(nameof(HasReleaseNotes));
        }
    }

    public bool HasUpdate => AvailableUpdate is { IsNewer: true } && !string.IsNullOrEmpty(AvailableUpdate.InstallerUrl);
    public string ReleaseNotes => AvailableUpdate?.ReleaseNotes ?? "";
    public bool HasReleaseNotes => HasUpdate && !string.IsNullOrWhiteSpace(ReleaseNotes);

    public bool IsChecking
    {
        get => isChecking;
        private set { if (isChecking != value) { isChecking = value; Notify(); Notify(nameof(CanCheck)); Notify(nameof(CanInstall)); } }
    }

    public bool IsDownloading
    {
        get => isDownloading;
        private set
        {
            if (isDownloading != value)
            {
                isDownloading = value;
                Notify();
                Notify(nameof(CanCheck));
                Notify(nameof(CanInstall));
                Notify(nameof(UpdateButtonLabel));
            }
        }
    }

    public int DownloadProgress
    {
        get => downloadProgress;
        private set { if (downloadProgress != value) { downloadProgress = value; Notify(); Notify(nameof(UpdateButtonLabel)); } }
    }

    public string StatusText
    {
        get => statusText;
        private set { if (statusText != value) { statusText = value; Notify(); Notify(nameof(HasStatus)); } }
    }

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusText);
    public bool CanCheck => !IsChecking && !IsDownloading;
    public bool CanInstall => HasUpdate && !IsChecking && !IsDownloading;

    public string UpdateButtonLabel => IsDownloading
        ? (DownloadProgress > 0 ? $"Updating {DownloadProgress}%" : "Updating…")
        : AvailableUpdate is { IsNewer: true } r
            ? $"Update {r.Version.ToString(3)}"
            : "Update";

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CydLan", CurrentVersion.ToString(3)));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    public async Task<AppUpdate.ReleaseInfo?> CheckForUpdatesAsync(bool silent = false, CancellationToken ct = default)
    {
        if (IsChecking || IsDownloading) return AvailableUpdate;
        IsChecking = true;
        if (!silent) StatusText = "Checking…";
        try
        {
            using var response = await Http.GetAsync(AppUpdate.LatestReleaseApiUrl, ct);
            if (!response.IsSuccessStatusCode)
            {
                if (!silent) StatusText = response.StatusCode == System.Net.HttpStatusCode.NotFound
                    ? "No release published"
                    : $"Update check failed ({(int)response.StatusCode})";
                return null;
            }
            string json = await response.Content.ReadAsStringAsync(ct);
            var info = AppUpdate.ParseReleaseJson(json, CurrentVersion);
            if (info is null)
            {
                if (!silent) StatusText = "Up to date";
                return null;
            }
            if (info.IsNewer && !string.IsNullOrEmpty(info.InstallerUrl))
            {
                AvailableUpdate = info;
                StatusText = $"Version {info.Version.ToString(3)} available";
            }
            else
            {
                AvailableUpdate = null;
                if (!silent) StatusText = "Up to date";
            }
            return info;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException or System.Text.Json.JsonException)
        {
            if (!silent) StatusText = "Offline";
            return null;
        }
        finally
        {
            IsChecking = false;
        }
    }

    /// <summary>Downloads the latest installer, verifies its SHA-256 if published, and launches a silent in-place update.</summary>
    public async Task<bool> DownloadAndInstallAsync(CancellationToken ct = default)
    {
        if (IsDownloading || AvailableUpdate is not { IsNewer: true } release || string.IsNullOrEmpty(release.InstallerUrl))
            return false;

        IsDownloading = true;
        DownloadProgress = 0;
        StatusText = $"Downloading {release.Version.ToString(3)}…";

        string stagingDir = Path.Combine(Path.GetTempPath(), "CydLan-Update");
        string installerPath = Path.Combine(stagingDir, Path.GetFileName(release.InstallerName));
        try
        {
            Directory.CreateDirectory(stagingDir);
            using var downloadClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            downloadClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CydLan", CurrentVersion.ToString(3)));

            using (var resp = await downloadClient.GetAsync(release.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? release.InstallerSize;
                await using var input = await resp.Content.ReadAsStreamAsync(ct);
                await using var output = new FileStream(installerPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                byte[] buffer = new byte[81920];
                long readTotal = 0;
                int lastPct = -1;
                int n;
                while ((n = await input.ReadAsync(buffer, ct)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, n), ct);
                    readTotal += n;
                    if (total > 0)
                    {
                        int pct = (int)Math.Clamp(readTotal * 100 / total, 0, 100);
                        if (pct != lastPct)
                        {
                            lastPct = pct;
                            DownloadProgress = pct;
                            StatusText = $"Downloading {pct}%";
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(release.Sha256Url))
            {
                StatusText = "Verifying…";
                string shaText = await downloadClient.GetStringAsync(release.Sha256Url, ct);
                string? expected = AppUpdate.ParseSha256(shaText);
                if (expected is not null)
                {
                    string actual = await Task.Run(() => AppUpdate.ComputeFileSha256(installerPath), ct);
                    if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        TryDelete(installerPath);
                        StatusText = "Checksum mismatch";
                        return false;
                    }
                }
            }

            StatusText = "Installing…";
            LaunchSilentUpdater(installerPath, ResolveInstallDir());
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => System.Windows.Application.Current.Shutdown());
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or TaskCanceledException or OperationCanceledException or Win32Exception)
        {
            TryDelete(installerPath);
            StatusText = "Update failed";
            return false;
        }
        finally
        {
            IsDownloading = false;
        }
    }

    internal static string ResolveInstallDir()
    {
        string? processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath)
            && string.Equals(Path.GetFileName(processPath), "CydLan.exe", StringComparison.OrdinalIgnoreCase))
        {
            string? dir = Path.GetDirectoryName(processPath);
            if (!string.IsNullOrWhiteSpace(dir)) return dir;
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CydLan");
    }

    private static void LaunchSilentUpdater(string installerPath, string installDir)
    {
        string scriptPath = Path.Combine(Path.GetDirectoryName(installerPath)!, "apply-update.cmd");
        string targetExe = Path.Combine(installDir, "CydLan.exe");
        int pid = Environment.ProcessId;

        string script = $"""
            @echo off
            setlocal
            :wait
            tasklist /FI "PID eq {pid}" 2>NUL | find "{pid}" >NUL
            if not errorlevel 1 (
                timeout /t 1 /nobreak >NUL
                goto wait
            )
            "{installerPath}" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="{installDir}"
            if exist "{targetExe}" start "" "{targetExe}"
            del /f /q "{installerPath}" >NUL 2>&1
            del /f /q "%~f0" >NUL 2>&1
            """;
        File.WriteAllText(scriptPath, script);

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"\"{scriptPath}\"\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
