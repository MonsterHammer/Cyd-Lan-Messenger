using System.Windows;
using System.Windows.Input;
using CydLan.Core;

namespace CydLan.Desktop;

public enum PinDialogMode
{
    Set,
    SetForLogout,
    Change,
    VerifyDelete
}

public partial class PinDialog : Window
{
    private readonly PinDialogMode mode;
    private readonly Func<string, string?>? customValidate;

    public string CurrentPin => CurrentPinBox.Password;
    public string NewPin => NewPinBox.Password;

    public PinDialog(PinDialogMode mode, string? subjectName = null, bool requirePin = true, Func<string, string?>? customValidate = null)
    {
        InitializeComponent();
        this.mode = mode;
        this.customValidate = customValidate;
        PopupHost.EnableDrag(this, TitleBar);

        switch (mode)
        {
            case PinDialogMode.Set:
                Title = "Set PIN";
                HeadingText.Text = "Set PIN";
                ConfirmButton.Content = "Save";
                break;
            case PinDialogMode.SetForLogout:
                Title = "Set PIN";
                HeadingText.Text = "Set PIN";
                ConfirmButton.Content = "Save and log out";
                break;
            case PinDialogMode.Change:
                Title = "Change PIN";
                HeadingText.Text = "Change PIN";
                CurrentPinPanel.Visibility = Visibility.Visible;
                NewPinLabel.Text = "New PIN";
                ConfirmButton.Content = "Save";
                break;
            case PinDialogMode.VerifyDelete:
                Title = "Delete account";
                HeadingText.Text = "Delete account";
                if (!string.IsNullOrWhiteSpace(subjectName))
                {
                    SubjectText.Text = subjectName;
                    SubjectText.Visibility = Visibility.Visible;
                }
                if (!requirePin) NewPinPanel.Visibility = Visibility.Collapsed;
                ConfirmPinPanel.Visibility = Visibility.Collapsed;
                ConfirmButton.Content = "Delete";
                break;
        }

        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                args.Handled = true;
                DialogResult = false;
            }
            else if (args.Key == Key.Enter)
            {
                args.Handled = true;
                Submit();
            }
        };

        Loaded += (_, _) =>
        {
            if (CurrentPinPanel.Visibility == Visibility.Visible) CurrentPinBox.Focus();
            else if (NewPinPanel.Visibility == Visibility.Visible) NewPinBox.Focus();
            else ConfirmButton.Focus();
        };
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Confirm_Click(object sender, RoutedEventArgs e) => Submit();

    internal void Submit()
    {
        SetError(null);
        if (mode == PinDialogMode.VerifyDelete)
        {
            if (NewPinPanel.Visibility == Visibility.Visible)
            {
                if (string.IsNullOrEmpty(NewPinBox.Password))
                {
                    SetError("Enter PIN");
                    NewPinBox.Focus();
                    return;
                }
                if (customValidate?.Invoke(NewPinBox.Password) is { } err)
                {
                    SetError(err);
                    NewPinBox.SelectAll();
                    NewPinBox.Focus();
                    return;
                }
            }
            DialogResult = true;
            return;
        }

        if (mode == PinDialogMode.Change)
        {
            if (string.IsNullOrEmpty(CurrentPinBox.Password))
            {
                SetError("Enter current PIN");
                CurrentPinBox.Focus();
                return;
            }
            if (customValidate?.Invoke(CurrentPinBox.Password) is { } err)
            {
                SetError(err);
                CurrentPinBox.SelectAll();
                CurrentPinBox.Focus();
                return;
            }
        }

        if (AccountStore.ValidatePin(NewPinBox.Password) is { } pinError)
        {
            SetError(pinError);
            NewPinBox.Focus();
            return;
        }

        if (NewPinBox.Password != ConfirmPinBox.Password)
        {
            SetError("PINs do not match");
            ConfirmPinBox.SelectAll();
            ConfirmPinBox.Focus();
            return;
        }

        DialogResult = true;
    }

    private void SetError(string? message)
    {
        ErrorText.Text = message ?? "";
        ErrorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }
}
