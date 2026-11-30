using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CydLan.Core;
using Color = System.Windows.Media.Color;

namespace CydLan.Desktop;

/// <summary>Encodes, decodes, randomizes, and resets full CydLan appearance configurations.</summary>
public static partial class AppearanceCodec
{
    public const string Prefix = "CYDLAN1:";
    public const int MaxCodeLength = 13_600_000;
    private const int ShareableCodeTargetLength = 13_500_000;
    private const int MaxDecompressedBytes = 256 * 1024;
    private const int MaxLegacyBackgroundImageChars = 64_000;
    private const int MaxRawBackgroundBytes = 10_000_000;
    private const int MaxBackgroundPixelDimension = 4096;
    private static readonly byte[] BinaryEnvelopeMagic = [0x00, (byte)'C', (byte)'L', 0x02];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public sealed class LookData
    {
        public string? Theme { get; set; }
        public bool? ThemeDetails { get; set; }
        public string? ColorFinish { get; set; }
        public double? ColorFinishIntensity { get; set; }
        public string? Accent { get; set; }
        public string? EffectColor { get; set; }
        public string? OutBubble { get; set; }
        public string? InBubble { get; set; }
        public string? TitleColor { get; set; }
        public string? HeaderColor { get; set; }
        public string? RailColor { get; set; }
        public string? SidebarColor { get; set; }
        public string? ChatSurface { get; set; }
        public string? ChatBg { get; set; }
        public string? BubbleStyle { get; set; }
        public string? BubbleShape { get; set; }
        public string? ChatDensity { get; set; }
        public string? CanvasGradient { get; set; }
        public double? CanvasGradientIntensity { get; set; }
        public bool? SeamlessComposer { get; set; }
        public double? BgBlur { get; set; }
        public double? BgOpacity { get; set; }
        public string? BgFade { get; set; }
        public double? BgFadeStrength { get; set; }
        public string? BgImage { get; set; }
        [JsonIgnore] public byte[]? BgImageBytes { get; set; }
        public double? BgDim { get; set; }
        public double? BgScale { get; set; }
        public string? BgFit { get; set; }
        public string? BgAnchor { get; set; }
        public bool? BgGrayscale { get; set; }
        public bool? AnimUnfocused { get; set; }
        public string? CornerStyle { get; set; }
        public string? AvatarShape { get; set; }
        public bool? OnlineRing { get; set; }
        public string? UiFont { get; set; }
        public string? MsgFont { get; set; }
        public string? MsgSize { get; set; }
        public double? MsgSizePx { get; set; }
        public double? WindowOpacity { get; set; }
        public double? EffectSpeed { get; set; }
        public string? MsgAnim { get; set; }
        public string? ChromeTexture { get; set; }
        public double? ChromeTextureIntensity { get; set; }
        public string? TargetAura { get; set; }
        public double? TargetAuraIntensity { get; set; }
        public bool? AuraModule { get; set; }
        public bool? AuraPerson { get; set; }
        public bool? AuraButtons { get; set; }
        public string? TypingEffect { get; set; }
        public double? TypingIntensity { get; set; }
        public double? InkBloomIntensity { get; set; }
        public string? ClickEffect { get; set; }
        public double? ClickIntensity { get; set; }
        public bool? SendPulse { get; set; }
        public double? SendPulseIntensity { get; set; }
        public bool? Engine { get; set; }
        public double? EngineIntensity { get; set; }
        public bool? Petals { get; set; }
        public double? PetalIntensity { get; set; }
        public bool? Fireflies { get; set; }
        public double? FireflyIntensity { get; set; }
        public bool? Rain { get; set; }
        public double? RainIntensity { get; set; }
        public bool? Snow { get; set; }
        public double? SnowIntensity { get; set; }
        public bool? Starfield { get; set; }
        public double? StarfieldIntensity { get; set; }
        public bool? Bubbles { get; set; }
        public double? BubblesIntensity { get; set; }
        public bool? Embers { get; set; }
        public double? EmbersIntensity { get; set; }
        public bool? Matrix { get; set; }
        public double? MatrixIntensity { get; set; }
        public bool? Constellation { get; set; }
        public double? ConstellationIntensity { get; set; }
        public bool? Bokeh { get; set; }
        public double? BokehIntensity { get; set; }
        public bool? WingPlumes { get; set; }
        public double? WingPlumesIntensity { get; set; }
        public bool? Repulsor { get; set; }
        public double? RepulsorIntensity { get; set; }
        public bool? AmbientSidebar { get; set; }
        public bool? HeaderAurora { get; set; }
        public double? HeaderAuroraIntensity { get; set; }
        public bool? TitleSparkles { get; set; }
        public double? TitleSparklesIntensity { get; set; }
        public bool? HeaderPulse { get; set; }
        public double? HeaderPulseIntensity { get; set; }
        public bool? TitleShimmer { get; set; }
        public double? TitleShimmerIntensity { get; set; }
        public bool? TitleComet { get; set; }
        public List<string>? TitleFx { get; set; }
        public double? TitleFxIntensity { get; set; }
        public List<string>? HeaderFx { get; set; }
        public double? HeaderFxIntensity { get; set; }
        public bool? TextureMotion { get; set; }
        public List<string>? AmbientFx { get; set; }
        public double? AmbientFxIntensity { get; set; }
        public List<string>? RailFx { get; set; }
        public double? RailFxIntensity { get; set; }
        public List<string>? SidebarFx { get; set; }
        public double? SidebarFxIntensity { get; set; }
        public bool? AuraOverflow { get; set; }
        public string? WordPopColor { get; set; }
        public string? HoverEffect { get; set; }
        public double? HoverIntensity { get; set; }
        public string? CursorEffect { get; set; }
        public double? CursorIntensity { get; set; }
        public bool? SolidComposer { get; set; }
        public double? TitleCometIntensity { get; set; }
        public bool? TitleEqualizer { get; set; }
        public double? TitleEqualizerIntensity { get; set; }
        public bool? TitleLaser { get; set; }
        public double? TitleLaserIntensity { get; set; }
        public bool? TitleAurora { get; set; }
        public double? TitleAuroraIntensity { get; set; }
        public bool? TitleWave { get; set; }
        public double? TitleWaveIntensity { get; set; }
        public bool? TitleWings { get; set; }
        public double? TitleWingsIntensity { get; set; }
        public bool? TitleReactor { get; set; }
        public double? TitleReactorIntensity { get; set; }
        public bool? HeaderPrism { get; set; }
        public double? HeaderPrismIntensity { get; set; }
        public bool? HeaderRipples { get; set; }
        public double? HeaderRipplesIntensity { get; set; }
        public bool? HeaderCircuit { get; set; }
        public double? HeaderCircuitIntensity { get; set; }
        public bool? HeaderStarlight { get; set; }
        public double? HeaderStarlightIntensity { get; set; }
        public bool? HeaderNebula { get; set; }
        public double? HeaderNebulaIntensity { get; set; }
        public bool? HeaderSilk { get; set; }
        public double? HeaderSilkIntensity { get; set; }
        public bool? HeaderPlasma { get; set; }
        public double? HeaderPlasmaIntensity { get; set; }
        public bool? HeaderBurst { get; set; }
        public double? HeaderBurstIntensity { get; set; }
        public bool? HeaderArc { get; set; }
        public double? HeaderArcIntensity { get; set; }
        public bool? RailBeacon { get; set; }
        public double? RailBeaconIntensity { get; set; }
        public bool? RailStream { get; set; }
        public double? RailStreamIntensity { get; set; }
        public bool? RailStardust { get; set; }
        public double? RailStardustIntensity { get; set; }
        public bool? RailScan { get; set; }
        public double? RailScanIntensity { get; set; }
        public bool? RailAurora { get; set; }
        public double? RailAuroraIntensity { get; set; }
        public bool? RailPulse { get; set; }
        public double? RailPulseIntensity { get; set; }
        public bool? RailPlasma { get; set; }
        public double? RailPlasmaIntensity { get; set; }
        public bool? RailCascade { get; set; }
        public double? RailCascadeIntensity { get; set; }
        public bool? RailWings { get; set; }
        public double? RailWingsIntensity { get; set; }
        public bool? RailArc { get; set; }
        public double? RailArcIntensity { get; set; }
        public bool? SidebarMotes { get; set; }
        public double? SidebarMotesIntensity { get; set; }
        public bool? SidebarGlow { get; set; }
        public double? SidebarGlowIntensity { get; set; }
        public bool? SidebarPrism { get; set; }
        public double? SidebarPrismIntensity { get; set; }
        public bool? SidebarSweep { get; set; }
        public double? SidebarSweepIntensity { get; set; }
        public bool? SidebarAurora { get; set; }
        public double? SidebarAuroraIntensity { get; set; }
        public bool? SidebarNebula { get; set; }
        public double? SidebarNebulaIntensity { get; set; }
        public bool? SidebarWaves { get; set; }
        public double? SidebarWavesIntensity { get; set; }
        public bool? SidebarRipples { get; set; }
        public double? SidebarRipplesIntensity { get; set; }
        public bool? SidebarCircuit { get; set; }
        public double? SidebarCircuitIntensity { get; set; }
        public bool? SidebarWings { get; set; }
        public double? SidebarWingsIntensity { get; set; }
        public bool? SidebarHud { get; set; }
        public double? SidebarHudIntensity { get; set; }
        public bool? ButtonGlow { get; set; }
        public double? ButtonGlowIntensity { get; set; }
        public bool? ButtonSheen { get; set; }
        public double? ButtonSheenIntensity { get; set; }
        public bool? ButtonBounce { get; set; }
        public double? ButtonBounceIntensity { get; set; }
        public bool? ButtonRing { get; set; }
        public double? ButtonRingIntensity { get; set; }
        public bool? ButtonPulse { get; set; }
        public double? ButtonPulseIntensity { get; set; }
        public bool? ButtonLift { get; set; }
        public double? ButtonLiftIntensity { get; set; }
        public bool? ButtonSpark { get; set; }
        public double? ButtonSparkIntensity { get; set; }
        public string? PetBody { get; set; }
        public string? PetEars { get; set; }
        public string? PetEyes { get; set; }
        public string? PetBrows { get; set; }
        public string? PetMouth { get; set; }
        public string? PetCheeks { get; set; }
        public string? PetGlasses { get; set; }
        public string? PetHat { get; set; }
        public string? PetOutfit { get; set; }
        public string? PetBack { get; set; }
        public string? PetProp { get; set; }
        public string? PetGesture { get; set; }
        public string? PetAura { get; set; }
        public string? PetFeet { get; set; }
        public string? PetPattern { get; set; }
        public string? PetVibe { get; set; }
        public string? PetBodyColor { get; set; }
        public string? PetAccentColor { get; set; }
        public string? PetDetailColor { get; set; }
        public double? PetSize { get; set; }
        public List<LookSceneEffect>? SceneEffects { get; set; }
    }

