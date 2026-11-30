using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace CydLan.Desktop;

/// <summary>Draws a lightweight preview icon or unoccluded companion part thumbnail for Companion Studio squares and option tiles.</summary>
public sealed class PetPartThumb : FrameworkElement
{
    public static readonly DependencyProperty BaseStyleProperty = DependencyProperty.Register(
        nameof(BaseStyle), typeof(PetAppearance), typeof(PetPartThumb),
        new FrameworkPropertyMetadata(PetAppearance.Default, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SlotProperty = DependencyProperty.Register(
        nameof(Slot), typeof(string), typeof(PetPartThumb),
        new FrameworkPropertyMetadata("body", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty OptionValueProperty = DependencyProperty.Register(
        nameof(OptionValue), typeof(string), typeof(PetPartThumb),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public PetAppearance BaseStyle
    {
        get => (PetAppearance?)GetValue(BaseStyleProperty) ?? PetAppearance.Default;
        set => SetValue(BaseStyleProperty, value ?? PetAppearance.Default);
    }

    public string Slot
    {
        get => (string)(GetValue(SlotProperty) ?? "body");
        set => SetValue(SlotProperty, value ?? "body");
    }

    public string? OptionValue
    {
        get => (string?)GetValue(OptionValueProperty);
        set => SetValue(OptionValueProperty, value);
    }

    public PetPartThumb()
    {
        IsHitTestVisible = false;
    }

    private Color ThemeColor(string key, Color fallback) =>
        TryFindResource(key) is SolidColorBrush s ? s.Color : fallback;

    private static SolidColorBrush FrozenBrush(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    private static Pen FrozenPen(Color c, double w) { var p = new Pen(FrozenBrush(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 6 || h <= 6) return;

        Color accent = ThemeColor("Accent", Color.FromRgb(0x3B, 0x82, 0xF6));
        Color accentSoft = ThemeColor("AccentSoft", Color.FromRgb(0x1E, 0x29, 0x3B));
        Color surface = ThemeColor("Surface", Color.FromRgb(0xE2, 0xE8, 0xF0));
        Color line = ThemeColor("Line", Color.FromRgb(0x94, 0xA3, 0xB8));
        Color ink = ThemeColor("Ink", Color.FromRgb(0xF8, 0xFA, 0xFC));

        string slot = (Slot ?? "body").ToLowerInvariant();
        PetAppearance style = BaseStyle;

        if (DrawUtilityBadge(dc, w, h, slot, style, accent, surface, line, ink)) return;

        string? val = OptionValue;
        bool isNoneOption = val is FloatingPetStyle.None or "plain";
        PetAppearance preview = BuildPreviewAppearance(style, slot, val);

        FloatingPetVisual.RenderThumbnail(dc, w, h, preview, slot, accent, accentSoft, surface, line, ink);

        if (isNoneOption)
        {
            double cx = w * .5, cy = h * .5;
            double r = Math.Min(w, h) * .22;
            Pen slashPen = FrozenPen(Color.FromArgb(165, line.R, line.G, line.B), 1.6);
            dc.DrawEllipse(null, slashPen, new Point(cx, cy), r, r);
            dc.DrawLine(slashPen, new Point(cx - r * .7, cy + r * .7), new Point(cx + r * .7, cy - r * .7));
        }
    }

    private static PetAppearance BuildPreviewAppearance(PetAppearance b, string slot, string? val)
    {
        PetAppearance p = val is null
            ? b
            : slot switch
            {
                "body" => b with { Body = val },
                "pattern" => b with { Pattern = val },
                "ears" => b with { Ears = val },
                "tail" => b with { Tail = val },
                "feet" => b with { Feet = val },
                "eyes" => b with { Eyes = val },
                "brows" => b with { Brows = val },
                "mark" => b with { Mark = val },
                "mouth" => b with { Mouth = val },
                "cheeks" => b with { Cheeks = val },
                "glasses" => b with { Glasses = val },
                "hat" => b with { Hat = val },
                "outfit" => b with { Outfit = val },
                "back" => b with { Back = val },
                "gesture" => b with { Gesture = val },
                "prop" => b with { Prop = val },
                "aura" => b with { Aura = val },
                "outline" => b with { Outline = val },
                _ => b
            };

        // Keep the inspected feature unobstructed so every part square and option card reads cleanly.
        return slot switch
        {
            "eyes" or "brows" => p with { Glasses = FloatingPetStyle.None, Hat = p.Hat == "cathood" ? FloatingPetStyle.None : p.Hat },
            "mark" => p with { Hat = FloatingPetStyle.None, Brows = FloatingPetStyle.None },
            "mouth" => p with { Cheeks = FloatingPetStyle.None },
            "glasses" => p with { Hat = p.Hat == "helmet" ? FloatingPetStyle.None : p.Hat },
            "gesture" => p with { Prop = FloatingPetStyle.None, Outfit = FloatingPetStyle.None, Back = FloatingPetStyle.None },
            "prop" => p with { Gesture = FloatingPetStyle.None, Back = FloatingPetStyle.None },
            "ears" => p with { Hat = FloatingPetStyle.None },
            "hat" => p with { Ears = p.Ears is "unicorn" or "dragon" or "ram" or "antler" ? FloatingPetStyle.None : p.Ears },
            "outline" => p with { Hat = FloatingPetStyle.None, Aura = FloatingPetStyle.None, Back = FloatingPetStyle.None, Gesture = FloatingPetStyle.None, Prop = FloatingPetStyle.None },
            "pattern" => p with { Outfit = FloatingPetStyle.None },
            _ => p
        };
    }

    private static bool DrawUtilityBadge(
        DrawingContext dc, double w, double h, string slot, PetAppearance style,
        Color accent, Color surface, Color line, Color ink)
    {
        double cx = w * .5, cy = h * .5;
        switch (slot)
        {
            case "colors":
            {
                Color c1 = AppearanceOptions.TryParseHex(style.BodyColor, out var bc) ? bc : Color.FromRgb(0xFF, 0xFD, 0xF9);
                Color c2 = AppearanceOptions.TryParseHex(style.AccentColor, out var ac) ? ac : accent;
                Color c3 = AppearanceOptions.TryParseHex(style.DetailColor, out var dcol) ? dcol : Color.FromRgb(0xF4, 0x72, 0xB6);
                Color c4 = AppearanceOptions.TryParseHex(style.EyeColor, out var ec) ? ec : ink;
                Pen rim = FrozenPen(line, 1.1);
                dc.DrawEllipse(FrozenBrush(c1), rim, new Point(cx - 8, cy - 4), 5.5, 5.5);
                dc.DrawEllipse(FrozenBrush(c2), rim, new Point(cx + 8, cy - 4), 5.5, 5.5);
                dc.DrawEllipse(FrozenBrush(c3), rim, new Point(cx - 8, cy + 5), 5.5, 5.5);
                dc.DrawEllipse(FrozenBrush(c4), rim, new Point(cx + 8, cy + 5), 5.5, 5.5);
                return true;
            }
            case "vibe":
            {
                Pen p = FrozenPen(accent, 1.8);
                dc.DrawEllipse(null, FrozenPen(Color.FromArgb(140, line.R, line.G, line.B), 1.3), new Point(cx, cy + 2), 11, 11);
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(new Point(cx - 8, cy + 2), false, false);
                    c.QuadraticBezierTo(new Point(cx - 4, cy - 5), new Point(cx, cy + 2), true, false);
                    c.QuadraticBezierTo(new Point(cx + 4, cy + 8), new Point(cx + 8, cy + 1), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(null, p, g);
                return true;
            }
            case "roam":
            {
                Pen p = FrozenPen(accent, 1.6);
                Pen soft = FrozenPen(line, 1.2);
                dc.DrawRoundedRectangle(null, soft, new Rect(cx - 12, cy - 8, 24, 16), 3, 3);
                dc.DrawPolygon(FrozenBrush(accent), null,
                    new Point(cx - 4, cy - 4), new Point(cx - 4, cy + 5), new Point(cx - 1, cy + 2.5),
                    new Point(cx + 2, cy + 6), new Point(cx + 3.5, cy + 5), new Point(cx + .8, cy + 1.8), new Point(cx + 4.5, cy + 1.5));
                dc.DrawEllipse(null, p, new Point(cx + 7, cy - 3), 2.5, 2.5);
                return true;
            }
            case "traits":
            {
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(new Point(cx, cy + 7.5), true, true);
                    c.BezierTo(new Point(cx - 12, cy - 1), new Point(cx - 7, cy - 9.5), new Point(cx, cy - 3), true, false);
                    c.BezierTo(new Point(cx + 7, cy - 9.5), new Point(cx + 12, cy - 1), new Point(cx, cy + 7.5), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(FrozenBrush(Color.FromArgb(65, accent.R, accent.G, accent.B)), FrozenPen(accent, 1.6), g);
                dc.DrawEllipse(FrozenBrush(accent), null, new Point(cx + 8, cy - 6), 2.2, 2.2);
                return true;
            }
            case "saved":
            {
                Pen p = FrozenPen(accent, 1.6);
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(new Point(cx - 7, cy - 8), true, true);
                    c.LineTo(new Point(cx + 7, cy - 8), true, false);
                    c.LineTo(new Point(cx + 7, cy + 8), true, false);
                    c.LineTo(new Point(cx, cy + 3.5), true, false);
                    c.LineTo(new Point(cx - 7, cy + 8), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(FrozenBrush(Color.FromArgb(45, accent.R, accent.G, accent.B)), p, g);
                return true;
            }
            case "presets":
            {
                Pen rim = FrozenPen(accent, 1.3);
                Brush fill = FrozenBrush(Color.FromArgb(55, accent.R, accent.G, accent.B));
                dc.DrawRoundedRectangle(fill, rim, new Rect(cx - 10, cy - 8, 9, 7), 2, 2);
                dc.DrawRoundedRectangle(fill, rim, new Rect(cx + 1, cy - 8, 9, 7), 2, 2);
                dc.DrawRoundedRectangle(fill, rim, new Rect(cx - 10, cy + 1, 9, 7), 2, 2);
                dc.DrawRoundedRectangle(fill, rim, new Rect(cx + 1, cy + 1, 9, 7), 2, 2);
                return true;
            }
            default:
                return false;
        }
    }
}
