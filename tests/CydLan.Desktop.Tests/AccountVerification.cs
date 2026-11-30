using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CydLan.Core;
using CydLan.Desktop;

internal static partial class Program
{
    /// <summary>Multi-account UI, PIN flows, logout, and reset verification (see --accounts-only).</summary>
    private static async Task RunAccountVerificationAsync()
    {
        string artifacts = Path.GetFullPath("artifacts");
        Directory.CreateDirectory(artifacts);
        string tempRoot = Path.Combine(Path.GetTempPath(), "CydLan-desktop-accounts-" + Guid.NewGuid().ToString("N"));
        try
        {
            await TestAccountsWindowAndPinFlowsAsync(tempRoot, artifacts);
            Console.WriteLine("PASS  AccountsWindow, PIN validation, PinDialog, AccountPage, rail/tray Log out, and reset");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                try { Directory.Delete(tempRoot, recursive: true); } catch (IOException) { }
        }
    }

    private static async Task TestAccountsWindowAndPinFlowsAsync(string tempRoot, string artifacts)
    {
        string uiRoot = Path.Combine(tempRoot, "ui");
        // Seed one legacy account (without PIN) and test migration + multi-account UI.
        var legacyDir = Directory.CreateDirectory(uiRoot).FullName;
        new LocalStore(legacyDir).SaveSettings(new AppSettings
        {
            DisplayName = "Jamie Chen",
            PetGame = new PetProgress { Level = 5, Coins = 420 }
        });

        var store = new AccountStore(uiRoot);
        var migrated = store.LoadOrMigrate();
        Check(migrated.Accounts.Count == 1 && !migrated.Accounts[0].HasPin, "Legacy account should migrate with no PIN.");
        var jamie = migrated.Accounts[0];

        // 1. Empty fresh store opens directly to Create account and validates errors.
        var freshStore = new AccountStore(Path.Combine(tempRoot, "fresh"));
        freshStore.LoadOrMigrate();
        AccountRecord? signedInFresh = null;
        var freshWindow = new AccountsWindow(freshStore, acc => { signedInFresh = acc; return Task.CompletedTask; });
        ThemeManager.Apply(ThemeManager.Light);
        freshWindow.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var createPanel = (FrameworkElement)freshWindow.FindName("CreateAccountPanel");
        Check(createPanel.IsVisible && !((FrameworkElement)freshWindow.FindName("CreateBackButton")).IsVisible,
            "Fresh store should show Create account without a back button.");
        Capture(freshWindow, Path.Combine(artifacts, "accounts-create-tested.png"));

        var createName = (System.Windows.Controls.TextBox)freshWindow.FindName("CreateNameBox");
        var createPin = (System.Windows.Controls.PasswordBox)freshWindow.FindName("CreatePinBox");
        var createConfirm = (System.Windows.Controls.PasswordBox)freshWindow.FindName("CreateConfirmPinBox");
        var createErr = (System.Windows.Controls.TextBlock)freshWindow.FindName("CreateErrorText");
        createName.Text = "Alex Morgan";
        createPin.Password = "123";
        createConfirm.Password = "123";
        Check(!await freshWindow.SubmitCreateAsync() && createErr.IsVisible && createErr.Text.Contains("4"),
            "Short PIN should display validation error.");
        createPin.Password = "1234";
        createConfirm.Password = "9999";
        Check(!await freshWindow.SubmitCreateAsync() && createErr.Text == "PINs do not match",
            "Mismatched PINs should display error.");
        Capture(freshWindow, Path.Combine(artifacts, "accounts-create-error-tested.png"));
        createConfirm.Password = "1234";
        Check(await freshWindow.SubmitCreateAsync() && signedInFresh is { DisplayName: "Alex Morgan", HasPin: true },
            "Valid Create account form should create and sign in.");
        freshWindow.CloseAfterSignIn();

        // 2. Multi-account list (including long name truncation & dark theme), PIN prompt, wrong PIN error, and sign-in.
        var alex = store.CreateAccount("Alex Morgan", "1234");
        var sofia = store.CreateAccount("Sofia Reyes", "5678");
        var longUser = store.CreateAccount("Maximilian Alexander Montgomery-Fitzwilliam III", "2468");
        store.SignOut();

        AccountRecord? chosen = null;
        var listWindow = new AccountsWindow(store, acc => { chosen = acc; return Task.CompletedTask; });
        listWindow.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var listPanel = (FrameworkElement)listWindow.FindName("AccountsListPanel");
        Check(listPanel.IsVisible && FindVisibleText(listWindow, "Alex Morgan") is not null &&
            FindVisibleText(listWindow, "Sofia Reyes") is not null && FindVisibleText(listWindow, "Jamie Chen") is not null &&
            FindVisibleText(listWindow, longUser.DisplayName) is not null,
            "Accounts list should display all saved accounts.");
        Capture(listWindow, Path.Combine(artifacts, "accounts-list-tested.png"));

        ThemeManager.Apply(ThemeManager.Dark);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Capture(listWindow, Path.Combine(artifacts, "accounts-list-dark-tested.png"));
        ThemeManager.Apply(ThemeManager.Light);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

        listWindow.ShowPinEntry(sofia);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var signInPin = (System.Windows.Controls.PasswordBox)listWindow.FindName("SignInPinBox");
        var pinErr = (System.Windows.Controls.TextBlock)listWindow.FindName("PinErrorText");
        signInPin.Password = "0000";
        Check(!await listWindow.SubmitSignInAsync() && pinErr.IsVisible && pinErr.Text == "Wrong PIN",
            "Wrong PIN on sign-in should show Wrong PIN.");
        Capture(listWindow, Path.Combine(artifacts, "accounts-pin-error-tested.png"));
        signInPin.Password = "5678";
        Check(await listWindow.SubmitSignInAsync() && chosen?.Id == sofia.Id,
            "Correct PIN should sign into Sofia's account.");
        listWindow.CloseAfterSignIn();

        // 3. MainWindow rail Log out, SettingsWindow AccountPage PIN/Log out, PinDialog, and TrayMenuWindow Log out.
        store.TrySignIn(jamie.Id, null, out _, out _);
        await using var jamieVm = new MainViewModel(
            preview: false,
            seedPreview: false,
            localStore: new LocalStore(store.AccountDirectory(jamie.Id)),
            accountStore: store,
            accountId: jamie.Id);
        Check(jamieVm.CanManageAccount && !jamieVm.AccountHasPin && jamieVm.AccountPinStatus == "Not set" && jamieVm.AccountPinActionLabel == "Set PIN",
            "Migrated account ViewModel should show PIN unset.");

        ThemeManager.Apply(jamieVm.Settings.Theme, AppearanceOverrides.From(jamieVm.Settings));
        var main = new MainWindow(jamieVm);
        main.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(FindButtons(main, "Log out").Single().IsVisible, "MainWindow rail should show Log out button when signed in.");
        Capture(main, Path.Combine(artifacts, "main-rail-logout-tested.png"));

        var tray = new TrayMenuWindow(main, jamieVm);
        tray.ShowNear(new System.Drawing.Point(800, 600));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(FindVisibleText(tray, "Log out") is not null, "Tray menu should include Log out when signed in.");
        Capture(tray, Path.Combine(artifacts, "tray-logout-tested.png"));
        tray.CloseOnce();

        var prefs = main.CreateSettingsWindow("AccountPage", rememberNavigation: false);
        prefs.Owner = main;
        prefs.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var pinButton = (System.Windows.Controls.Button)prefs.FindName("PinButton");
        var logoutButton = (System.Windows.Controls.Button)prefs.FindName("LogoutButton");
        Check(pinButton.IsVisible && pinButton.IsEnabled && (string)pinButton.Content == "Set PIN" && logoutButton.IsVisible && logoutButton.IsEnabled,
            "AccountPage should show enabled Set PIN and Log out controls.");
        var scroller = (System.Windows.Controls.ScrollViewer)prefs.FindName("PreferencesScroller");
        Check(scroller.ScrollableHeight == 0, $"AccountPage controls should all fit without scrolling; overflow={scroller.ScrollableHeight}.");
        Capture(prefs, Path.Combine(artifacts, "account-settings-tested.png"));

        // Verify PinDialog in SetForLogout and Change modes (including mismatch & wrong current PIN).
        var setDialog = new PinDialog(PinDialogMode.SetForLogout);
        PopupHost.Attach(prefs, setDialog);
        setDialog.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        ((System.Windows.Controls.PasswordBox)setDialog.FindName("NewPinBox")).Password = "4321";
        ((System.Windows.Controls.PasswordBox)setDialog.FindName("ConfirmPinBox")).Password = "0000";
        setDialog.Submit();
        Check(((System.Windows.Controls.TextBlock)setDialog.FindName("ErrorText")).Text == "PINs do not match",
            "SetForLogout dialog must reject mismatched PINs.");
        Capture(setDialog, Path.Combine(artifacts, "pin-dialog-set-tested.png"));
        setDialog.Close();

        jamieVm.SetAccountPin("4321");
        Check(jamieVm.AccountHasPin && jamieVm.AccountPinStatus == "PIN set" && (string)pinButton.Content == "Change PIN",
            "Setting PIN must update AccountPage bindings immediately.");

        var changeDialog = new PinDialog(PinDialogMode.Change, customValidate: cur => jamieVm.VerifyAccountPin(cur) ? null : "Wrong current PIN");
        PopupHost.Attach(prefs, changeDialog);
        changeDialog.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        ((System.Windows.Controls.PasswordBox)changeDialog.FindName("CurrentPinBox")).Password = "1111";
        ((System.Windows.Controls.PasswordBox)changeDialog.FindName("NewPinBox")).Password = "8765";
        ((System.Windows.Controls.PasswordBox)changeDialog.FindName("ConfirmPinBox")).Password = "8765";
        changeDialog.Submit();
        Check(((System.Windows.Controls.TextBlock)changeDialog.FindName("ErrorText")).Text == "Wrong current PIN",
            "Change PIN dialog must reject wrong current PIN.");
        Capture(changeDialog, Path.Combine(artifacts, "pin-dialog-change-tested.png"));
        changeDialog.Close();

        prefs.Close();
        main.Close();

        // 4. Uninstall stats reset clears PetGame across all account directories.
        App.ResetAllAccountPetStats(uiRoot);
        var resetJamie = new LocalStore(store.AccountDirectory(jamie.Id)).LoadSettings();
        Check(resetJamie.PetGame.Level == 1 && resetJamie.PetGame.Coins == PetGame.StartingCoins,
            "ResetAllAccountPetStats must reset PetGame inside per-account folders.");
    }
}