    public sealed class LookSceneEffect
    {
        public string Kind { get; set; } = SceneEffectCatalog.Grass;
        public string Zone { get; set; } = SceneEffectCatalog.ZoneContent;
        public double X { get; set; }
        public double Y { get; set; }
        public double? Scale { get; set; }
        public double? Opacity { get; set; }
        public double? Speed { get; set; }
        public double? Rot { get; set; }
        public bool? Flip { get; set; }
        public string? Color { get; set; }
        public double? Seed { get; set; }
    }

    public static LookData Capture(AppSettings s) => new()
    {
        Theme = ThemeManager.Normalize(s.Theme),
        ThemeDetails = s.ThemeDetailsEnabled ? true : null,
        ColorFinish = NonDefault(Desktop.ColorFinish.Normalize(s.ColorFinish), Desktop.ColorFinish.Off),
        ColorFinishIntensity = Desktop.ColorFinish.Normalize(s.ColorFinish) != Desktop.ColorFinish.Off ? Round2(s.ColorFinishIntensity) : null,
        Accent = NormalizeHexOrNull(s.CustomAccentColor),
        EffectColor = NormalizeHexOrNull(s.CustomEffectColor),
        OutBubble = NormalizeHexOrNull(s.CustomOutgoingBubbleColor),
        InBubble = NormalizeHexOrNull(s.CustomIncomingBubbleColor),
        TitleColor = NormalizeHexOrNull(s.CustomTitleColor),
        HeaderColor = NormalizeHexOrNull(s.CustomHeaderColor),
        RailColor = NormalizeHexOrNull(s.CustomRailColor),
        SidebarColor = NormalizeHexOrNull(s.CustomSidebarColor),
        ChatSurface = NonDefault(AppearanceOptions.NormalizeChatSurfaceMode(s.ChatSurfaceMode), AppearanceOptions.ChatSurfaceSeparate),
        ChatBg = NormalizeHexOrNull(s.CustomChatBackgroundColor),
        SceneEffects = s.SceneEffects is { Count: > 0 }
            ? SceneEffectCatalog.NormalizeList(s.SceneEffects).Select(e => new LookSceneEffect
            {
                Kind = e.Kind,
                Zone = e.Zone,
                X = Math.Round(e.X, 4),
                Y = Math.Round(e.Y, 4),
                Scale = Math.Abs(e.Scale - 1.0) > .01 ? Math.Round(e.Scale, 2) : null,
                Opacity = Math.Abs(e.Opacity - .90) > .01 ? Math.Round(e.Opacity, 2) : null,
                Speed = Math.Abs(e.Speed - 1.0) > .01 ? Math.Round(e.Speed, 2) : null,
                Rot = Math.Abs(e.Rotation) > .1 ? Math.Round(e.Rotation, 1) : null,
                Flip = e.FlipX ? true : null,
                Color = NormalizeHexOrNull(e.ColorHex),
                Seed = Math.Abs(e.Seed) > .001 ? Math.Round(e.Seed, 3) : null
            }).ToList()
            : null,
        BubbleStyle = NonDefault(AppearanceOptions.NormalizeBubbleStyle(s.BubbleStyle), AppearanceOptions.BubbleSoft),
        BubbleShape = NonDefault(AppearanceOptions.NormalizeBubbleShape(s.BubbleShape), AppearanceOptions.Default),
        ChatDensity = NonDefault(AppearanceOptions.NormalizeChatDensity(s.ChatDensity), AppearanceOptions.DensityCozy),
        CanvasGradient = NonDefault(ChatCanvasOverlay.Normalize(s.ChatCanvasGradient), ChatCanvasOverlay.Off),
        CanvasGradientIntensity = ChatCanvasOverlay.Normalize(s.ChatCanvasGradient) != ChatCanvasOverlay.Off ? Round2(s.ChatCanvasGradientIntensity) : null,
        SeamlessComposer = s.SeamlessComposerEnabled ? true : null,
        BgBlur = s.ChatBackgroundBlur > .1 ? Math.Round(Math.Clamp(s.ChatBackgroundBlur, 0, 24), 1) : null,
        BgFade = NonDefault(BackgroundSideTransition.Normalize(s.ChatBackgroundTransition), BackgroundSideTransition.Off),
        BgFadeStrength = BackgroundSideTransition.Normalize(s.ChatBackgroundTransition) != BackgroundSideTransition.Off ? Round2(s.ChatBackgroundTransitionStrength) : null,
        BgDim = s.ChatBackgroundDim > .005 ? Math.Round(Math.Clamp(s.ChatBackgroundDim, 0, .80), 2) : null,
        BgScale = Math.Abs(s.ChatBackgroundScale - 1.0) > .01 ? Math.Round(Math.Clamp(s.ChatBackgroundScale, 1.0, 1.6), 2) : null,
        BgFit = NonDefault(NormalizeBgFit(s.ChatBackgroundFit), "fill"),
        BgAnchor = NonDefault(BackgroundAnchor.Normalize(s.ChatBackgroundAnchor), BackgroundAnchor.Center),
        BgGrayscale = s.ChatBackgroundGrayscale ? true : null,
        AnimUnfocused = s.AnimateWhenUnfocused ? true : null,
        CornerStyle = NonDefault(AppearanceOptions.NormalizeCornerStyle(s.CornerStyle), AppearanceOptions.Default),
        AvatarShape = NonDefault(AppearanceOptions.NormalizeAvatarShape(s.AvatarShape), AppearanceOptions.Default),
        OnlineRing = s.OnlineRingEnabled ? true : null,
        UiFont = string.IsNullOrWhiteSpace(s.UiFont) ? null : s.UiFont.Trim(),
        MsgFont = s.MessageFont == "Segoe UI Variable Text" ? null : s.MessageFont,
        MsgSize = s.MessageFontSize == "medium" ? null : s.MessageFontSize,
        MsgSizePx = s.MessageFontSizePx is { } px ? Math.Clamp(Math.Round(px), 11, 22) : null,
        WindowOpacity = Math.Abs(s.WindowOpacity - 1.0) > .005 ? Math.Round(Math.Clamp(s.WindowOpacity, .80, 1.0), 2) : null,
        EffectSpeed = Math.Abs(s.EffectSpeed - 1.0) > .01 ? Math.Round(Math.Clamp(s.EffectSpeed, .4, 2.0), 2) : null,
        MsgAnim = NonDefault(MessageMotion.Normalize(s.MessageAnimation), MessageMotion.Off),
        ChromeTexture = NonDefault(ChromeTexture.Normalize(s.ChromeTexture), ChromeTexture.Off),
        ChromeTextureIntensity = ChromeTexture.Normalize(s.ChromeTexture) != ChromeTexture.Off ? Round2(s.ChromeTextureIntensity) : null,
        TargetAura = NonDefault(TargetAura.Normalize(s.TargetAura), TargetAura.Off),
        TargetAuraIntensity = TargetAura.Normalize(s.TargetAura) != TargetAura.Off ? Round2(s.TargetAuraIntensity) : null,
        AuraModule = TargetAura.Normalize(s.TargetAura) != TargetAura.Off ? s.AuraSelectedModuleEnabled : null,
        AuraPerson = TargetAura.Normalize(s.TargetAura) != TargetAura.Off ? s.AuraSelectedPersonEnabled : null,
        AuraButtons = TargetAura.Normalize(s.TargetAura) != TargetAura.Off ? s.AuraHighlightButtonsEnabled : null,
        TypingEffect = NonDefault(ChatEffects.Normalize(s.TypingEffect, typing: true), "off"),
        TypingIntensity = s.TypingEffect != "off" && s.TypingIntensity is { } ti ? Round2(ti) : null,
        InkBloomIntensity = s.TypingEffect == "ink" ? Round2(s.InkBloomIntensity) : null,
        ClickEffect = NonDefault(ChatEffects.Normalize(s.ClickEffect), "off"),
        ClickIntensity = s.ClickEffect != "off" && s.ClickIntensity is { } ci ? Round2(ci) : null,
        SendPulse = s.SendPulseEnabled ? true : null,
        SendPulseIntensity = s.SendPulseEnabled ? Round2(s.SendPulseIntensity) : null,
        Engine = s.SteampunkEngineEnabled ? true : null,
        EngineIntensity = s.SteampunkEngineEnabled ? Round2(s.EngineIntensity) : null,
        Petals = s.SakuraPetalsEnabled ? true : null,
        PetalIntensity = s.SakuraPetalsEnabled ? Round2(s.PetalIntensity) : null,
        Fireflies = s.FirefliesEnabled ? true : null,
        FireflyIntensity = s.FirefliesEnabled ? Round2(s.FireflyIntensity) : null,
        Rain = s.RainEnabled ? true : null,
        RainIntensity = s.RainEnabled ? Round2(s.RainIntensity) : null,
        Snow = s.SnowEnabled ? true : null,
        SnowIntensity = s.SnowEnabled ? Round2(s.SnowIntensity) : null,
        Starfield = s.StarfieldEnabled ? true : null,
        StarfieldIntensity = s.StarfieldEnabled ? Round2(s.StarfieldIntensity) : null,
        Bubbles = s.BubblesEnabled ? true : null,
        BubblesIntensity = s.BubblesEnabled ? Round2(s.BubblesIntensity) : null,
        Embers = s.EmbersEnabled ? true : null,
        EmbersIntensity = s.EmbersEnabled ? Round2(s.EmbersIntensity) : null,
        Matrix = s.MatrixEnabled ? true : null,
        MatrixIntensity = s.MatrixEnabled ? Round2(s.MatrixIntensity) : null,
        Constellation = s.ConstellationEnabled ? true : null,
        ConstellationIntensity = s.ConstellationEnabled ? Round2(s.ConstellationIntensity) : null,
        Bokeh = s.BokehEnabled ? true : null,
        BokehIntensity = s.BokehEnabled ? Round2(s.BokehIntensity) : null,
        WingPlumes = s.WingPlumesEnabled ? true : null,
        WingPlumesIntensity = s.WingPlumesEnabled ? Round2(s.WingPlumesIntensity) : null,
        Repulsor = s.RepulsorEnabled ? true : null,
        RepulsorIntensity = s.RepulsorEnabled ? Round2(s.RepulsorIntensity) : null,
        AmbientSidebar = s.AmbientOnSidebarEnabled ? true : null,
        HeaderAurora = s.HeaderAuroraEnabled ? true : null,
        HeaderAuroraIntensity = s.HeaderAuroraEnabled ? Round2(s.HeaderAuroraIntensity) : null,
        TitleSparkles = s.TitleSparklesEnabled ? true : null,
        TitleSparklesIntensity = s.TitleSparklesEnabled ? Round2(s.TitleSparklesIntensity) : null,
        HeaderPulse = s.HeaderPulseEnabled ? true : null,
        HeaderPulseIntensity = s.HeaderPulseEnabled ? Round2(s.HeaderPulseIntensity) : null,
        TitleShimmer = s.TitleShimmerEnabled ? true : null,
        TitleShimmerIntensity = s.TitleShimmerEnabled ? Round2(s.TitleShimmerIntensity) : null,
        TitleComet = s.TitleCometEnabled ? true : null,
        TitleFx = BandEffects.Normalize(s.TitleFx) is { Count: > 0 } tfx ? tfx : null,
        TitleFxIntensity = BandEffects.Normalize(s.TitleFx).Count > 0 ? Round2(s.TitleFxIntensity) : null,
        HeaderFx = BandEffects.Normalize(s.HeaderFx) is { Count: > 0 } hfx ? hfx : null,
        HeaderFxIntensity = BandEffects.Normalize(s.HeaderFx).Count > 0 ? Round2(s.HeaderFxIntensity) : null,
        TextureMotion = s.TextureMotionEnabled ? true : null,
        AmbientFx = AmbientFxCatalog.Normalize(s.AmbientFx) is { Count: > 0 } afx ? afx : null,
        AmbientFxIntensity = AmbientFxCatalog.Normalize(s.AmbientFx).Count > 0 ? Round2(s.AmbientFxIntensity) : null,
        RailFx = PanelFxCatalog.Normalize(s.RailFx) is { Count: > 0 } rfx ? rfx : null,
        RailFxIntensity = PanelFxCatalog.Normalize(s.RailFx).Count > 0 ? Round2(s.RailFxIntensity) : null,
        SidebarFx = PanelFxCatalog.Normalize(s.SidebarFx) is { Count: > 0 } sfx ? sfx : null,
        SidebarFxIntensity = PanelFxCatalog.Normalize(s.SidebarFx).Count > 0 ? Round2(s.SidebarFxIntensity) : null,
        AuraOverflow = s.AuraOverflowEnabled ? true : null,
        WordPopColor = AppearanceOptions.NormalizeHex(s.WordPopColor) is { Length: > 0 } pop ? pop : null,
        HoverEffect = NonDefault(InteractionEffects.NormalizeHover(s.HoverEffect), "off"),
        HoverIntensity = InteractionEffects.NormalizeHover(s.HoverEffect) != "off" ? Round2(s.HoverIntensity) : null,
        CursorEffect = NonDefault(InteractionEffects.NormalizeCursor(s.CursorEffect), "off"),
        CursorIntensity = InteractionEffects.NormalizeCursor(s.CursorEffect) != "off" ? Round2(s.CursorIntensity) : null,
        SolidComposer = s.SolidComposerEnabled ? true : null,
        TitleCometIntensity = s.TitleCometEnabled ? Round2(s.TitleCometIntensity) : null,
        TitleEqualizer = s.TitleEqualizerEnabled ? true : null,
        TitleEqualizerIntensity = s.TitleEqualizerEnabled ? Round2(s.TitleEqualizerIntensity) : null,
        TitleLaser = s.TitleLaserEnabled ? true : null,
        TitleLaserIntensity = s.TitleLaserEnabled ? Round2(s.TitleLaserIntensity) : null,
        TitleAurora = s.TitleAuroraEnabled ? true : null,
        TitleAuroraIntensity = s.TitleAuroraEnabled ? Round2(s.TitleAuroraIntensity) : null,
        TitleWave = s.TitleWaveEnabled ? true : null,
        TitleWaveIntensity = s.TitleWaveEnabled ? Round2(s.TitleWaveIntensity) : null,
        TitleWings = s.TitleWingsEnabled ? true : null,
        TitleWingsIntensity = s.TitleWingsEnabled ? Round2(s.TitleWingsIntensity) : null,
        TitleReactor = s.TitleReactorEnabled ? true : null,
        TitleReactorIntensity = s.TitleReactorEnabled ? Round2(s.TitleReactorIntensity) : null,
        HeaderPrism = s.HeaderPrismEnabled ? true : null,
        HeaderPrismIntensity = s.HeaderPrismEnabled ? Round2(s.HeaderPrismIntensity) : null,
        HeaderRipples = s.HeaderRipplesEnabled ? true : null,
        HeaderRipplesIntensity = s.HeaderRipplesEnabled ? Round2(s.HeaderRipplesIntensity) : null,
        HeaderCircuit = s.HeaderCircuitEnabled ? true : null,
        HeaderCircuitIntensity = s.HeaderCircuitEnabled ? Round2(s.HeaderCircuitIntensity) : null,
        HeaderStarlight = s.HeaderStarlightEnabled ? true : null,
        HeaderStarlightIntensity = s.HeaderStarlightEnabled ? Round2(s.HeaderStarlightIntensity) : null,
        HeaderNebula = s.HeaderNebulaEnabled ? true : null,
        HeaderNebulaIntensity = s.HeaderNebulaEnabled ? Round2(s.HeaderNebulaIntensity) : null,
        HeaderSilk = s.HeaderSilkEnabled ? true : null,
        HeaderSilkIntensity = s.HeaderSilkEnabled ? Round2(s.HeaderSilkIntensity) : null,
        HeaderPlasma = s.HeaderPlasmaEnabled ? true : null,
        HeaderPlasmaIntensity = s.HeaderPlasmaEnabled ? Round2(s.HeaderPlasmaIntensity) : null,
        HeaderBurst = s.HeaderBurstEnabled ? true : null,
        HeaderBurstIntensity = s.HeaderBurstEnabled ? Round2(s.HeaderBurstIntensity) : null,
        HeaderArc = s.HeaderArcEnabled ? true : null,
        HeaderArcIntensity = s.HeaderArcEnabled ? Round2(s.HeaderArcIntensity) : null,
        RailBeacon = s.RailBeaconEnabled ? true : null,
        RailBeaconIntensity = s.RailBeaconEnabled ? Round2(s.RailBeaconIntensity) : null,
        RailStream = s.RailStreamEnabled ? true : null,
        RailStreamIntensity = s.RailStreamEnabled ? Round2(s.RailStreamIntensity) : null,
        RailStardust = s.RailStardustEnabled ? true : null,
        RailStardustIntensity = s.RailStardustEnabled ? Round2(s.RailStardustIntensity) : null,
        RailScan = s.RailScanEnabled ? true : null,
        RailScanIntensity = s.RailScanEnabled ? Round2(s.RailScanIntensity) : null,
        RailAurora = s.RailAuroraEnabled ? true : null,
        RailAuroraIntensity = s.RailAuroraEnabled ? Round2(s.RailAuroraIntensity) : null,
        RailPulse = s.RailPulseEnabled ? true : null,
        RailPulseIntensity = s.RailPulseEnabled ? Round2(s.RailPulseIntensity) : null,
        RailPlasma = s.RailPlasmaEnabled ? true : null,
        RailPlasmaIntensity = s.RailPlasmaEnabled ? Round2(s.RailPlasmaIntensity) : null,
        RailCascade = s.RailCascadeEnabled ? true : null,
        RailCascadeIntensity = s.RailCascadeEnabled ? Round2(s.RailCascadeIntensity) : null,
        RailWings = s.RailWingsEnabled ? true : null,
        RailWingsIntensity = s.RailWingsEnabled ? Round2(s.RailWingsIntensity) : null,
        RailArc = s.RailArcEnabled ? true : null,
        RailArcIntensity = s.RailArcEnabled ? Round2(s.RailArcIntensity) : null,
        SidebarMotes = s.SidebarMotesEnabled ? true : null,
        SidebarMotesIntensity = s.SidebarMotesEnabled ? Round2(s.SidebarMotesIntensity) : null,
        SidebarGlow = s.SidebarGlowEnabled ? true : null,
        SidebarGlowIntensity = s.SidebarGlowEnabled ? Round2(s.SidebarGlowIntensity) : null,
        SidebarPrism = s.SidebarPrismEnabled ? true : null,
        SidebarPrismIntensity = s.SidebarPrismEnabled ? Round2(s.SidebarPrismIntensity) : null,
        SidebarSweep = s.SidebarSweepEnabled ? true : null,
        SidebarSweepIntensity = s.SidebarSweepEnabled ? Round2(s.SidebarSweepIntensity) : null,
        SidebarAurora = s.SidebarAuroraEnabled ? true : null,
        SidebarAuroraIntensity = s.SidebarAuroraEnabled ? Round2(s.SidebarAuroraIntensity) : null,
        SidebarNebula = s.SidebarNebulaEnabled ? true : null,
        SidebarNebulaIntensity = s.SidebarNebulaEnabled ? Round2(s.SidebarNebulaIntensity) : null,
        SidebarWaves = s.SidebarWavesEnabled ? true : null,
        SidebarWavesIntensity = s.SidebarWavesEnabled ? Round2(s.SidebarWavesIntensity) : null,
        SidebarRipples = s.SidebarRipplesEnabled ? true : null,
        SidebarRipplesIntensity = s.SidebarRipplesEnabled ? Round2(s.SidebarRipplesIntensity) : null,
        SidebarCircuit = s.SidebarCircuitEnabled ? true : null,
        SidebarCircuitIntensity = s.SidebarCircuitEnabled ? Round2(s.SidebarCircuitIntensity) : null,
        SidebarWings = s.SidebarWingsEnabled ? true : null,
        SidebarWingsIntensity = s.SidebarWingsEnabled ? Round2(s.SidebarWingsIntensity) : null,
        SidebarHud = s.SidebarHudEnabled ? true : null,
        SidebarHudIntensity = s.SidebarHudEnabled ? Round2(s.SidebarHudIntensity) : null,
        ButtonGlow = s.ButtonGlowEnabled ? true : null,
        ButtonGlowIntensity = s.ButtonGlowEnabled ? Round2(s.ButtonGlowIntensity) : null,
        ButtonSheen = s.ButtonSheenEnabled ? true : null,
        ButtonSheenIntensity = s.ButtonSheenEnabled ? Round2(s.ButtonSheenIntensity) : null,
        ButtonBounce = s.ButtonBounceEnabled ? true : null,
        ButtonBounceIntensity = s.ButtonBounceEnabled ? Round2(s.ButtonBounceIntensity) : null,
        ButtonRing = s.ButtonRingEnabled ? true : null,
        ButtonRingIntensity = s.ButtonRingEnabled ? Round2(s.ButtonRingIntensity) : null,
        ButtonPulse = s.ButtonPulseEnabled ? true : null,
        ButtonPulseIntensity = s.ButtonPulseEnabled ? Round2(s.ButtonPulseIntensity) : null,
        ButtonLift = s.ButtonLiftEnabled ? true : null,
        ButtonLiftIntensity = s.ButtonLiftEnabled ? Round2(s.ButtonLiftIntensity) : null,
        ButtonSpark = s.ButtonSparkEnabled ? true : null,
        ButtonSparkIntensity = s.ButtonSparkEnabled ? Round2(s.ButtonSparkIntensity) : null
    };

