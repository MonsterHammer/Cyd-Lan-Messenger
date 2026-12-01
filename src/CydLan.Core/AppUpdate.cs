using System.Security.Cryptography;
using System.Text.Json;

namespace CydLan.Core;

/// <summary>Parses GitHub Release metadata and verifies downloaded Windows installer packages.</summary>
public static class AppUpdate
{
    public const string RepoOwner = "MonsterHammer";
    public const string RepoName = "Cyd-Lan-Messenger";
    public const string LatestReleaseApiUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";
    public const string ReleasesPageUrl = $"https://github.com/{RepoOwner}/{RepoName}/releases/latest";

    public sealed record ReleaseInfo(
        Version Version,
        string Tag,
        string HtmlUrl,
        string InstallerUrl,
        string InstallerName,
        long InstallerSize,
        string? Sha256Url,
        bool IsNewer,
        string ReleaseNotes = "");

    /// <summary>Parses a GitHub tag or assembly version ("v0.1.33", "0.1.33", "0.1.33.0") into a normalized 3-part Version.</summary>
    public static Version? ParseVersion(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string s = raw.Trim();
        if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s[1..];
        int dash = s.IndexOfAny(['-', '+']);
        if (dash >= 0) s = s[..dash];
        if (!Version.TryParse(s, out var v)) return null;
        return Normalize(v);
    }

    public static Version Normalize(Version v) =>
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build), Math.Max(0, v.Revision));

    public static bool IsNewer(Version candidate, Version current) =>
        Normalize(candidate) > Normalize(current);

    /// <summary>Parses the JSON body from GitHub's /releases/latest endpoint and locates the Windows x64 setup exe.</summary>
    public static ReleaseInfo? ParseReleaseJson(string json, Version currentVersion)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True) return null;
        if (root.TryGetProperty("prerelease", out var pre) && pre.ValueKind == JsonValueKind.True) return null;

        string tag = root.TryGetProperty("tag_name", out var tagEl) ? (tagEl.GetString() ?? "") : "";
        var version = ParseVersion(tag);
        if (version is null) return null;

        string htmlUrl = root.TryGetProperty("html_url", out var htmlEl) && !string.IsNullOrWhiteSpace(htmlEl.GetString())
            ? htmlEl.GetString()!
            : ReleasesPageUrl;

        string releaseNotes = root.TryGetProperty("body", out var bodyEl) ? (bodyEl.GetString() ?? "").Trim() : "";

        string installerUrl = "";
        string installerName = "";
        long installerSize = 0;
        string? shaUrl = null;

        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assets.EnumerateArray())
            {
                string name = asset.TryGetProperty("name", out var nEl) ? (nEl.GetString() ?? "") : "";
                string url = asset.TryGetProperty("browser_download_url", out var uEl) ? (uEl.GetString() ?? "") : "";
                long size = asset.TryGetProperty("size", out var sEl) && sEl.TryGetInt64(out long sz) ? sz : 0;
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url)) continue;

                if (name.EndsWith("-Setup-x64.exe", StringComparison.OrdinalIgnoreCase))
                {
                    installerName = name;
                    installerUrl = url;
                    installerSize = size;
                }
                else if (string.IsNullOrEmpty(installerUrl) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    installerName = name;
                    installerUrl = url;
                    installerSize = size;
                }
            }

            if (!string.IsNullOrEmpty(installerName))
            {
                string expectedShaName = installerName + ".sha256";
                foreach (var asset in assets.EnumerateArray())
                {
                    string name = asset.TryGetProperty("name", out var nEl) ? (nEl.GetString() ?? "") : "";
                    string url = asset.TryGetProperty("browser_download_url", out var uEl) ? (uEl.GetString() ?? "") : "";
                    if (string.Equals(name, expectedShaName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(url))
                    {
                        shaUrl = url;
                        break;
                    }
                }
            }
        }

        return new ReleaseInfo(
            version,
            tag,
            htmlUrl,
            installerUrl,
            installerName,
            installerSize,
            shaUrl,
            IsNewer(version, currentVersion),
            releaseNotes);
    }

    /// <summary>Extracts a 64-character lowercase hex SHA-256 digest from a .sha256 file.</summary>
    public static string? ParseSha256(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        string token = content.Trim().Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        if (token.Length != 64) return null;
        foreach (char c in token)
            if (!Uri.IsHexDigit(c)) return null;
        return token.ToLowerInvariant();
    }

    public static string ComputeFileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
