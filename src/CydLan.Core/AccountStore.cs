using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CydLan.Core;

public sealed class AccountRecord
{
    public string Id { get; set; } = "";
    public string UserId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string AvatarPath { get; set; } = "";
    public string PinSalt { get; set; } = "";
    public string PinHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastUsedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonIgnore]
    public bool HasPin => PinHash.Length > 0 && PinSalt.Length > 0;

    [JsonIgnore]
    public string Initial => DisplayName.Length > 0 ? DisplayName[..1].ToUpperInvariant() : "C";
}

public sealed class AccountRegistry
{
    public string? ActiveAccountId { get; set; }
    public List<AccountRecord> Accounts { get; set; } = [];
}

/// <summary>Manages per-account isolated storage directories, legacy single-profile migration, and salted PIN verification.</summary>
public sealed class AccountStore
{
    public const int MinPinLength = 4;
    public const int MaxPinLength = 24;
    private const int Pbkdf2Iterations = 100_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    private static readonly string[] LegacyRootFiles =
    [
        "settings.json", "history.json", "contacts.json", "drafts.json",
        "groups.json", "transfers.json", "reminders.json"
    ];

    private static readonly string[] LegacyRootDirectories = ["images", "fonts", "logs"];

    private static readonly HashSet<string> ReservedWindowsNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    private readonly JsonSerializerOptions jsonOptions = new() { WriteIndented = true };

    public string RootDirectory { get; }
    public string AccountsDirectory => Path.Combine(RootDirectory, "accounts");
    public string RegistryPath => Path.Combine(RootDirectory, "accounts.json");

    public AccountStore(string rootDirectory)
    {
        RootDirectory = Path.GetFullPath(rootDirectory);
        Directory.CreateDirectory(RootDirectory);
    }

    public static string NewAccountId() => Guid.NewGuid().ToString("N")[..12];

    public static bool IsValidAccountId(string? id) =>
        !string.IsNullOrEmpty(id) &&
        id.Length <= 32 &&
        id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public string AccountDirectory(string accountId)
    {
        if (!IsValidAccountId(accountId)) throw new ArgumentException("Invalid account identifier.", nameof(accountId));
        return Path.Combine(AccountsDirectory, accountId);
    }