    public static string Encode(LookData data)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions);
        byte[] deflatedJson;
        using (var output = new MemoryStream())
        {
            using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
                deflate.Write(json, 0, json.Length);
            deflatedJson = output.ToArray();
        }

        byte[] payload;
        if (data.BgImageBytes is { Length: > 0 and <= MaxRawBackgroundBytes } rawBg)
        {
            payload = new byte[BinaryEnvelopeMagic.Length + 4 + deflatedJson.Length + rawBg.Length];
            BinaryEnvelopeMagic.CopyTo(payload, 0);
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4, 4), deflatedJson.Length);
            deflatedJson.CopyTo(payload, 8);
            rawBg.CopyTo(payload, 8 + deflatedJson.Length);
        }
        else
        {
            payload = deflatedJson;
        }

        string b64 = Convert.ToBase64String(payload).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return Prefix + b64;
    }

    public static string NormalizeBgFit(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "fit" => "fit",
        "stretch" => "stretch",
        "center" => "center",
        _ => "fill"
    };

    public static string Encode(AppSettings settings) => Encode(settings, null, null);

    public static string Encode(AppSettings settings, BitmapSource? backgroundImage) =>
        Encode(settings, backgroundImage, null);

    public static string Encode(AppSettings settings, BitmapSource? backgroundImage, byte[]? backgroundBytes)
    {
        var data = Capture(settings);
        byte[]? rawBytes = backgroundBytes is { Length: > 0 }
            ? backgroundBytes
            : TryLoadSavedBackgroundBytes(settings.ChatBackgroundPath);

        BitmapSource? bg = backgroundImage;
        if (bg is null && rawBytes is not null)
            bg = Images.LoadChatBackgroundFromBytes(rawBytes);
        if (bg is null && !string.IsNullOrWhiteSpace(settings.ChatBackgroundPath))
            bg = Images.LoadChatBackground(settings.ChatBackgroundPath);

        if (bg is not null || rawBytes is not null)
        {
            double opacity = double.IsFinite(settings.ChatBackgroundOpacity)
                ? Math.Clamp(settings.ChatBackgroundOpacity, .10, 1.0)
                : .26;
            data.BgOpacity = Round2(opacity);
            if (!(rawBytes is not null && TryAttachRawBackgroundBytes(data, rawBytes)) && bg is not null)
                AttachBackgroundImage(data, bg);
        }

        return Encode(data);
    }

    private static byte[]? TryLoadSavedBackgroundBytes(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            if (!File.Exists(path)) return null;
            var info = new FileInfo(path);
            if (info.Length is <= 0 or > 20 * 1024 * 1024) return null;
            return File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool TryAttachRawBackgroundBytes(LookData data, byte[] rawBytes)
    {
        if (rawBytes.Length is <= 0 or > MaxRawBackgroundBytes) return false;
        BitmapImage? probe = Images.LoadChatBackgroundFromBytes(rawBytes);
        if (probe is null || probe.PixelWidth <= 0 || probe.PixelHeight <= 0 ||
            probe.PixelWidth > MaxBackgroundPixelDimension || probe.PixelHeight > MaxBackgroundPixelDimension)
            return false;
        data.BgImage = null;
        data.BgImageBytes = rawBytes;
        if (Encode(data).Length <= ShareableCodeTargetLength) return true;
        if (Encode(data).Length <= MaxCodeLength) return true;
        data.BgImageBytes = null;
        return false;
    }

    private static void AttachBackgroundImage(LookData data, BitmapSource source)
    {
        if (source.PixelWidth <= 0 || source.PixelHeight <= 0) return;

        foreach (byte[] candidate in EncodeBackgroundCandidates(source))
        {
            if (candidate.Length is <= 0 or > MaxRawBackgroundBytes) continue;
            data.BgImage = null;
            data.BgImageBytes = candidate;
            string encoded = Encode(data);
            if (encoded.Length <= ShareableCodeTargetLength) return;
        }

        // Last-chance fit under hard MaxCodeLength if other look properties were exceptionally dense.
        foreach (byte[] candidate in EncodeBackgroundCandidates(source).Reverse())
        {
            if (candidate.Length is <= 0 or > MaxRawBackgroundBytes) continue;
            data.BgImage = null;
            data.BgImageBytes = candidate;
            if (Encode(data).Length <= MaxCodeLength) return;
        }

        data.BgImageBytes = null;
    }

    private static IEnumerable<byte[]> EncodeBackgroundCandidates(BitmapSource source)
    {
        // Preserve full-resolution lossless PNG whenever it fits within the raw payload budget.
        byte[] png = EncodePngBytes(source);
        if (png.Length <= MaxRawBackgroundBytes)
            yield return png;

        BitmapSource opaque = FlattenToOpaqueBitmap(source);
        foreach (var (maxSide, quality) in new[]
        {
            (0, 95),
            (0, 92),
            (0, 88),
            (0, 84),
            (0, 78),
            (0, 72),
            (2560, 90),
            (2048, 88),
            (1920, 86),
            (1600, 82),
            (1280, 76),
            (960, 70),
            (800, 62)
        })
        {
            BitmapSource scaled = maxSide > 0 ? (TryScaleImage(opaque, maxSide) ?? opaque) : opaque;
            byte[] jpeg = EncodeJpegBytes(scaled, quality);
            if (jpeg.Length <= MaxRawBackgroundBytes)
                yield return jpeg;
        }
    }

    private static BitmapSource? TryScaleImage(BitmapSource source, int maxSide)
    {
        int w = source.PixelWidth;
        int h = source.PixelHeight;
        if (w <= 0 || h <= 0) return null;
        int longest = Math.Max(w, h);
        if (longest <= maxSide) return source;
        double scale = (double)maxSide / longest;
        var scaled = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        scaled.Freeze();
        return scaled;
    }

    private static BitmapSource FlattenToOpaqueBitmap(BitmapSource source)
    {
        if (source.Format == PixelFormats.Bgr32 || source.Format == PixelFormats.Bgr24) return source;
        Color backdrop = Color.FromRgb(0x14, 0x18, 0x1F);
        if (System.Windows.Application.Current?.Resources["Canvas"] is SolidColorBrush canvasBrush)
            backdrop = canvasBrush.Color;

        int w = Math.Max(1, source.PixelWidth);
        int h = Math.Max(1, source.PixelHeight);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(backdrop), null, new Rect(0, 0, w, h));
            dc.DrawImage(source, new Rect(0, 0, w, h));
        }
        var flattened = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        flattened.Render(visual);
        var bgr = new FormatConvertedBitmap(flattened, PixelFormats.Bgr32, null, 0);
        bgr.Freeze();
        return bgr;
    }

    private static byte[] EncodePngBytes(BitmapSource source)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    private static byte[] EncodeJpegBytes(BitmapSource source, int quality)
    {
        var encoder = new JpegBitmapEncoder { QualityLevel = Math.Clamp(quality, 10, 95) };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    public static (BitmapImage? StaticBitmap, byte[]? RawBytes, string Extension, bool IsAnimatedGif) TryDecodeBackgroundRaw(LookData data)
    {
        byte[]? bytes = null;
        if (data.BgImageBytes is { Length: > 0 and <= MaxRawBackgroundBytes })
        {
            bytes = data.BgImageBytes;
        }
        else if (!string.IsNullOrWhiteSpace(data.BgImage) && data.BgImage.Length <= MaxLegacyBackgroundImageChars)
        {
            try { bytes = Convert.FromBase64String(data.BgImage); }
            catch (FormatException) { return (null, null, ".png", false); }
        }
        if (bytes is null || bytes.Length == 0 || bytes.Length > MaxRawBackgroundBytes)
            return (null, null, ".png", false);

        BitmapImage? image = Images.LoadChatBackgroundFromBytes(bytes);
        if (image is null || image.PixelWidth <= 0 || image.PixelHeight <= 0 ||
            image.PixelWidth > MaxBackgroundPixelDimension || image.PixelHeight > MaxBackgroundPixelDimension)
            return (null, null, ".png", false);
        string ext = Images.DetectImageExtension(bytes);
        bool isGif = Images.HasGifSignature(bytes) && AnimatedGifSequence.TryLoadFromBytes(bytes) is not null;
        return (image, bytes, ext, isGif);
    }

    public static (BitmapImage? StaticBitmap, byte[]? GifBytes) TryDecodeBackground(LookData data)
    {
        var (image, raw, _, isGif) = TryDecodeBackgroundRaw(data);
        return (image, isGif ? raw : null);
    }

    public static BitmapImage? TryDecodeBackgroundImage(LookData data) => TryDecodeBackgroundRaw(data).StaticBitmap;

    [GeneratedRegex(@"CYDLAN1:[A-Za-z0-9\-_]+")]
    private static partial Regex LookCodeRegex();

    public static bool TryExtractLookCode(string? text, out string code, out LookData look, out string caption)
    {
        code = "";
        look = new LookData();
        caption = "";
        if (string.IsNullOrWhiteSpace(text) || !text.Contains(Prefix, StringComparison.Ordinal)) return false;

        foreach (Match match in LookCodeRegex().Matches(text))
        {
            if (TryDecode(match.Value, out look))
            {
                code = match.Value;
                string before = text[..match.Index].Trim();
                string after = text[(match.Index + match.Length)..].Trim();
                caption = before.Length > 0 && after.Length > 0 ? before + "\n" + after : before.Length > 0 ? before : after;
                return true;
            }
        }
        return false;
    }

    public static bool TryDecode(string? code, out LookData data)
    {
        data = new LookData();
        if (string.IsNullOrWhiteSpace(code)) return false;
        string trimmed = code.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal) || trimmed.Length > MaxCodeLength) return false;
        string payload = trimmed[Prefix.Length..].Replace('-', '+').Replace('_', '/');
        int mod = payload.Length % 4;
        if (mod == 1) return false;
        if (mod > 0) payload += new string('=', 4 - mod);
        try
        {
            byte[] rawPayload = Convert.FromBase64String(payload);
            byte[]? bgBytes = null;
            ReadOnlyMemory<byte> deflateSlice;

            if (rawPayload.Length >= 8 && rawPayload.AsSpan(0, 4).SequenceEqual(BinaryEnvelopeMagic))
            {
                int jsonLen = BinaryPrimitives.ReadInt32LittleEndian(rawPayload.AsSpan(4, 4));
                if (jsonLen <= 0 || 8 + jsonLen > rawPayload.Length) return false;
                deflateSlice = rawPayload.AsMemory(8, jsonLen);
                int bgLen = rawPayload.Length - (8 + jsonLen);
                if (bgLen > MaxRawBackgroundBytes) return false;
                if (bgLen > 0) bgBytes = rawPayload[(8 + jsonLen)..];
            }
            else
            {
                deflateSlice = rawPayload;
            }

            using var input = new MemoryStream(deflateSlice.ToArray(), writable: false);
            using var deflate = new DeflateStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            byte[] buffer = new byte[4096];
            int read;
            while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (output.Length + read > MaxDecompressedBytes) return false;
                output.Write(buffer, 0, read);
            }
            var parsed = JsonSerializer.Deserialize<LookData>(output.ToArray(), JsonOptions);
            if (parsed is null) return false;
            if (bgBytes is not null) parsed.BgImageBytes = bgBytes;
            data = parsed;
            return true;
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or JsonException)
        {
            return false;
        }
    }

    public static void Apply(LookData d, AppSettings s)
    {
        ResetDefaults(s);
        s.Theme = ThemeManager.Normalize(d.Theme);
        s.ThemeDetailsEnabled = d.ThemeDetails == true;
        s.ColorFinish = Desktop.ColorFinish.Normalize(d.ColorFinish);
        s.ColorFinishIntensity = ClampUnit(d.ColorFinishIntensity, .65);
        s.CustomAccentColor = AppearanceOptions.NormalizeHex(d.Accent);
        s.CustomEffectColor = AppearanceOptions.NormalizeHex(d.EffectColor);
        s.CustomOutgoingBubbleColor = AppearanceOptions.NormalizeHex(d.OutBubble);
        s.CustomIncomingBubbleColor = AppearanceOptions.NormalizeHex(d.InBubble);
        s.CustomTitleColor = AppearanceOptions.NormalizeHex(d.TitleColor);
        s.CustomHeaderColor = AppearanceOptions.NormalizeHex(d.HeaderColor);
        s.CustomRailColor = AppearanceOptions.NormalizeHex(d.RailColor);
        s.CustomSidebarColor = AppearanceOptions.NormalizeHex(d.SidebarColor);
        s.ChatSurfaceMode = AppearanceOptions.NormalizeChatSurfaceMode(d.ChatSurface);
        s.CustomChatBackgroundColor = AppearanceOptions.NormalizeHex(d.ChatBg);
        s.SceneEffects = d.SceneEffects is { Count: > 0 }
            ? SceneEffectCatalog.NormalizeList(d.SceneEffects.Select(e => new SceneEffectItem
            {
                Kind = e.Kind,
                Zone = e.Zone,
                X = e.X,
                Y = e.Y,
                Scale = e.Scale ?? 1.0,
                Opacity = e.Opacity ?? .90,
                Speed = e.Speed ?? 1.0,
                Rotation = e.Rot ?? 0,
                FlipX = e.Flip == true,
                ColorHex = e.Color ?? "",
                Seed = e.Seed ?? 0
            }))
            : [];
        s.BubbleStyle = AppearanceOptions.NormalizeBubbleStyle(d.BubbleStyle);
        s.BubbleShape = AppearanceOptions.NormalizeBubbleShape(d.BubbleShape);
        s.ChatDensity = AppearanceOptions.NormalizeChatDensity(d.ChatDensity);
        s.ChatCanvasGradient = ChatCanvasOverlay.Normalize(d.CanvasGradient);
        s.ChatCanvasGradientIntensity = ClampUnit(d.CanvasGradientIntensity, .55);
        s.SeamlessComposerEnabled = d.SeamlessComposer == true;
        s.ChatBackgroundBlur = Math.Clamp(d.BgBlur ?? 0, 0, 24);
        s.ChatBackgroundOpacity = d.BgOpacity is { } bo && double.IsFinite(bo) ? Math.Clamp(bo, .10, 1.0) : .26;
        s.ChatBackgroundTransition = BackgroundSideTransition.Normalize(d.BgFade);
        s.ChatBackgroundTransitionStrength = ClampUnit(d.BgFadeStrength, .55);
        s.ChatBackgroundDim = d.BgDim is { } dim && double.IsFinite(dim) ? Math.Clamp(dim, 0, .80) : 0;
        s.ChatBackgroundScale = d.BgScale is { } sc && double.IsFinite(sc) ? Math.Clamp(sc, 1.0, 1.6) : 1.0;
        s.ChatBackgroundFit = NormalizeBgFit(d.BgFit);
        s.ChatBackgroundAnchor = BackgroundAnchor.Normalize(d.BgAnchor);
        s.ChatBackgroundGrayscale = d.BgGrayscale == true;
        s.AnimateWhenUnfocused = d.AnimUnfocused == true;
        s.CornerStyle = AppearanceOptions.NormalizeCornerStyle(d.CornerStyle);
        s.AvatarShape = AppearanceOptions.NormalizeAvatarShape(d.AvatarShape);
        s.OnlineRingEnabled = d.OnlineRing == true;
        s.UiFont = (d.UiFont ?? "").Trim();
        s.MessageFont = string.IsNullOrWhiteSpace(d.MsgFont) ? "Segoe UI Variable Text" : d.MsgFont.Trim();
        s.MessageFontSize = d.MsgSize is "small" or "large" ? d.MsgSize : "medium";
        s.MessageFontSizePx = d.MsgSizePx is { } px && double.IsFinite(px) ? Math.Clamp(Math.Round(px), 11, 22) : null;
        s.WindowOpacity = double.IsFinite(d.WindowOpacity ?? 1) ? Math.Clamp(d.WindowOpacity ?? 1.0, .80, 1.0) : 1.0;
        s.EffectSpeed = double.IsFinite(d.EffectSpeed ?? 1) ? Math.Clamp(d.EffectSpeed ?? 1.0, .4, 2.0) : 1.0;
        s.MessageAnimation = MessageMotion.Normalize(d.MsgAnim);
        s.ChromeTexture = ChromeTexture.Normalize(d.ChromeTexture);
        s.ChromeTextureIntensity = ClampUnit(d.ChromeTextureIntensity, .65);
        s.TargetAura = TargetAura.Normalize(d.TargetAura);
        s.TargetAuraIntensity = ClampUnit(d.TargetAuraIntensity, .70);
        s.AuraSelectedModuleEnabled = d.AuraModule ?? true;
        s.AuraSelectedPersonEnabled = d.AuraPerson ?? true;
        s.AuraHighlightButtonsEnabled = d.AuraButtons ?? true;
        s.TypingEffect = ChatEffects.Normalize(d.TypingEffect, typing: true);
        s.TypingIntensity = d.TypingIntensity is { } ti ? ClampUnit(ti, .75) : null;
        s.InkBloomIntensity = ClampUnit(d.InkBloomIntensity, .65);
        s.ClickEffect = ChatEffects.Normalize(d.ClickEffect);
        s.ClickIntensity = d.ClickIntensity is { } ci ? ClampUnit(ci, .75) : null;
        s.SendPulseEnabled = d.SendPulse == true;
        s.SendPulseIntensity = ClampUnit(d.SendPulseIntensity, .65);
        s.SteampunkEngineEnabled = d.Engine == true;
        s.EngineIntensity = ClampUnit(d.EngineIntensity, .85);
        s.SakuraPetalsEnabled = d.Petals == true;
        s.PetalIntensity = ClampUnit(d.PetalIntensity, .75);
        s.FirefliesEnabled = d.Fireflies == true;
        s.FireflyIntensity = ClampUnit(d.FireflyIntensity, .65);
        s.RainEnabled = d.Rain == true;
        s.RainIntensity = ClampUnit(d.RainIntensity, .65);
        s.SnowEnabled = d.Snow == true;
        s.SnowIntensity = ClampUnit(d.SnowIntensity, .65);
        s.StarfieldEnabled = d.Starfield == true;
        s.StarfieldIntensity = ClampUnit(d.StarfieldIntensity, .65);
        s.BubblesEnabled = d.Bubbles == true;
        s.BubblesIntensity = ClampUnit(d.BubblesIntensity, .65);
        s.EmbersEnabled = d.Embers == true;
        s.EmbersIntensity = ClampUnit(d.EmbersIntensity, .65);
        s.MatrixEnabled = d.Matrix == true;
        s.MatrixIntensity = ClampUnit(d.MatrixIntensity, .65);
        s.ConstellationEnabled = d.Constellation == true;
        s.ConstellationIntensity = ClampUnit(d.ConstellationIntensity, .65);
        s.BokehEnabled = d.Bokeh == true;
        s.BokehIntensity = ClampUnit(d.BokehIntensity, .65);
        s.WingPlumesEnabled = d.WingPlumes == true;
        s.WingPlumesIntensity = ClampUnit(d.WingPlumesIntensity, .65);
        s.RepulsorEnabled = d.Repulsor == true;
        s.RepulsorIntensity = ClampUnit(d.RepulsorIntensity, .65);
        s.AmbientOnSidebarEnabled = d.AmbientSidebar == true;
        s.HeaderAuroraEnabled = d.HeaderAurora == true;
        s.HeaderAuroraIntensity = ClampUnit(d.HeaderAuroraIntensity, .65);
        s.TitleSparklesEnabled = d.TitleSparkles == true;
        s.TitleSparklesIntensity = ClampUnit(d.TitleSparklesIntensity, .65);
        s.HeaderPulseEnabled = d.HeaderPulse == true;
        s.HeaderPulseIntensity = ClampUnit(d.HeaderPulseIntensity, .65);
        s.TitleShimmerEnabled = d.TitleShimmer == true;
        s.TitleShimmerIntensity = ClampUnit(d.TitleShimmerIntensity, .65);
        s.TitleCometEnabled = d.TitleComet == true;
        s.TitleFx = BandEffects.Normalize(d.TitleFx);
        s.TitleFxIntensity = ClampUnit(d.TitleFxIntensity, .65);
        s.HeaderFx = BandEffects.Normalize(d.HeaderFx);
        s.HeaderFxIntensity = ClampUnit(d.HeaderFxIntensity, .65);
        s.TextureMotionEnabled = d.TextureMotion == true;
        s.AmbientFx = AmbientFxCatalog.Normalize(d.AmbientFx);
        s.AmbientFxIntensity = ClampUnit(d.AmbientFxIntensity, .65);
        s.RailFx = PanelFxCatalog.Normalize(d.RailFx);
        s.RailFxIntensity = ClampUnit(d.RailFxIntensity, .65);
        s.SidebarFx = PanelFxCatalog.Normalize(d.SidebarFx);
        s.SidebarFxIntensity = ClampUnit(d.SidebarFxIntensity, .65);
        s.AuraOverflowEnabled = d.AuraOverflow == true;
        s.WordPopColor = AppearanceOptions.NormalizeHex(d.WordPopColor);
        s.HoverEffect = InteractionEffects.NormalizeHover(d.HoverEffect);
        s.HoverIntensity = ClampUnit(d.HoverIntensity, .65);
        s.CursorEffect = InteractionEffects.NormalizeCursor(d.CursorEffect);
        s.CursorIntensity = ClampUnit(d.CursorIntensity, .65);
        s.SolidComposerEnabled = d.SolidComposer == true;
        s.TitleCometIntensity = ClampUnit(d.TitleCometIntensity, .65);
        s.TitleEqualizerEnabled = d.TitleEqualizer == true;
        s.TitleEqualizerIntensity = ClampUnit(d.TitleEqualizerIntensity, .65);
        s.TitleLaserEnabled = d.TitleLaser == true;
        s.TitleLaserIntensity = ClampUnit(d.TitleLaserIntensity, .65);
        s.TitleAuroraEnabled = d.TitleAurora == true;
        s.TitleAuroraIntensity = ClampUnit(d.TitleAuroraIntensity, .65);
        s.TitleWaveEnabled = d.TitleWave == true;
        s.TitleWaveIntensity = ClampUnit(d.TitleWaveIntensity, .65);
        s.TitleWingsEnabled = d.TitleWings == true;
        s.TitleWingsIntensity = ClampUnit(d.TitleWingsIntensity, .65);
        s.TitleReactorEnabled = d.TitleReactor == true;
        s.TitleReactorIntensity = ClampUnit(d.TitleReactorIntensity, .65);
        s.HeaderPrismEnabled = d.HeaderPrism == true;
        s.HeaderPrismIntensity = ClampUnit(d.HeaderPrismIntensity, .65);
        s.HeaderRipplesEnabled = d.HeaderRipples == true;
        s.HeaderRipplesIntensity = ClampUnit(d.HeaderRipplesIntensity, .65);
        s.HeaderCircuitEnabled = d.HeaderCircuit == true;
        s.HeaderCircuitIntensity = ClampUnit(d.HeaderCircuitIntensity, .65);
        s.HeaderStarlightEnabled = d.HeaderStarlight == true;
        s.HeaderStarlightIntensity = ClampUnit(d.HeaderStarlightIntensity, .65);
        s.HeaderNebulaEnabled = d.HeaderNebula == true;
        s.HeaderNebulaIntensity = ClampUnit(d.HeaderNebulaIntensity, .65);
        s.HeaderSilkEnabled = d.HeaderSilk == true;
        s.HeaderSilkIntensity = ClampUnit(d.HeaderSilkIntensity, .65);
        s.HeaderPlasmaEnabled = d.HeaderPlasma == true;
        s.HeaderPlasmaIntensity = ClampUnit(d.HeaderPlasmaIntensity, .65);
        s.HeaderBurstEnabled = d.HeaderBurst == true;
        s.HeaderBurstIntensity = ClampUnit(d.HeaderBurstIntensity, .65);
        s.HeaderArcEnabled = d.HeaderArc == true;
        s.HeaderArcIntensity = ClampUnit(d.HeaderArcIntensity, .65);
        s.RailBeaconEnabled = d.RailBeacon == true;
        s.RailBeaconIntensity = ClampUnit(d.RailBeaconIntensity, .65);
        s.RailStreamEnabled = d.RailStream == true;
        s.RailStreamIntensity = ClampUnit(d.RailStreamIntensity, .65);
        s.RailStardustEnabled = d.RailStardust == true;
        s.RailStardustIntensity = ClampUnit(d.RailStardustIntensity, .65);
        s.RailScanEnabled = d.RailScan == true;
        s.RailScanIntensity = ClampUnit(d.RailScanIntensity, .65);
        s.RailAuroraEnabled = d.RailAurora == true;
        s.RailAuroraIntensity = ClampUnit(d.RailAuroraIntensity, .65);
        s.RailPulseEnabled = d.RailPulse == true;
        s.RailPulseIntensity = ClampUnit(d.RailPulseIntensity, .65);
        s.RailPlasmaEnabled = d.RailPlasma == true;
        s.RailPlasmaIntensity = ClampUnit(d.RailPlasmaIntensity, .65);
        s.RailCascadeEnabled = d.RailCascade == true;
        s.RailCascadeIntensity = ClampUnit(d.RailCascadeIntensity, .65);
        s.RailWingsEnabled = d.RailWings == true;
        s.RailWingsIntensity = ClampUnit(d.RailWingsIntensity, .65);
        s.RailArcEnabled = d.RailArc == true;
        s.RailArcIntensity = ClampUnit(d.RailArcIntensity, .65);
        s.SidebarMotesEnabled = d.SidebarMotes == true;
        s.SidebarMotesIntensity = ClampUnit(d.SidebarMotesIntensity, .65);
        s.SidebarGlowEnabled = d.SidebarGlow == true;
        s.SidebarGlowIntensity = ClampUnit(d.SidebarGlowIntensity, .65);
        s.SidebarPrismEnabled = d.SidebarPrism == true;
        s.SidebarPrismIntensity = ClampUnit(d.SidebarPrismIntensity, .65);
        s.SidebarSweepEnabled = d.SidebarSweep == true;
        s.SidebarSweepIntensity = ClampUnit(d.SidebarSweepIntensity, .65);
        s.SidebarAuroraEnabled = d.SidebarAurora == true;
        s.SidebarAuroraIntensity = ClampUnit(d.SidebarAuroraIntensity, .65);
        s.SidebarNebulaEnabled = d.SidebarNebula == true;
        s.SidebarNebulaIntensity = ClampUnit(d.SidebarNebulaIntensity, .65);
        s.SidebarWavesEnabled = d.SidebarWaves == true;
        s.SidebarWavesIntensity = ClampUnit(d.SidebarWavesIntensity, .65);
        s.SidebarRipplesEnabled = d.SidebarRipples == true;
        s.SidebarRipplesIntensity = ClampUnit(d.SidebarRipplesIntensity, .65);
        s.SidebarCircuitEnabled = d.SidebarCircuit == true;
        s.SidebarCircuitIntensity = ClampUnit(d.SidebarCircuitIntensity, .65);
        s.SidebarWingsEnabled = d.SidebarWings == true;
        s.SidebarWingsIntensity = ClampUnit(d.SidebarWingsIntensity, .65);
        s.SidebarHudEnabled = d.SidebarHud == true;
        s.SidebarHudIntensity = ClampUnit(d.SidebarHudIntensity, .65);
        s.ButtonGlowEnabled = d.ButtonGlow == true;
        s.ButtonGlowIntensity = ClampUnit(d.ButtonGlowIntensity, .65);
        s.ButtonSheenEnabled = d.ButtonSheen == true;
        s.ButtonSheenIntensity = ClampUnit(d.ButtonSheenIntensity, .65);
        s.ButtonBounceEnabled = d.ButtonBounce == true;
        s.ButtonBounceIntensity = ClampUnit(d.ButtonBounceIntensity, .65);
        s.ButtonRingEnabled = d.ButtonRing == true;
        s.ButtonRingIntensity = ClampUnit(d.ButtonRingIntensity, .65);
        s.ButtonPulseEnabled = d.ButtonPulse == true;
        s.ButtonPulseIntensity = ClampUnit(d.ButtonPulseIntensity, .65);
        s.ButtonLiftEnabled = d.ButtonLift == true;
        s.ButtonLiftIntensity = ClampUnit(d.ButtonLiftIntensity, .65);
        s.ButtonSparkEnabled = d.ButtonSpark == true;
        s.ButtonSparkIntensity = ClampUnit(d.ButtonSparkIntensity, .65);
    }

    public static void ResetDefaults(AppSettings s)
    {
        s.ThemeDetailsEnabled = false;
        s.ColorFinish = Desktop.ColorFinish.Off;
        s.ColorFinishIntensity = .65;
        s.CustomAccentColor = "";
        s.CustomEffectColor = "";
        s.CustomOutgoingBubbleColor = "";
        s.CustomIncomingBubbleColor = "";
        s.CustomTitleColor = "";
        s.CustomHeaderColor = "";
        s.CustomRailColor = "";
        s.CustomSidebarColor = "";
        s.ChatSurfaceMode = AppearanceOptions.ChatSurfaceSeparate;
        s.CustomChatBackgroundColor = "";
        s.SceneEffects = [];
        s.BubbleStyle = AppearanceOptions.BubbleSoft;
        s.BubbleShape = AppearanceOptions.Default;
        s.ChatDensity = AppearanceOptions.DensityCozy;
        s.MessageFont = "Segoe UI Variable Text";
        s.MessageFontSize = "medium";
        s.MessageFontSizePx = null;
        s.ChatCanvasGradient = ChatCanvasOverlay.Off;
        s.ChatCanvasGradientIntensity = .55;
        s.SeamlessComposerEnabled = false;
        s.ChatBackgroundBlur = 0;
        s.ChatBackgroundOpacity = .26;
        s.ChatBackgroundTransition = BackgroundSideTransition.Off;
        s.ChatBackgroundTransitionStrength = .55;
        s.ChatBackgroundDim = 0;
        s.ChatBackgroundScale = 1.0;
        s.ChatBackgroundFit = "fill";
        s.ChatBackgroundAnchor = BackgroundAnchor.Center;
        s.ChatBackgroundGrayscale = false;
        s.AnimateWhenUnfocused = false;
        s.CornerStyle = AppearanceOptions.Default;
        s.AvatarShape = AppearanceOptions.Default;
        s.OnlineRingEnabled = false;
        s.UiFont = "";
        s.WindowOpacity = 1.0;
        s.EffectSpeed = 1.0;
        s.MessageAnimation = MessageMotion.Off;
        s.ChromeTexture = ChromeTexture.Off;
        s.ChromeTextureIntensity = .65;
        s.TargetAura = TargetAura.Off;
        s.TargetAuraIntensity = .70;
        s.AuraSelectedModuleEnabled = true;
        s.AuraSelectedPersonEnabled = true;
        s.AuraHighlightButtonsEnabled = true;
        s.TypingEffect = "off";
        s.TypingIntensity = null;
        s.ClickEffect = "off";
        s.ClickIntensity = null;
        s.InkBloomIntensity = .65;
        s.SendPulseEnabled = false;
        s.SendPulseIntensity = .65;
        s.SteampunkEngineEnabled = false;
        s.EngineIntensity = .85;
        s.SakuraPetalsEnabled = false;
        s.PetalIntensity = .75;
        s.FirefliesEnabled = false;
        s.FireflyIntensity = .65;
        s.RainEnabled = false;
        s.RainIntensity = .65;
        s.SnowEnabled = false;
        s.SnowIntensity = .65;
        s.StarfieldEnabled = false;
        s.StarfieldIntensity = .65;
        s.BubblesEnabled = false;
        s.BubblesIntensity = .65;
        s.EmbersEnabled = false;
        s.EmbersIntensity = .65;
        s.MatrixEnabled = false;
        s.MatrixIntensity = .65;
        s.ConstellationEnabled = false;
        s.ConstellationIntensity = .65;
        s.BokehEnabled = false;
        s.BokehIntensity = .65;
        s.WingPlumesEnabled = false;
        s.WingPlumesIntensity = .65;
        s.RepulsorEnabled = false;
        s.RepulsorIntensity = .65;
        s.AmbientOnSidebarEnabled = false;
        s.HeaderAuroraEnabled = false;
        s.HeaderAuroraIntensity = .65;
        s.TitleSparklesEnabled = false;
        s.TitleSparklesIntensity = .65;
        s.HeaderPulseEnabled = false;
        s.HeaderPulseIntensity = .65;
        s.TitleShimmerEnabled = false;
        s.TitleShimmerIntensity = .65;
        s.TitleCometEnabled = false;
        s.TitleFx = [];
        s.TitleFxIntensity = .65;
        s.HeaderFx = [];
        s.HeaderFxIntensity = .65;
        s.TextureMotionEnabled = false;
        s.AmbientFx = [];
        s.AmbientFxIntensity = .65;
        s.RailFx = [];
        s.RailFxIntensity = .65;
        s.SidebarFx = [];
        s.SidebarFxIntensity = .65;
        s.AuraOverflowEnabled = false;
        s.WordPopColor = "";
        s.HoverEffect = "off";
        s.HoverIntensity = .65;
        s.CursorEffect = "off";
        s.CursorIntensity = .65;
        s.SolidComposerEnabled = false;
        s.TitleCometIntensity = .65;
        s.TitleEqualizerEnabled = false;
        s.TitleEqualizerIntensity = .65;
        s.TitleLaserEnabled = false;
        s.TitleLaserIntensity = .65;
        s.TitleAuroraEnabled = false;
        s.TitleAuroraIntensity = .65;
        s.TitleWaveEnabled = false;
        s.TitleWaveIntensity = .65;
        s.TitleWingsEnabled = false;
        s.TitleWingsIntensity = .65;
        s.TitleReactorEnabled = false;
        s.TitleReactorIntensity = .65;
        s.HeaderPrismEnabled = false;
        s.HeaderPrismIntensity = .65;
        s.HeaderRipplesEnabled = false;
        s.HeaderRipplesIntensity = .65;
        s.HeaderCircuitEnabled = false;
        s.HeaderCircuitIntensity = .65;
        s.HeaderStarlightEnabled = false;
        s.HeaderStarlightIntensity = .65;
        s.HeaderNebulaEnabled = false;
        s.HeaderNebulaIntensity = .65;
        s.HeaderSilkEnabled = false;
        s.HeaderSilkIntensity = .65;
        s.HeaderPlasmaEnabled = false;
        s.HeaderPlasmaIntensity = .65;
        s.HeaderBurstEnabled = false;
        s.HeaderBurstIntensity = .65;
        s.HeaderArcEnabled = false;
        s.HeaderArcIntensity = .65;
        s.RailBeaconEnabled = false;
        s.RailBeaconIntensity = .65;
        s.RailStreamEnabled = false;
        s.RailStreamIntensity = .65;
        s.RailStardustEnabled = false;
        s.RailStardustIntensity = .65;
        s.RailScanEnabled = false;
        s.RailScanIntensity = .65;
        s.RailAuroraEnabled = false;
        s.RailAuroraIntensity = .65;
        s.RailPulseEnabled = false;
        s.RailPulseIntensity = .65;
        s.RailPlasmaEnabled = false;
        s.RailPlasmaIntensity = .65;
        s.RailCascadeEnabled = false;
        s.RailCascadeIntensity = .65;
        s.RailWingsEnabled = false;
        s.RailWingsIntensity = .65;
        s.RailArcEnabled = false;
        s.RailArcIntensity = .65;
        s.SidebarMotesEnabled = false;
        s.SidebarMotesIntensity = .65;
        s.SidebarGlowEnabled = false;
        s.SidebarGlowIntensity = .65;
        s.SidebarPrismEnabled = false;
        s.SidebarPrismIntensity = .65;
        s.SidebarSweepEnabled = false;
        s.SidebarSweepIntensity = .65;
        s.SidebarAuroraEnabled = false;
        s.SidebarAuroraIntensity = .65;
        s.SidebarNebulaEnabled = false;
        s.SidebarNebulaIntensity = .65;
        s.SidebarWavesEnabled = false;
        s.SidebarWavesIntensity = .65;
        s.SidebarRipplesEnabled = false;
        s.SidebarRipplesIntensity = .65;
        s.SidebarCircuitEnabled = false;
        s.SidebarCircuitIntensity = .65;
        s.SidebarWingsEnabled = false;
        s.SidebarWingsIntensity = .65;
        s.SidebarHudEnabled = false;
        s.SidebarHudIntensity = .65;
        s.ButtonGlowEnabled = false;
        s.ButtonGlowIntensity = .65;
        s.ButtonSheenEnabled = false;
        s.ButtonSheenIntensity = .65;
        s.ButtonBounceEnabled = false;
        s.ButtonBounceIntensity = .65;
        s.ButtonRingEnabled = false;
        s.ButtonRingIntensity = .65;
        s.ButtonPulseEnabled = false;
        s.ButtonPulseIntensity = .65;
        s.ButtonLiftEnabled = false;
        s.ButtonLiftIntensity = .65;
        s.ButtonSparkEnabled = false;
        s.ButtonSparkIntensity = .65;
    }

    public static LookData Randomize(Random? random = null)
    {
        var rng = random ?? Random.Shared;
        var themes = ThemeManager.Catalog.Where(t => !t.IsSystem).Select(t => t.Tag).ToArray();
        string theme = themes[rng.Next(themes.Length)];
        string[] textures = ChromeTexture.Catalog.Select(t => t.Value).ToArray();
        string[] finishes = Desktop.ColorFinish.Catalog.Select(f => f.Value).ToArray();
        string[] bubbleStyles = [AppearanceOptions.BubbleSoft, AppearanceOptions.BubbleSolid, AppearanceOptions.BubbleOutlined, AppearanceOptions.BubbleGlass, AppearanceOptions.BubbleGradient, AppearanceOptions.BubbleMinimal, AppearanceOptions.BubbleMecha, AppearanceOptions.BubbleReactor];
        string[] bubbleShapes = [AppearanceOptions.Default, AppearanceOptions.ShapeSubtle, AppearanceOptions.ShapeRounded, AppearanceOptions.ShapePill, AppearanceOptions.ShapeTail];
        string[] gradients = [ChatCanvasOverlay.Off, ChatCanvasOverlay.Vignette, ChatCanvasOverlay.Spotlight, ChatCanvasOverlay.Mesh, ChatCanvasOverlay.Diagonal, ChatCanvasOverlay.Aurora, ChatCanvasOverlay.FullBurst, ChatCanvasOverlay.ArcCore];
        string[] auras = TargetAura.Catalog.Select(a => a.Value).ToArray();
        string[] anims = [MessageMotion.Off, MessageMotion.Fade, MessageMotion.Slide, MessageMotion.Pop];
        string[] avatars = [AppearanceOptions.Default, AppearanceOptions.AvatarCircle, AppearanceOptions.AvatarSquircle, AppearanceOptions.AvatarRounded];

        var d = new LookData
        {
            Theme = theme,
            ThemeDetails = rng.Next(2) == 0 ? true : null,
            ColorFinish = rng.Next(2) == 0 ? NonDefault(finishes[rng.Next(finishes.Length)], Desktop.ColorFinish.Off) : null,
            ColorFinishIntensity = .65,
            BubbleStyle = bubbleStyles[rng.Next(bubbleStyles.Length)],
            BubbleShape = bubbleShapes[rng.Next(bubbleShapes.Length)],
            CanvasGradient = gradients[rng.Next(gradients.Length)],
            CanvasGradientIntensity = .55,
            SeamlessComposer = rng.Next(2) == 0 ? true : null,
            ChromeTexture = textures[rng.Next(textures.Length)],
            ChromeTextureIntensity = .65,
            TargetAura = auras[rng.Next(auras.Length)],
            TargetAuraIntensity = .70,
            AuraModule = true,
            AuraPerson = true,
            AuraButtons = true,
            AvatarShape = avatars[rng.Next(avatars.Length)],
            OnlineRing = rng.Next(3) == 0 ? true : null,
            MsgAnim = anims[rng.Next(anims.Length)],
            EffectSpeed = Math.Round(.7 + rng.NextDouble() * .6, 2),
            ButtonGlow = rng.Next(2) == 0 ? true : null,
            ButtonBounce = rng.Next(2) == 0 ? true : null,
            ButtonLift = rng.Next(3) == 0 ? true : null,
            ButtonSpark = rng.Next(3) == 0 ? true : null,
            ButtonRing = rng.Next(3) == 0 ? true : null
        };

        // Pick one ambient effect cleanly so random looks stay tasteful and legible.
        switch (rng.Next(12))
        {
            case 0: d.Petals = true; break;
            case 1: d.Fireflies = true; break;
            case 2: d.Rain = true; break;
            case 3: d.Snow = true; break;
            case 4: d.Starfield = true; break;
            case 5: d.Bubbles = true; break;
            case 6: d.Embers = true; break;
            case 7: d.Matrix = true; break;
            case 8: d.Constellation = true; break;
            case 9: d.Bokeh = true; break;
            case 10: d.WingPlumes = true; break;
            case 11: d.Repulsor = true; break;
        }
        switch (rng.Next(10))
        {
            case 0: d.TitleSparkles = true; break;
            case 1: d.TitleShimmer = true; break;
            case 2: d.TitleComet = true; break;
            case 3: d.TitleEqualizer = true; break;
            case 4: d.TitleLaser = true; break;
            case 5: d.TitleAurora = true; break;
            case 6: d.TitleWave = true; break;
            case 7: d.TitleWings = true; break;
            case 8: d.TitleReactor = true; break;
        }
        switch (rng.Next(12))
        {
            case 0: d.HeaderAurora = true; break;
            case 1: d.HeaderPulse = true; break;
            case 2: d.HeaderPrism = true; break;
            case 3: d.HeaderRipples = true; break;
            case 4: d.HeaderCircuit = true; break;
            case 5: d.HeaderStarlight = true; break;
            case 6: d.HeaderNebula = true; break;
            case 7: d.HeaderSilk = true; break;
            case 8: d.HeaderPlasma = true; break;
            case 9: d.HeaderBurst = true; break;
            case 10: d.HeaderArc = true; break;
        }
        switch (rng.Next(11))
        {
            case 0: d.RailBeacon = true; break;
            case 1: d.RailStream = true; break;
            case 2: d.RailStardust = true; break;
            case 3: d.RailScan = true; break;
            case 4: d.RailAurora = true; break;
            case 5: d.RailPulse = true; break;
            case 6: d.RailPlasma = true; break;
            case 7: d.RailCascade = true; break;
            case 8: d.RailWings = true; break;
            case 9: d.RailArc = true; break;
        }
        switch (rng.Next(12))
        {
            case 0: d.SidebarMotes = true; break;
            case 1: d.SidebarGlow = true; break;
            case 2: d.SidebarPrism = true; break;
            case 3: d.SidebarSweep = true; break;
            case 4: d.SidebarAurora = true; break;
            case 5: d.SidebarNebula = true; break;
            case 6: d.SidebarWaves = true; break;
            case 7: d.SidebarRipples = true; break;
            case 8: d.SidebarCircuit = true; break;
            case 9: d.SidebarWings = true; break;
            case 10: d.SidebarHud = true; break;
        }
        if (rng.Next(2) == 0) d.ChatSurface = AppearanceOptions.ChatSurfaceTheme;
        return d;
    }

    private static string? NormalizeHexOrNull(string? value)
    {
        string normalized = AppearanceOptions.NormalizeHex(value);
        return normalized.Length == 0 ? null : normalized;
    }

    private static string? NonDefault(string value, string fallback) => value == fallback ? null : value;
    private static double Round2(double value) => Math.Round(Math.Clamp(value, .1, 1), 2);
    private static double ClampUnit(double? value, double fallback) => value is { } v && double.IsFinite(v) ? Math.Clamp(v, .1, 1) : fallback;
}
