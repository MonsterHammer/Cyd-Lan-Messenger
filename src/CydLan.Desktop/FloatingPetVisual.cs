using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;

namespace CydLan.Desktop;

/// <summary>Draws a customizable animated CydLan companion pet with modular bodies, patterns, faces, hats, wings, outfits, props, and vibes.</summary>
public sealed partial class FloatingPetVisual : FrameworkElement
{
    private static SolidColorBrush Fixed(byte r, byte g, byte b) { var br = new SolidColorBrush(Color.FromRgb(r, g, b)); br.Freeze(); return br; }

    public static readonly DependencyProperty AccentBrushProperty = DependencyProperty.Register(
        nameof(AccentBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0x3B, 0x7A, 0x8C), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AccentSoftBrushProperty = DependencyProperty.Register(
        nameof(AccentSoftBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0xE1, 0xED, 0xF1), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SurfaceBrushProperty = DependencyProperty.Register(
        nameof(SurfaceBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0xF0, 0xF2, 0xF3), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LineBrushProperty = DependencyProperty.Register(
        nameof(LineBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0xC0, 0xC8, 0xCE), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty InkBrushProperty = DependencyProperty.Register(
        nameof(InkBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0x1D, 0x23, 0x26), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty OnlineBrushProperty = DependencyProperty.Register(
        nameof(OnlineBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0x4E, 0x95, 0xA9), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AwayBrushProperty = DependencyProperty.Register(
        nameof(AwayBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0xB0, 0x8A, 0x3E), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DangerBrushProperty = DependencyProperty.Register(
        nameof(DangerBrush), typeof(Brush), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(Fixed(0xB4, 0x49, 0x5B), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThemeDesignProperty = DependencyProperty.Register(
        nameof(ThemeDesign), typeof(DecorationDesign), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(DecorationDesign.None, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PetStyleProperty = DependencyProperty.Register(
        nameof(PetStyle), typeof(PetAppearance), typeof(FloatingPetVisual),
        new FrameworkPropertyMetadata(PetAppearance.Default, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The host already sizes this control by the companion size.</summary>
    public bool SizeFromBounds { get; set; }

    public Brush AccentBrush { get => (Brush)GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }
    public Brush AccentSoftBrush { get => (Brush)GetValue(AccentSoftBrushProperty); set => SetValue(AccentSoftBrushProperty, value); }
    public Brush SurfaceBrush { get => (Brush)GetValue(SurfaceBrushProperty); set => SetValue(SurfaceBrushProperty, value); }
    public Brush LineBrush { get => (Brush)GetValue(LineBrushProperty); set => SetValue(LineBrushProperty, value); }
    public Brush InkBrush { get => (Brush)GetValue(InkBrushProperty); set => SetValue(InkBrushProperty, value); }
    public Brush OnlineBrush { get => (Brush)GetValue(OnlineBrushProperty); set => SetValue(OnlineBrushProperty, value); }
    public Brush AwayBrush { get => (Brush)GetValue(AwayBrushProperty); set => SetValue(AwayBrushProperty, value); }
    public Brush DangerBrush { get => (Brush)GetValue(DangerBrushProperty); set => SetValue(DangerBrushProperty, value); }
    public DecorationDesign ThemeDesign { get => (DecorationDesign)GetValue(ThemeDesignProperty); set => SetValue(ThemeDesignProperty, value); }
    public PetAppearance PetStyle { get => (PetAppearance?)GetValue(PetStyleProperty) ?? PetAppearance.Default; set => SetValue(PetStyleProperty, value ?? PetAppearance.Default); }

    private double breathPhase;
    private double blinkProgress;
    private double hopProgress;
    private double stepPhase;
    private double facing = 1;
    private bool isHovered;
    private bool isExcited;
    private bool isSleepy;
    private bool isOnline;
    private bool isRoaming;
    private bool isDancing;
    private string userStatus = "chat";

    public void SetMotionState(
        double breathPhase,
        double blinkProgress,
        double hopProgress,
        double stepPhase,
        double facing,
        bool hovered,
        bool excited,
        bool sleepy,
        bool online,
        bool roaming,
        string status,
        bool dancing = false)
    {
        this.breathPhase = breathPhase;
        this.blinkProgress = blinkProgress;
        this.hopProgress = hopProgress;
        this.stepPhase = stepPhase;
        this.facing = facing;
        isHovered = hovered;
        isExcited = excited;
        isSleepy = sleepy;
        isOnline = online;
        isRoaming = roaming;
        isDancing = dancing;
        userStatus = status;
        InvalidateVisual();
    }

    public FloatingPetVisual()
    {
        // The companion keeps its own look; theme changes never restyle it.
        IsHitTestVisible = false;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 12 || h <= 12) return;
        if (IsHitTestVisible) dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));

        Color themeAccent = ColorOf(AccentBrush, Color.FromRgb(0x3B, 0x7A, 0x8C));
        Color themeAccentSoft = ColorOf(AccentSoftBrush, Color.FromRgb(0xE1, 0xED, 0xF1));
        Color themeSurface = ColorOf(SurfaceBrush, Color.FromRgb(0xF0, 0xF2, 0xF3));
        Color themeLine = ColorOf(LineBrush, Color.FromRgb(0xC0, 0xC8, 0xCE));
        Color themeInk = ColorOf(InkBrush, Color.FromRgb(0x1D, 0x23, 0x26));
        Color onlineCol = ColorOf(OnlineBrush, Color.FromRgb(0x4E, 0x95, 0xA9));
        Color awayCol = ColorOf(AwayBrush, Color.FromRgb(0xB0, 0x8A, 0x3E));
        Color dangerCol = ColorOf(DangerBrush, Color.FromRgb(0xB4, 0x49, 0x5B));

        bool sleepyMood = isSleepy || (PetStyle.Vibe == "sleepy" && !isHovered && !isExcited);
        var (moodTilt, moodShake, moodSquash) = MoodMotion(breathPhase, facing >= 0 ? 1 : -1);
        RenderPetCore(
            dc, w, h, PetStyle, ThemeDesign, SizeFromBounds,
            breathPhase, blinkProgress, hopProgress, stepPhase, facing,
            isHovered, isExcited, sleepyMood, isOnline, isRoaming, isDancing, userStatus,
            poseSpin, poseLift, poseStretchX, poseStretchY, actionGesture,
            moodTilt, moodShake, moodSquash, MoodIsHappy,
            DrawMoodBodyTint, DrawMoodCheeks, DrawMoodEyes, DrawMoodBrows, DrawMoodMouth, DrawMoodCues,
            themeAccent, themeAccentSoft, themeSurface, themeLine, themeInk, onlineCol, awayCol, dangerCol);
    }

    /// <summary>Renders a static preview or focused part thumbnail using the exact companion renderer.</summary>
    internal static void RenderThumbnail(
        DrawingContext dc, double w, double h, PetAppearance style, string slotFocus,
        Color themeAccent, Color themeAccentSoft, Color themeSurface, Color themeLine, Color themeInk)
    {
        if (w <= 4 || h <= 4) return;
        double baseFit = Math.Min(w / 144.0, h / 130.0);
        double groundScreenY = h - Math.Max(6, 7 * baseFit);
        double liftOffset = style.Feet == "hover" || style.Vibe == "floaty" ? -5.8 : style.Body is "ghost" or "phantom" ? -3.4 : 0;
        bool propActive = style.Prop is not (FloatingPetStyle.None or "shield" or "sparkles" or "hearts" or "music" or "fire" or "orbit");

        var (focusX, focusY, zoom) = slotFocus switch
        {
            "eyes" or "glasses" => (2.3, -27.0, 2.05),
            "brows" => (2.3, -33.0, 2.15),
            "mark" => (2.3, -37.0, 2.25),
            "mouth" => (2.3, -20.5, 2.10),
            "cheeks" => (2.3, -23.0, 1.95),
            "hat" => (0.0, -50.0, 1.48),
            "ears" => (0.0, -47.0, 1.50),
            "outfit" => (0.0, -14.5, 1.80),
            "feet" => (0.0, -5.0, 1.85),
            "tail" => style.Tail == FloatingPetStyle.None ? (0.0, -26.0, 1.18) : (-19.0, -19.0, 1.65),
            "gesture" => style.Gesture == FloatingPetStyle.None
                ? (0.0, -26.0, 1.18)
                : (style.Gesture == "shrug" ? 0.0 : (propActive ? -22.0 : 22.0), style.Gesture == "salute" ? -34.0 : -19.0, style.Gesture == "shrug" ? 1.32 : 1.78),
            "prop" => style.Prop switch
            {
                FloatingPetStyle.None => (0.0, -26.0, 1.18),
                "shield" => (-19.0, -18.0, 1.62),
                "umbrella" => (2.0, -48.0, 1.35),
                "sparkles" or "hearts" or "music" or "fire" or "orbit" => (0.0, -28.0, 1.22),
                _ => (20.0, -21.0, 1.65)
            },
            "back" or "aura" => (0.0, -28.0, 1.06),
            _ => (0.0, -26.0, 1.22)
        };

        double rawX = w * .5 + focusX * baseFit;
        double rawY = groundScreenY + (focusY + liftOffset) * baseFit;

        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
        dc.PushTransform(new TranslateTransform(w * .5, h * .5));
        dc.PushTransform(new ScaleTransform(zoom, zoom));
        dc.PushTransform(new TranslateTransform(-rawX, -rawY));

        RenderPetCore(
            dc, w, h, style, DecorationDesign.None, sizeFromBounds: true,
            breathPhase: .55, blinkProgress: 0, hopProgress: 0, stepPhase: 0, facing: 1,
            isHovered: false, isExcited: false, sleepyMood: false, isOnline: true, isRoaming: false, isDancing: false, userStatus: "chat",
            poseSpin: 0, poseLift: 0, poseStretchX: 1, poseStretchY: 1, actionGesture: "",
            moodTilt: 0, moodShake: 0, moodSquash: 1, moodHappy: false,
            null, null, null, null, null, null,
            themeAccent, themeAccentSoft, themeSurface, themeLine, themeInk, themeAccent, themeAccent, themeAccent);

        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static readonly Pen RainbowOutlinePen = CreateRainbowPen();

    private static Pen CreateRainbowPen()
    {
        var g = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromRgb(0xF4, 0x3F, 0x5E), 0.0),
                new(Color.FromRgb(0xFA, 0xCC, 0x15), 0.33),
                new(Color.FromRgb(0x22, 0xD3, 0xEE), 0.66),
                new(Color.FromRgb(0xA8, 0x55, 0xF7), 1.0)
            },
            45);
        g.Freeze();
        var p = new Pen(g, 2.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze();
        return p;
    }

    private static void RenderPetCore(
        DrawingContext dc, double w, double h, PetAppearance style, DecorationDesign themeDesign, bool sizeFromBounds,
        double breathPhase, double blinkProgress, double hopProgress, double stepPhase, double facing,
        bool isHovered, bool isExcited, bool sleepyMood, bool isOnline, bool isRoaming, bool isDancing, string userStatus,
        double poseSpin, double poseLift, double poseStretchX, double poseStretchY, string actionGesture,
        double moodTilt, double moodShake, double moodSquash, bool moodHappy,
        Action<DrawingContext, Geometry, double>? drawMoodBodyTint,
        Action<DrawingContext, double, double, double>? drawMoodCheeks,
        Func<DrawingContext, double, double, double, Color, Color, double, double, bool>? drawMoodEyes,
        Func<DrawingContext, double, double, double, Color, bool>? drawMoodBrows,
        Func<DrawingContext, double, double, Color, Color, double, bool>? drawMoodMouth,
        Action<DrawingContext, double, double, double, double, double, double, Color, Color, Color, double>? drawMoodCues,
        Color themeAccent, Color themeAccentSoft, Color themeSurface, Color themeLine, Color themeInk,
        Color onlineCol, Color awayCol, Color dangerCol)
    {
        Color accent = AppearanceOptions.TryParseHex(style.AccentColor, out var customAcc) ? customAcc : themeAccent;
        Color surface = AppearanceOptions.TryParseHex(style.BodyColor, out var customBody) ? customBody : themeSurface;
        Color detail = AppearanceOptions.TryParseHex(style.DetailColor, out var customDetail)
            ? customDetail
            : EffectPalette.Blend(accent, Color.FromRgb(0xF4, 0x72, 0xB6), .45);
        Color accentSoft = AppearanceOptions.TryParseHex(style.AccentColor, out _) || AppearanceOptions.TryParseHex(style.BodyColor, out _)
            ? EffectPalette.Blend(surface, accent, .26)
            : themeAccentSoft;
        Color line = AppearanceOptions.TryParseHex(style.BodyColor, out _)
            ? EffectPalette.Blend(surface, AppearanceOptions.RelativeLuminance(surface) < .42 ? Colors.White : Colors.Black, .28)
            : themeLine;

        Color signalColor = userStatus == "dnd" ? dangerCol
            : userStatus is "away" or "busy" ? awayCol
            : isOnline ? onlineCol
            : EffectPalette.Blend(line, themeInk, .25);

        var studioMotion = GetStudioMotion(style.Vibe);
        double cadence = style.Vibe switch
        {
            "hyper" => 1.85,
            "zoomies" => 1.55,
            "floaty" => .68,
            "calm" => .72,
            "sleepy" => .58,
            _ => studioMotion.Cadence
        };
        double breath = sleepyMood
            ? Math.Sin(breathPhase * .6) * 1.8
            : Math.Sin(breathPhase * cadence) * (style.Vibe is "zoomies" or "hyper" ? 1.55 : 1.35);
        double hopArc = hopProgress > 0 ? Math.Sin(hopProgress * Math.PI) * 12.0 : 0;
        double walkHop = isRoaming ? Math.Abs(Math.Sin(stepPhase)) * (style.Vibe is "zoomies" or "hyper" ? 3.8 : 2.8) : 0;
        double danceHop = isDancing ? Math.Abs(Math.Sin(breathPhase * 3.1)) * 3.2 : 0;
        double hoverBob = style.Feet == "hover" || style.Vibe == "floaty"
            ? 5.0 + Math.Sin(breathPhase * cadence * 1.3) * 2.2
            : style.Body is "ghost" or "phantom" ? 3.0 + Math.Sin(breathPhase * cadence * 1.1) * 1.6 : 0;
        double idleBob = isRoaming || isDancing || hopArc > 0 || style.Feet == "hover" || style.Vibe == "floaty" || style.Body is "ghost" or "phantom" ? 0
            : sleepyMood ? (Math.Sin(breathPhase * .6) + 1) * .8
            : (Math.Sin(breathPhase * cadence * .5) + 1) * .9;
        double studioLift = (1 + Math.Sin(breathPhase * studioMotion.Cadence)) * studioMotion.Lift;
        double totalLift = hopArc + Math.Max(walkHop, danceHop) + hoverBob + idleBob + poseLift + studioLift;
        double tiltDeg = isRoaming
            ? Math.Sin(stepPhase) * 4.5
            : isDancing ? Math.Sin(breathPhase * 3.1) * 4.8
            : hopArc > 2 ? facing * 3.5
            : isHovered ? -3.0 * facing
            : sleepyMood ? Math.Sin(breathPhase * .3) * 2.4
            : Math.Sin(breathPhase * .55 * cadence) * (style.Vibe is "zoomies" or "hyper" ? 3.4 : 2.2);

        tiltDeg += moodTilt + Math.Sin(breathPhase * studioMotion.Cadence) * studioMotion.Tilt;
        bool showHappy = isExcited || moodHappy;

        double baseFit = Math.Min(w / 144.0, h / 130.0);
        double totalScale = baseFit * (sizeFromBounds ? 1.0 : Math.Min(FloatingPetStyle.ClampSize(style.Size), FloatingPetStyle.MaxInlineSize));
        double groundScreenY = h - Math.Max(6, 7 * baseFit);

        dc.PushTransform(new TranslateTransform(w * .5 + moodShake * totalScale, groundScreenY));
        dc.PushTransform(new ScaleTransform(totalScale * poseStretchX, totalScale * moodSquash * poseStretchY));

        double shadowScale = Math.Clamp(1.0 - totalLift / 34.0, .58, 1.0);
        byte shadowAlpha = (byte)Math.Round((style.Feet == "hover" || style.Vibe == "floaty" ? 28 : 40) * shadowScale);
        dc.DrawEllipse(FrozenBrush(Color.FromArgb(shadowAlpha, themeInk.R, themeInk.G, themeInk.B)), null,
            new Point(0, 0), 20 * shadowScale, 4.3 * shadowScale);

        double bodyBottom = -4.5 - totalLift;
        var (bodyGeo, bodyW, bodyH, bodyTop, faceCenterY) = BuildBodyMetrics(style.Body, bodyBottom, breath);

        if (style.Aura != FloatingPetStyle.None)
            DrawAura(dc, style.Aura, faceCenterY, bodyW, accent, detail, breathPhase);

        bool darkBody = AppearanceOptions.RelativeLuminance(surface) < .40;
        Color featureInk = darkBody ? Color.FromRgb(0xF8, 0xFA, 0xFC) : Color.FromRgb(0x18, 0x1F, 0x26);
        bool hasCustomEye = AppearanceOptions.TryParseHex(style.EyeColor, out var customEye);
        Color eyeInk = hasCustomEye ? customEye : featureInk;
        Color eyeAccent = hasCustomEye ? customEye : accent;
        Color outlineColor = style.Outline switch
        {
            "dark" or "sticker" => Color.FromRgb(0x0F, 0x17, 0x2A),
            "soft" => EffectPalette.Blend(surface, accent, .32),
            "gold" => Color.FromRgb(0xF5, 0x9E, 0x0B),
            "neon" => accent,
            "pastel" => EffectPalette.Blend(detail, Colors.MediumPurple, .42),
            "rainbow" => accent,
            _ => AppearanceOptions.RelativeLuminance(surface) < .30
                ? EffectPalette.Blend(accent, Colors.White, .38)
                : EffectPalette.Blend(accent, line, .44)
        };
        double outlineWidth = style.Outline switch { "dark" or "sticker" => 2.1, "soft" => 1.1, "gold" or "pastel" => 1.85, "neon" or "rainbow" => 2.0, _ => 1.5 };
        Pen outlinePen = style.Outline == FloatingPetStyle.None
            ? FrozenPen(Colors.Transparent, 0)
            : style.Outline == "rainbow" ? RainbowOutlinePen : NewOutline(style.Outline) ?? FrozenPen(outlineColor, outlineWidth);
        Pen? bodyBorderPen = style.Outline == FloatingPetStyle.None ? null : outlinePen;

        dc.PushTransform(new RotateTransform(tiltDeg, 0, bodyBottom));
        dc.PushTransform(new RotateTransform(poseSpin, 0, bodyBottom - bodyH * .5));

        if (style.Tail != FloatingPetStyle.None)
            DrawTail(dc, style.Tail, bodyBottom, bodyW, bodyH, surface, accent, detail, outlinePen, breathPhase, facing);
        DrawBackAccessory(dc, style.Back, 0, bodyBottom, bodyTop, bodyW, bodyH, accent, accentSoft, surface, detail, outlinePen, breathPhase, hopArc, isRoaming, facing);

        string effectiveEars = style.Ears == FloatingPetStyle.Auto
            ? (themeDesign == DecorationDesign.FreedomWings ? "mecha" : "cat")
            : style.Ears;
        if (effectiveEars != FloatingPetStyle.None && effectiveEars != "mecha")
            DrawEars(dc, effectiveEars, bodyTop, bodyW, surface, accent, accentSoft, detail, outlinePen, breathPhase, isHovered, isExcited);

        DrawFeet(dc, style.Feet, bodyBottom, surface, accent, detail, outlinePen, stepPhase, isRoaming, breathPhase);

        Color topFill = EffectPalette.Blend(surface, Colors.White, darkBody ? .15 : .42);
        Color botFill = style.Pattern == "gradient"
            ? EffectPalette.Blend(surface, detail, .58)
            : EffectPalette.Blend(accentSoft, surface, .46);
        var bodyFill = new LinearGradientBrush(topFill, botFill, 75);
        bodyFill.Freeze();

        if (style.Outline == "sticker")
            dc.DrawGeometry(null, FrozenPen(Colors.White, 5.4), bodyGeo);

        string effectiveOutfit = style.Outfit == FloatingPetStyle.Auto
            ? (themeDesign == DecorationDesign.ArcReactor ? "arc" : FloatingPetStyle.None)
            : style.Outfit;
        bool outfitClipsToBody = effectiveOutfit != FloatingPetStyle.None && IsBodyClippedOutfit(effectiveOutfit);

        dc.PushClip(bodyGeo);
        dc.DrawGeometry(bodyFill, null, bodyGeo);
        DrawPatternOverlay(dc, style.Pattern, bodyTop, bodyBottom, bodyW, bodyH, surface, accent, accentSoft, detail, topFill, darkBody);
        drawMoodBodyTint?.Invoke(dc, bodyGeo, breathPhase);

        dc.DrawRoundedRectangle(
            FrozenBrush(Color.FromArgb((byte)(darkBody ? 32 : 54), 255, 255, 255)), null,
            new Rect(-bodyW * .34, bodyTop + 4, bodyW * .56, 6.2), 3.1, 3.1);

        if (outfitClipsToBody)
            DrawOutfit(dc, effectiveOutfit, bodyBottom, bodyW, bodyH, surface, accent, accentSoft, detail, featureInk, outlinePen, facing);
        dc.Pop();

        if (style.Outline == "neon")
            dc.DrawGeometry(null, FrozenPen(Color.FromArgb(95, accent.R, accent.G, accent.B), 4.6), bodyGeo);
        if (bodyBorderPen is not null)
            dc.DrawGeometry(null, bodyBorderPen, bodyGeo);

        if (effectiveOutfit != FloatingPetStyle.None && !outfitClipsToBody)
            DrawOutfit(dc, effectiveOutfit, bodyBottom, bodyW, bodyH, surface, accent, accentSoft, detail, featureInk, outlinePen, facing);

        double lookX = facing * 2.3;
        double eyeY = faceCenterY + (isExcited || hopArc > 3 ? -1.4 : 0);
        double eyeSep = style.Body == "bean" ? 7.2 : 8.4;

        DrawCheeks(dc, style.Cheeks, lookX, eyeY, eyeSep, accent, detail, featureInk, isHovered, showHappy);
        drawMoodCheeks?.Invoke(dc, lookX, eyeY, eyeSep);
        if (sleepyMood || drawMoodEyes is null || !drawMoodEyes(dc, lookX, eyeY, eyeSep, eyeInk, eyeAccent, breathPhase, blinkProgress))
            DrawEyes(dc, style.Eyes, lookX, eyeY, eyeSep, eyeAccent, detail, eyeInk, surface, blinkProgress, isHovered, showHappy, sleepyMood);
        if (style.Mark != FloatingPetStyle.None)
            DrawForeheadMark(dc, style.Mark, lookX, eyeY - 10.5, accent, detail, featureInk, breathPhase);
        if ((drawMoodBrows is null || !drawMoodBrows(dc, lookX, eyeY - 6.3, eyeSep, featureInk)) && style.Brows != FloatingPetStyle.None)
            DrawBrows(dc, style.Brows, lookX, eyeY - 6.3, eyeSep, featureInk);
        if (sleepyMood || drawMoodMouth is null || !drawMoodMouth(dc, lookX, eyeY + 4.5, featureInk, detail, breathPhase))
            DrawMouth(dc, style.Mouth, lookX, eyeY + 4.5, featureInk, detail, isHovered, showHappy, sleepyMood, blinkProgress);
        if (style.Glasses != FloatingPetStyle.None)
            DrawGlasses(dc, style.Glasses, lookX, eyeY, eyeSep, accent, detail, featureInk, facing);

        if (effectiveEars == "mecha")
            DrawMechaFin(dc, bodyTop, accent, outlinePen);
        DrawHeadwear(dc, style.Hat, bodyTop, bodyW, accent, accentSoft, surface, detail, signalColor, outlinePen, breathPhase, facing, themeDesign == DecorationDesign.Pineapple, isOnline);

        DrawPropAndCues(dc, style.Prop, bodyTop, bodyBottom, bodyW, accent, detail, featureInk, breathPhase, hopArc, facing, isExcited, sleepyMood, isDancing);
        if (!sleepyMood) drawMoodCues?.Invoke(dc, bodyTop, bodyBottom, bodyW, eyeY, eyeSep, lookX, accent, detail, featureInk, breathPhase);
        string activeGesture = !string.IsNullOrEmpty(actionGesture) ? actionGesture : (sleepyMood ? FloatingPetStyle.None : style.Gesture);
        DrawHandGesture(dc, activeGesture, bodyTop, bodyBottom, bodyW, surface, accent, detail, featureInk, breathPhase, facing,
            style.Prop is not (FloatingPetStyle.None or "shield" or "sparkles" or "hearts" or "music" or "fire" or "orbit"));

        dc.Pop(); // pose spin
        dc.Pop(); // tilt
        dc.Pop(); // scale
        dc.Pop(); // translate
    }

    private static (Geometry Geo, double Width, double Height, double Top, double FaceY) BuildBodyMetrics(
        string body, double bodyBottom, double breath)
    {
        if (BuildNewBody(body, bodyBottom, breath) is { } studioBody) return studioBody;
        if (MoreBody(body, bodyBottom, breath) is { } more) return more;
        switch (body)
        {
            case "round":
            {
                double w = 48 + breath * .75;
                double h = 38 - breath * .75;
                double top = bodyBottom - h;
                var geo = new RectangleGeometry(new Rect(-w * .5, top, w, h), w * .46, h * .48);
                geo.Freeze();
                return (geo, w, h, top, top + h * .49);
            }
            case "bean":
            {
                double w = 39 + breath * .5;
                double h = 44 - breath * .6;
                double top = bodyBottom - h;
                var geo = new RectangleGeometry(new Rect(-w * .5, top, w, h), 19, 19);
                geo.Freeze();
                return (geo, w, h, top, top + h * .44);
            }
            case "pear":
            {
                double w = 47 + breath * .6;
                double h = 43 - breath * .7;
                double top = bodyBottom - h;
                double topW = w * .34;
                double hipW = w * .50;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(0, top), true, true);
                    ctx.BezierTo(new Point(topW, top), new Point(hipW, top + h * .44), new Point(hipW, bodyBottom - h * .28), true, false);
                    ctx.BezierTo(new Point(hipW, bodyBottom), new Point(w * .24, bodyBottom), new Point(0, bodyBottom), true, false);
                    ctx.BezierTo(new Point(-w * .24, bodyBottom), new Point(-hipW, bodyBottom), new Point(-hipW, bodyBottom - h * .28), true, false);
                    ctx.BezierTo(new Point(-hipW, top + h * .44), new Point(-topW, top), new Point(0, top), true, false);
                }
                g.Freeze();
                return (g, w, h, top, top + h * .48);
            }
            case "star":
            {
                double w = 48 + breath * .6;
                double h = 44 - breath * .6;
                double top = bodyBottom - h;
                double cy = top + h * .52;
                double outerR = 25.0 - breath * .2;
                double innerR = 16.8 + breath * .2;
                var pts = new Point[10];
                for (int i = 0; i < 10; i++)
                {
                    double ang = -Math.PI * .5 + i * Math.PI / 5.0;
                    double r = i % 2 == 0 ? outerR : innerR;
                    pts[i] = new Point(Math.Cos(ang) * r, cy + Math.Sin(ang) * r * .92);
                }
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    Point Mid(Point a, Point b) => new((a.X + b.X) * .5, (a.Y + b.Y) * .5);
                    Point start = Mid(pts[^1], pts[0]);
                    ctx.BeginFigure(start, true, true);
                    for (int i = 0; i < pts.Length; i++)
                    {
                        Point next = Mid(pts[i], pts[(i + 1) % pts.Length]);
                        ctx.QuadraticBezierTo(pts[i], next, true, false);
                    }
                }
                g.Freeze();
                return (g, w, h, top, cy);
            }
            case "mecha":
            {
                double w = 45 + breath * .5;
                double h = 40 - breath * .5;
                double top = bodyBottom - h;
                double l = -w * .5, r = w * .5, c = 8.5;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(l + c, top), true, true);
                    ctx.LineTo(new Point(r - c, top), true, false);
                    ctx.LineTo(new Point(r, top + c), true, false);
                    ctx.LineTo(new Point(r, bodyBottom - c), true, false);
                    ctx.LineTo(new Point(r - c, bodyBottom), true, false);
                    ctx.LineTo(new Point(l + c, bodyBottom), true, false);
                    ctx.LineTo(new Point(l, bodyBottom - c), true, false);
                    ctx.LineTo(new Point(l, top + c), true, false);
                }
                g.Freeze();
                return (g, w, h, top, top + h * .48);
            }
            case "cloud":
            {
                double w = 48 + breath * .7;
                double h = 40 - breath * .6;
                double top = bodyBottom - h;
                double l = -w * .5, r = w * .5;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(l + 10, bodyBottom), true, true);
                    ctx.QuadraticBezierTo(new Point(l - 4, bodyBottom - 2), new Point(l + 2, top + h * .55), true, false);
                    ctx.QuadraticBezierTo(new Point(l + 1, top + 4), new Point(-7, top + 4), true, false);
                    ctx.QuadraticBezierTo(new Point(0, top - 4), new Point(7, top + 4), true, false);
                    ctx.QuadraticBezierTo(new Point(r - 1, top + 4), new Point(r - 2, top + h * .55), true, false);
                    ctx.QuadraticBezierTo(new Point(r + 4, bodyBottom - 2), new Point(r - 10, bodyBottom), true, false);
                    ctx.QuadraticBezierTo(new Point(6, bodyBottom + 3), new Point(0, bodyBottom - 1), true, false);
                    ctx.QuadraticBezierTo(new Point(-6, bodyBottom + 3), new Point(l + 10, bodyBottom), true, false);
                }
                g.Freeze();
                return (g, w, h, top, top + h * .49);
            }
            case "ghost":
            {
                double w = 44 + breath * .6;
                double h = 43 - breath * .6;
                double top = bodyBottom - h;
                double l = -w * .5, r = w * .5;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(l, bodyBottom - 4), true, true);
                    ctx.BezierTo(new Point(l, top + 4), new Point(l + 6, top), new Point(0, top), true, false);
                    ctx.BezierTo(new Point(r - 6, top), new Point(r, top + 4), new Point(r, bodyBottom - 4), true, false);
                    ctx.QuadraticBezierTo(new Point(r - 4, bodyBottom + 4), new Point(r - 11, bodyBottom - 3), true, false);
                    ctx.QuadraticBezierTo(new Point(4, bodyBottom + 4), new Point(0, bodyBottom - 3), true, false);
                    ctx.QuadraticBezierTo(new Point(-4, bodyBottom + 4), new Point(l + 11, bodyBottom - 3), true, false);
                    ctx.QuadraticBezierTo(new Point(l + 4, bodyBottom + 4), new Point(l, bodyBottom - 4), true, false);
                }
                g.Freeze();
                return (g, w, h, top, top + h * .43);
            }
            case "heart":
            {
                double w = 48 + breath * .7;
                double h = 42 - breath * .6;
                double top = bodyBottom - h;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(0, bodyBottom), true, true);
                    ctx.BezierTo(new Point(w * .56, bodyBottom - h * .34), new Point(w * .54, top - 2), new Point(0, top + 9), true, false);
                    ctx.BezierTo(new Point(-w * .54, top - 2), new Point(-w * .56, bodyBottom - h * .34), new Point(0, bodyBottom), true, false);
                }
                g.Freeze();
                return (g, w, h, top, top + h * .46);
            }
            case "cube":
            {
                double w = 44 + breath * .5;
                double h = 42 - breath * .5;
                double top = bodyBottom - h;
                var geo = new RectangleGeometry(new Rect(-w * .5, top, w, h), 6, 6);
                geo.Freeze();
                return (geo, w, h, top, top + h * .48);
            }
            default: // "squircle"
            {
                double w = 45 + breath * .6;
                double h = 41 - breath * .7;
                double top = bodyBottom - h;
                var geo = new RectangleGeometry(new Rect(-w * .5, top, w, h), 17, 17);
                geo.Freeze();
                return (geo, w, h, top, top + h * .48);
            }
        }
    }

    private static Color ColorOf(Brush? brush, Color fallback) =>
        brush is SolidColorBrush s ? s.Color
        : brush is GradientBrush g && g.GradientStops.Count > 0 ? g.GradientStops[0].Color
        : fallback;

    private static SolidColorBrush FrozenBrush(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    private static Pen FrozenPen(Color c, double t) { var p = new Pen(FrozenBrush(c), t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
}

internal static class DrawingContextPolygonExtensions
{
    internal static void DrawPolygon(this DrawingContext dc, Brush? fill, Pen? pen, params Point[] points)
    {
        if (points.Length < 2) return;
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(points[0], fill is not null, true);
            for (int i = 1; i < points.Length; i++) g.LineTo(points[i], true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(fill, pen, geo);
    }
}