    public static string? ValidatePin(string? pin)
    {
        if (string.IsNullOrEmpty(pin)) return "Enter a PIN";
        if (pin.Length < MinPinLength || pin.Length > MaxPinLength)
            return $"PIN must be {MinPinLength}–{MaxPinLength} characters";
        if (pin.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)))
            return "PIN cannot contain spaces";
        return null;
    }

    public static (string Salt, string Hash) HashPin(string pin)
    {
        if (ValidatePin(pin) is { } error) throw new ArgumentException(error, nameof(pin));
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, HashBytes);
        return (Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    public static bool VerifyPin(AccountRecord account, string? pin)
    {
        if (!account.HasPin) return true;
        if (string.IsNullOrEmpty(pin)) return false;
        try
        {
            byte[] salt = Convert.FromBase64String(account.PinSalt);
            byte[] expected = Convert.FromBase64String(account.PinHash);
            if (salt.Length == 0 || expected.Length == 0) return false;
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public AccountRegistry LoadOrMigrate()
    {
        if (File.Exists(RegistryPath))
        {
            var existing = ReadRegistry();
            if (NormalizeRegistry(existing)) SaveRegistry(existing);
            return existing;
        }

        if (HasLegacyData())
            return MigrateLegacyProfile();

        var fresh = new AccountRegistry();
        SaveRegistry(fresh);
        return fresh;
    }

    public AccountRegistry Load()
    {
        if (!File.Exists(RegistryPath)) return LoadOrMigrate();
        var existing = ReadRegistry();
        if (NormalizeRegistry(existing)) SaveRegistry(existing);
        return existing;
    }

    public AccountRecord? GetActiveAccount()
    {
        var registry = Load();
        if (string.IsNullOrEmpty(registry.ActiveAccountId)) return null;
        return registry.Accounts.FirstOrDefault(a => a.Id == registry.ActiveAccountId);
    }

    public IEnumerable<string> EnumerateAccountDirectories()
    {
        if (!Directory.Exists(AccountsDirectory)) yield break;
        foreach (var dir in Directory.EnumerateDirectories(AccountsDirectory))
            yield return dir;
    }

    public AccountRecord CreateAccount(string displayName, string pin, string firstName = "", string lastName = "", string about = "")
    {
        string trimmedName = (displayName ?? "").Trim();
        if (trimmedName.Length == 0) throw new ArgumentException("Enter a name.", nameof(displayName));
        if (ValidatePin(pin) is { } pinError) throw new ArgumentException(pinError, nameof(pin));

        var registry = Load();
        string id = NewAccountId();
        while (registry.Accounts.Any(a => a.Id == id) || Directory.Exists(Path.Combine(AccountsDirectory, id)))
            id = NewAccountId();

        string dir = AccountDirectory(id);
        Directory.CreateDirectory(dir);
        var store = new LocalStore(dir);
        var (salt, hash) = HashPin(pin);

        string receivedFolder = AllocateReceivedFilesFolder(registry, trimmedName);
        var settings = new AppSettings
        {
            UserId = AppSettings.NewUserId(),
            DisplayName = trimmedName,
            FirstName = (firstName ?? "").Trim(),
            LastName = (lastName ?? "").Trim(),
            About = (about ?? "").Trim(),
            ReceivedFilesFolder = receivedFolder
        };
        store.SaveSettings(settings);

        var now = DateTimeOffset.UtcNow;
        var record = new AccountRecord
        {
            Id = id,
            UserId = settings.UserId,
            DisplayName = settings.DisplayName,
            AvatarPath = settings.AvatarPath,
            PinSalt = salt,
            PinHash = hash,
            CreatedAt = now,
            LastUsedAt = now
        };
        registry.Accounts.Add(record);
        registry.ActiveAccountId = id;
        SaveRegistry(registry);
        return record;
    }

    public bool TrySignIn(string accountId, string? pin, out AccountRecord? account, out string error)
    {
        var registry = Load();
        account = registry.Accounts.FirstOrDefault(a => a.Id == accountId);
        if (account is null)
        {
            error = "Account not found";
            return false;
        }
        if (account.HasPin && !VerifyPin(account, pin))
        {
            error = "Wrong PIN";
            return false;
        }
        account.LastUsedAt = DateTimeOffset.UtcNow;
        registry.ActiveAccountId = account.Id;
        SaveRegistry(registry);
        error = "";
        return true;
    }

    public void SignOut()
    {
        var registry = Load();
        if (registry.ActiveAccountId is null) return;
        registry.ActiveAccountId = null;
        SaveRegistry(registry);
    }

    public void SetPin(string accountId, string newPin)
    {
        if (ValidatePin(newPin) is { } pinError) throw new ArgumentException(pinError, nameof(newPin));
        var registry = Load();
        var account = registry.Accounts.FirstOrDefault(a => a.Id == accountId)
            ?? throw new InvalidOperationException("Account not found.");
        var (salt, hash) = HashPin(newPin);
        account.PinSalt = salt;
        account.PinHash = hash;
        SaveRegistry(registry);
    }

    public bool TryChangePin(string accountId, string? currentPin, string newPin, out string error)
    {
        if (ValidatePin(newPin) is { } pinError)
        {
            error = pinError;
            return false;
        }
        var registry = Load();
        var account = registry.Accounts.FirstOrDefault(a => a.Id == accountId);
        if (account is null)
        {
            error = "Account not found";
            return false;
        }
        if (account.HasPin && !VerifyPin(account, currentPin))
        {
            error = "Wrong current PIN";
            return false;
        }
        var (salt, hash) = HashPin(newPin);
        account.PinSalt = salt;
        account.PinHash = hash;
        SaveRegistry(registry);
        error = "";
        return true;
    }

    public void SyncProfile(string accountId, AppSettings settings)
    {
        var registry = Load();
        var account = registry.Accounts.FirstOrDefault(a => a.Id == accountId);
        if (account is null) return;

        bool changed = false;
        string name = (settings.DisplayName ?? "").Trim();
        if (name.Length > 0 && account.DisplayName != name) { account.DisplayName = name; changed = true; }
        if (AppSettings.IsValidUserId(settings.UserId) && account.UserId != settings.UserId) { account.UserId = settings.UserId; changed = true; }
        if (account.AvatarPath != settings.AvatarPath) { account.AvatarPath = settings.AvatarPath; changed = true; }
        if (changed) SaveRegistry(registry);
    }

    public bool TryDeleteAccount(string accountId, string? pin, out string error)
    {
        var registry = Load();
        var account = registry.Accounts.FirstOrDefault(a => a.Id == accountId);
        if (account is null)
        {
            error = "Account not found";
            return false;
        }
        if (registry.ActiveAccountId == accountId)
        {
            error = "Log out before deleting this account";
            return false;
        }
        if (account.HasPin && !VerifyPin(account, pin))
        {
            error = "Wrong PIN";
            return false;
        }

        registry.Accounts.Remove(account);
        SaveRegistry(registry);

        string dir = AccountDirectory(accountId);
        if (Directory.Exists(dir))
        {
            try { Directory.Delete(dir, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        error = "";
        return true;
    }

    private string AllocateReceivedFilesFolder(AccountRegistry registry, string displayName)
    {
        string baseRoot = AppSettings.DefaultReceivedFilesFolder;
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var existing in registry.Accounts)
        {
            string dir = AccountDirectory(existing.Id);
            if (!Directory.Exists(dir)) continue;
            var s = new LocalStore(dir).LoadSettings();
            string resolved = string.IsNullOrWhiteSpace(s.ReceivedFilesFolder) ? baseRoot : Path.GetFullPath(s.ReceivedFilesFolder);
            taken.Add(resolved);
        }

        string safe = SafeFolderName(displayName);
        string candidate = Path.Combine(baseRoot, safe);
        for (int n = 1; Directory.Exists(candidate) || File.Exists(candidate) || taken.Contains(Path.GetFullPath(candidate)); n++)
            candidate = Path.Combine(baseRoot, $"{safe} [{n}]");
        return candidate;
    }

    private static string SafeFolderName(string displayName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        string cleaned = new(displayName.Where(c => !invalid.Contains(c) && !char.IsControl(c)).ToArray());
        cleaned = cleaned.Trim().TrimEnd('.', ' ');
        if (cleaned.Length > 48) cleaned = cleaned[..48].TrimEnd('.', ' ');
        if (cleaned.Length == 0) cleaned = "Account";
        if (ReservedWindowsNames.Contains(cleaned)) cleaned = "_" + cleaned;
        return cleaned;
    }

    private bool HasLegacyData()
    {
        foreach (string file in LegacyRootFiles)
            if (File.Exists(Path.Combine(RootDirectory, file))) return true;
        foreach (string dir in LegacyRootDirectories)
            if (Directory.Exists(Path.Combine(RootDirectory, dir))) return true;
        return false;
    }

    private AccountRegistry MigrateLegacyProfile()
    {
        string id = NewAccountId();
        string accountDir = AccountDirectory(id);
        Directory.CreateDirectory(accountDir);

        foreach (string file in LegacyRootFiles)
        {
            string source = Path.Combine(RootDirectory, file);
            if (File.Exists(source))
                File.Move(source, Path.Combine(accountDir, file), overwrite: true);
        }

        foreach (string dir in LegacyRootDirectories)
        {
            string source = Path.Combine(RootDirectory, dir);
            string target = Path.Combine(accountDir, dir);
            if (Directory.Exists(source) && !Directory.Exists(target))
                Directory.Move(source, target);
        }

        var store = new LocalStore(accountDir);
        var settings = store.LoadSettings();
        bool settingsChanged = !File.Exists(Path.Combine(accountDir, "settings.json"));
        if (!AppSettings.IsValidUserId(settings.UserId))
        {
            settings.UserId = AppSettings.NewUserId();
            settingsChanged = true;
        }
        if (string.IsNullOrWhiteSpace(settings.DisplayName))
        {
            settings.DisplayName = Environment.UserName;
            settingsChanged = true;
        }

        string oldImages = Path.GetFullPath(Path.Combine(RootDirectory, "images"));
        string newImages = Path.GetFullPath(Path.Combine(accountDir, "images"));
        string oldFontsDir = Path.GetFullPath(Path.Combine(RootDirectory, "fonts"));
        string newFontsDir = Path.GetFullPath(Path.Combine(accountDir, "fonts"));
        string oldFontsUri = new Uri(oldFontsDir + Path.DirectorySeparatorChar).AbsoluteUri;
        string newFontsUri = new Uri(newFontsDir + Path.DirectorySeparatorChar).AbsoluteUri;

        string rewrittenAvatar = RewritePathPrefix(settings.AvatarPath, oldImages, newImages);
        if (rewrittenAvatar != settings.AvatarPath) { settings.AvatarPath = rewrittenAvatar; settingsChanged = true; }

        string rewrittenBg = RewritePathPrefix(settings.ChatBackgroundPath, oldImages, newImages);
        if (rewrittenBg != settings.ChatBackgroundPath) { settings.ChatBackgroundPath = rewrittenBg; settingsChanged = true; }

        if (settings.ImportedFonts is { Count: > 0 })
        {
            for (int i = 0; i < settings.ImportedFonts.Count; i++)
            {
                string original = settings.ImportedFonts[i];
                string updated = RewriteUriOrPath(original, oldFontsUri, newFontsUri, oldFontsDir, newFontsDir);
                if (updated != original) { settings.ImportedFonts[i] = updated; settingsChanged = true; }
            }
        }
        if (settingsChanged) store.SaveSettings(settings);

        var history = store.LoadHistory();
        bool historyChanged = false;
        foreach (var message in history)
        {
            string rewritten = RewritePathPrefix(message.ImagePath, oldImages, newImages);
            if (rewritten != message.ImagePath) { message.ImagePath = rewritten; historyChanged = true; }
        }
        if (historyChanged) store.SaveHistory(history);

        var peers = store.LoadPeers();
        bool peersChanged = false;
        foreach (var peer in peers)
        {
            string rewritten = RewritePathPrefix(peer.AvatarPath, oldImages, newImages);
            if (rewritten != peer.AvatarPath) { peer.AvatarPath = rewritten; peersChanged = true; }
        }
        if (peersChanged) store.SavePeers(peers);

        var transfers = store.LoadTransfers();
        bool transfersChanged = false;
        foreach (var transfer in transfers)
        {
            string rewritten = RewritePathPrefix(transfer.Path, oldImages, newImages);
            if (rewritten != transfer.Path) { transfer.Path = rewritten; transfersChanged = true; }
        }
        if (transfersChanged) store.SaveTransfers(transfers);

        var now = DateTimeOffset.UtcNow;
        var record = new AccountRecord
        {
            Id = id,
            UserId = settings.UserId,
            DisplayName = settings.DisplayName.Trim(),
            AvatarPath = settings.AvatarPath,
            PinSalt = "",
            PinHash = "",
            CreatedAt = now,
            LastUsedAt = now
        };
        var registry = new AccountRegistry
        {
            ActiveAccountId = id,
            Accounts = [record]
        };
        SaveRegistry(registry);
        return registry;
    }

    private static string RewritePathPrefix(string path, string oldRoot, string newRoot)
    {
        if (string.IsNullOrEmpty(path)) return path;
        if (!path.StartsWith(oldRoot, StringComparison.OrdinalIgnoreCase)) return path;
        if (path.Length > oldRoot.Length && path[oldRoot.Length] is not ('\\' or '/')) return path;
        return newRoot + path[oldRoot.Length..];
    }

    private static string RewriteUriOrPath(string value, string oldUriPrefix, string newUriPrefix, string oldDir, string newDir)
    {
        if (string.IsNullOrEmpty(value)) return value;
        if (value.StartsWith(oldUriPrefix, StringComparison.OrdinalIgnoreCase))
            return newUriPrefix + value[oldUriPrefix.Length..];
        return RewritePathPrefix(value, oldDir, newDir);
    }

    private bool NormalizeRegistry(AccountRegistry registry)
    {
        bool changed = false;
        registry.Accounts ??= [];
        for (int i = registry.Accounts.Count - 1; i >= 0; i--)
        {
            var account = registry.Accounts[i];
            if (!IsValidAccountId(account.Id))
            {
                registry.Accounts.RemoveAt(i);
                changed = true;
                continue;
            }
            string dir = AccountDirectory(account.Id);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            if (!AppSettings.IsValidUserId(account.UserId))
            {
                var store = new LocalStore(dir);
                var s = store.LoadSettings();
                if (!AppSettings.IsValidUserId(s.UserId)) { s.UserId = AppSettings.NewUserId(); store.SaveSettings(s); }
                account.UserId = s.UserId;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(account.DisplayName))
            {
                var s = new LocalStore(dir).LoadSettings();
                account.DisplayName = string.IsNullOrWhiteSpace(s.DisplayName) ? Environment.UserName : s.DisplayName.Trim();
                changed = true;
            }
        }
        if (registry.ActiveAccountId is not null && !registry.Accounts.Any(a => a.Id == registry.ActiveAccountId))
        {
            registry.ActiveAccountId = null;
            changed = true;
        }
        return changed;
    }

    private AccountRegistry ReadRegistry()
    {
        try
        {
            return JsonSerializer.Deserialize<AccountRegistry>(File.ReadAllText(RegistryPath), jsonOptions) ?? new();
        }
        catch (JsonException)
        {
            File.Copy(RegistryPath, RegistryPath + ".corrupt-" + DateTime.UtcNow.Ticks, overwrite: true);
            return new();
        }
    }

    private void SaveRegistry(AccountRegistry registry)
    {
        Directory.CreateDirectory(RootDirectory);
        string tmp = RegistryPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(registry, jsonOptions));
        File.Move(tmp, RegistryPath, overwrite: true);
    }
}
