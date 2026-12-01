using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CydLan.Core;
using Forms = System.Windows.Forms;
using Point = System.Windows.Point;

namespace CydLan.Desktop;

/// <summary>Always-on-top desktop companion pet toggled from the system tray (hidden from taskbar, nav rail, and Alt+Tab).</summary>
public partial class FloatingPetWindow : Window
{
    // Saved positions describe the original 240×198 window, so older settings keep the pet where it was.
    private const double SavedWidth = 240, SavedHeight = 198;

    private readonly MainViewModel model;
    private readonly int petSlot;
    private readonly Action toggleQuickChat;
    private readonly Action openMainWindow;
    private readonly Func<bool> isQuickChatOpen;
    private readonly Action? customizePet;
    private readonly Action<string?>? openReminders;
    private readonly Action? openArena;
    private bool showUnreadBadge = true;
    private readonly DispatcherTimer animTimer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly DispatcherTimer speechTimer = new() { Interval = TimeSpan.FromSeconds(4.5) };
    private readonly DispatcherTimer mindTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer gentleReminderTimer = new() { Interval = TimeSpan.FromSeconds(25) };
    private string? speechPeerId;
    private bool speechIsLine;

    private bool dragging;
    private bool movedPastThreshold;
    private System.Drawing.Point dragStartCursor;
    private Point dragStartWindow;

    private double breathPhase;
    private double stepPhase;
    private double blinkProgress;
    private double blinkElapsed;
    private double nextBlinkDelay = 3.2;
    private bool blinkingDown;
    private double hopProgress;
    private double facing = 1;
    private bool hovered;
    private bool excited;
    private DateTime excitedUntilUtc = DateTime.MinValue;
    private int roamPauseTicks;

    // Personality.
    private readonly PetMind mind = new();
    private string currentMood = PetMood.Neutral;
    private bool mindAsleep;
    private bool followCursor;
    private bool faceCursor;
    private DateTime zoomiesUntilUtc = DateTime.MinValue;
    private DateTime shownAtUtc = DateTime.UtcNow;

    // Petting (rubbing the cursor over the pet) and shaking (dragging back and forth).
    private Point? lastPetPoint;
    private double petDistance;
    private DateTime petWindowStartUtc = DateTime.MinValue;
    private DateTime lastPetPokeUtc = DateTime.MinValue;
    private double lastDragX;
    private double lastDragVx;
    private int dragReversals;
    private DateTime reversalWindowStartUtc = DateTime.MinValue;

    // Reminders.
    private readonly List<ReminderAlert> reminderQueue = [];
    private ReminderAlert? currentReminder;
    private double shakeClock;

    public int PetSlot => petSlot;
    private PetAppearance CurrentAppearance => model.GetPetAppearance(petSlot);

    public void SetPrimaryBadge(bool primary)
    {
        showUnreadBadge = primary;
        UnreadBadge.Opacity = primary ? 1 : 0;
    }

    public FloatingPetWindow(
        MainViewModel model,
        Action toggleQuickChat,
        Action openMainWindow,
        Func<bool> isQuickChatOpen,
        Action? customizePet = null,
        Action<string?>? openReminders = null,
        Action? openArena = null,
        int petSlot = 0)
    {
        InitializeComponent();
        this.petSlot = Math.Clamp(petSlot, 0, PetCards.SquadSize - 1);
        this.openArena = openArena;
        this.model = model;
        this.toggleQuickChat = toggleQuickChat;
        this.openMainWindow = openMainWindow;
        this.isQuickChatOpen = isQuickChatOpen;
        this.customizePet = customizePet;
        this.openReminders = openReminders;
        DataContext = model;
        PetVisual.PetStyle = CurrentAppearance;
        mind.SetTraits(model.PetTraitList);
        ApplyPetSize();

        SourceInitialized += (_, _) => PopupHost.MakeToolWindow(this);
        Loaded += (_, _) => RestoreOrPlaceDefault();
        IsVisibleChanged += (_, _) => { if (IsVisible) shownAtUtc = DateTime.UtcNow; UpdateTimerState(); };
        Closed += (_, _) =>
        {
            animTimer.Stop(); speechTimer.Stop(); mindTimer.Stop(); gentleReminderTimer.Stop();
            model.PropertyChanged -= ModelChanged;
            model.PetSlotAppearanceChanged -= OnSlotAppearanceChanged;
        };

        animTimer.Tick += (_, _) => StepAnimation();
        speechTimer.Tick += (_, _) => HideSpeech();
        mindTimer.Tick += (_, _) => TickAction();
        mindTimer.Tick += (_, _) => ApplyMind(mind.Tick(1.0, DateTime.Now, hovered, model.Settings.Status == "dnd"));
        mindTimer.Tick += (_, _) => MaybeTriggerIdleInteraction();
        gentleReminderTimer.Tick += (_, _) => { gentleReminderTimer.Stop(); if (currentReminder?.Reminder.Priority == "gentle") CollapseReminder(); };
        PetContextMenu.Opened += (_, _) => SyncContextMenu();
        model.PropertyChanged += ModelChanged;
        model.PetSlotAppearanceChanged += OnSlotAppearanceChanged;
    }

    private void OnSlotAppearanceChanged(int slot)
    {
        if (slot != petSlot) return;
        PetVisual.PetStyle = CurrentAppearance;
        ApplyPetSize();
        UpdateVisual();
    }

