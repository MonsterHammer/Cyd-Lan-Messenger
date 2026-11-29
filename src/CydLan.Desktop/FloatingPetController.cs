using CydLan.Core;

namespace CydLan.Desktop;

/// <summary>Coordinates up to 3 toggleable floating desktop pets (Pet 1–3), quick-chat popup, and reminder delivery.</summary>
public sealed class FloatingPetController : IDisposable
{
    private readonly MainViewModel model;
    private readonly Action openMainWindow;
    private readonly Action? customizePet;
    private readonly Action<int>? customizePetSlot;
    private readonly Action<string?> openReminders;
    private readonly FloatingPetWindow?[] petWindows = new FloatingPetWindow?[PetCards.SquadSize];
    private FloatingQuickChatWindow? quickChatWindow;
    private ReminderToastWindow? reminderToast;
    private DateTime lastQuickChatDeactivatedUtc = DateTime.MinValue;
    private bool disposed;

    /// <summary>Primary visible floating pet window (or slot 0 if created), for reminders and backwards compatibility.</summary>
    public FloatingPetWindow? PetWindow => PrimaryVisiblePet() ?? petWindows[0];
    public IReadOnlyList<FloatingPetWindow?> PetWindows => petWindows;
    public FloatingQuickChatWindow? QuickChatWindow => quickChatWindow;
    internal ReminderToastWindow? ReminderToast => reminderToast;

    public FloatingPetController(
        MainViewModel model,
        Action openMainWindow,
        Action? customizePet = null,
        Action<string?>? openReminders = null,
        Action<int>? customizePetSlot = null)
    {
        this.model = model;
        this.openMainWindow = openMainWindow;
        this.customizePet = customizePet;
        this.customizePetSlot = customizePetSlot;
        this.openReminders = openReminders ?? (_ => openMainWindow());
        model.FloatingStateChanged += SyncVisibility;
        model.PetActivity += OnPetActivity;
        model.PetSlotHopRequested += OnPetSlotHopRequested;
        model.ReminderDue += OnReminderDue;
        model.ReminderResolved += OnReminderResolved;
        model.PeerCameOnline += OnPeerCameOnline;
        model.Arena.PetAction += OnArenaAction;
        model.Arena.PetLine += OnArenaLine;
        model.Arena.InviteReceived += OnInvite;
        model.Arena.BattleStarted += OnBattleStarted;
        model.Arena.CardBattleStarted += OnCardBattleStarted;
    }

    private FloatingPetWindow? PrimaryVisiblePet() => petWindows.FirstOrDefault(w => w is { IsVisible: true });
    private IEnumerable<FloatingPetWindow> VisiblePets() => petWindows.Where(w => w is { IsVisible: true })!;

    private void OpenArena()
    {
        openMainWindow();
        model.PetsOpen = true;
    }

    private void OnArenaAction(string action, string? food)
    {
        if (disposed || !model.FloatingLanEnabled) return;
        foreach (var w in VisiblePets()) w.PlayAction(action, food);
    }

    private void OnArenaLine(string line)
    {
        if (disposed || !model.FloatingLanEnabled) return;
        PrimaryVisiblePet()?.ShowLine(line);
    }

    private void OnInvite(PetInvite invite)
    {
        if (disposed) return;
        if (model.PetsOpen) return;
        if (model.FloatingLanEnabled && PrimaryVisiblePet() is { } primary)
        {
            primary.PlayAction("surprise");
            primary.ShowLine($"{invite.PeerName} wants to battle!");
        }
        PetInviteToast.Show(model, invite);
    }

    private void OnBattleStarted(PetBattleSession session)
    {
        if (disposed) return;
        OpenArena();
    }

    private void OnCardBattleStarted(CardBattleSession session)
    {
        if (disposed || !session.IsLan) return;
        OpenArena();
    }

