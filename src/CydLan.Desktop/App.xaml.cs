using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using CydLan.Core;

namespace CydLan.Desktop;

public partial class App : System.Windows.Application
{
    private Mutex? mutex;
    private EventWaitHandle? activateEvent;
    private RegisteredWaitHandle? activateRegistration;
    private Forms.NotifyIcon? tray;
    private TrayMenuWindow? trayMenu;
    private FloatingPetController? floatingPet;
    private MessageNotificationWindow? notification;
    private MainViewModel? model;
    private MainWindow? mainWindow;
    private AccountsWindow? accountsWindow;
    private AccountStore? accountStore;
    private AccountRecord? currentAccount;
    private System.Net.IPAddress? labAddress;
    private DiagnosticLog? log;
    private DiagnosticLog? fallbackLog;
    private bool crashLoggingRegistered;
    private bool iconHooked;
    private bool switchingAccount;
    private bool quitting;
    internal bool IsQuitting => quitting;
    internal bool AllowMainWindowClose => quitting || switchingAccount || (model?.Preview == true);
    internal System.Net.IPAddress? LabAddress => labAddress;
    public static bool ResetPetStats(string dataDirectory)
    {
        string path = Path.Combine(dataDirectory, "settings.json");
        if (!File.Exists(path)) return false;
        var store = new LocalStore(dataDirectory);
        var settings = store.LoadSettings();
        settings.PetGame = new PetProgress();
        store.SaveSettings(settings);
        return true;
    }

