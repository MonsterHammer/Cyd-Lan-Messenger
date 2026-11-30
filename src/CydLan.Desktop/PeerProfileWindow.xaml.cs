using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CydLan.Core;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace CydLan.Desktop;

/// <summary>Expanded profile modal displaying avatar, bio, CydLan 3-pet squad, World/Tournament progress, read-only theme preview, and LAN info.</summary>
public partial class PeerProfileWindow : Window
{
    private static readonly string[] RoleLabels = ["Front", "Mid", "Back"];

    private readonly Peer peer;
    private readonly PetAppearance?[] slotAppearances = new PetAppearance?[PetCards.SquadSize];
    private readonly FloatingPetVisual[] petVisuals;
    private readonly double[] slotHops = new double[PetCards.SquadSize];
    private readonly DateTime[] slotExcitedUntil = new DateTime[PetCards.SquadSize];
    private readonly DispatcherTimer animTimer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    private int hoveredSlot = -1;
    private double breath, blink, blinkElapsed, nextBlink = 2.6;
    private bool blinkDown;

    public PeerProfileWindow(Peer peer, MainViewModel model)
    {
        _ = model;
        InitializeComponent();
        this.peer = peer;
        petVisuals = [PeerPetVisual, PetSlot1Visual, PetSlot2Visual];
        PopupHost.EnableDrag(this, TitleBar);
        SourceInitialized += (_, _) => PopupHost.RoundCorners(this);

        AvatarInitialsText.Text = peer.Initials;
        AvatarPhoto.Source = peer.AvatarPath.Length > 0 ? Images.Load(peer.AvatarPath, 256) : null;

        DisplayNameText.Text = peer.Name;
        FullNameText.Text = peer.FullName;
        FullNameText.Visibility = peer.HasFullName ? Visibility.Visible : Visibility.Collapsed;

        PresenceText.Text = peer.Presence;
        PresenceDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, peer.Online ? peer.Presence switch
        {
            "Away" or "Busy" => "Away",
            "Do not disturb" => "Danger",
            _ => "Online"
        } : "Faint");

        if (peer.HasAbout)
        {
            BioSection.Visibility = Visibility.Visible;
            BioText.Text = peer.About;
        }
        else
        {
            BioSection.Visibility = Visibility.Collapsed;
        }

        bool isCydLan = LanService.IsCydLanVersion(peer.Version);
        PeerShowcase? showcase = isCydLan && PeerShowcaseCodec.TryDecode(peer.ShowcaseCode, out var decoded) ? decoded : null;
        PetAppearance? legacyCompanion = isCydLan ? PetAppearance.FromWireCode(peer.PetCode) : null;

        if (showcase is not null)
        {
            PopulateFullShowcase(showcase, legacyCompanion);
        }
        else if (legacyCompanion is not null)
        {
            PopulateSingleLegacyCompanion(legacyCompanion);
        }
        else
        {
            LevelBadge.Visibility = Visibility.Collapsed;
            CompanionSection.Visibility = Visibility.Collapsed;
            ProgressSection.Visibility = Visibility.Collapsed;
            ThemeSection.Visibility = Visibility.Collapsed;
        }