    public void SyncVisibility()
    {
        if (disposed) return;
        bool anyVisible = false;
        for (int slot = 0; slot < PetCards.SquadSize; slot++)
        {
            int s = slot;
            if (model.GetPetOnScreen(s))
            {
                petWindows[s] ??= new FloatingPetWindow(
                    model,
                    () => ToggleQuickChat(s),
                    openMainWindow,
                    () => quickChatWindow?.IsVisible == true,
                    customizePetSlot is not null ? () => customizePetSlot(s) : (customizePet ?? openMainWindow),
                    openReminders,
                    OpenArena,
                    petSlot: s);
                if (!petWindows[s]!.IsVisible) petWindows[s]!.Show();
                anyVisible = true;
            }
            else
            {
                if (petWindows[s]?.IsVisible == true) petWindows[s]!.Hide();
            }
        }
        var primary = PrimaryVisiblePet();
        foreach (var w in petWindows)
            w?.SetPrimaryBadge(w == primary);
        if (!anyVisible && quickChatWindow?.IsVisible == true)
            quickChatWindow.Hide();
    }

    public void ToggleQuickChat() => ToggleQuickChat(PrimaryVisiblePet()?.PetSlot ?? 0);

    public void ToggleQuickChat(int slot)
    {
        if (disposed) return;
        if (quickChatWindow?.IsVisible == true)
        {
            quickChatWindow.Hide();
            return;
        }
        if ((DateTime.UtcNow - lastQuickChatDeactivatedUtc).TotalMilliseconds < 250)
            return;

        var anchor = petWindows[Math.Clamp(slot, 0, PetCards.SquadSize - 1)];
        if (anchor is not { IsVisible: true })
        {
            SyncVisibility();
            anchor = PrimaryVisiblePet();
        }
        if (anchor is null) return;

        quickChatWindow ??= new FloatingQuickChatWindow(
            model,
            openMainWindow,
            () => lastQuickChatDeactivatedUtc = DateTime.UtcNow);
        quickChatWindow.ShowNear(anchor.PetScreenRectDip());
    }

    private void OnPetActivity(string sender, string preview, string? peerId)
    {
        if (disposed || !model.FloatingLanEnabled) return;
        PrimaryVisiblePet()?.ReactToIncoming(sender, preview, peerId);
    }

    private void OnPetSlotHopRequested(int slot)
    {
        if (disposed || !model.FloatingLanEnabled) return;
        int i = Math.Clamp(slot, 0, PetCards.SquadSize - 1);
        if (petWindows[i] is { IsVisible: true } w) w.TriggerHop();
    }

    private void OnPeerCameOnline(string name)
    {
        if (disposed || !model.FloatingLanEnabled) return;
        PrimaryVisiblePet()?.ReactToPeerOnline(name);
    }

    private void OnReminderDue(ReminderAlert alert)
    {
        if (disposed) return;
        if (model.ShouldPlaySound)
        {
            if (alert.Reminder.Priority == "urgent" || alert.Nag >= 2) System.Media.SystemSounds.Exclamation.Play();
            else if (alert.Reminder.Priority != "gentle" || alert.Nag == 0) System.Media.SystemSounds.Asterisk.Play();
        }
        if (model.FloatingLanEnabled && PrimaryVisiblePet() is { } primary)
        {
            primary.ShowReminder(alert);
            return;
        }
        if (reminderToast is null)
        {
            reminderToast = new ReminderToastWindow(model, openReminders);
            reminderToast.Closed += (_, _) => reminderToast = null;
        }
        var voice = new PetMind();
        voice.SetTraits(model.PetTraitList);
        var line = voice.ReminderLine(alert.Reminder.Title, alert.Nag, alert.Overdue, alert.Reminder.Priority);
        reminderToast.Present(alert, line);
    }

    private void OnReminderResolved(Reminder reminder, ReminderOutcome outcome)
    {
        if (disposed) return;
        foreach (var w in petWindows) w?.ResolveReminder(reminder, outcome);
        if (reminderToast?.Alert?.Reminder.Id == reminder.Id) reminderToast.Close();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        model.FloatingStateChanged -= SyncVisibility;
        model.PetActivity -= OnPetActivity;
        model.PetSlotHopRequested -= OnPetSlotHopRequested;
        model.ReminderDue -= OnReminderDue;
        model.ReminderResolved -= OnReminderResolved;
        model.PeerCameOnline -= OnPeerCameOnline;
        model.Arena.PetAction -= OnArenaAction;
        model.Arena.PetLine -= OnArenaLine;
        model.Arena.InviteReceived -= OnInvite;
        model.Arena.BattleStarted -= OnBattleStarted;
        model.Arena.CardBattleStarted -= OnCardBattleStarted;
        PetInviteToast.CloseAll();
        reminderToast?.Close();
        quickChatWindow?.Close();
        foreach (var w in petWindows) w?.Close();
    }
}
