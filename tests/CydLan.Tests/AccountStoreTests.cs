using CydLan.Core;

internal static class AccountStoreTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static Task RunAsync()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "CydLan-accounts-" + Guid.NewGuid().ToString("N"));
        try
        {
            TestFreshInstall(Path.Combine(tempRoot, "fresh"));
            TestLegacyMigrationAndPathRewrite(Path.Combine(tempRoot, "migrated"));
            TestAccountLifecycleAndPinIsolation(Path.Combine(tempRoot, "multi"));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
        return Task.CompletedTask;
    }

    private static void TestFreshInstall(string root)
    {
        var store = new AccountStore(root);
        var registry = store.LoadOrMigrate();
        Check(registry.Accounts.Count == 0 && registry.ActiveAccountId is null, "Fresh install should have zero accounts and no active session.");
        Check(store.GetActiveAccount() is null, "Fresh install must not report an active account.");
    }

    private static void TestLegacyMigrationAndPathRewrite(string root)
    {
        Directory.CreateDirectory(Path.Combine(root, "images", "profile"));
        Directory.CreateDirectory(Path.Combine(root, "images", "sent", "m1"));
        Directory.CreateDirectory(Path.Combine(root, "images", "avatars"));
        Directory.CreateDirectory(Path.Combine(root, "images", "received"));
        Directory.CreateDirectory(Path.Combine(root, "images", "backgrounds"));
        Directory.CreateDirectory(Path.Combine(root, "fonts", "f1"));
        Directory.CreateDirectory(Path.Combine(root, "logs"));

        string oldAvatar = Path.Combine(root, "images", "profile", "me.png");
        string oldBg = Path.Combine(root, "images", "backgrounds", "bg.png");
        string oldSentImg = Path.Combine(root, "images", "sent", "m1", "shot.png");
        string oldPeerAvatar = Path.Combine(root, "images", "avatars", "peer.img");
        string oldInlineTransfer = Path.Combine(root, "images", "received", "t1.png");
        string externalTransfer = Path.Combine(AppSettings.DefaultReceivedFilesFolder, "report.pdf");
        string oldFontUri = new Uri(Path.Combine(root, "fonts", "f1") + Path.DirectorySeparatorChar).AbsoluteUri + "#CustomFont";

        File.WriteAllBytes(oldAvatar, [1, 2, 3]);
        File.WriteAllBytes(oldBg, [4, 5, 6]);
        File.WriteAllBytes(oldSentImg, [7, 8, 9]);
        File.WriteAllBytes(oldPeerAvatar, [10, 11, 12]);
        File.WriteAllBytes(oldInlineTransfer, [13, 14, 15]);
        File.WriteAllText(Path.Combine(root, "fonts", "f1", "font.ttf"), "font");
        File.WriteAllText(Path.Combine(root, "logs", "cydlan.log"), "log");

        var legacyStore = new LocalStore(root);
        string legacyUserId = AppSettings.NewUserId();
        legacyStore.SaveSettings(new AppSettings
        {
            UserId = legacyUserId,
            DisplayName = "Legacy User",
            AvatarPath = oldAvatar,
            ChatBackgroundPath = oldBg,
            ImportedFonts = [oldFontUri],
            PetGame = new PetProgress { Level = 4, Coins = 250 }
        });
        legacyStore.SaveHistory([new ChatMessage { PeerId = "p1", ImagePath = oldSentImg, Text = "hi" }]);
        legacyStore.SavePeers([new Peer { Id = "p1", Name = "Peer One", AvatarPath = oldPeerAvatar }]);
        legacyStore.SaveTransfers(
        [
            new FileTransfer { Id = "t1", PeerId = "p1", Name = "t1.png", Inline = true, Path = oldInlineTransfer, State = "Received" },
            new FileTransfer { Id = "t2", PeerId = "p1", Name = "report.pdf", Inline = false, Path = externalTransfer, State = "Received" }
        ]);
        legacyStore.SaveDrafts(new Dictionary<string, string> { ["p1"] = "unsent" });
        legacyStore.SaveGroups([new GroupChat { Id = "g1", Name = "Team", Members = ["p1"] }]);
        legacyStore.SaveReminders([new Reminder { Id = "r1", Title = "Water" }]);

        var accountStore = new AccountStore(root);
        var registry = accountStore.LoadOrMigrate();
        Check(registry.Accounts.Count == 1, "Legacy profile should migrate into one account.");
        var migrated = registry.Accounts[0];
        Check(!migrated.HasPin, "Migrated legacy profile must start without a PIN.");
        Check(registry.ActiveAccountId == migrated.Id, "Migrated legacy profile must stay signed in.");
        Check(migrated.UserId == legacyUserId && migrated.DisplayName == "Legacy User", "Migration must preserve UserId and DisplayName.");
        Check(!File.Exists(Path.Combine(root, "settings.json")) && !Directory.Exists(Path.Combine(root, "images")),
            "Legacy files and directories should move into the migrated account folder.");

        string dir = accountStore.AccountDirectory(migrated.Id);
        var migratedLocal = new LocalStore(dir);
        var s = migratedLocal.LoadSettings();
        string newAvatar = Path.Combine(dir, "images", "profile", "me.png");
        string newBg = Path.Combine(dir, "images", "backgrounds", "bg.png");
        string newFontUri = new Uri(Path.Combine(dir, "fonts", "f1") + Path.DirectorySeparatorChar).AbsoluteUri + "#CustomFont";
        Check(s.AvatarPath == newAvatar && File.Exists(s.AvatarPath), "Settings AvatarPath should rewrite to the account folder.");
        Check(s.ChatBackgroundPath == newBg && File.Exists(s.ChatBackgroundPath), "ChatBackgroundPath should rewrite to the account folder.");
        Check(s.ImportedFonts.SequenceEqual([newFontUri]), "ImportedFonts URI should rewrite to the account folder.");
        Check(migrated.AvatarPath == newAvatar, "AccountRecord AvatarPath should reflect the migrated avatar.");
        Check(s.PetGame.Level == 4 && s.PetGame.Coins == 250, "Pet stats should survive migration.");

        var hist = migratedLocal.LoadHistory();
        Check(hist.Single().ImagePath == Path.Combine(dir, "images", "sent", "m1", "shot.png"), "History ImagePath should rewrite.");
        var peers = migratedLocal.LoadPeers();
        Check(peers.Single().AvatarPath == Path.Combine(dir, "images", "avatars", "peer.img"), "Peer AvatarPath should rewrite.");
        var transfers = migratedLocal.LoadTransfers();
        Check(transfers[0].Path == Path.Combine(dir, "images", "received", "t1.png"), "Inline transfer path should rewrite.");
        Check(transfers[1].Path == externalTransfer, "External received file path must remain untouched.");
        Check(migratedLocal.LoadDrafts()["p1"] == "unsent" && migratedLocal.LoadGroups().Single().Id == "g1" && migratedLocal.LoadReminders().Single().Id == "r1",
            "Drafts, groups, and reminders must migrate intact.");
        Check(File.Exists(Path.Combine(dir, "logs", "cydlan.log")), "Diagnostic logs should move to the account folder.");

        var reloaded = accountStore.LoadOrMigrate();
        Check(reloaded.Accounts.Count == 1 && reloaded.ActiveAccountId == migrated.Id, "Migration must be idempotent.");
    }

    private static void TestAccountLifecycleAndPinIsolation(string root)
    {
        var store = new AccountStore(root);
        store.LoadOrMigrate();

        Check(AccountStore.ValidatePin("") is not null, "Empty PIN must fail.");
        Check(AccountStore.ValidatePin("123") is not null, "Short PIN must fail.");
        Check(AccountStore.ValidatePin("12 34") is not null, "PIN with spaces must fail.");
        Check(AccountStore.ValidatePin("1234") is null, "4-character PIN should validate.");

        var alice = store.CreateAccount("Alice", "1234");
        var bob = store.CreateAccount("Bob", "4321");
        var bob2 = store.CreateAccount("Bob", "9876");

        Check(new[] { alice.Id, bob.Id, bob2.Id }.Distinct().Count() == 3, "Account IDs must be unique.");
        Check(new[] { alice.UserId, bob.UserId, bob2.UserId }.Distinct().Count() == 3, "Wire UserIds must be unique.");
        Check(new[] { alice.UserId, bob.UserId, bob2.UserId }.All(AppSettings.IsValidUserId), "All account UserIds must fit legacy file greetings.");

        string registryJson = File.ReadAllText(store.RegistryPath);
        Check(!registryJson.Contains("1234") && !registryJson.Contains("4321") && !registryJson.Contains("9876"),
            "PINs must never be stored in plaintext.");

        var aliceStore = new LocalStore(store.AccountDirectory(alice.Id));
        var bobStore = new LocalStore(store.AccountDirectory(bob.Id));
        var bob2Store = new LocalStore(store.AccountDirectory(bob2.Id));
        Check(bobStore.LoadSettings().ReceivedFilesFolder != bob2Store.LoadSettings().ReceivedFilesFolder,
            "Accounts with the same display name must get separate received-files folders.");

        aliceStore.SaveHistory([new ChatMessage { PeerId = "p", Text = "Alice secret" }]);
        bobStore.SaveHistory([new ChatMessage { PeerId = "p", Text = "Bob secret" }]);
        Check(aliceStore.LoadHistory().Single().Text == "Alice secret" && bobStore.LoadHistory().Single().Text == "Bob secret",
            "Account histories must be strictly divided.");

        store.SignOut();
        Check(store.GetActiveAccount() is null, "SignOut must clear ActiveAccountId.");
        Check(!store.TrySignIn(alice.Id, "0000", out _, out var wrongPinError) && wrongPinError == "Wrong PIN",
            "Wrong PIN must reject sign-in.");
        Check(store.GetActiveAccount() is null, "Failed sign-in must leave ActiveAccountId empty.");
        Check(store.TrySignIn(alice.Id, "1234", out var signedAlice, out _) && signedAlice?.Id == alice.Id,
            "Valid PIN must sign in.");

        Check(!store.TryChangePin(alice.Id, "0000", "5555", out _), "Changing PIN with wrong current PIN must fail.");
        Check(store.TryChangePin(alice.Id, "1234", "5555", out _), "Changing PIN with matching current PIN should succeed.");
        store.SignOut();
        Check(!store.TrySignIn(alice.Id, "1234", out _, out _) && store.TrySignIn(alice.Id, "5555", out _, out _),
            "Old PIN must stop working after PIN change.");

        Check(!store.TryDeleteAccount(alice.Id, "5555", out _), "Cannot delete an active account while signed in.");
        store.SignOut();
        Check(!store.TryDeleteAccount(bob.Id, "0000", out _), "Deleting with wrong PIN must fail.");
        string bobDir = store.AccountDirectory(bob.Id);
        Check(store.TryDeleteAccount(bob.Id, "4321", out _), "Deleting with valid PIN should succeed.");
        Check(!Directory.Exists(bobDir) && store.Load().Accounts.All(a => a.Id != bob.Id),
            "Deleted account directory and registry entry must be removed.");
    }
}