        AddressText.Text = peer.Address;
        AddressGroup.Visibility = string.IsNullOrWhiteSpace(peer.Address) ? Visibility.Collapsed : Visibility.Visible;
        ClientText.Text = peer.Version;
        ClientGroup.Visibility = string.IsNullOrWhiteSpace(peer.Version) ? Visibility.Collapsed : Visibility.Visible;

        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        Closed += (_, _) =>
        {
            animTimer.Stop();
            AvatarPhoto.Source = null;
        };
    }

    private void PopulateFullShowcase(PeerShowcase showcase, PetAppearance? slot0Fallback)
    {
        LevelBadge.Visibility = Visibility.Visible;
        LevelText.Text = $"Lv {showcase.Level}";

        CompanionSection.Visibility = Visibility.Visible;
        ProgressSection.Visibility = Visibility.Visible;
        ThemeSection.Visibility = Visibility.Visible;

        Grid.SetColumnSpan(PetCard0, 1);
        PetCard1.Visibility = Visibility.Visible;
        PetCard2.Visibility = Visibility.Visible;
        PetSlot0RoleText.Text = RoleLabels[0];
        PetSlot0ElementBadge.Visibility = Visibility.Visible;
        PetSlot0NameText.Visibility = Visibility.Visible;

        Border[] elementBadges = [PetSlot0ElementBadge, PetSlot1ElementBadge, PetSlot2ElementBadge];
        TextBlock[] elementTexts = [PetSlot0ElementText, PetSlot1ElementText, PetSlot2ElementText];
        TextBlock[] nameTexts = [PetSlot0NameText, PetSlot1NameText, PetSlot2NameText];

        for (int i = 0; i < PetCards.SquadSize; i++)
        {
            var entry = i < showcase.Pets.Count ? showcase.Pets[i] : new PeerPetShowcase(PetGame.DefaultPetName(i), PetGame.Wheel[i], "");
            var appearance = PetAppearance.FromWireCode(entry.PetCode)
                ?? (i == 0 ? slot0Fallback : null)
                ?? MainViewModel.DefaultCompanionAppearance(i);
            slotAppearances[i] = appearance;
            petVisuals[i].PetStyle = appearance;
            nameTexts[i].Text = entry.Name;
            ApplyElementBadge(elementBadges[i], elementTexts[i], entry.Element);
        }

        StartCompanionAnimation();

        // World progress
        ApplyElementBadge(WorldElementBadge, WorldElementText, showcase.WorldElement);
        WorldStageText.Text = $"Lv {showcase.Level} · Stage {showcase.WorldStage}";
        WorldDetailText.Text = $"Fight {showcase.WorldFight + 1}/{PetWorld.FightsPerStage} · {showcase.WorldStageName}";
        ApplyProgressPips([WorldPip0, WorldPip1, WorldPip2], showcase.WorldFight, completed: false);

        // Tournament progress
        bool currentCup = showcase.TourneySlot == PetTournament.SlotFor(DateTime.Now);
        int round = currentCup ? showcase.TourneyRound : 0;
        bool cleared = currentCup && showcase.TourneyCleared;
        ApplyElementBadge(TourneyElementBadge, TourneyElementText, showcase.TourneyElement);
        TourneyStageText.Text = cleared
            ? $"Lv {showcase.Level} · Cleared"
            : $"Lv {showcase.Level} · Round {round + 1}/{PetTournament.RoundsPerTournament}";
        TourneyDetailText.Text = showcase.TourneyName.Length > 0
            ? $"Wins: {showcase.TourneyWins} · {showcase.TourneyName}"
            : $"Wins: {showcase.TourneyWins}";
        ApplyProgressPips([TourneyPip0, TourneyPip1, TourneyPip2], round, completed: cleared);

        // Read-only theme preview (no copy or apply controls)
        ApplyThemeShowcase(showcase.Theme);
    }

    private void PopulateSingleLegacyCompanion(PetAppearance companion)
    {
        LevelBadge.Visibility = Visibility.Collapsed;
        ProgressSection.Visibility = Visibility.Collapsed;
        ThemeSection.Visibility = Visibility.Collapsed;
        CompanionSection.Visibility = Visibility.Visible;

        Grid.SetColumnSpan(PetCard0, 5);
        PetCard1.Visibility = Visibility.Collapsed;
        PetCard2.Visibility = Visibility.Collapsed;
        PetSlot0RoleText.Text = "Companion";
        PetSlot0ElementBadge.Visibility = Visibility.Collapsed;
        PetSlot0NameText.Visibility = Visibility.Collapsed;

        slotAppearances[0] = companion;
        slotAppearances[1] = null;
        slotAppearances[2] = null;
        PeerPetVisual.PetStyle = companion;
        StartCompanionAnimation();
    }

    private void StartCompanionAnimation()
    {
        RenderPets();
        if (SystemParameters.ClientAreaAnimation)
        {
            animTimer.Tick += (_, _) => StepAnimation();
            animTimer.Start();
        }
    }

    private static void ApplyElementBadge(Border badge, TextBlock label, string elementId)
    {
        var element = PetGame.ElementOf(elementId);
        var bg = (Color)ColorConverter.ConvertFromString(element.Color);
        badge.Background = FrozenBrush(bg);
        label.Text = element.Name;
        label.Foreground = FrozenBrush(AppearanceOptions.RelativeLuminance(bg) >= .46
            ? Color.FromRgb(0x16, 0x1B, 0x20)
            : Color.FromRgb(0xFF, 0xFF, 0xFF));
    }

    private static void ApplyProgressPips(Border[] pips, int activeIndex, bool completed)
    {
        for (int i = 0; i < pips.Length; i++)
        {
            bool lit = completed || i <= activeIndex;
            pips[i].SetResourceReference(Border.BackgroundProperty, lit ? "Accent" : "Line");
            pips[i].Opacity = completed || i == activeIndex ? 1.0 : lit ? .55 : .85;
        }
    }

    private void ApplyThemeShowcase(PeerThemeShowcase theme)
    {
        ThemeSwatch baseSwatch = ThemeManager.SwatchFor(theme.Tag == ThemeManager.FollowSystem
            ? (theme.SystemDark ? ThemeManager.Dark : ThemeManager.Light)
            : theme.Tag);

        Color canvas = BrushColor(baseSwatch.Canvas, Color.FromRgb(0xF6, 0xF8, 0xFA));
        Color rail = BrushColor(baseSwatch.Rail, Color.FromRgb(0xE8, 0xEE, 0xF2));
        Color sidebar = BrushColor(baseSwatch.Sidebar, Color.FromRgb(0xEF, 0xF3, 0xF6));
        Color surface = BrushColor(baseSwatch.Surface, Color.FromRgb(0xFF, 0xFF, 0xFF));
        Color accent = BrushColor(baseSwatch.Accent, Color.FromRgb(0x2B, 0x7A, 0x8F));
        Color line = BrushColor(baseSwatch.Line, Color.FromRgb(0xD8, 0xE1, 0xE6));

        var finishKind = ColorFinish.KindFor(theme.Finish);
        if (finishKind != ColorFinishKind.Off)
        {
            bool baseDark = AppearanceOptions.RelativeLuminance(canvas) < .50;
            Color T(Color raw, ColorPaletteRole role) =>
                ColorFinish.TransformColor(raw, role, finishKind, theme.FinishIntensity, accent, canvas, sidebar, baseDark);
            Color cCanvas = T(canvas, ColorPaletteRole.Canvas);
            Color cRail = T(rail, ColorPaletteRole.Rail);
            Color cSidebar = T(sidebar, ColorPaletteRole.Sidebar);
            Color cSurface = T(surface, ColorPaletteRole.Surface);
            Color cAccent = T(accent, ColorPaletteRole.Accent);
            Color cLine = T(line, ColorPaletteRole.Line);
            canvas = cCanvas; rail = cRail; sidebar = cSidebar; surface = cSurface; accent = cAccent; line = cLine;
        }

        bool hasCustomColors = false;
        if (AppearanceOptions.TryParseHex(theme.Canvas, out var customCanvas)) { canvas = customCanvas; hasCustomColors = true; }
        if (AppearanceOptions.TryParseHex(theme.Sidebar, out var customSidebar)) { sidebar = customSidebar; hasCustomColors = true; }
        if (AppearanceOptions.TryParseHex(theme.Rail, out var customRail)) { rail = customRail; hasCustomColors = true; }
        if (AppearanceOptions.TryParseHex(theme.Accent, out var customAccent)) { accent = customAccent; hasCustomColors = true; }

        bool isDark = AppearanceOptions.RelativeLuminance(canvas) < .50;
        Color outBubble = AppearanceOptions.TryParseHex(theme.OutBubble, out var customOut)
            ? customOut
            : EffectPalette.Blend(canvas, accent, isDark ? .28 : .20);
        Color inBubble = AppearanceOptions.TryParseHex(theme.InBubble, out var customIn)
            ? customIn
            : surface;
        if (theme.OutBubble.Length > 0 || theme.InBubble.Length > 0) hasCustomColors = true;

        ThemeSwatchFrame.Background = FrozenBrush(canvas);
        ThemeSwatchFrame.BorderBrush = FrozenBrush(line);
        ThemeSwatchRail.Background = FrozenBrush(rail);
        ThemeSwatchSidebar.Background = FrozenBrush(sidebar);
        ThemeSwatchInBubble.Background = FrozenBrush(inBubble);
        ThemeSwatchOutBubble.Background = FrozenBrush(outBubble);
        ThemeSwatchAccent.Fill = FrozenBrush(accent);

        ThemeNameText.Text = theme.Tag == ThemeManager.FollowSystem ? "Match Windows" : baseSwatch.Name;

        var details = new List<string>(3);
        if (hasCustomColors) details.Add("Custom colors");
        if (finishKind != ColorFinishKind.Off)
        {
            string finishLabel = ColorFinish.Catalog.FirstOrDefault(o => o.Value == ColorFinish.Normalize(theme.Finish))?.Name ?? "";
            if (finishLabel.Length > 0) details.Add(finishLabel);
        }
        if (theme.UiFont.Length > 0) details.Add(theme.UiFont);
        if (details.Count > 0)
        {
            ThemeMetaText.Text = string.Join(" · ", details);
            ThemeMetaText.Visibility = Visibility.Visible;
        }
        else
        {
            ThemeMetaText.Text = "";
            ThemeMetaText.Visibility = Visibility.Collapsed;
        }
    }

    private static Color BrushColor(Brush brush, Color fallback) =>
        brush is SolidColorBrush solid ? solid.Color : fallback;

    private static SolidColorBrush FrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private void StepAnimation()
    {
        const double dt = .033;
        breath = (breath + dt * 2.3) % (Math.PI * 20);
        var now = DateTime.UtcNow;
        for (int i = 0; i < slotHops.Length; i++)
        {
            if (slotExcitedUntil[i] != DateTime.MinValue && now >= slotExcitedUntil[i]) slotExcitedUntil[i] = DateTime.MinValue;
            if (slotHops[i] > 0)
            {
                slotHops[i] += dt * 2.1;
                if (slotHops[i] >= 1.0) slotHops[i] = 0;
            }
        }
        blinkElapsed += dt;
        if (blink == 0 && blinkElapsed >= nextBlink)
        {
            blinkElapsed = 0;
            blinkDown = true;
            blink = .25;
            nextBlink = 2.4 + Random.Shared.NextDouble() * 2.2;
        }
        else if (blink > 0)
        {
            blink += (blinkDown ? 1 : -1) * dt * 11.0;
            if (blink >= 1.0) { blink = 1.0; blinkDown = false; }
            else if (blink <= 0) blink = 0;
        }
        RenderPets();
    }

    private void RenderPets()
    {
        var now = DateTime.UtcNow;
        for (int i = 0; i < petVisuals.Length; i++)
        {
            if (slotAppearances[i] is not { } style) continue;
            bool hovered = hoveredSlot == i;
            bool excited = slotExcitedUntil[i] > now;
            bool sleepy = (!peer.Online || peer.Status == "dnd" || style.Vibe == "sleepy") && !hovered && !excited;
            petVisuals[i].SetMotionState(
                breath + i * .7, blink, slotHops[i], 0, 1,
                hovered, excited, sleepy,
                peer.Online, roaming: false, peer.Status);
        }
    }

    private static int SlotFrom(object sender) =>
        sender is FrameworkElement { Tag: string raw } && int.TryParse(raw, out int idx)
            ? Math.Clamp(idx, 0, PetCards.SquadSize - 1)
            : 0;

    private void CompanionStage_Click(object sender, MouseButtonEventArgs e)
    {
        int slot = SlotFrom(sender);
        slotHops[slot] = .02;
        slotExcitedUntil[slot] = DateTime.UtcNow.AddSeconds(1.8);
        RenderPets();
    }

    private void CompanionStage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e) { hoveredSlot = SlotFrom(sender); RenderPets(); }
    private void CompanionStage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) { if (hoveredSlot == SlotFrom(sender)) hoveredSlot = -1; RenderPets(); }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