    public static void ResetAllAccountPetStats(string rootDirectory)
    {
        ResetPetStats(rootDirectory);
        string accountsDirectory = Path.Combine(rootDirectory, "accounts");
        if (!Directory.Exists(accountsDirectory)) return;
        foreach (string dir in Directory.EnumerateDirectories(accountsDirectory))
            ResetPetStats(dir);
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Contains("--reset-stats"))
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            ResetAllAccountPetStats(Path.Combine(appData, "CydLan"));
            ResetAllAccountPetStats(Path.Combine(appData, "CydLan-Lab"));
            Shutdown(0);
            return;
        }
        bool captureTray = e.Args.Contains("--tray-screenshot");
        bool captureSettings = e.Args.Contains("--settings-screenshot");
        bool capturing = captureTray || captureSettings || e.Args.Contains("--screenshot");
        bool preview = capturing || e.Args.Contains("--preview") || e.Args.Contains("--empty-preview");
        // Lab mode: a separate profile bound to one local address (e.g. the Windows Sandbox adapter), so it never
        // reaches real contacts or the office LAN. Usage: --lab 172.x.x.x
        int labArg = Array.IndexOf(e.Args, "--lab");
        labAddress = null;
        if (!preview && labArg >= 0 && (labArg + 1 >= e.Args.Length || !System.Net.IPAddress.TryParse(e.Args[labArg + 1], out labAddress)))
        { System.Windows.MessageBox.Show("--lab needs a local IPv4 address.", "CydLan"); Shutdown(); return; }
        string rootDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), labAddress is null ? "CydLan" : "CydLan-Lab");
        if (!capturing)
        {
            string mutexName = preview ? "Local\\CydLan.Desktop.Preview" : labAddress is null ? "Local\\CydLan.Desktop" : "Local\\CydLan.Desktop.Lab";
            string activateName = mutexName + ".Activate";
            mutex = new Mutex(true, mutexName, out var first);
            if (!first)
            {
                bool signaled = false;
                try
                {
                    using var existing = EventWaitHandle.OpenExisting(activateName);
                    signaled = existing.Set();
                }
                catch (WaitHandleCannotBeOpenedException) { }
                catch (UnauthorizedAccessException) { }
                if (!signaled) System.Windows.MessageBox.Show("CydLan is already running.", "CydLan");
                Shutdown();
                return;
            }
            activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, activateName);
        }
        try
        {
            if (activateEvent is not null)
            {
                activateRegistration = ThreadPool.RegisterWaitForSingleObject(activateEvent, (_, _) =>
                {
                    if (quitting) return;
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (quitting) return;
                        if (mainWindow is not null)
                        {
                            if (tray is not null) tray.Visible = true;
                            ShowWindow(mainWindow);
                        }
                        else if (accountsWindow is not null)
                        {
                            ShowWindow(accountsWindow);
                        }
                    });
                }, null, Timeout.Infinite, executeOnlyOnce: false);
            }

            if (!iconHooked)
            {
                iconHooked = true;
                ThemeManager.AppIconChanged += () => Dispatcher.BeginInvoke(RefreshAppIcon);
            }

            if (preview)
            {
                await StartPreviewSessionAsync(e.Args, capturing, captureTray, captureSettings);
                return;
            }

            accountStore = new AccountStore(rootDirectory);
            RegisterCrashLogging(rootDirectory);
            accountStore.LoadOrMigrate();
            if (accountStore.GetActiveAccount() is { } active)
            {
                await StartAccountSessionAsync(active, e.Args, honorStartMinimized: true);
            }
            else
            {
                ApplySignedOutTheme();
                ShowAccountsWindow();
            }
        }
        catch (Exception ex)
        {
            (log ?? fallbackLog)?.Write("application.start_failed", ex);
            if (capturing) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
            else System.Windows.MessageBox.Show(ex.Message, "CydLan could not start");
            await QuitAsync();
        }
    }

    private async Task StartPreviewSessionAsync(string[] args, bool capturing, bool captureTray, bool captureSettings)
    {
        model = new MainViewModel(preview: true, seedPreview: !args.Contains("--empty-preview"));
        if (args.Contains("--floating")) model.Settings.FloatingLanEnabled = true;
        int themeArg = Array.IndexOf(args, "--theme");
        if (themeArg >= 0 && themeArg + 1 < args.Length) model.Settings.Theme = ThemeManager.Normalize(args[themeArg + 1]);
        ThemeManager.Apply(model.Settings.Theme, AppearanceOverrides.From(model.Settings));
        var window = new MainWindow(model);
        if (args.Contains("--compact")) { window.Width = window.MinWidth; window.Height = window.MinHeight; }
        window.Title = "CydLan · Offline preview";
        if (args.Contains("--transfers")) model.TransfersOpen = true;
        if (args.Contains("--reminders")) model.RemindersOpen = true;
        if (args.Contains("--groups")) { model.GroupsOpen = true; model.SelectedGroup = model.Groups.FirstOrDefault(); }
        mainWindow = window;
        MainWindow = window;
        if (!capturing)
        {
            CreateTray(window);
            AttachFloatingPet(window, model);
            window.Closed += async (_, _) => await QuitAsync();
        }
        if (!captureTray) window.Show();
        if (args.Contains("--details")) window.ShowConnectionDetails();
        if (quitting) return;
        await model.StartAsync();
        if (quitting) return;
        Window captureWindow = window;
        if (captureTray)
        {
            trayMenu = new TrayMenuWindow(window, model);
            trayMenu.ShowNear(Forms.Cursor.Position);
            captureWindow = trayMenu;
        }
        if (captureSettings)
        {
            var settingsWindow = new SettingsWindow(model);
            PopupHost.Attach(window, settingsWindow);
            window.SetScrim(true);
            settingsWindow.Show();
            int pageArg = Array.IndexOf(args, "--settings-page");
            if (pageArg >= 0 && pageArg + 1 < args.Length) settingsWindow.ShowPage(args[pageArg + 1] + "Page");
            int tabArg = Array.IndexOf(args, "--settings-tab");
            if (tabArg >= 0 && tabArg + 1 < args.Length) settingsWindow.ShowAppearanceTab(args[tabArg + 1]);
            captureWindow = settingsWindow;
        }
        int capture = Array.IndexOf(args, captureTray ? "--tray-screenshot" : captureSettings ? "--settings-screenshot" : "--screenshot");
        if (capture >= 0 && capture + 1 < args.Length)
        {
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            await Task.Delay(300);
            captureWindow.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(captureWindow.ActualWidth), (int)Math.Ceiling(captureWindow.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(captureWindow);
            if (captureSettings) bitmap = Composite(window, captureWindow);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            var path = Path.GetFullPath(args[capture + 1]); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var file = File.Create(path)) encoder.Save(file);
            await QuitAsync();
        }
    }

    private async Task StartAccountSessionAsync(AccountRecord account, string[]? args, bool honorStartMinimized)
    {
        if (quitting || accountStore is null) return;
        currentAccount = account;
        string dataDirectory = accountStore.AccountDirectory(account.Id);
        log = new DiagnosticLog(Path.Combine(dataDirectory, "logs"));
        log.Write("application.start", null, ("version", typeof(App).Assembly.GetName().Version), ("runtime", Environment.Version), ("os", Environment.OSVersion.VersionString), ("account", account.Id));

        model = new MainViewModel(preview: false, seedPreview: false, localStore: new LocalStore(dataDirectory), log: log, accountStore: accountStore, accountId: account.Id);
        ThemeManager.Apply(model.Settings.Theme, AppearanceOverrides.From(model.Settings));
        var window = new MainWindow(model);
        if (args?.Contains("--compact") == true) { window.Width = window.MinWidth; window.Height = window.MinHeight; }
        window.Title = labAddress is not null ? $"CydLan · Lab {labAddress}" : "CydLan · LAN messenger";
        if (args?.Contains("--transfers") == true) model.TransfersOpen = true;
        if (args?.Contains("--reminders") == true) model.RemindersOpen = true;
        if (args?.Contains("--groups") == true) { model.GroupsOpen = true; model.SelectedGroup = model.Groups.FirstOrDefault(); }
        mainWindow = window;
        MainWindow = window;

        CreateTray(window);
        AttachFloatingPet(window, model);
        ConnectNotifications(window, model);

        if (!honorStartMinimized || !model.Settings.StartMinimized) window.Show();
        if (args?.Contains("--details") == true) window.ShowConnectionDetails();
        await System.Windows.Threading.Dispatcher.Yield(DispatcherPriority.Background);
        if (quitting || switchingAccount || currentAccount?.Id != account.Id || model is null) return;
        await model.StartAsync(bindAddress: labAddress);
    }

    private void AttachFloatingPet(MainWindow window, MainViewModel viewModel)
    {
        floatingPet = new FloatingPetController(
            viewModel,
            () => ShowWindow(window),
            () =>
            {
                ShowWindow(window);
                viewModel.PetsOpen = false;
                window.OpenAppearanceTab("Companion");
            },
            id =>
            {
                ShowWindow(window);
                window.OpenReminders(id);
            },
            slot =>
            {
                ShowWindow(window);
                window.OpenCompanionSlot(slot);
            });
        floatingPet.SyncVisibility();
    }

    /// <summary>Uses the light theme with the most recently used account's logo while no account is signed in.</summary>
    private void ApplySignedOutTheme()
    {
        var overrides = AppearanceOverrides.Default;
        try
        {
            if (accountStore?.Load().Accounts.OrderByDescending(a => a.LastUsedAt).FirstOrDefault() is { } recent)
            {
                var logo = AppearanceOverrides.From(new LocalStore(accountStore.AccountDirectory(recent.Id)).LoadSettings());
                overrides = overrides with
                {
                    LogoColor = logo.LogoColor,
                    LogoStyle = logo.LogoStyle,
                    LogoEffect = logo.LogoEffect,
                    LogoDotColor = logo.LogoDotColor,
                    LogoDotEffect = logo.LogoDotEffect
                };
            }
        }
        catch (IOException) { } // The stock logo applies when the account's settings cannot be read.
        catch (UnauthorizedAccessException) { }
        catch (System.Text.Json.JsonException) { }
        ThemeManager.Apply(ThemeManager.Light, overrides);
    }

    private void ShowAccountsWindow()
    {
        if (quitting || accountStore is null) return;
        if (accountsWindow is not null)
        {
            ShowWindow(accountsWindow);
            return;
        }
        accountsWindow = new AccountsWindow(accountStore, async account =>
        {
            var aw = accountsWindow;
            accountsWindow = null;
            aw?.CloseAfterSignIn();
            await StartAccountSessionAsync(account, args: null, honorStartMinimized: false);
        });
        accountsWindow.Closed += async (_, _) =>
        {
            if (quitting || switchingAccount || accountsWindow is null) return;
            accountsWindow = null;
            await QuitAsync();
        };
        MainWindow = accountsWindow;
        accountsWindow.Show();
        accountsWindow.Activate();
    }

    public async Task<bool> LogoutAsync(Window? dialogOwner = null, Func<Task>? beforeSignOut = null)
    {
        if (quitting || switchingAccount || model is null || model.Preview || accountStore is null || currentAccount is null)
            return false;

        var latest = accountStore.Load().Accounts.FirstOrDefault(a => a.Id == currentAccount.Id);
        string? newPin = null;
        if (latest is { HasPin: false })
        {
            var owner = dialogOwner;
            if (owner is null || !owner.IsVisible)
            {
                if (mainWindow is not null) ShowWindow(mainWindow);
                owner = mainWindow;
            }
            if (owner is null) return false;
            var dialog = new PinDialog(PinDialogMode.SetForLogout);
            if (PopupHost.ShowModal(owner, dialog) != true) return false;
            newPin = dialog.NewPin;
        }

        if (beforeSignOut is not null) await beforeSignOut();
        if (newPin is not null)
        {
            accountStore.SetPin(currentAccount.Id, newPin);
            model.NotifyAccountPinChanged();
        }

        switchingAccount = true;
        try
        {
            log?.Write("application.logout", null, ("account", currentAccount.Id));
            trayMenu?.CloseOnce(); trayMenu = null;
            notification?.Close(); notification = null;
            floatingPet?.Dispose(); floatingPet = null;
            tray?.Dispose(); tray = null;

            if (mainWindow is { } mw)
            {
                foreach (var owned in mw.OwnedWindows.OfType<Window>().ToList())
                {
                    try { owned.Close(); }
                    catch (InvalidOperationException) { }
                }
                mainWindow = null;
                mw.Close();
            }

            AmbientEffect.SetSpeed(1.0);
            AmbientEffect.SetAnimateWhenUnfocused(false);
            MessageMotion.Configure(MessageMotion.Off);
            InteractionEffects.Configure("off", .65, "off", .65, "");
            ButtonEffects.Configure(false, .65, false, .65, false, .65, false, .65, false, .65, false, .65, false, .65);
            TargetAura.Configure("off", .70, true, true, true, false);

            var oldModel = model;
            model = null;
            await oldModel.DisposeAsync();
            accountStore.SignOut();
            currentAccount = null;
            log = null;
            ApplySignedOutTheme();
        }
        finally
        {
            switchingAccount = false;
        }

        ShowAccountsWindow();
        return true;
    }

    private void RegisterCrashLogging(string rootDirectory)
    {
        if (crashLoggingRegistered) return;
        crashLoggingRegistered = true;
        fallbackLog = new DiagnosticLog(Path.Combine(rootDirectory, "logs"));
        // Preserve normal fatal-error behavior: write evidence without declaring the exception handled.
        DispatcherUnhandledException += (_, args) => (log ?? fallbackLog)?.Write("application.dispatcher_crash", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => (log ?? fallbackLog)?.Write("application.unhandled_exception", args.ExceptionObject as Exception, ("terminating", args.IsTerminating));
        TaskScheduler.UnobservedTaskException += (_, args) => (log ?? fallbackLog)?.Write("application.unobserved_task", args.Exception);
    }
    protected override void OnExit(ExitEventArgs e)
    {
        (log ?? fallbackLog)?.Write("application.exit", null, ("exitCode", e.ApplicationExitCode));
        base.OnExit(e);
    }
    private void CreateTray(MainWindow window)
    {
        tray = new Forms.NotifyIcon { Text = model!.Preview ? "CydLan · Offline preview" : "CydLan · LAN messenger", Icon = MakeIcon(), Visible = true };
        tray.MouseClick += (_, args) => {
            if (args.Button != Forms.MouseButtons.Right) return;
            Dispatcher.Invoke(() => {
                trayMenu?.CloseOnce();
                trayMenu = new TrayMenuWindow(window, model!);
                trayMenu.ShowNear(Forms.Cursor.Position);
            });
        };
        tray.DoubleClick += (_, _) => ShowWindow(window);
    }
    internal void ConnectNotifications(MainWindow window, MainViewModel source)
    {
        source.PropertyChanged += (_, args) => {
            if (args.PropertyName == nameof(MainViewModel.ShouldShowNotificationPopup) && !source.ShouldShowNotificationPopup)
                notification?.Close();
        };
        source.Notify += preview => {
            if (quitting) return;
            if (source.ShouldPlaySound) System.Media.SystemSounds.Asterisk.Play();
            if (!source.ShouldAlert) return;
            window.RequestTaskbarAttention();
            if (preview is not { } message) return;
            if (notification is null)
            {
                notification = new MessageNotificationWindow(() => ShowWindow(window));
                notification.Closed += (_, _) => notification = null;
            }
            notification.Present(message.Sender, message.Text);
        };
    }
    internal static Icon MakeIcon(int size = 32)
    {
        if (ThemeManager.CustomAppIcon is { } custom) return RenderIcon(custom, size);
        using var stream = GetResourceStream(new Uri("pack://application:,,,/CydLan;component/Assets/cydlan.ico")).Stream;
        using var icon = new Icon(stream, size, size);
        return (Icon)icon.Clone();
    }
    private static Icon RenderIcon(ImageSource source, int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) dc.DrawImage(source, new Rect(0, 0, size, size));
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var png = new MemoryStream();
        encoder.Save(png);
        png.Position = 0;
        using var drawn = new Bitmap(png);
        IntPtr handle = drawn.GetHicon();
        try
        {
            using var borrowed = System.Drawing.Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);

    private void RefreshAppIcon()
    {
        if (tray is not null)
        {
            var old = tray.Icon;
            tray.Icon = MakeIcon();
            old?.Dispose();
        }
    }

    // Draws the popup over the main window at its real offset, so the screenshot shows the backdrop too.
    private static RenderTargetBitmap Composite(Window main, Window popup)
    {
        main.UpdateLayout();
        var origin = main.PointToScreen(new System.Windows.Point(0, 0));
        var target = PresentationSource.FromVisual(main)!.CompositionTarget!.TransformFromDevice;
        origin = target.Transform(origin);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new VisualBrush(main), null, new Rect(0, 0, main.ActualWidth, main.ActualHeight));
            dc.DrawRectangle(new VisualBrush(popup), null, new Rect(popup.Left - origin.X, popup.Top - origin.Y, popup.ActualWidth, popup.ActualHeight));
        }
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(main.ActualWidth), (int)Math.Ceiling(main.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }
    internal static void ShowWindow(Window window) { window.Show(); window.WindowState = WindowState.Normal; window.Activate(); }
    public async Task QuitAsync()
    {
        if (quitting) return;
        quitting = true;
        (log ?? fallbackLog)?.Write("application.stopping");
        try { if (model is not null) await model.DisposeAsync(); }
        catch (Exception e) { (log ?? fallbackLog)?.Write("application.shutdown_failed", e); Environment.ExitCode = 1; }
        finally
        {
            activateRegistration?.Unregister(null);
            activateEvent?.Dispose();
            floatingPet?.Dispose();
            trayMenu?.CloseOnce();
            notification?.Close();
            var aw = accountsWindow; accountsWindow = null; aw?.Close();
            mainWindow = null;
            tray?.Dispose(); mutex?.Dispose(); Shutdown(Environment.ExitCode);
        }
    }
}
