using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CydLan.Core;

namespace CydLan.Desktop;

public partial class SettingsWindow
{
    private readonly DispatcherTimer petStudioTimer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    private List<SavedCompanion> savedCompanions = [];
    private ColorChannel[] companionChannels = [];
    private readonly PetAppearance[] editedPetLooks = new PetAppearance[PetCards.SquadSize];
    private int companionSlot;
    private string petBodyHex = "", petAccentHex = "", petDetailHex = "", petEyeHex = "";
    private double studioBreath, studioBlink, studioBlinkElapsed, studioNextBlink = 2.6, studioHop;
    private bool studioBlinkDown, studioHovered, studioExcited, syncingSlotUi;
    private DateTime studioExcitedUntil = DateTime.MinValue;

    private void InitCompanionControls(AppSettings s)
    {
        companionChannels =
        [
            new(PetBodyColorBox, PetBodyHexBox, PetBodyColorPicker, () => petBodyHex, v => petBodyHex = v),
            new(PetAccentColorBox, PetAccentHexBox, PetAccentColorPicker, () => petAccentHex, v => petAccentHex = v),
            new(PetDetailColorBox, PetDetailHexBox, PetDetailColorPicker, () => petDetailHex, v => petDetailHex = v),
            new(PetEyeColorBox, PetEyeHexBox, PetEyeColorPicker, () => petEyeHex, v => petEyeHex = v)
        ];
        savedCompanions = (s.SavedCompanions ?? []).Select(p => new SavedCompanion { Id = p.Id, Name = p.Name, Code = p.Code }).ToList();
        PetPresetBox.ItemsSource = FloatingPetStyle.Presets;
        PetPresetGridBox.ItemsSource = FloatingPetStyle.Presets;
        PetBodyBox.ItemsSource = FloatingPetStyle.Bodies;
        PetPatternBox.ItemsSource = FloatingPetStyle.Patterns;
        PetEarsBox.ItemsSource = FloatingPetStyle.Ears;
        PetTailBox.ItemsSource = FloatingPetStyle.Tails;
        PetFeetBox.ItemsSource = FloatingPetStyle.Feet;
        PetEyesBox.ItemsSource = FloatingPetStyle.Eyes;
        PetBrowsBox.ItemsSource = FloatingPetStyle.Brows;
        PetMarkBox.ItemsSource = FloatingPetStyle.Marks;
        PetMouthBox.ItemsSource = FloatingPetStyle.Mouths;
        PetCheeksBox.ItemsSource = FloatingPetStyle.Cheeks;
        PetGlassesBox.ItemsSource = FloatingPetStyle.Glasses;
        PetHatBox.ItemsSource = FloatingPetStyle.Hats;
        PetOutfitBox.ItemsSource = FloatingPetStyle.Outfits;
        PetBackBox.ItemsSource = FloatingPetStyle.Backs;
        PetGestureBox.ItemsSource = FloatingPetStyle.Gestures;
        PetPropBox.ItemsSource = FloatingPetStyle.Props;
        PetVibeBox.ItemsSource = FloatingPetStyle.Vibes;
        PetRoamStyleBox.ItemsSource = FloatingPetStyle.RoamStyles;
        PetRoamSpeedBox.ItemsSource = FloatingPetStyle.RoamSpeeds;
        PetCursorModeBox.ItemsSource = FloatingPetStyle.CursorModes;
        PetAuraBox.ItemsSource = FloatingPetStyle.Auras;
        PetOutlineBox.ItemsSource = FloatingPetStyle.Outlines;
        PetBodyColorBox.ItemsSource = FloatingPetStyle.BodySwatches;
        PetAccentColorBox.ItemsSource = FloatingPetStyle.AccentSwatches;
        PetDetailColorBox.ItemsSource = FloatingPetStyle.DetailSwatches;
        PetEyeColorBox.ItemsSource = FloatingPetStyle.AccentSwatches;

        PetFloatingBox.IsChecked = model.GetPetOnScreen(0);
        Pet2FloatingBox.IsChecked = model.GetPetOnScreen(1);
        Pet3FloatingBox.IsChecked = model.GetPetOnScreen(2);
        PetRoamBox.IsChecked = model.FloatingLanRoam;
        PetRoamStyleBox.SelectedValue = model.PetRoamStyle;
        PetRoamSpeedBox.SelectedValue = model.PetRoamSpeed;
        PetCursorModeBox.SelectedValue = model.PetCursorMode;
        PetMultiScreenBox.IsChecked = model.PetMultiScreenRoam;
        RefreshSavedCompanions();

        petStudioTimer.Tick += (_, _) => StepCompanionStage();
        IsVisibleChanged += (_, _) => UpdateCompanionTimerState();
    }

