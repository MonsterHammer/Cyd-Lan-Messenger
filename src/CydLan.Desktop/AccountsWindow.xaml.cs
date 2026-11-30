using System.Windows;
using System.Windows.Input;
using CydLan.Core;

namespace CydLan.Desktop;

public partial class AccountsWindow : Window
{
    private readonly AccountStore store;
    private readonly Func<AccountRecord, Task> onSignedIn;
    private List<AccountRecord> accounts = [];
    private AccountRecord? selectedAccount;
    private bool busy;
    private bool signedIn;

    public bool SignedIn => signedIn;

    public AccountsWindow(AccountStore store, Func<AccountRecord, Task> onSignedIn)
    {
        InitializeComponent();
        this.store = store;
        this.onSignedIn = onSignedIn;

        SourceInitialized += (_, _) => PopupHost.RoundCorners(this);
        TaskbarWindowProperties.Brand(this);
        PreviewKeyDown += Window_PreviewKeyDown;
        Loaded += (_, _) => RefreshAccounts();
    }

    internal void RefreshAccounts()
    {
        accounts = store.Load().Accounts
            .OrderByDescending(a => a.LastUsedAt)
            .ThenBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        AccountsList.ItemsSource = accounts;

        if (accounts.Count == 0) ShowCreate();
        else ShowList();
    }

    internal void ShowList()
    {
        selectedAccount = null;
        AccountsListPanel.Visibility = Visibility.Visible;
        PinEntryPanel.Visibility = Visibility.Collapsed;
        CreateAccountPanel.Visibility = Visibility.Collapsed;
        SetPinError(null);
        SetCreateError(null);
    }

    internal void ShowPinEntry(AccountRecord account)
    {
        selectedAccount = account;
        SelectedInitialText.Text = account.Initial;
        SelectedAvatarImage.Source = string.IsNullOrEmpty(account.AvatarPath) ? null : Images.Load(account.AvatarPath, 112);
        SelectedNameText.Text = account.DisplayName;
        SignInPinBox.Clear();
        SetPinError(null);

        AccountsListPanel.Visibility = Visibility.Collapsed;
        PinEntryPanel.Visibility = Visibility.Visible;
        CreateAccountPanel.Visibility = Visibility.Collapsed;
        Dispatcher.BeginInvoke(() => SignInPinBox.Focus());
    }

    internal void ShowCreate()
    {
        selectedAccount = null;
        CreateBackButton.Visibility = accounts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CreateNameBox.Text = "";
        CreatePinBox.Clear();
        CreateConfirmPinBox.Clear();
        SetCreateError(null);

        AccountsListPanel.Visibility = Visibility.Collapsed;
        PinEntryPanel.Visibility = Visibility.Collapsed;
        CreateAccountPanel.Visibility = Visibility.Visible;
        Dispatcher.BeginInvoke(() => CreateNameBox.Focus());
    }

    internal void CloseAfterSignIn()
    {
        signedIn = true;
        Close();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (busy) return;
        if (e.Key == Key.Escape)
        {
            if (PinEntryPanel.Visibility == Visibility.Visible || (CreateAccountPanel.Visibility == Visibility.Visible && accounts.Count > 0))
            {
                e.Handled = true;
                ShowList();
            }
        }
        else if (e.Key == Key.Enter && e.OriginalSource is not System.Windows.Controls.Button)
        {
            if (PinEntryPanel.Visibility == Visibility.Visible)
            {
                e.Handled = true;
                _ = SubmitSignInAsync();
            }
            else if (CreateAccountPanel.Visibility == Visibility.Visible)
            {
                e.Handled = true;
                _ = SubmitCreateAsync();
            }
        }
    }

    private async void SelectAccount_Click(object sender, RoutedEventArgs e)
    {
        if (busy || sender is not FrameworkElement { Tag: string id }) return;
        var account = accounts.FirstOrDefault(a => a.Id == id);
        if (account is null) return;

        if (!account.HasPin)
        {
            if (store.TrySignIn(account.Id, null, out var signed, out var error) && signed is not null)
                await CompleteSignInAsync(signed);
            else
                RefreshAccounts();
            return;
        }

        ShowPinEntry(account);
    }

    private void DeleteAccount_Click(object sender, RoutedEventArgs e)
    {
        if (busy || sender is not FrameworkElement { Tag: string id }) return;
        var account = accounts.FirstOrDefault(a => a.Id == id);
        if (account is null) return;

        var dialog = new PinDialog(
            PinDialogMode.VerifyDelete,
            subjectName: account.DisplayName,
            requirePin: account.HasPin,
            customValidate: pin => AccountStore.VerifyPin(account, pin) ? null : "Wrong PIN");

        if (PopupHost.ShowModal(this, dialog) != true) return;
        if (store.TryDeleteAccount(account.Id, account.HasPin ? dialog.NewPin : null, out _))
            RefreshAccounts();
    }

    private void OpenCreate_Click(object sender, RoutedEventArgs e) => ShowCreate();

    private void BackToList_Click(object sender, RoutedEventArgs e) => ShowList();

    private async void SignIn_Click(object sender, RoutedEventArgs e) => await SubmitSignInAsync();

    private async void Create_Click(object sender, RoutedEventArgs e) => await SubmitCreateAsync();

    internal async Task<bool> SubmitSignInAsync()
    {
        if (busy || selectedAccount is null) return false;
        SetPinError(null);
        string pin = SignInPinBox.Password;
        if (string.IsNullOrEmpty(pin))
        {
            SetPinError("Enter PIN");
            SignInPinBox.Focus();
            return false;
        }
        if (!store.TrySignIn(selectedAccount.Id, pin, out var signed, out var error) || signed is null)
        {
            SetPinError(error);
            SignInPinBox.SelectAll();
            SignInPinBox.Focus();
            return false;
        }

        await CompleteSignInAsync(signed);
        return true;
    }

    internal async Task<bool> SubmitCreateAsync()
    {
        if (busy) return false;
        SetCreateError(null);
        string name = CreateNameBox.Text.Trim();
        if (name.Length == 0)
        {
            SetCreateError("Enter a name");
            CreateNameBox.Focus();
            return false;
        }

        string pin = CreatePinBox.Password;
        if (AccountStore.ValidatePin(pin) is { } pinError)
        {
            SetCreateError(pinError);
            CreatePinBox.Focus();
            return false;
        }

        if (pin != CreateConfirmPinBox.Password)
        {
            SetCreateError("PINs do not match");
            CreateConfirmPinBox.SelectAll();
            CreateConfirmPinBox.Focus();
            return false;
        }

        var created = store.CreateAccount(name, pin);
        await CompleteSignInAsync(created);
        return true;
    }

    private async Task CompleteSignInAsync(AccountRecord account)
    {
        busy = true;
        try { await onSignedIn(account); }
        finally { busy = false; }
    }

    private void SetPinError(string? message)
    {
        PinErrorText.Text = message ?? "";
        PinErrorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SetCreateError(string? message)
    {
        CreateErrorText.Text = message ?? "";
        CreateErrorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }
}