    private void ModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.PetTraitList)) { mind.SetTraits(model.PetTraitList); ApplyMindNow(); }
        else if (e.PropertyName is nameof(MainViewModel.PetRoamStyle) or nameof(MainViewModel.PetMultiScreenRoam) or nameof(MainViewModel.PetFreeRoam))
        {
            wanderTarget = null;
        }
        else if (e.PropertyName == nameof(MainViewModel.PetAppearance) && petSlot == 0)
        {
            PetVisual.PetStyle = CurrentAppearance;
            ApplyPetSize();
            UpdateVisual();
        }
    }

    private const double BaseHitWidth = 136, BaseHitHeight = 124, BubbleRoom = 172;
    private double appliedPetSize;

    /// <summary>Grows the window, hit area and bubble anchors with the companion size, keeping its feet in place.</summary>
    private void ApplyPetSize()
    {
        double s = FloatingPetStyle.ClampSize(CurrentAppearance.Size);
        if (Math.Abs(s - appliedPetSize) < .001) return;
        bool reposition = appliedPetSize > 0 && IsLoaded;
        appliedPetSize = s;
        PetHitArea.Width = BaseHitWidth * s;
        PetHitArea.Height = BaseHitHeight * s;
        PetRow.Height = new GridLength(BaseHitHeight * s + 4);
        UnreadBadge.Margin = new Thickness(0, 62 * s, 24 * s, 0);
        UnreadBadge.LayoutTransform = Math.Abs(s - 1) < .001 ? Transform.Identity : new ScaleTransform(s, s);
        SpeechBubble.Margin = new Thickness(6, 0, 6, -36 * s);
        ReminderBubble.Margin = new Thickness(4, 0, 4, -36 * s);
        Width = Math.Max(260, BaseHitWidth * s + 124);
        Height = BubbleRoom + BaseHitHeight * s + 4;
        // Place from the saved spot, not the clamped one, so growing and shrinking back returns home.
        if (reposition) MoveToSavedSpot();
    }

    public double AppliedPetSize => appliedPetSize;

    public PetMind Mind => mind;
    public string CurrentMood => currentMood;
    public ReminderAlert? CurrentReminder => currentReminder;
    public int PendingReminderCount => reminderQueue.Count;

    public Rect PetScreenRectDip()
    {
        double left = double.IsFinite(Left) ? Left : 0;
        double top = double.IsFinite(Top) ? Top : 0;
        return new Rect(left + (Width - PetHitArea.Width) * .5, top + Height - PetHitArea.Height - 4, PetHitArea.Width, PetHitArea.Height);
    }

    public void ReactToIncoming(string sender, string previewText, string? peerId)
    {
        if (currentReminder is null)
        {
            speechPeerId = peerId;
            speechIsLine = false;
            SpeechSender.Text = sender;
            SpeechSender.Visibility = Visibility.Visible;
            SpeechText.Text = string.IsNullOrWhiteSpace(previewText) ? "New message" : previewText.ReplaceLineEndings(" ");
            SpeechBubble.Visibility = Visibility.Visible;
            speechTimer.Stop();
            speechTimer.Interval = TimeSpan.FromSeconds(4.5);
            speechTimer.Start();
        }

        mind.Poke(PetPoke.Wake);
        hopProgress = .02;
        excited = true;
        excitedUntilUtc = DateTime.UtcNow.AddSeconds(3.2);
        if (mind.MessageLine(sender) is { } line) Dispatcher.BeginInvoke(DispatcherPriority.Background, () => mind.Say(line));
        UpdateVisual();
    }

    public void ReactToPeerOnline(string name)
    {
        // Ignore the burst of peers that appear right after startup.
        if ((DateTime.UtcNow - shownAtUtc).TotalSeconds < 20 || string.IsNullOrWhiteSpace(name)) return;
        if (mind.PeerOnlineLine(name) is { } line) { mind.Say(line); ApplyMindNow(); }
    }

    // ── Actions ──────────────────────────────────────────────────────────

    private string actionName = "", actionFood = "", actionGesture = "", actionMoodOverride = "";
    private double actionTime, actionLength;
    private DateTime actionStartedUtc;
    private readonly PetInteractionDeck interactionDeck = new();
    private DateTime nextIdleInteractionUtc = DateTime.UtcNow.AddSeconds(Random.Shared.Next(30, 55));
    private Point? wanderTarget;
    private DateTime lastWanderUtc;
    private int wanderPauseTicks = 30;
    private double bounceVx = .78, bounceVy = .62;
    private int edgeIndex;
    private int edgeDir = 1;
    private double orbitPhase;
    private bool activelyRoaming;
    private DateTime lastDodgeLineUtc = DateTime.MinValue;

    public string CurrentAction => actionName;

    /// <summary>Acts something out for a few seconds: 36 choreographed motions or gesture:&lt;id&gt;.</summary>
    public void PlayAction(string action, string? food = null, string? moodOverride = null, bool suppressDefaultLine = false)
    {
        if (action.StartsWith("gesture:", StringComparison.Ordinal))
        {
            string gesture = FloatingPetStyle.NormalizeGesture(action["gesture:".Length..]);
            if (gesture == FloatingPetStyle.None) return;
            actionName = "gesture"; actionFood = ""; actionGesture = gesture; actionMoodOverride = moodOverride ?? "";
            actionTime = 0; actionLength = 2.8; actionStartedUtc = DateTime.UtcNow;
            PetVisual.SetActionGesture(gesture);
            if (gesture is "peace" or "rock" or "salute" or "thumbsup" or "heart" or "clap") hopProgress = .02;
            UpdateVisual();
            return;
        }
        double length = action switch
        {
            "laugh" => 3.2, "cry" => 4.4, "dance" => 4.2, "spin" => .9, "flip" => 1.1, "surprise" => 1.7,
            "yawn" => 2.6, "eat" => 3.0, "fired" => 2.6, "nervous" => 2.8, "hurt" => 1.0,
            "double_flip" => 1.45, "wiggle" => 2.2, "boing" => 1.8, "moonwalk" => 2.6, "headbang" => 2.4,
            "vibrate" => 1.6, "melt" => 2.6, "inflate" => 2.0, "peekaboo" => 2.1, "tiptoe" => 2.4,
            "salute_march" => 2.4, "cartwheel" => 1.35, "levitate" => 3.0, "sneeze" => 1.7, "hiccup" => 2.1,
            "bow" => 2.0, "shiver" => 1.9, "dizzy_sway" => 2.8, "karate" => 1.6, "ballet" => 2.2,
            "zoom_dash" => 1.8, "nuzzle" => 2.2, "grumble_stomp" => 2.0, "sleepy_nod" => 2.5, "victory_jump" => 1.7,
            _ => 0
        };
        if (length == 0) return;
        actionName = action; actionFood = food ?? ""; actionGesture = ""; actionMoodOverride = moodOverride ?? "";
        PetVisual.SetActionGesture("");
        actionTime = 0; actionLength = length; actionStartedUtc = DateTime.UtcNow;
        if (action is "surprise" or "laugh" or "victory_jump") hopProgress = .02;
        if (!suppressDefaultLine)
        {
            if (action == "cry") ShowLine(Random.Shared.Next(3) switch { 0 => "Waaah!", 1 => "*sniff*", _ => "It's not fair..." });
            else if (action == "laugh") ShowLine(Random.Shared.Next(3) switch { 0 => "Hahaha!", 1 => "LOL", _ => "Hehe!" });
        }
        UpdateVisual();
    }

    /// <summary>Plays a non-repeating choreographed interaction (animation, mood, hop/zoomies, and speech line).</summary>
    public void PlayInteraction(PetInteraction interaction, string? name = null, string? food = null)
    {
        if (currentReminder is not null) return;
        string line = interactionDeck.FormatLine(interaction, name);
        if (interaction.Hop && hopProgress == 0) hopProgress = .02;
        if (interaction.Zoomies) zoomiesUntilUtc = DateTime.UtcNow.AddSeconds(4.5);
        PlayAction(interaction.Action, food, interaction.Mood, suppressDefaultLine: true);
        ShowLine(line);
    }

    /// <summary>Triggers a brand-new surprise interaction from the 1,000+ non-repeating deck.</summary>
    public void TriggerSurpriseInteraction()
    {
        if (mindAsleep) mind.Poke(PetPoke.Wake);
        var next = interactionDeck.NextSurprise(mind.Traits);
        PlayInteraction(next);
    }

    /// <summary>Triggers a non-repeating interaction from a specific category.</summary>
    public void TriggerCategoryInteraction(string category, string? name = null, string? food = null)
    {
        var next = interactionDeck.Next(category, mind.Traits);
        PlayInteraction(next, name, food);
    }

    /// <summary>Actions run on wall-clock time so a slow or paused animation timer can't stretch them.</summary>
    private void TickAction()
    {
        if (actionName.Length == 0) return;
        actionTime = (DateTime.UtcNow - actionStartedUtc).TotalSeconds;
        if (actionTime >= actionLength)
        {
            actionName = ""; actionFood = ""; actionGesture = ""; actionMoodOverride = "";
            PetVisual.SetActionGesture("");
            PetVisual.SetPose(0, 0);
        }
    }

    private string? ActionMood
    {
        get
        {
            if (actionMoodOverride.Length > 0) return actionMoodOverride;
            return actionName switch
            {
                "laugh" => PetMood.Laughing, "cry" => PetMood.Crying,
                "dance" or "spin" or "flip" or "double_flip" or "wiggle" or "boing" or "moonwalk" or "headbang" or "cartwheel" or "ballet" or "zoom_dash" or "victory_jump" => PetMood.Happy,
                "surprise" or "peekaboo" or "sneeze" or "hiccup" => PetMood.Surprised,
                "yawn" or "sleepy_nod" => PetMood.Yawning, "eat" => PetMood.Eating,
                "fired" or "karate" or "salute_march" => PetMood.Fired,
                "nervous" or "shiver" or "tiptoe" => PetMood.Nervous,
                "hurt" => PetMood.Hurt,
                "dizzy_sway" => PetMood.Dizzy,
                "nuzzle" or "melt" or "bow" or "levitate" => PetMood.Love,
                "grumble_stomp" or "inflate" => PetMood.Angry,
                "vibrate" => PetMood.Celebrate,
                _ => null
            };
        }
    }

    private void ApplyActionPose()
    {
        double t = actionLength > 0 ? Math.Clamp(actionTime / actionLength, 0, 1) : 0;
        switch (actionName)
        {
            case "spin":
                PetVisual.SetPose(360 * (1 - Math.Pow(1 - t, 2)) * facing, Math.Sin(t * Math.PI) * 8);
                break;
            case "flip":
                PetVisual.SetPose(-360 * (t < .15 ? 0 : (t - .15) / .85) * facing, Math.Sin(t * Math.PI) * 30,
                    1, t < .15 ? 1 - Math.Sin(t / .15 * Math.PI) * .18 : 1);
                break;
            case "double_flip":
                PetVisual.SetPose(-720 * (t < .12 ? 0 : (t - .12) / .88) * facing, Math.Sin(t * Math.PI) * 38,
                    1, t < .12 ? 1 - Math.Sin(t / .12 * Math.PI) * .2 : 1.04);
                break;
            case "dance":
                PetVisual.SetPose(Math.Sin(actionTime * 9) * 12, Math.Abs(Math.Sin(actionTime * 9)) * 6, 1 + Math.Sin(actionTime * 18) * .04, 1 - Math.Sin(actionTime * 18) * .04);
                break;
            case "laugh":
                PetVisual.SetPose(0, Math.Abs(Math.Sin(actionTime * 14)) * 3);
                break;
            case "surprise":
                PetVisual.SetPose(0, 0, t < .2 ? 1 - t : .92, t < .2 ? 1 + t * .8 : 1.08);
                break;
            case "wiggle":
                PetVisual.SetPose(Math.Sin(actionTime * 18) * 14, Math.Abs(Math.Sin(actionTime * 18)) * 3,
                    1 + Math.Sin(actionTime * 18) * .08, 1 - Math.Sin(actionTime * 18) * .06);
                break;
            case "boing":
            {
                double b = Math.Abs(Math.Sin(t * Math.PI * 3));
                double decay = 1 - t * .35;
                PetVisual.SetPose(Math.Sin(t * Math.PI * 6) * 5, b * 24 * decay, 1 + (1 - b) * .12, 1 + (b - .4) * .16);
                break;
            }
            case "moonwalk":
                PetVisual.SetPose(-11 * facing + Math.Sin(actionTime * 10) * 4, Math.Abs(Math.Sin(actionTime * 10)) * 5, 1.02, .98);
                break;
            case "headbang":
                PetVisual.SetPose(Math.Sin(actionTime * 20) * 18, Math.Abs(Math.Sin(actionTime * 20)) * 4, 1.05, 1 - Math.Abs(Math.Sin(actionTime * 20)) * .12);
                break;
            case "vibrate":
                PetVisual.SetPose(Math.Sin(actionTime * 55) * 6, Math.Abs(Math.Sin(actionTime * 42)) * 3, 1.04, .97);
                break;
            case "melt":
            {
                double m = t < .25 ? t / .25 : t < .78 ? 1.0 : (1 - t) / .22;
                PetVisual.SetPose(0, -m * 5, 1 + m * .28, 1 - m * .32);
                break;
            }
            case "inflate":
            {
                double p = t < .65 ? t / .65 : (1 - t) / .35;
                double s = 1 + Math.Sin(p * Math.PI * .5) * .22;
                PetVisual.SetPose(Math.Sin(actionTime * 16) * 2 * p, p * 4, s, s);
                break;
            }
            case "peekaboo":
            {
                if (t < .45) PetVisual.SetPose(0, -6, 1.16, .72);
                else if (t < .65) { double u = (t - .45) / .2; PetVisual.SetPose(0, u * 16, .92, 1.16); }
                else PetVisual.SetPose(Math.Sin(actionTime * 12) * 5, 6 * (1 - t), 1, 1);
                break;
            }
            case "tiptoe":
                PetVisual.SetPose(Math.Sin(actionTime * 7) * 9, Math.Abs(Math.Sin(actionTime * 7)) * 4, .94, 1.06);
                break;
            case "salute_march":
                PetVisual.SetPose(Math.Sin(actionTime * 11) * 6, Math.Abs(Math.Sin(actionTime * 11)) * 7, .96, 1.05);
                break;
            case "cartwheel":
                PetVisual.SetPose(360 * t * facing, Math.Sin(t * Math.PI) * 20, 1.06, .95);
                break;
            case "levitate":
            {
                double env = t < .18 ? t / .18 : t > .82 ? (1 - t) / .18 : 1.0;
                PetVisual.SetPose(Math.Sin(actionTime * 4) * 5 * env, (18 + Math.Sin(actionTime * 5) * 5) * env, 1, 1);
                break;
            }
            case "sneeze":
            {
                if (t < .58) { double b = t / .58; PetVisual.SetPose(-18 * b * facing, b * 4, 1 - b * .1, 1 + b * .16); }
                else { double r = (t - .58) / .42; PetVisual.SetPose(24 * (1 - r) * facing, Math.Sin(r * Math.PI) * 14, 1 + (1 - r) * .18, 1 - (1 - r) * .16); }
                break;
            }
            case "hiccup":
            {
                double pulse = Math.Pow(Math.Max(0, Math.Sin(t * Math.PI * 3)), 6);
                PetVisual.SetPose(pulse * 5 * facing, pulse * 13, 1 - pulse * .08, 1 + pulse * .14);
                break;
            }
            case "bow":
            {
                double b = Math.Sin(t * Math.PI);
                PetVisual.SetPose(24 * b * facing, -b * 3, 1 + b * .05, 1 - b * .08);
                break;
            }
            case "shiver":
                PetVisual.SetPose(Math.Sin(actionTime * 48) * 7, 0, .96, 1.02);
                break;
            case "dizzy_sway":
                PetVisual.SetPose(Math.Sin(actionTime * 6.5) * 22, Math.Abs(Math.Cos(actionTime * 6.5)) * 4, 1 + Math.Sin(actionTime * 6.5) * .06, 1);
                break;
            case "karate":
            {
                if (t < .3) PetVisual.SetPose(-15 * facing, 2, .94, 1.06);
                else if (t < .55) PetVisual.SetPose(26 * facing, 14, 1.14, .92);
                else PetVisual.SetPose(8 * facing * (1 - t), 4 * (1 - t), 1, 1);
                break;
            }
            case "ballet":
                PetVisual.SetPose(720 * t * facing, Math.Sin(t * Math.PI) * 18, .92, 1.1);
                break;
            case "zoom_dash":
                PetVisual.SetPose(18 * facing * Math.Sin(t * Math.PI * 2), Math.Abs(Math.Sin(t * Math.PI * 4)) * 12, 1.12, .92);
                break;
            case "nuzzle":
                PetVisual.SetPose(Math.Sin(actionTime * 8) * 13, Math.Abs(Math.Sin(actionTime * 8)) * 2, 1.06, .95);
                break;
            case "grumble_stomp":
            {
                double s = Math.Abs(Math.Sin(t * Math.PI * 4));
                PetVisual.SetPose(Math.Sin(t * Math.PI * 4) * 8, s * 9, 1 + (1 - s) * .14, 1 - (1 - s) * .12);
                break;
            }
            case "sleepy_nod":
            {
                if (t < .72) { double d = t / .72; PetVisual.SetPose(16 * d * facing, -3 * d, 1.04, 1 - d * .08); }
                else { double snap = (t - .72) / .28; PetVisual.SetPose(-10 * (1 - snap) * facing, Math.Sin(snap * Math.PI) * 12, .94, 1.1); }
                break;
            }
            case "victory_jump":
            {
                double j = Math.Abs(Math.Sin(t * Math.PI * 2));
                PetVisual.SetPose(Math.Sin(t * Math.PI * 4) * 10, j * 26, 1 + j * .08, 1 + j * .1);
                break;
            }
            default:
                PetVisual.SetPose(0, 0);
                break;
        }
    }

    private static bool IsFlyerAppearance(PetAppearance look) =>
        look.Feet is "hover" or "rockets" || look.Vibe == "floaty"
        || look.Body is "ghost" or "phantom" or "cloud"
        || look.Back is "angel" or "bat" or "fairy" or "mecha" or "jetpack" or "dragon" or "butterfly" or "seraph"
            or "cyber_wings" or "phoenix" or "halo_wheel";

    /// <summary>Free roaming: picks spots anywhere on the active screen(s) and hops, walks or floats there.</summary>
    private void Wander(double dt, string vibe, bool zoom, IReadOnlyList<Rect> screens, bool multiScreen)
    {
        if (wanderPauseTicks > 0 && !zoom)
        {
            lastWanderUtc = default;
            wanderPauseTicks--;
            stepPhase = 0;
            activelyRoaming = false;
            if (Random.Shared.Next(vibe == "calm" ? 260 : 170) == 0) facing = -facing;
            return;
        }
        if (wanderTarget is not { } target)
        {
            wanderTarget = target = PetRoamEngine.PickWanderTarget(
                screens, multiScreen, Left, Top, Width, Height, PetHitArea.Width, PetHitArea.Height);
        }
        double dx = target.X - Left, dy = target.Y - Top, dist = Math.Sqrt(dx * dx + dy * dy);
        var look = CurrentAppearance;
        bool flyer = IsFlyerAppearance(look);
        var now = DateTime.UtcNow;
        double pace = lastWanderUtc == default ? 1 : Math.Clamp((now - lastWanderUtc).TotalSeconds / .033, .5, 3);
        lastWanderUtc = now;
        double speed = 1.6 * PetRoamEngine.SpeedMultiplier(vibe, model.PetRoamSpeed, zoom, flyer) * pace;
        if (dist <= speed)
        {
            Left = target.X; Top = target.Y;
            wanderTarget = null;
            stepPhase = 0;
            activelyRoaming = false;
            wanderPauseTicks = zoom ? 0 : Random.Shared.Next(45, 160);
            if (!zoom && Random.Shared.Next(100) < 35)
            {
                if (currentReminder is null && Random.Shared.Next(2) == 0)
                    TriggerCategoryInteraction(PetInteractionCategory.Idle);
                else
                {
                    string[] moves = vibe switch
                    {
                        "sleepy" => ["yawn", "sleepy_nod", "melt", "spin"],
                        "calm" => ["yawn", "dance", "spin", "levitate", "bow"],
                        "zoomies" => ["flip", "double_flip", "cartwheel", "boing", "zoom_dash", "victory_jump"],
                        _ => ["dance", "spin", "flip", "wiggle", "boing", "moonwalk", "ballet", "peekaboo", "sneeze", "hiccup"]
                    };
                    PlayAction(moves[Random.Shared.Next(moves.Length)]);
                }
            }
            return;
        }
        activelyRoaming = true;
        if (Math.Abs(dx) > .5) facing = dx > 0 ? 1 : -1;
        Left += dx / dist * speed;
        Top += dy / dist * speed;
        double stepRate = zoom || model.PetRoamSpeed is "fast" or "turbo" ? 14 : 10;
        stepPhase = (stepPhase + dt * stepRate) % (Math.PI * 2);
        if (!flyer && hopProgress == 0 && (Math.Abs(dy) > Math.Abs(dx) * .35 || Random.Shared.Next(90) == 0)) hopProgress = .02;
    }

    private void StepEdges(double dt, string vibe, bool zoom, IReadOnlyList<Rect> screens, bool multiScreen)
    {
        if (roamPauseTicks > 0 && !zoom)
        {
            roamPauseTicks--;
            stepPhase = 0;
            activelyRoaming = false;
            return;
        }
        bool flyer = IsFlyerAppearance(CurrentAppearance);
        double speed = 1.45 * PetRoamEngine.SpeedMultiplier(vibe, model.PetRoamSpeed, zoom, flyer);
        var step = PetRoamEngine.StepEdgePatrol(
            screens, multiScreen, Left, Top, edgeIndex, edgeDir, speed,
            Width, Height, PetHitArea.Width, PetHitArea.Height);
        Left = step.NextLeft;
        Top = step.NextTop;
        edgeIndex = step.NextEdge;
        edgeDir = step.NextDir;
        facing = step.Facing;
        activelyRoaming = true;
        stepPhase = (stepPhase + dt * (zoom || model.PetRoamSpeed is "fast" or "turbo" ? 13 : 9.5)) % (Math.PI * 2);
        if (step.TurnedCorner)
        {
            if (hopProgress == 0) hopProgress = .02;
            if (!zoom && Random.Shared.Next(4) == 0) roamPauseTicks = Random.Shared.Next(18, 45);
        }
    }

    private void StepBounce(double dt, string vibe, bool zoom, IReadOnlyList<Rect> screens, bool multiScreen)
    {
        bool flyer = IsFlyerAppearance(CurrentAppearance);
        double speed = 1.95 * PetRoamEngine.SpeedMultiplier(vibe, model.PetRoamSpeed, zoom, flyer);
        var step = PetRoamEngine.StepBounce(
            screens, multiScreen, Left, Top, bounceVx, bounceVy, speed,
            Width, Height, PetHitArea.Width, PetHitArea.Height);
        Left = step.NextLeft;
        Top = step.NextTop;
        bounceVx = step.NextVx;
        bounceVy = step.NextVy;
        if (Math.Abs(bounceVx) > .1) facing = bounceVx > 0 ? 1 : -1;
        activelyRoaming = true;
        stepPhase = (stepPhase + dt * (flyer ? 7 : 12)) % (Math.PI * 2);
        if (step.Bounced && hopProgress == 0) hopProgress = .02;
    }

    public void TriggerHop()
    {
        hopProgress = .02;
        excited = true;
        excitedUntilUtc = DateTime.UtcNow.AddSeconds(1.8);
        UpdateVisual();
    }

    public void SyncPositionAfterQuickChatMove(double deltaX, double deltaY)
    {
        _ = (deltaX, deltaY);
    }

    private void HideSpeech()
    {
        speechTimer.Stop();
        SpeechBubble.Visibility = Visibility.Collapsed;
    }

    /// <summary>Shows a personality line in the speech bubble (never over a reminder).</summary>
    public void ShowLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || currentReminder is not null) return;
        speechPeerId = null;
        speechIsLine = true;
        SpeechSender.Text = "";
        SpeechSender.Visibility = Visibility.Collapsed;
        SpeechText.Text = line;
        SpeechBubble.Visibility = Visibility.Visible;
        speechTimer.Stop();
        speechTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(2.4 + line.Length * .06, 3, 6));
        speechTimer.Start();
    }

    // ── Reminders ─────────────────────────────────────────────────────────

    public void ShowReminder(ReminderAlert alert)
    {
        reminderQueue.RemoveAll(a => a.Reminder.Id == alert.Reminder.Id);
        reminderQueue.Insert(0, alert);
        PresentReminder(alert);
    }

    private void PresentReminder(ReminderAlert alert)
    {
        currentReminder = alert;
        HideSpeech();
        var r = alert.Reminder;
        mind.Poke(PetPoke.Wake);
        mind.ReminderNag = alert.Nag;
        mind.ReminderUrgent = r.Priority == "urgent";
        ReminderTitleText.Text = string.IsNullOrWhiteSpace(r.Title) ? "Reminder" : r.Title;
        ReminderWhenText.Text = alert.Overdue ? "Missed · " + ReminderSchedule.DescribeTime(r) : ReminderSchedule.DescribeTime(r);
        ReminderLineText.Text = mind.ReminderLine(r.Title, alert.Nag, alert.Overdue, r.Priority);
        ReminderNoteText.Text = r.Note;
        ReminderNoteText.Visibility = r.Note.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        ReminderGlyph.Data = TryFindResource(ReminderIcons.Resource(r.Icon)) as Geometry;
        int others = reminderQueue.Count - 1;
        ReminderQueueBadge.Visibility = others > 0 ? Visibility.Visible : Visibility.Collapsed;
        ReminderQueueText.Text = "+" + others;
        if (r.Priority == "urgent" || alert.Nag >= 2) ReminderBubble.SetResourceReference(Border.BorderBrushProperty, "Danger");
        else ReminderBubble.SetResourceReference(Border.BorderBrushProperty, "Accent");
        ReminderBubble.Visibility = Visibility.Visible;
        gentleReminderTimer.Stop();
        if (r.Priority == "gentle") gentleReminderTimer.Start();
        hopProgress = .02;
        excited = true;
        excitedUntilUtc = DateTime.UtcNow.AddSeconds(2.2);
        ApplyMindNow();
    }

    /// <summary>Called when a reminder was handled anywhere (here, in the main window, or deleted).</summary>
    public void ResolveReminder(Reminder r, ReminderOutcome outcome)
    {
        bool wasCurrent = currentReminder?.Reminder.Id == r.Id;
        bool wasQueued = reminderQueue.RemoveAll(a => a.Reminder.Id == r.Id) > 0;
        if (!wasCurrent && !wasQueued && outcome != ReminderOutcome.Done) return;
        if (wasCurrent) CollapseReminder(keepQueue: true);
        string? line = outcome switch
        {
            ReminderOutcome.Done => mind.DoneLine(r.Streak),
            ReminderOutcome.Snoozed when wasCurrent || wasQueued => mind.SnoozeLine(r.SnoozeUntil is { } until ? Math.Max(1, (int)Math.Round((until - DateTime.Now).TotalMinutes)) : 10),
            _ => null
        };
        if (outcome == ReminderOutcome.Done) { hopProgress = .02; excited = true; excitedUntilUtc = DateTime.UtcNow.AddSeconds(3); }
        if (reminderQueue.Count > 0) PresentReminder(reminderQueue[0]);
        else
        {
            mind.ReminderNag = -1;
            if (line is not null) mind.Say(line, force: true);
            ApplyMindNow();
        }
    }

    private void CollapseReminder(bool keepQueue = false)
    {
        gentleReminderTimer.Stop();
        ReminderBubble.Visibility = Visibility.Collapsed;
        ReminderShake.X = 0;
        if (!keepQueue && currentReminder is { } c) reminderQueue.RemoveAll(a => a.Reminder.Id == c.Reminder.Id);
        currentReminder = null;
        if (!keepQueue)
        {
            if (reminderQueue.Count > 0) { PresentReminder(reminderQueue[0]); return; }
            mind.ReminderNag = -1;
            ApplyMindNow();
        }
    }

    private void ReminderDone_Click(object sender, RoutedEventArgs e)
    {
        if (currentReminder is not { } alert) return;
        if (alert.Test || !model.CompleteReminder(alert.Reminder.Id))
            ResolveReminder(alert.Reminder, ReminderOutcome.Done);
    }

    private void ReminderSnooze_Click(object sender, RoutedEventArgs e) => SnoozeCurrent(10);

    private void ReminderSnoozeFor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag } && int.TryParse(tag, out int minutes)) SnoozeCurrent(minutes);
    }

    private void SnoozeCurrent(int minutes)
    {
        if (currentReminder is not { } alert) return;
        if (alert.Test)
        {
            var copy = alert.Reminder.Clone();
            copy.SnoozeUntil = DateTime.Now.AddMinutes(minutes);
            ResolveReminder(copy, ReminderOutcome.Snoozed);
        }
        else model.SnoozeReminder(alert.Reminder.Id, minutes);
    }

    private void ReminderSkip_Click(object sender, RoutedEventArgs e)
    {
        if (currentReminder is not { } alert) return;
        if (alert.Test) ResolveReminder(alert.Reminder, ReminderOutcome.Skipped);
        else model.SkipReminder(alert.Reminder.Id);
    }

    private void ReminderMore_Click(object sender, RoutedEventArgs e)
    {
        ReminderMoreMenu.PlacementTarget = ReminderMoreButton;
        ReminderMoreMenu.IsOpen = true;
    }

    private void ReminderOpen_Click(object sender, RoutedEventArgs e) => (openReminders ?? (_ => openMainWindow()))(currentReminder?.Reminder.Id);
    private void ReminderDismiss_Click(object sender, RoutedEventArgs e) => CollapseReminder();

    // ── Personality ──────────────────────────────────────────────────────

    private void ApplyMindNow() => ApplyMind(mind.Tick(0, DateTime.Now, hovered, model.Settings.Status == "dnd"));

    private void ApplyMind(PetMindOutput o)
    {
        currentMood = o.Mood;
        mindAsleep = o.Asleep;
        followCursor = o.FollowCursor;
        faceCursor = o.FaceCursor;
        if (o.Zoomies && DateTime.UtcNow > zoomiesUntilUtc) zoomiesUntilUtc = DateTime.UtcNow.AddSeconds(5);
        if (o.AngryHop && hopProgress == 0 && !dragging) hopProgress = .02;
        if (o.Line is { } line) ShowLine(line);
        if (currentReminder is not null && currentMood is PetMood.Angry or PetMood.Fainted)
            ReminderBubble.SetResourceReference(Border.BorderBrushProperty, "Danger");
        UpdateVisual();
    }

    private void SyncContextMenu()
    {
        RoamMenuItem.IsChecked = model.FloatingLanRoam;
        WanderMenuItem.IsChecked = model.PetFreeRoam;
        string style = model.PetRoamStyle;
        RoamStyleFloorItem.IsChecked = style == "floor";
        RoamStyleAnywhereItem.IsChecked = style == "anywhere";
        RoamStyleEdgesItem.IsChecked = style == "edges";
        RoamStyleBounceItem.IsChecked = style == "bounce";
        string pace = model.PetRoamSpeed;
        RoamSpeedChillItem.IsChecked = pace == "chill";
        RoamSpeedNormalItem.IsChecked = pace == "normal";
        RoamSpeedFastItem.IsChecked = pace == "fast";
        RoamSpeedTurboItem.IsChecked = pace == "turbo";
        DodgeMenuItem.IsChecked = model.PetCursorMode == "dodge";
        OrbitMenuItem.IsChecked = model.PetCursorMode == "orbit";
        MultiScreenMenuItem.IsChecked = model.PetMultiScreenRoam;
        BuildFeedMenu();
        MoodMenuItem.Header = MoodLabel(currentMood, mindAsleep);
        SleepMenuItem.Header = mindAsleep ? "Wake up" : "Tuck in";
    }

    internal static string MoodLabel(string mood, bool asleep) => asleep ? "Sleeping" : mood switch
    {
        PetMood.Happy => "Feeling happy",
        PetMood.Love => "Feeling loved",
        PetMood.Angry => "Feeling angry",
        PetMood.Sad => "Feeling lonely",
        PetMood.Bored => "Bored",
        PetMood.Alert => "On reminder duty",
        PetMood.Shy => "Feeling shy",
        PetMood.Dizzy => "Dizzy",
        PetMood.Hungry => "Hungry",
        PetMood.Fainted => "Fainted",
        PetMood.Celebrate => "Celebrating",
        PetMood.Drowsy => "Drowsy",
        PetMood.Sleeping => "Sleeping",
        PetMood.Curious => "Curious",
        PetMood.Smug => "Feeling smug",
        PetMood.Crying => "Crying",
        PetMood.Laughing => "Laughing",
        PetMood.Surprised => "Surprised",
        PetMood.Eating => "Eating",
        PetMood.Yawning => "Yawning",
        PetMood.Nervous => "Nervous",
        PetMood.Fired => "Fired up",
        PetMood.Hurt => "Ouch",
        _ => "Feeling fine"
    };

    private void MaybeTriggerIdleInteraction()
    {
        if (!IsVisible || currentReminder is not null || mindAsleep || Fainted || dragging || isQuickChatOpen() || actionName.Length > 0)
            return;
        var now = DateTime.UtcNow;
        if (now < nextIdleInteractionUtc) return;
        nextIdleInteractionUtc = now.AddSeconds(Random.Shared.Next(45, 90));
        if (IsSleepy()) return;
        TriggerCategoryInteraction(Random.Shared.Next(3) == 0 ? PetInteractionCategory.Trick : PetInteractionCategory.Idle);
    }

    private void PetPet_Click(object sender, RoutedEventArgs e)
    {
        mind.Poke(PetPoke.Pet);
        hopProgress = .02;
        ApplyMindNow();
        TriggerCategoryInteraction(PetInteractionCategory.Pet);
    }
    private void BuildFeedMenu()
    {
        FeedMenuItem.Items.Clear();
        var progress = model.Arena.Progress;
        foreach (var food in CydLan.Core.PetGame.Foods)
        {
            int count = CydLan.Core.PetGame.FoodCount(progress, food.Id);
            if (count <= 0) continue;
            var item = new System.Windows.Controls.MenuItem { Header = $"{food.Name} ×{count}", Tag = food.Id };
            item.Click += (_, _) => FeedFood(food.Id);
            FeedMenuItem.Items.Add(item);
        }
        if (FeedMenuItem.Items.Count == 0) FeedMenuItem.Items.Add(new System.Windows.Controls.MenuItem { Header = "No food", IsEnabled = false });
        FeedMenuItem.Items.Add(new System.Windows.Controls.Separator());
        var shop = new System.Windows.Controls.MenuItem { Header = "Shop" };
        shop.Click += (_, _) => openArena?.Invoke();
        FeedMenuItem.Items.Add(shop);
    }

    private void FeedFood(string food)
    {
        var result = model.Arena.Feed(food);
        if (result == CydLan.Core.PetGame.FeedResult.TooFull) { ShowLine("I'm stuffed!"); return; }
        if (result != CydLan.Core.PetGame.FeedResult.Fed) return;
        mind.Poke(PetPoke.Feed);
        ApplyMindNow();
    }

    private void PetAction_Click(object sender, RoutedEventArgs e) { if (sender is FrameworkElement { Tag: string action }) PlayAction(action); }
    private void Arena_Click(object sender, RoutedEventArgs e) => openArena?.Invoke();
    private void Wander_Click(object sender, RoutedEventArgs e) => model.UpdateFloatingState(freeRoam: !model.PetFreeRoam);
    private void RoamStyle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string style })
            model.UpdateFloatingState(roamStyle: style);
    }
    private void RoamSpeed_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string speed })
            model.UpdateFloatingState(roamSpeed: speed);
    }
    private void Dodge_Click(object sender, RoutedEventArgs e) =>
        model.UpdateFloatingState(cursorMode: model.PetCursorMode == "dodge" ? "auto" : "dodge");
    private void Orbit_Click(object sender, RoutedEventArgs e) =>
        model.UpdateFloatingState(cursorMode: model.PetCursorMode == "orbit" ? "auto" : "orbit");
    private void MultiScreen_Click(object sender, RoutedEventArgs e) =>
        model.UpdateFloatingState(multiScreenRoam: !model.PetMultiScreenRoam);
    private void PetPlay_Click(object sender, RoutedEventArgs e)
    {
        mind.Poke(PetPoke.Play);
        zoomiesUntilUtc = DateTime.UtcNow.AddSeconds(5.5);
        hopProgress = .02;
        ApplyMindNow();
        TriggerCategoryInteraction(PetInteractionCategory.Play);
    }
    private void PetInteract_Click(object sender, RoutedEventArgs e) => TriggerSurpriseInteraction();
    private void PetSleep_Click(object sender, RoutedEventArgs e)
    {
        mind.Poke(mindAsleep ? PetPoke.Wake : PetPoke.Tuck);
        ApplyMindNow();
    }
    private void Reminders_Click(object sender, RoutedEventArgs e) => (openReminders ?? (_ => openMainWindow()))(null);

    // ── Placement & animation ────────────────────────────────────────────

    private void RestoreOrPlaceDefault()
    {
        MoveToSavedSpot();
        UpdateVisual();
        UpdateTimerState();
    }

    private void MoveToSavedSpot()
    {
        var work = CurrentWorkAreaDip();
        var (savedLeft, savedTop) = model.GetPetScreenPosition(petSlot);
        double targetLeft = savedLeft is { } l && double.IsFinite(l)
            ? l - (Width - SavedWidth) * .5
            : work.Right - Width + 38 - petSlot * 145;
        double targetTop = savedTop is { } t && double.IsFinite(t)
            ? t - (Height - SavedHeight)
            : work.Bottom - Height - 10;
        MoveClamped(targetLeft, targetTop);
    }

    private void SavePosition() => model.UpdatePetScreenPosition(petSlot, Left + (Width - SavedWidth) * .5, Top + (Height - SavedHeight));

    private void UpdateTimerState()
    {
        if (IsVisible)
        {
            if (!mindTimer.IsEnabled) mindTimer.Start();
        }
        else mindTimer.Stop();

        if (IsVisible && SystemParameters.ClientAreaAnimation)
        {
            if (!animTimer.IsEnabled) animTimer.Start();
        }
        else
        {
            animTimer.Stop();
            UpdateVisual();
        }
    }

    private bool Fainted => currentMood == PetMood.Fainted;
    private bool Zoomies => DateTime.UtcNow < zoomiesUntilUtc;

    private bool IsCursorDodgeActive =>
        model.PetCursorMode == "dodge"
        && !dragging && !Fainted && !mindAsleep
        && !isQuickChatOpen() && !PetContextMenu.IsOpen
        && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

    private bool PerformCursorDodge(double dt)
    {
        if (!IsCursorDodgeActive) return false;
        var look = CurrentAppearance;
        bool flyer = IsFlyerAppearance(look);
        var screens = AllowedScreensDip(model.PetMultiScreenRoam);
        double speedMult = PetRoamEngine.SpeedMultiplier(look.Vibe, model.PetRoamSpeed, Zoomies, flyer);
        bool allowVertical = model.PetRoamStyle != "floor" || model.PetFreeRoam || flyer;
        var result = PetRoamEngine.TryComputeDodge(
            PetScreenRectDip(), CursorDip(), screens, model.PetMultiScreenRoam,
            Left, Top, Width, Height, PetHitArea.Width, PetHitArea.Height, speedMult, allowVertical);
        if (!result.Dodged) return false;

        hovered = false;
        lastPetPoint = null;
        Left = result.NextLeft;
        Top = result.NextTop;
        facing = result.Facing;
        activelyRoaming = true;
        wanderTarget = null;
        stepPhase = (stepPhase + dt * 18.0) % (Math.PI * 2);
        if (result.Leaped || hopProgress == 0) hopProgress = .02;
        if ((DateTime.UtcNow - lastDodgeLineUtc).TotalSeconds >= 7.0 && currentReminder is null && Random.Shared.Next(result.Leaped ? 2 : 12) == 0)
        {
            lastDodgeLineUtc = DateTime.UtcNow;
            TriggerCategoryInteraction(PetInteractionCategory.Dodge);
        }
        return true;
    }

    private void StepAnimation()
    {
        const double dt = .033;
        breathPhase = (breathPhase + dt * 2.3) % (Math.PI * 20);
        TickAction();

        if (excited && DateTime.UtcNow >= excitedUntilUtc)
            excited = false;

        if (hopProgress > 0)
        {
            hopProgress += dt * (currentMood == PetMood.Angry ? 2.8 : 2.1);
            if (hopProgress >= 1.0) hopProgress = 0;
        }

        // Natural blinking every ~2.5 - 5 seconds.
        blinkElapsed += dt;
        if (blinkProgress == 0 && blinkElapsed >= nextBlinkDelay)
        {
            blinkElapsed = 0;
            blinkingDown = true;
            blinkProgress = .25;
            nextBlinkDelay = 2.6 + (Random.Shared.NextDouble() * 2.4);
        }
        else if (blinkProgress > 0)
        {
            blinkProgress += (blinkingDown ? 1 : -1) * dt * 11.0;
            if (blinkProgress >= 1.0) { blinkProgress = 1.0; blinkingDown = false; }
            else if (blinkProgress <= 0) blinkProgress = 0;
        }

        // Shake an ignored or urgent reminder bubble in short bursts.
        shakeClock += dt;
        if (currentReminder is { } alert && ReminderBubble.IsVisible && (alert.Nag >= 2 || alert.Reminder.Priority == "urgent" || currentMood == PetMood.Angry))
            ReminderShake.X = (shakeClock % 2.2) < .45 ? Math.Sin(shakeClock * 60) * 2.6 : 0;
        else if (ReminderShake.X != 0) ReminderShake.X = 0;

        if (PerformCursorDodge(dt))
        {
            UpdateVisual();
            return;
        }

        string vibe = CurrentAppearance.Vibe;
        bool busy = dragging || hovered || isQuickChatOpen() || Fainted || mindAsleep || IsSleepy() || actionName.Length > 0;
        bool zoom = Zoomies;
        string roamStyle = model.PetFreeRoam ? "anywhere" : model.PetRoamStyle;
        bool roamEnabled = model.FloatingLanRoam || model.PetFreeRoam;
        bool multiScreen = model.PetMultiScreenRoam;
        var screens = AllowedScreensDip(multiScreen);
        bool chaseCursor = model.PetCursorMode == "chase" || (model.PetCursorMode == "auto" && followCursor);
        bool orbitCursor = model.PetCursorMode == "orbit" && !busy && !Zoomies && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        bool lookAtCursor = orbitCursor || model.PetCursorMode == "chase" || (model.PetCursorMode == "auto" && (faceCursor || followCursor));

        Point? cursor = orbitCursor || chaseCursor || lookAtCursor ? CursorDip() : null;
        double centerX = Left + Width * .5;
        double centerY = Top + Height * .5;
        if (orbitCursor && cursor is { } oc)
        {
            bool flyer = IsFlyerAppearance(CurrentAppearance);
            double mult = PetRoamEngine.SpeedMultiplier(vibe, model.PetRoamSpeed, zoom, flyer);
            bool allowVertical = roamStyle != "floor" || model.PetFreeRoam || flyer;
            orbitPhase = (orbitPhase + dt * 1.9 * mult) % (Math.PI * 2);
            var orb = PetRoamEngine.StepCursorOrbit(
                oc, screens, multiScreen, Left, Top, orbitPhase, 118,
                Width, Height, PetHitArea.Width, PetHitArea.Height, mult, allowVertical);
            Left = orb.NextLeft; Top = orb.NextTop;
            facing = orb.Facing;
            activelyRoaming = true;
            stepPhase = (stepPhase + dt * 11) % (Math.PI * 2);
            UpdateVisual();
            return;
        }
        bool explicitChaseNow = model.PetCursorMode == "chase" && !busy && !Zoomies && cursor is { } cx0
            && Math.Sqrt(Math.Pow(cx0.X - centerX, 2) + Math.Pow(cx0.Y - centerY, 2)) > 110;
        if (explicitChaseNow && cursor is { } cx)
        {
            double dx = cx.X - centerX, dy = roamStyle == "floor" ? 0 : cx.Y - centerY;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist > 1)
            {
                bool flyer = IsFlyerAppearance(CurrentAppearance);
                double step = Math.Clamp(1.8 * PetRoamEngine.SpeedMultiplier(vibe, model.PetRoamSpeed, zoom, flyer), 1.2, 6.0);
                double nextLeft = Left + dx / dist * step;
                double nextTop = roamStyle == "floor" ? Top : Top + dy / dist * step;
                var clamped = PetRoamEngine.ClampPosition(screens, multiScreen, nextLeft, nextTop, Width, Height, PetHitArea.Width, PetHitArea.Height);
                Left = clamped.Left; Top = clamped.Top;
                facing = dx >= 0 ? 1 : -1;
                activelyRoaming = true;
                stepPhase = (stepPhase + dt * 11) % (Math.PI * 2);
                UpdateVisual();
                return;
            }
        }

        if (roamEnabled && !busy && roamStyle == "anywhere")
        {
            Wander(dt, vibe, zoom, screens, multiScreen);
            UpdateVisual();
            return;
        }
        if (roamEnabled && !busy && roamStyle == "edges")
        {
            StepEdges(dt, vibe, zoom, screens, multiScreen);
            UpdateVisual();
            return;
        }
        if (roamEnabled && !busy && roamStyle == "bounce")
        {
            StepBounce(dt, vibe, zoom, screens, multiScreen);
            UpdateVisual();
            return;
        }

        bool chasingNow = chaseCursor && !zoom && cursor is { } c0 && Math.Abs(c0.X - centerX) > 150;
        bool walking = !busy && (roamEnabled || zoom || chasingNow);
        if (walking)
        {
            int curScreenIdx = multiScreen ? PetRoamEngine.FindScreenIndex(screens, Left + Width * .5, Top + Height * .5) : 0;
            var bounds = PetRoamEngine.MovementBoundsForScreen(screens[curScreenIdx], Width, Height, PetHitArea.Width, PetHitArea.Height);
            double minLeft = bounds.Left, maxLeft = bounds.Right;
            bool flyer = IsFlyerAppearance(CurrentAppearance);
            double mult = PetRoamEngine.SpeedMultiplier(vibe, model.PetRoamSpeed, zoom, flyer);

            if (chasingNow && cursor is { } c)
            {
                facing = c.X > centerX ? 1 : -1;
                roamPauseTicks = 0;
                double chaseStep = Math.Clamp(1.6 * mult, 1.1, 4.5);
                double nextLeft = Left + facing * chaseStep;
                if (multiScreen && screens.Count > 1 && ((facing < 0 && nextLeft < minLeft) || (facing > 0 && nextLeft > maxLeft))
                    && PetRoamEngine.FindAdjacentScreen(screens, curScreenIdx, (int)facing) is int adj)
                {
                    var ab = PetRoamEngine.MovementBoundsForScreen(screens[adj], Width, Height, PetHitArea.Width, PetHitArea.Height);
                    Left = facing > 0 ? Math.Max(ab.Left, nextLeft) : Math.Min(ab.Right, nextLeft);
                    Top = Math.Clamp(c.Y - Height * .5, ab.Top, ab.Bottom);
                }
                else
                {
                    Left = Math.Clamp(nextLeft, minLeft, Math.Max(minLeft, maxLeft));
                }
                activelyRoaming = true;
                stepPhase = (stepPhase + dt * 10) % (Math.PI * 2);
            }
            else if (roamPauseTicks > 0 && !zoom)
            {
                roamPauseTicks--;
                stepPhase = 0;
                activelyRoaming = false;
            }
            else
            {
                double walkSpeed = 1.2 * mult;
                double stepRate = zoom || model.PetRoamSpeed is "fast" or "turbo" ? 14.0 : vibe == "zoomies" ? 12.0 : 9.5;
                double nextLeft = Left + facing * walkSpeed;
                if (nextLeft <= minLeft)
                {
                    if (multiScreen && PetRoamEngine.FindAdjacentScreen(screens, curScreenIdx, -1) is int adj)
                    {
                        var ab = PetRoamEngine.MovementBoundsForScreen(screens[adj], Width, Height, PetHitArea.Width, PetHitArea.Height);
                        nextLeft = Math.Min(ab.Right, nextLeft);
                        Top = ab.Bottom;
                    }
                    else
                    {
                        nextLeft = minLeft;
                        facing = 1;
                        roamPauseTicks = zoom ? 0 : vibe == "zoomies" ? 20 : 45;
                    }
                }
                else if (nextLeft >= maxLeft)
                {
                    if (multiScreen && PetRoamEngine.FindAdjacentScreen(screens, curScreenIdx, +1) is int adj)
                    {
                        var ab = PetRoamEngine.MovementBoundsForScreen(screens[adj], Width, Height, PetHitArea.Width, PetHitArea.Height);
                        nextLeft = Math.Max(ab.Left, nextLeft);
                        Top = ab.Bottom;
                    }
                    else
                    {
                        nextLeft = maxLeft;
                        facing = -1;
                        roamPauseTicks = zoom ? 0 : vibe == "zoomies" ? 20 : 45;
                    }
                }
                else if (!zoom && Random.Shared.Next(vibe == "zoomies" ? 360 : 260) == 0)
                {
                    roamPauseTicks = Random.Shared.Next(35, 90);
                    if (Random.Shared.Next(2) == 0) facing = -facing;
                }
                else if ((zoom || vibe == "zoomies") && hopProgress == 0 && Random.Shared.Next(zoom ? 45 : 150) == 0)
                {
                    hopProgress = .02;
                }
                Left = nextLeft;
                activelyRoaming = roamPauseTicks == 0;
                stepPhase = (stepPhase + dt * stepRate) % (Math.PI * 2);
            }
        }
        else
        {
            stepPhase = 0;
            activelyRoaming = false;
            bool idleFree = hopProgress == 0 && !busy;
            if (lookAtCursor && cursor is { } c && !dragging && !Fainted && Math.Abs(c.X - centerX) > 30)
                facing = c.X > centerX ? 1 : -1;
            else if (idleFree)
            {
                // Idle life while perched: glance around and give the occasional hop.
                if (Random.Shared.Next(vibe == "calm" ? 260 : 170) == 0)
                    facing = -facing;
                else if (Random.Shared.Next(vibe == "zoomies" ? 220 : vibe == "calm" ? 600 : 360) == 0)
                    hopProgress = .02;
            }
        }

        UpdateVisual();
    }

    private bool IsSleepy()
    {
        if (mindAsleep) return true;
        // An active personality mood (angry, alert, love…) keeps the companion awake.
        if (currentMood is not (PetMood.Neutral or PetMood.Sleeping or PetMood.Drowsy or PetMood.Bored or PetMood.Happy or PetMood.Smug)) return false;
        bool online = model.OnlineCount > 0;
        bool sleepyVibe = CurrentAppearance.Vibe == "sleepy" && !hovered && !excited && !model.IsMediaPlaying;
        return sleepyVibe || model.Settings.Status == "dnd" || (!online && !hovered && !excited && !model.IsMediaPlaying);
    }

    private void UpdateVisual()
    {
        bool online = model.OnlineCount > 0;
        string? acting = ActionMood;
        bool sleepy = acting is null && IsSleepy();
        PetVisual.SetMood(acting ?? (sleepy ? PetMood.Neutral : currentMood));
        PetVisual.SetHeldFood(actionName == "eat" ? actionFood : "");
        ApplyActionPose();
        PetVisual.SetMotionState(
            breathPhase,
            blinkProgress,
            hopProgress,
            stepPhase,
            facing,
            hovered,
            excited,
            sleepy,
            online,
            activelyRoaming && !dragging && !hovered && !isQuickChatOpen() && !sleepy && !Fainted && actionName.Length == 0,
            model.Settings.Status,
            model.IsMediaPlaying || actionName == "dance");
    }

    // ── Mouse ────────────────────────────────────────────────────────────

    private void Pet_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle)
        {
            TriggerSurpriseInteraction();
            e.Handled = true;
        }
    }

    private void Pet_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        dragStartCursor = Forms.Cursor.Position;
        dragStartWindow = new Point(Left, Top);
        dragging = PetHitArea.CaptureMouse();
        movedPastThreshold = false;
        lastDragX = dragStartWindow.X;
        lastDragVx = 0;
        dragReversals = 0;
        e.Handled = true;
    }

    private void Pet_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!dragging)
        {
            if (PerformCursorDodge(.033)) { UpdateVisual(); return; }
            TrackPetting(e.GetPosition(PetHitArea));
            return;
        }
        var now = Forms.Cursor.Position;
        var dpi = VisualTreeHelper.GetDpi(this);
        double dx = (now.X - dragStartCursor.X) / dpi.DpiScaleX;
        double dy = (now.Y - dragStartCursor.Y) / dpi.DpiScaleY;
        if (!movedPastThreshold && (Math.Abs(dx) > 5 || Math.Abs(dy) > 5))
        {
            movedPastThreshold = true;
            mind.Poke(PetPoke.DragStart);
            ApplyMindNow();
        }
        if (!movedPastThreshold) return;

        if (Math.Abs(dx) > 1.5) facing = dx > 0 ? 1 : -1;
        MoveClamped(dragStartWindow.X + dx, dragStartWindow.Y + dy);
        TrackShake(Left);
    }

    private void TrackPetting(Point p)
    {
        var nowUtc = DateTime.UtcNow;
        if ((nowUtc - petWindowStartUtc).TotalSeconds > 1.6) { petWindowStartUtc = nowUtc; petDistance = 0; }
        if (lastPetPoint is { } last) petDistance += (p - last).Length;
        lastPetPoint = p;
        if (petDistance > 240 && (nowUtc - lastPetPokeUtc).TotalSeconds > 2.5)
        {
            lastPetPokeUtc = nowUtc;
            petDistance = 0;
            mind.Poke(PetPoke.Pet);
            ApplyMindNow();
            TriggerCategoryInteraction(PetInteractionCategory.Pet);
        }
    }

    private void TrackShake(double x)
    {
        var nowUtc = DateTime.UtcNow;
        double vx = x - lastDragX;
        lastDragX = x;
        if (Math.Abs(vx) < 5) return;
        if (lastDragVx != 0 && Math.Sign(vx) != Math.Sign(lastDragVx))
        {
            if ((nowUtc - reversalWindowStartUtc).TotalSeconds > 1.4) { reversalWindowStartUtc = nowUtc; dragReversals = 0; }
            dragReversals++;
            if (dragReversals >= 5)
            {
                dragReversals = 0;
                mind.Poke(PetPoke.Shake);
                ApplyMindNow();
                TriggerCategoryInteraction(PetInteractionCategory.Shake);
            }
        }
        lastDragVx = vx;
    }

    private void Pet_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!dragging) return;
        PetHitArea.ReleaseMouseCapture();
        dragging = false;
        if (movedPastThreshold)
        {
            SavePosition();
            mind.Poke(PetPoke.Drop);
            if (Random.Shared.Next(2) == 0) TriggerCategoryInteraction(PetInteractionCategory.Drop);
        }
        else
        {
            hopProgress = .02;
            mind.Poke(PetPoke.Click);
            ApplyMindNow();
            toggleQuickChat();
        }
        e.Handled = true;
    }

    private void Pet_LostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e) => dragging = false;

    private void Pet_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (PerformCursorDodge(.033))
        {
            UpdateVisual();
            return;
        }
        hovered = true;
        lastPetPoint = null;
        mind.Poke(PetPoke.Hover);
        ApplyMindNow();
    }

    private void Pet_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) { hovered = false; lastPetPoint = null; UpdateVisual(); }

    private void SpeechBubble_Click(object sender, MouseButtonEventArgs e)
    {
        HideSpeech();
        if (speechIsLine) { e.Handled = true; return; }
        if (!string.IsNullOrEmpty(speechPeerId) && model.Peers.FirstOrDefault(p => p.Id == speechPeerId) is { } peer)
            model.SelectedPeer = peer;
        if (!isQuickChatOpen()) toggleQuickChat();
        e.Handled = true;
    }

    private void QuickChat_Click(object sender, RoutedEventArgs e)
    {
        // Wait for the context menu popup to finish closing and restoring focus before activating QuickChat.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!isQuickChatOpen()) toggleQuickChat();
        });
    }

    private void Roam_Click(object sender, RoutedEventArgs e) =>
        model.UpdateFloatingState(roam: !model.FloatingLanRoam);

    private void Customize_Click(object sender, RoutedEventArgs e) => (customizePet ?? openMainWindow)();
    private void OpenApp_Click(object sender, RoutedEventArgs e) => openMainWindow();
    private void HidePet_Click(object sender, RoutedEventArgs e) => model.SetPetOnScreen(petSlot, false);

    private void MoveClamped(double targetLeft, double targetTop)
    {
        var work = WorkAreaDipForPoint(targetLeft + Width * .5, targetTop + Height * .5);
        double petSideMargin = (Width - PetHitArea.Width) * .5;
        double minLeft = work.Left - petSideMargin + 6;
        double maxLeft = work.Right - Width + petSideMargin - 6;
        double minTop = work.Top - (Height - PetHitArea.Height) + 6;
        double maxTop = work.Bottom - Height - 6;
        Left = Math.Clamp(targetLeft, minLeft, Math.Max(minLeft, maxLeft));
        Top = Math.Clamp(targetTop, minTop, Math.Max(minTop, maxTop));
    }

    private Point CursorDip()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var p = Forms.Cursor.Position;
        return new Point(p.X / dpi.DpiScaleX, p.Y / dpi.DpiScaleY);
    }

    private Rect WorkAreaDipForCurrentWindow() =>
        WorkAreaDipForPoint((double.IsFinite(Left) ? Left : 0) + Width * .5, (double.IsFinite(Top) ? Top : 0) + Height * .5);

    private List<Rect> AllowedScreensDip(bool multiScreen)
    {
        if (!multiScreen || Forms.Screen.AllScreens.Length <= 1)
            return [WorkAreaDipForCurrentWindow()];
        var dpi = VisualTreeHelper.GetDpi(this);
        var list = new List<Rect>(Forms.Screen.AllScreens.Length);
        foreach (var screen in Forms.Screen.AllScreens)
        {
            var area = screen.WorkingArea;
            list.Add(new Rect(area.Left / dpi.DpiScaleX, area.Top / dpi.DpiScaleY, area.Width / dpi.DpiScaleX, area.Height / dpi.DpiScaleY));
        }
        return list;
    }

    private Rect WorkAreaDipForPoint(double dipX, double dipY)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var px = new System.Drawing.Point((int)Math.Round(dipX * dpi.DpiScaleX), (int)Math.Round(dipY * dpi.DpiScaleY));
        var area = Forms.Screen.FromPoint(px).WorkingArea;
        return new Rect(area.Left / dpi.DpiScaleX, area.Top / dpi.DpiScaleY, area.Width / dpi.DpiScaleX, area.Height / dpi.DpiScaleY);
    }

    private Rect CurrentWorkAreaDip()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var area = (Forms.Screen.PrimaryScreen ?? Forms.Screen.FromPoint(Forms.Cursor.Position)).WorkingArea;
        return new Rect(area.Left / dpi.DpiScaleX, area.Top / dpi.DpiScaleY, area.Width / dpi.DpiScaleX, area.Height / dpi.DpiScaleY);
    }
}