    public void SelectCompanionSlot(int slot)
    {
        int next = Math.Clamp(slot, 0, PetCards.SquadSize - 1);
        var btn = next switch { 1 => CompanionSlot1, 2 => CompanionSlot2, _ => CompanionSlot0 };
        if (btn is not null) btn.IsChecked = true;
        SwitchCompanionSlot(next);
    }

    private void CompanionSlot_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance || sender is not FrameworkElement { Tag: string raw } || !int.TryParse(raw, out int idx)) return;
        SwitchCompanionSlot(idx);
    }

    private void SwitchCompanionSlot(int next)
    {
        next = Math.Clamp(next, 0, PetCards.SquadSize - 1);
        if (next == companionSlot && editedPetLooks[next] is not null) return;
        if (IsInitialized && !applyingAppearance)
        {
            CommitCompanionHexInputs();
            editedPetLooks[companionSlot] = BuildCurrentPetAppearance();
        }
        companionSlot = next;
        applyingAppearance = true;
        LoadCompanionAppearance(editedPetLooks[companionSlot] ?? model.GetPetAppearance(companionSlot));
        applyingAppearance = false;
        ApplyCompanionPreview();
    }

    private void DisposeCompanionControls()
    {
        petStudioTimer.Stop();
        SavedPetBox.ItemsSource = null;
        PetPresetBox.ItemsSource = null;
        PetPresetGridBox.ItemsSource = null;
        PetBodyBox.ItemsSource = null;
        PetPatternBox.ItemsSource = null;
        PetEarsBox.ItemsSource = null;
        PetTailBox.ItemsSource = null;
        PetFeetBox.ItemsSource = null;
        PetEyesBox.ItemsSource = null;
        PetBrowsBox.ItemsSource = null;
        PetMarkBox.ItemsSource = null;
        PetMouthBox.ItemsSource = null;
        PetCheeksBox.ItemsSource = null;
        PetGlassesBox.ItemsSource = null;
        PetHatBox.ItemsSource = null;
        PetOutfitBox.ItemsSource = null;
        PetBackBox.ItemsSource = null;
        PetGestureBox.ItemsSource = null;
        PetPropBox.ItemsSource = null;
        PetVibeBox.ItemsSource = null;
        PetRoamStyleBox.ItemsSource = null;
        PetRoamSpeedBox.ItemsSource = null;
        PetCursorModeBox.ItemsSource = null;
        PetAuraBox.ItemsSource = null;
        PetOutlineBox.ItemsSource = null;
        PetBodyColorBox.ItemsSource = null;
        PetAccentColorBox.ItemsSource = null;
        PetDetailColorBox.ItemsSource = null;
        PetEyeColorBox.ItemsSource = null;
    }

    private void LoadCompanionControls(AppSettings s)
    {
        editedPetLooks[0] = PetAppearance.From(s);
        for (int i = 1; i < PetCards.SquadSize; i++) editedPetLooks[i] = model.GetPetAppearance(i);
        companionSlot = 0;
        LoadCompanionAppearance(editedPetLooks[0]);
        SelectSlotButton("body");
        OpenCompanionSlot("body");
    }

    private void LoadCompanionAppearance(PetAppearance p)
    {
        StudioPreviewStyle = p;
        PetStudioPreview.PetStyle = p;
        PetBodyBox.SelectedValue = p.Body;
        PetPatternBox.SelectedValue = p.Pattern;
        PetEarsBox.SelectedValue = p.Ears;
        PetTailBox.SelectedValue = p.Tail;
        PetFeetBox.SelectedValue = p.Feet;
        PetEyesBox.SelectedValue = p.Eyes;
        PetBrowsBox.SelectedValue = p.Brows;
        PetMarkBox.SelectedValue = p.Mark;
        PetMouthBox.SelectedValue = p.Mouth;
        PetCheeksBox.SelectedValue = p.Cheeks;
        PetGlassesBox.SelectedValue = p.Glasses;
        PetHatBox.SelectedValue = p.Hat;
        PetOutfitBox.SelectedValue = p.Outfit;
        PetBackBox.SelectedValue = p.Back;
        PetGestureBox.SelectedValue = p.Gesture;
        PetPropBox.SelectedValue = p.Prop;
        PetVibeBox.SelectedValue = p.Vibe;
        PetAuraBox.SelectedValue = p.Aura;
        PetOutlineBox.SelectedValue = p.Outline;
        PetSizeBox.Value = FloatingPetStyle.ClampSize(p.Size);
        SetColorChannel(companionChannels[0], p.BodyColor);
        SetColorChannel(companionChannels[1], p.AccentColor);
        SetColorChannel(companionChannels[2], p.DetailColor);
        SetColorChannel(companionChannels[3], p.EyeColor);
        SyncMatchedPreset(p);
        UpdateCompanionSummary(p);
    }

    private PetAppearance BuildCurrentPetAppearance() => new(
        FloatingPetStyle.NormalizeBody(PetBodyBox.SelectedValue as string),
        FloatingPetStyle.NormalizeEars(PetEarsBox.SelectedValue as string),
        FloatingPetStyle.NormalizeEyes(PetEyesBox.SelectedValue as string),
        FloatingPetStyle.NormalizeMouth(PetMouthBox.SelectedValue as string),
        FloatingPetStyle.NormalizeCheeks(PetCheeksBox.SelectedValue as string),
        FloatingPetStyle.NormalizeGlasses(PetGlassesBox.SelectedValue as string),
        FloatingPetStyle.NormalizeHat(PetHatBox.SelectedValue as string),
        FloatingPetStyle.NormalizeOutfit(PetOutfitBox.SelectedValue as string),
        FloatingPetStyle.NormalizeBack(PetBackBox.SelectedValue as string),
        FloatingPetStyle.NormalizeProp(PetPropBox.SelectedValue as string),
        FloatingPetStyle.NormalizeFeet(PetFeetBox.SelectedValue as string),
        FloatingPetStyle.NormalizePattern(PetPatternBox.SelectedValue as string),
        FloatingPetStyle.NormalizeVibe(PetVibeBox.SelectedValue as string),
        petBodyHex,
        petAccentHex,
        petDetailHex,
        FloatingPetStyle.ClampSize(PetSizeBox.Value),
        FloatingPetStyle.NormalizeBrows(PetBrowsBox.SelectedValue as string),
        FloatingPetStyle.NormalizeAura(PetAuraBox.SelectedValue as string),
        FloatingPetStyle.NormalizeTail(PetTailBox.SelectedValue as string),
        FloatingPetStyle.NormalizeMark(PetMarkBox.SelectedValue as string),
        FloatingPetStyle.NormalizeOutline(PetOutlineBox.SelectedValue as string),
        petEyeHex,
        FloatingPetStyle.NormalizeGesture(PetGestureBox.SelectedValue as string));

    private void WriteCompanionTo(AppSettings s)
    {
        editedPetLooks[companionSlot] = BuildCurrentPetAppearance();
        var look0 = editedPetLooks[0] ?? PetAppearance.From(s);
        FloatingPetStyle.Apply(look0, s);
        s.FloatingLanRoam = PetRoamBox.IsChecked == true;
        s.PetRoamStyle = FloatingPetStyle.NormalizeRoamStyle(PetRoamStyleBox.SelectedValue as string);
        s.PetFreeRoam = s.PetRoamStyle == "anywhere";
        s.PetRoamSpeed = FloatingPetStyle.NormalizeRoamSpeed(PetRoamSpeedBox.SelectedValue as string);
        s.PetCursorMode = FloatingPetStyle.NormalizeCursorMode(PetCursorModeBox.SelectedValue as string);
        s.PetMultiScreenRoam = PetMultiScreenBox.IsChecked == true;
        PetCards.EnsureSquad(s.PetGame);
        s.PetGame.Squad[0].PetCode = look0.ToWireCode();
        for (int i = 1; i < PetCards.SquadSize; i++)
            if (editedPetLooks[i] is { } look)
                s.PetGame.Squad[i].PetCode = look.ToWireCode();
    }

    private void SyncMatchedPreset(PetAppearance current)
    {
        var hit = FloatingPetStyle.Presets.FirstOrDefault(x => x.Appearance == current);
        PetPresetBox.SelectedValue = hit?.Name;
        PetPresetGridBox.SelectedValue = hit?.Name;
    }

    private void UpdateCompanionSummary(PetAppearance current)
    {
        if (PetComboSummary is null) return;
        double count = FloatingPetStyle.CombinationCount;
        string countLabel = count switch
        {
            >= 1e24 => $"{count / 1e24:0.#}Sp+ styles",
            >= 1e21 => $"{count / 1e21:0.#}Sx+ styles",
            >= 1e18 => $"{count / 1e18:0.#}Qi+ styles",
            >= 1e15 => $"{count / 1e15:0.#}Qa+ styles",
            >= 1e12 => $"{count / 1e12:0.#}T+ styles",
            >= 1e9 => $"{count / 1e9:0.#}B+ styles",
            _ => $"{count:N0}+ styles"
        };
        PetComboSummary.Text = $"{countLabel} · {Math.Round(current.Size * 100):0}%";
    }

    private void ApplyCompanionPreview()
    {
        if (!IsInitialized || closing) return;
        var current = BuildCurrentPetAppearance();
        editedPetLooks[companionSlot] = current;
        StudioPreviewStyle = current;
        PetStudioPreview.PetStyle = current;
        model.PreviewPetAppearance(companionSlot, current);
        SyncMatchedPreset(current);
        UpdateCompanionSummary(current);
        RenderCompanionStage();
    }

    private void TriggerCompanionHop()
    {
        studioHop = .02;
        studioExcited = true;
        studioExcitedUntil = DateTime.UtcNow.AddSeconds(1.8);
        model.RequestPetHop(companionSlot);
        RenderCompanionStage();
    }

    private void PetOption_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        ApplyCompanionPreview();
    }

    private void PetSize_SliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        ApplyCompanionPreview();
    }

    private void PetPreset_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        if (PetPresetBox.SelectedItem is not PetPreset preset) return;
        ApplySelectedPreset(preset);
    }

    private void PetPresetGrid_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        if (PetPresetGridBox.SelectedItem is not PetPreset preset) return;
        ApplySelectedPreset(preset);
    }

    private void ApplySelectedPreset(PetPreset preset)
    {
        applyingAppearance = true;
        LoadCompanionAppearance(preset.Appearance);
        applyingAppearance = false;
        ApplyCompanionPreview();
        TriggerCompanionHop();
    }

    private void PetRandomize_Click(object sender, RoutedEventArgs e)
    {
        applyingAppearance = true;
        LoadCompanionAppearance(FloatingPetStyle.Randomize());
        applyingAppearance = false;
        ApplyCompanionPreview();
        TriggerCompanionHop();
    }

    private void PetReset_Click(object sender, RoutedEventArgs e)
    {
        applyingAppearance = true;
        LoadCompanionAppearance(PetAppearance.Default);
        applyingAppearance = false;
        ApplyCompanionPreview();
        TriggerCompanionHop();
    }

    private void PetHop_Click(object sender, RoutedEventArgs e) => TriggerCompanionHop();
    private void PetStage_Click(object sender, MouseButtonEventArgs e) => TriggerCompanionHop();
    private void PetStage_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e) { studioHovered = true; RenderCompanionStage(); }
    private void PetStage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) { studioHovered = false; RenderCompanionStage(); }

    private void RefreshSavedCompanions(string? selectId = null)
    {
        SavedPetBox.ItemsSource = null;
        SavedPetBox.ItemsSource = savedCompanions.ToList();
        if (selectId is not null) SavedPetBox.SelectedValue = selectId;
        else if (savedCompanions.Count > 0) SavedPetBox.SelectedIndex = 0;
        bool hasAny = savedCompanions.Count > 0;
        LoadSavedPetButton.IsEnabled = hasAny;
        DeleteSavedPetButton.IsEnabled = hasAny;
    }

    private List<SavedCompanion> GetSavedCompanionsForSave() =>
        savedCompanions.Select(p => new SavedCompanion { Id = p.Id, Name = p.Name, Code = p.Code }).ToList();

    private void SavePet_Click(object sender, RoutedEventArgs e)
    {
        CommitCompanionHexInputs();
        string name = SavedPetNameBox.Text.Trim();
        if (name.Length == 0) name = $"Companion {savedCompanions.Count + 1}";
        string code = BuildCurrentPetAppearance().ToWireCode();
        var existing = savedCompanions.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        string selectedId;
        if (existing is not null)
        {
            existing.Name = name;
            existing.Code = code;
            selectedId = existing.Id;
        }
        else
        {
            var entry = new SavedCompanion { Name = name, Code = code };
            savedCompanions.Add(entry);
            selectedId = entry.Id;
        }
        SavedPetNameBox.Text = "";
        RefreshSavedCompanions(selectedId);
        PetStatusText.Text = "Saved";
        TriggerCompanionHop();
    }

    private void LoadSavedPet_Click(object sender, RoutedEventArgs e)
    {
        if (SavedPetBox.SelectedItem is not SavedCompanion saved) return;
        string code = CompanionProfileCodec.SanitizeWireCode(saved.Code);
        if (PetAppearance.FromWireCode(code) is not { } parsed) { PetStatusText.Text = "Invalid code"; return; }
        applyingAppearance = true;
        LoadCompanionAppearance(parsed);
        applyingAppearance = false;
        ApplyCompanionPreview();
        TriggerCompanionHop();
        PetStatusText.Text = "Loaded";
    }

    private void DeleteSavedPet_Click(object sender, RoutedEventArgs e)
    {
        if (SavedPetBox.SelectedItem is not SavedCompanion saved) return;
        savedCompanions.RemoveAll(p => p.Id == saved.Id);
        RefreshSavedCompanions();
        PetStatusText.Text = "Deleted";
    }

    private void CopyPetCode_Click(object sender, RoutedEventArgs e)
    {
        CommitCompanionHexInputs();
        string code = BuildCurrentPetAppearance().ToWireCode();
        PetCodeBox.Text = code;
        try { System.Windows.Clipboard.SetText(code); } catch (System.Runtime.InteropServices.ExternalException) { }
        PetStatusText.Text = "Copied";
    }

    private void ImportPetCode_Click(object sender, RoutedEventArgs e)
    {
        string code = CompanionProfileCodec.SanitizeWireCode(PetCodeBox.Text);
        if (PetAppearance.FromWireCode(code) is not { } parsed) { PetStatusText.Text = "Invalid code"; return; }
        applyingAppearance = true;
        LoadCompanionAppearance(parsed);
        applyingAppearance = false;
        ApplyCompanionPreview();
        TriggerCompanionHop();
        PetStatusText.Text = "Imported";
    }

    private void PetSlotFloating_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance || sender is not System.Windows.Controls.CheckBox cb || cb.Tag is not string raw || !int.TryParse(raw, out int slot)) return;
        model.SetPetOnScreen(slot, cb.IsChecked == true);
    }

    private void PetRoam_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        model.UpdateFloatingState(roam: PetRoamBox.IsChecked == true);
        SyncRoamControls();
    }

    private void PetRoamList_Changed(object sender, SelectionChangedEventArgs e) => ApplyRoamOptionChange(sender);

    private void PetRoamToggle_Changed(object sender, RoutedEventArgs e) => ApplyRoamOptionChange(sender);

    private void ApplyRoamOptionChange(object sender)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        model.UpdateFloatingState(
            roamStyle: sender == PetRoamStyleBox ? PetRoamStyleBox.SelectedValue as string : null,
            roamSpeed: sender == PetRoamSpeedBox ? PetRoamSpeedBox.SelectedValue as string : null,
            cursorMode: sender == PetCursorModeBox ? PetCursorModeBox.SelectedValue as string : null,
            multiScreenRoam: sender == PetMultiScreenBox ? PetMultiScreenBox.IsChecked == true : null);
        SyncRoamControls();
    }

    private void SyncRoamControls()
    {
        applyingAppearance = true;
        PetRoamBox.IsChecked = model.FloatingLanRoam;
        PetRoamStyleBox.SelectedValue = model.PetRoamStyle;
        PetRoamSpeedBox.SelectedValue = model.PetRoamSpeed;
        PetCursorModeBox.SelectedValue = model.PetCursorMode;
        PetMultiScreenBox.IsChecked = model.PetMultiScreenRoam;
        applyingAppearance = false;
    }

    private IEnumerable<(string Tag, System.Windows.Controls.RadioButton Button, FrameworkElement Panel, FrameworkElement? Section, System.Windows.Controls.RadioButton? CategoryButton, string Title)> CompanionSlots() =>
    [
        ("body", SlotBody, PetBodyPanel, SlotSectionBody, PetCatBody, "Body shape"),
        ("pattern", SlotPattern, PetBodyPanel, SlotSectionPattern, PetCatBody, "Pattern"),
        ("ears", SlotEars, PetBodyPanel, SlotSectionEars, PetCatBody, "Ears & horns"),
        ("tail", SlotTail, PetBodyPanel, SlotSectionTail, PetCatBody, "Tail"),
        ("feet", SlotFeet, PetBodyPanel, SlotSectionFeet, PetCatBody, "Feet"),
        ("eyes", SlotEyes, PetFacePanel, SlotSectionEyes, PetCatFace, "Eyes"),
        ("brows", SlotBrows, PetFacePanel, SlotSectionBrows, PetCatFace, "Eyebrows"),
        ("mark", SlotMark, PetFacePanel, SlotSectionMark, PetCatFace, "Forehead mark"),
        ("mouth", SlotMouth, PetFacePanel, SlotSectionMouth, PetCatFace, "Mouth"),
        ("cheeks", SlotCheeks, PetFacePanel, SlotSectionCheeks, PetCatFace, "Cheeks"),
        ("glasses", SlotGlasses, PetFacePanel, SlotSectionGlasses, PetCatFace, "Glasses"),
        ("hat", SlotHat, PetGearPanel, SlotSectionHat, PetCatGear, "Headwear"),
        ("outfit", SlotOutfit, PetGearPanel, SlotSectionOutfit, PetCatGear, "Outfit"),
        ("back", SlotBack, PetGearPanel, SlotSectionBack, PetCatGear, "Back & wings"),
        ("gesture", SlotGesture, PetGearPanel, SlotSectionGesture, PetCatGear, "Hand sign"),
        ("prop", SlotProp, PetGearPanel, SlotSectionProp, PetCatGear, "Held & orbit"),
        ("colors", SlotColors, PetColorsPanel, SlotSectionColorSwatches, PetCatColors, "Colors"),
        ("outline", SlotOutline, PetColorsPanel, SlotSectionOutline, PetCatColors, "Outline"),
        ("vibe", SlotVibe, PetMotionPanel, SlotSectionVibe, PetCatMotion, "Vibe & size"),
        ("roam", SlotRoam, PetMotionPanel, SlotSectionRoam, PetCatMotion, "Roaming"),
        ("traits", SlotTraits, PetMotionPanel, SlotSectionTraits, PetCatMotion, "Personality"),
        ("aura", SlotAura, PetMotionPanel, SlotSectionAura, PetCatMotion, "Aura"),
        ("presets", SlotPresets, PetPresetsPanel, null, null, "Presets"),
        ("saved", SlotSaved, PetSavedPanel, null, null, "Saved & code")
    ];

    private void SelectSlotButton(string? tag)
    {
        syncingSlotUi = true;
        foreach (var s in CompanionSlots()) s.Button.IsChecked = s.Tag == tag;
        syncingSlotUi = false;
    }

    private void OpenCompanionSlot(string tag)
    {
        var slots = CompanionSlots().ToList();
        var match = slots.FirstOrDefault(s => s.Tag == tag);
        if (string.IsNullOrEmpty(match.Tag)) return;

        FrameworkElement[] allPanels = [PetBodyPanel, PetFacePanel, PetGearPanel, PetColorsPanel, PetMotionPanel, PetPresetsPanel, PetSavedPanel];
        foreach (var panel in allPanels) panel.Visibility = panel == match.Panel ? Visibility.Visible : Visibility.Collapsed;
        foreach (var s in slots)
            if (s.Section is not null)
                s.Section.Visibility = s.Section == match.Section ? Visibility.Visible : Visibility.Collapsed;

        syncingSlotUi = true;
        foreach (var cat in new[] { PetCatBody, PetCatFace, PetCatGear, PetCatColors, PetCatMotion })
            cat.IsChecked = cat == match.CategoryButton;
        syncingSlotUi = false;

        if (PetActiveSlotTitle is not null) PetActiveSlotTitle.Text = match.Title;
        CompanionOptionsScroller?.ScrollToTop();
    }

    private void CompanionOptionsScroller_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (CompanionOptionsScroller is null) return;
        double width = CompanionOptionsScroller.ViewportWidth;
        if (width <= 0) width = CompanionOptionsScroller.ActualWidth - 18;
        if (width <= 0) return;
        int cols = Math.Clamp((int)Math.Floor((width + 5) / 80.0), 2, 6);
        if (CompanionGridColumns != cols) CompanionGridColumns = cols;
    }

    private void PetSlotRing_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || closing || syncingSlotUi || sender is not FrameworkElement { Tag: string tag }) return;
        OpenCompanionSlot(tag);
    }

    private void PetCategory_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || closing || syncingSlotUi || PetBodyPanel is null || sender is not FrameworkElement { Tag: string cat }) return;
        FrameworkElement targetPanel = cat switch
        {
            "Face" => PetFacePanel,
            "Gear" => PetGearPanel,
            "Colors" => PetColorsPanel,
            "Motion" => PetMotionPanel,
            _ => PetBodyPanel
        };
        FrameworkElement[] allPanels = [PetBodyPanel, PetFacePanel, PetGearPanel, PetColorsPanel, PetMotionPanel, PetPresetsPanel, PetSavedPanel];
        foreach (var panel in allPanels) panel.Visibility = panel == targetPanel ? Visibility.Visible : Visibility.Collapsed;
        foreach (var s in CompanionSlots())
            if (s.Section is not null)
                s.Section.Visibility = s.Panel == targetPanel ? Visibility.Visible : Visibility.Collapsed;

        SelectSlotButton(null);
        if (PetActiveSlotTitle is not null)
        {
            PetActiveSlotTitle.Text = cat switch
            {
                "Face" => "All face",
                "Gear" => "All gear",
                "Colors" => "All colors",
                "Motion" => "All vibe & roam",
                _ => "All body"
            };
        }
        CompanionOptionsScroller?.ScrollToTop();
    }

    private void PetColor_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        if (sender is not System.Windows.Controls.ListBox box || box.SelectedValue is not string value) return;
        var channel = companionChannels.FirstOrDefault(c => c.Swatches == box);
        if (channel is null) return;
        applyingAppearance = true;
        channel.Set(value);
        channel.HexBox.Text = value;
        channel.Picker.ColorHex = value;
        applyingAppearance = false;
        ApplyCompanionPreview();
    }

    private void PetColorPicker_Changed(object? sender, string value)
    {
        if (!IsInitialized || closing || applyingAppearance) return;
        if (sender is not ColorPickerButton picker) return;
        var channel = companionChannels.FirstOrDefault(c => c.Picker == picker);
        if (channel is null) return;
        SetColorChannel(channel, value);
        ApplyCompanionPreview();
    }

    private void PetHex_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        CommitPetHex(sender);
        e.Handled = true;
    }

    private void PetHex_Committed(object sender, KeyboardFocusChangedEventArgs e) => CommitPetHex(sender);

    private void CommitCompanionHexInputs()
    {
        foreach (var channel in companionChannels) CommitPetHex(channel.HexBox);
    }

    private void CommitPetHex(object sender)
    {
        if (!IsInitialized || closing || applyingAppearance || sender is not System.Windows.Controls.TextBox box) return;
        var channel = companionChannels.FirstOrDefault(c => c.HexBox == box);
        if (channel is null) return;
        string raw = box.Text.Trim();
        string normalized;
        if (raw.Length == 0) normalized = "";
        else if (AppearanceOptions.TryParseHex(raw, out _)) normalized = AppearanceOptions.NormalizeHex(raw);
        else
        {
            applyingAppearance = true;
            box.Text = channel.Get();
            applyingAppearance = false;
            return;
        }
        SetColorChannel(channel, normalized);
        ApplyCompanionPreview();
    }

    private void UpdateCompanionTimerState()
    {
        bool active = !closing && IsVisible && AppearancePage.IsVisible && AppearanceCompanionSection.IsVisible && SystemParameters.ClientAreaAnimation;
        if (active)
        {
            if (!petStudioTimer.IsEnabled) petStudioTimer.Start();
        }
        else
        {
            petStudioTimer.Stop();
            if (!closing) RenderCompanionStage();
        }
    }

    private void StepCompanionStage()
    {
        const double dt = .033;
        studioBreath = (studioBreath + dt * 2.3) % (Math.PI * 20);
        if (studioExcited && DateTime.UtcNow >= studioExcitedUntil) studioExcited = false;
        if (studioHop > 0)
        {
            studioHop += dt * 2.1;
            if (studioHop >= 1.0) studioHop = 0;
        }
        studioBlinkElapsed += dt;
        if (studioBlink == 0 && studioBlinkElapsed >= studioNextBlink)
        {
            studioBlinkElapsed = 0;
            studioBlinkDown = true;
            studioBlink = .25;
            studioNextBlink = 2.4 + Random.Shared.NextDouble() * 2.2;
        }
        else if (studioBlink > 0)
        {
            studioBlink += (studioBlinkDown ? 1 : -1) * dt * 11.0;
            if (studioBlink >= 1.0) { studioBlink = 1.0; studioBlinkDown = false; }
            else if (studioBlink <= 0) studioBlink = 0;
        }
        RenderCompanionStage();
    }

    private void RenderCompanionStage()
    {
        if (PetStudioPreview is null) return;
        bool sleepy = PetStudioPreview.PetStyle.Vibe == "sleepy" && !studioHovered && !studioExcited;
        PetStudioPreview.SetMotionState(
            studioBreath,
            studioBlink,
            studioHop,
            0,
            1,
            studioHovered,
            studioExcited,
            sleepy,
            online: model.OnlineCount > 0 || model.Settings.Status == "chat",
            roaming: false,
            model.Settings.Status);
    }
}
