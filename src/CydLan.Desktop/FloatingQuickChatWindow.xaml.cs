using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using DataFormats = System.Windows.DataFormats;
using DragDropEffects = System.Windows.DragDropEffects;
using DragEventArgs = System.Windows.DragEventArgs;
using Clipboard = System.Windows.Clipboard;

namespace CydLan.Desktop;

/// <summary>Compact floating quick-chat and online contact switcher opened from the desktop pet.</summary>
public partial class FloatingQuickChatWindow : Window
{
    public const int CloseAnimationCount = 5;

    private readonly MainViewModel model;
    private readonly Action openMainWindow;
    private readonly Func<bool> onDeactivated;

    private DateTime lastShownUtc = DateTime.MinValue;
    private bool pickingAttachment;
    private bool closingAnimated;

    public bool SentFilesInSession { get; private set; }
    public bool IsAnimatingClose => closingAnimated;

    public FloatingQuickChatWindow(MainViewModel model, Action openMainWindow, Func<bool> onDeactivated)
    {
        InitializeComponent();
        this.model = model;
        this.openMainWindow = openMainWindow;
        this.onDeactivated = onDeactivated;
        DataContext = model;

        SourceInitialized += (_, _) =>
        {
            PopupHost.RoundCorners(this);
            PopupHost.MakeToolWindow(this);
        };
        Loaded += (_, _) => QuickScroller.ScrollToEnd();
        Deactivated += (_, _) =>
        {
            if (pickingAttachment || closingAnimated) return;
            if ((DateTime.UtcNow - lastShownUtc).TotalMilliseconds < 120) return;
            model.Replying = false;
            if (onDeactivated()) return;
            if (IsVisible) Hide();
        };
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                args.Handled = true;
                Hide();
            }
        };
        ((INotifyCollectionChanged)model.Messages).CollectionChanged += OnMessagesChanged;
        QuickComposer.PreviewMouseDown += (_, _) => model.Replying = true;
        QuickComposer.PreviewTextInput += (_, _) => model.Replying = true;
        QuickComposer.TextChanged += (_, _) =>
        {
            var targetWrap = QuickComposer.Text.Length > 4096 ? TextWrapping.NoWrap : TextWrapping.Wrap;
            if (QuickComposer.TextWrapping != targetWrap) QuickComposer.TextWrapping = targetWrap;
        };
        CommandManager.AddPreviewExecutedHandler(QuickComposer, (_, e) => { if (e.Command == ApplicationCommands.Paste && TryPasteAttachments()) e.Handled = true; });
        CommandManager.AddPreviewCanExecuteHandler(QuickComposer, (_, e) => { if (e.Command == ApplicationCommands.Paste && ClipboardHasAttachment()) { e.CanExecute = true; e.Handled = true; } });
        Closed += (_, _) => ((INotifyCollectionChanged)model.Messages).CollectionChanged -= OnMessagesChanged;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        Dispatcher.BeginInvoke(() => QuickScroller.ScrollToEnd());

    private void ResetShellTransform()
    {
        closingAnimated = false;
        ShellScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        ShellScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        ShellRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        ShellMove.BeginAnimation(TranslateTransform.XProperty, null);
        ShellMove.BeginAnimation(TranslateTransform.YProperty, null);
        ChatShell.BeginAnimation(OpacityProperty, null);
        ShellScale.ScaleX = 1;
        ShellScale.ScaleY = 1;
        ShellRotate.Angle = 0;
        ShellMove.X = 0;
        ShellMove.Y = 0;
        ChatShell.Opacity = 1;
    }

    public void ShowNear(Rect petRectDip)
    {
        ResetShellTransform();
        SentFilesInSession = false;

        var dpi = VisualTreeHelper.GetDpi(this);
        double cxPx = (petRectDip.Left + petRectDip.Width * .5) * dpi.DpiScaleX;
        double cyPx = (petRectDip.Top + petRectDip.Height * .5) * dpi.DpiScaleY;
        var area = Forms.Screen.FromPoint(new System.Drawing.Point((int)Math.Round(cxPx), (int)Math.Round(cyPx))).WorkingArea;
        var work = new Rect(area.Left / dpi.DpiScaleX, area.Top / dpi.DpiScaleY, area.Width / dpi.DpiScaleX, area.Height / dpi.DpiScaleY);

        const double gap = 10;
        double left = Math.Clamp(petRectDip.Left + petRectDip.Width * .5 - Width * .5, work.Left + 8, Math.Max(work.Left + 8, work.Right - Width - 8));
        double aboveTop = petRectDip.Top - Height - gap;
        double belowTop = petRectDip.Bottom + gap;
        double top = aboveTop >= work.Top + 8 ? aboveTop : Math.Min(belowTop, Math.Max(work.Top + 8, work.Bottom - Height - 8));

        Left = left;
        Top = top;
        lastShownUtc = DateTime.UtcNow;
        model.ActivateQuickChatConversation();
        Show();
        Activate();
        if (QuickPeersList.SelectedItem is { } selectedPeer)
            QuickPeersList.ScrollIntoView(selectedPeer);
        QuickScroller.ScrollToEnd();
        QuickComposer.Focus();
    }

    /// <summary>Plays a creative animated close toward the desktop pet before hiding the quick-chat window.</summary>
    public void AnimateCloseToward(Rect petRectDip, int styleIndex, Action? onFinished = null)
    {
        if (!IsVisible || closingAnimated) { onFinished?.Invoke(); return; }
        closingAnimated = true;
        model.Replying = false;

        double winCx = Left + Width * .5;
        double winCy = Top + Height * .5;
        double petCx = petRectDip.Left + petRectDip.Width * .5;
        double petCy = petRectDip.Top + petRectDip.Height * .52;
        double dx = Math.Clamp(petCx - winCx, -220, 220);
        double dy = Math.Clamp(petCy - winCy, -260, 260);

        var easeIn = new CubicEase { EasingMode = EasingMode.EaseIn };
        var easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };
        var backIn = new BackEase { EasingMode = EasingMode.EaseIn, Amplitude = .45 };
        easeIn.Freeze(); easeOut.Freeze(); backIn.Freeze();

        int durMs;
        switch (Math.Abs(styleIndex) % CloseAnimationCount)
        {
            case 0: // Nom & Burp: sucked straight into the pet's mouth with a chew-wobble
                durMs = 380;
                ShellScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, .06, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = backIn });
                ShellScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, .06, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = backIn });
                ShellMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, dx * .85, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, dy * .85, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                var chew = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(durMs) };
                chew.KeyFrames.Add(new LinearDoubleKeyFrame(-7, KeyTime.FromPercent(.25)));
                chew.KeyFrames.Add(new LinearDoubleKeyFrame(8, KeyTime.FromPercent(.55)));
                chew.KeyFrames.Add(new LinearDoubleKeyFrame(-5, KeyTime.FromPercent(.85)));
                chew.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
                ShellRotate.BeginAnimation(RotateTransform.AngleProperty, chew);
                ChatShell.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(160)) { BeginTime = TimeSpan.FromMilliseconds(durMs - 160) });
                break;

            case 1: // Fold & Paper Airplane: flattens, tilts, and zips off diagonally
                durMs = 420;
                ShellScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, .16, TimeSpan.FromMilliseconds(180)) { EasingFunction = easeOut });
                ShellScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, .42, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, -18, TimeSpan.FromMilliseconds(200)) { EasingFunction = easeOut });
                ShellMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, 210, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(140), EasingFunction = easeIn });
                ShellMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -130, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(140), EasingFunction = easeIn });
                ChatShell.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200)) { BeginTime = TimeSpan.FromMilliseconds(200) });
                break;

            case 2: // Swallow Vortex & Hiccup: spirals 360° into the pet
                durMs = 400;
                ShellScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, .04, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, .04, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, dx * .8, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, dy * .8, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ChatShell.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180)) { BeginTime = TimeSpan.FromMilliseconds(durMs - 180) });
                break;

            case 3: // Pop & Poof: quick inflate pop then vanish
                durMs = 320;
                var popX = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(durMs) };
                popX.KeyFrames.Add(new EasingDoubleKeyFrame(1.09, KeyTime.FromPercent(.35), easeOut));
                popX.KeyFrames.Add(new EasingDoubleKeyFrame(.12, KeyTime.FromPercent(1), easeIn));
                var popY = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(durMs) };
                popY.KeyFrames.Add(new EasingDoubleKeyFrame(1.09, KeyTime.FromPercent(.35), easeOut));
                popY.KeyFrames.Add(new EasingDoubleKeyFrame(.12, KeyTime.FromPercent(1), easeIn));
                ShellScale.BeginAnimation(ScaleTransform.ScaleXProperty, popX);
                ShellScale.BeginAnimation(ScaleTransform.ScaleYProperty, popY);
                ShellMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -28, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeOut });
                ChatShell.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200)) { BeginTime = TimeSpan.FromMilliseconds(110) });
                break;

            default: // Stash in Pocket: slides smoothly behind the pet and tucks away
                durMs = 340;
                ShellScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, .65, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, .25, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, dx * .65, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ShellMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, dy * .75, TimeSpan.FromMilliseconds(durMs)) { EasingFunction = easeIn });
                ChatShell.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(220)) { BeginTime = TimeSpan.FromMilliseconds(110) });
                break;
        }

        var finish = new DoubleAnimation(ChatShell.Opacity, 0, TimeSpan.FromMilliseconds(durMs));
        finish.Completed += (_, _) =>
        {
            Hide();
            ResetShellTransform();
            onFinished?.Invoke();
        };
        // Drive completion cleanly via a dummy fade only on the final tick; opacity animation above handles visuals.
        Dispatcher.InvokeAsync(async () =>
        {
            await Task.Delay(durMs + 15);
            if (!closingAnimated) return;
            Hide();
            ResetShellTransform();
            onFinished?.Invoke();
        });
    }

    private void Peer_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!IsVisible) return;
        if (QuickPeersList.SelectedItem is { } selectedPeer)
            QuickPeersList.ScrollIntoView(selectedPeer);
        QuickScroller.ScrollToEnd();
        QuickComposer.Focus();
        if (QuickComposer.IsKeyboardFocusWithin || QuickComposer.IsFocused)
            model.Replying = true;
    }

    private void QuickPeers_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (FindScrollViewer(QuickPeersList) is not { } scroller) return;
        scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset - e.Delta * .45);
        e.Handled = true;
    }

    private static System.Windows.Controls.ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        if (root is System.Windows.Controls.ScrollViewer sv) return sv;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (FindScrollViewer(VisualTreeHelper.GetChild(root, i)) is { } found) return found;
        return null;
    }

    private void QuickComposer_GotFocus(object sender, KeyboardFocusChangedEventArgs e) => model.Replying = true;

    private async void QuickComposer_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        bool send = model.Settings.SendWithCtrlEnter ? ctrl : !ctrl && !shift;
        if (!send) return;
        e.Handled = true;
        if (model.CanSend)
        {
            if (model.HasAttachments) SentFilesInSession = true;
            await model.SendAsync();
        }
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        if (model.CanSend)
        {
            if (model.HasAttachments) SentFilesInSession = true;
            await model.SendAsync();
        }
        QuickComposer.Focus();
    }

    private void AttachMenu_Click(object sender, RoutedEventArgs e)
    {
        if (!model.CanAttach || QuickAttachButton.ContextMenu is not { } menu) return;
        pickingAttachment = true;
        menu.PlacementTarget = QuickAttachButton;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
        menu.IsOpen = true;
    }

    private void AttachMenu_Closed(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!IsActive && !pickingAttachment) return;
            if (QuickAttachButton.ContextMenu?.IsOpen != true) pickingAttachment = false;
        });
    }

    private void AttachFiles_Click(object sender, RoutedEventArgs e)
    {
        if (!model.CanAttach) return;
        pickingAttachment = true;
        try
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Attach images or files",
                CheckFileExists = true,
                Multiselect = true,
                Filter = "All files|*.*|Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp"
            };
            if (picker.ShowDialog(this) == true) AttachPaths(picker.FileNames);
        }
        finally
        {
            pickingAttachment = false;
            lastShownUtc = DateTime.UtcNow;
            if (IsVisible) { Activate(); QuickComposer.Focus(); }
        }
    }

    private void AttachFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!model.CanAttach) return;
        pickingAttachment = true;
        try
        {
            var picker = new OpenFolderDialog { Title = "Attach folder" };
            if (picker.ShowDialog(this) == true) AttachPaths([picker.FolderName]);
        }
        finally
        {
            pickingAttachment = false;
            lastShownUtc = DateTime.UtcNow;
            if (IsVisible) { Activate(); QuickComposer.Focus(); }
        }
    }

    private void RemoveAttachment_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Attachment item })
            model.RemoveAttachment(item);
        QuickComposer.Focus();
    }

    private void AttachPaths(IEnumerable<string> paths)
    {
        foreach (var path in paths)
            if (model.AddAttachment(path) is { } problem) { model.Toast = problem; break; }
    }

    private bool ClipboardHasAttachment() =>
        model.CanAttach && (Clipboard.ContainsFileDropList() || Clipboard.ContainsImage());

    private bool TryPasteAttachments()
    {
        if (!model.CanAttach) return false;
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList().Cast<string>().Where(p => File.Exists(p) || Directory.Exists(p)).ToArray();
                if (files.Length > 0) { AttachPaths(files); return true; }
            }
            if (Clipboard.ContainsText()) return false;
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } img)
            {
                if (model.AddImage(img) is { } problem) model.Toast = problem;
                return true;
            }
        }
        catch { }
        return false;
    }

    private void QuickWindow_DragOver(object sender, DragEventArgs e)
    {
        bool usable = e.Data.GetDataPresent(DataFormats.FileDrop) && model.CanAttach;
        e.Effects = usable ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void QuickWindow_Drop(object sender, DragEventArgs e)
    {
        if (!model.CanAttach || e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        AttachPaths(files);
        DropFocus.Activate(this, QuickComposer);
        e.Handled = true;
    }

    private async void AcceptFile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.AcceptMessageFileAsync(message);
        QuickComposer.Focus();
    }

    private async void DeclineFile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.DeclineMessageFileAsync(message);
        QuickComposer.Focus();
    }

    private async void CancelFile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.CancelMessageFileAsync(message);
        QuickComposer.Focus();
    }

    private async void Retry_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.RetryAsync(message);
        QuickComposer.Focus();
    }

    private async void ApplyLook_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: SharedLookInfo look })
            await model.ApplyLookCodeAsync(look.Code);
        QuickComposer.Focus();
    }

    private async void AcceptCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.AcceptMessageCardAsync(message);
        QuickComposer.Focus();
    }

    private async void DeclineCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.DeclineMessageCardAsync(message);
        QuickComposer.Focus();
    }

    private async void CancelCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CydLan.Core.ChatMessage message })
            await model.CancelMessageCardAsync(message);
        QuickComposer.Focus();
    }

    private void Roam_Click(object sender, RoutedEventArgs e) =>
        model.UpdateFloatingState(roam: !model.FloatingLanRoam);

    private void OpenFull_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        openMainWindow();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Hide();
}
