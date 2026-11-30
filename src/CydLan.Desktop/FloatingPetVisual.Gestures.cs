using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace CydLan.Desktop;

/// <summary>Draws perspective-clean hand gestures / signs and expands body, eye, mouth, gear, tail, and aura art.</summary>
public sealed partial class FloatingPetVisual
{
    private readonly record struct HandShape(
        double X,
        double Y,
        double W,
        double H,
        double Radius,
        double AngleDeg = 0,
        double PivotX = 0,
        double PivotY = 0,
        bool IsEllipse = false);

    private static void DrawHandGesture(
        DrawingContext dc,
        string gesture,
        double bodyTop,
        double bodyBottom,
        double bodyW,
        Color surface,
        Color accent,
        Color detail,
        Color ink,
        double breathPhase,
        double facing,
        bool propActive)
    {
        if (string.IsNullOrEmpty(gesture) || gesture == FloatingPetStyle.None) return;

        double bob = Math.Sin(breathPhase * 1.8) * 1.4;
        double side = facing >= 0 ? 1 : -1;
        double gSide = propActive ? -side : side;
        Brush glove = FrozenBrush(EffectPalette.Blend(Colors.White, surface, .14));
        Brush gloveShade = FrozenBrush(EffectPalette.Blend(surface, Colors.Gray, .22));
        Brush inkFill = FrozenBrush(ink);
        Brush cuff = FrozenBrush(accent);
        Pen outline = FrozenPen(ink, 2.2);
        Pen line = FrozenPen(ink, .95);
        Pen softLine = FrozenPen(Color.FromArgb(150, ink.R, ink.G, ink.B), .8);

        if (gesture == "shrug")
        {
            foreach (double s in new[] { -1.0, 1.0 })
            {
                double sx = s * (bodyW * .5 + 8.5);
                double sy = bodyBottom - 13 + bob;
                dc.PushTransform(new TranslateTransform(sx, sy));
                dc.PushTransform(new ScaleTransform(s, 1));
                DrawShrugHand(dc, glove, inkFill, outline, line, cuff, breathPhase);
                dc.Pop();
                dc.Pop();
            }
            return;
        }

        double gx = gSide * (bodyW * .5 + (gesture == "salute" ? 5.5 : 8.5));
        double gy = gesture == "salute" ? bodyTop + 12 + bob * .4 : bodyBottom - 13 + bob;
        if (DrawPart(dc, GesturesArtwork, gesture, gx, gy, glove, outline, FrozenPen(accent, 1.2), gSide)) return;

        dc.PushTransform(new TranslateTransform(gx, gy));
        dc.PushTransform(new ScaleTransform(gSide, 1));

        switch (gesture)
        {
            case "peace":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-2.0, -3.0, 3.1, 10.6, -16),
                    FingerShape(1.5, -3.2, 3.1, 11.4, 15),
                    new(-5.0, -3.8, 10.0, 8.4, 3.6),
                    new(-5.5, -1.6, 4.0, 3.2, 1.6)
                ]);
                // Front palm perspective: thumb tuck across lower-inner palm + outer curled finger arcs only.
                dc.DrawArcStroke(line, new Point(1.6, -2.9), new Point(4.6, -2.0), new Size(2.4, 1.8), true);
                dc.DrawArcStroke(line, new Point(-4.6, -1.2), new Point(.6, -.6), new Size(4.0, 2.0), false);
                dc.DrawLine(line, new Point(.6, -.6), new Point(-1.4, 1.6));
                DrawWristCuff(dc, cuff, line, -3.6, 3.4, 7.2, 3.0);
                break;

            case "thumbsup":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-2.5, -3.0, 3.9, 9.8, -26),
                    new(-4.8, -3.8, 10.2, 8.4, 3.8)
                ]);
                // Side perspective: thumb base merges seamlessly into fist; only outer finger-profile creases show.
                for (int i = 0; i < 3; i++)
                {
                    double y = -1.6 + i * 2.0;
                    dc.DrawLine(line, new Point(1.4, y), new Point(5.2, y));
                }
                DrawWristCuff(dc, cuff, line, -3.6, 3.4, 7.2, 3.0);
                break;

            case "middle":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(0, -3.2, 3.8, 13.8, 0),
                    new(-5.8, -4.0, 11.6, 8.6, 3.8),
                    new(-5.8, -1.6, 4.2, 3.2, 1.6),
                    new(3.8, -2.8, 2.8, 3.4, 1.4)
                ]);
                // Front palm perspective: curled side finger tops + single folded thumb curve + knuckle tick.
                dc.DrawArcStroke(line, new Point(-5.2, -3.2), new Point(-1.9, -2.6), new Size(2.4, 1.8), true);
                dc.DrawArcStroke(line, new Point(1.9, -2.6), new Point(5.0, -3.0), new Size(2.4, 1.8), true);
                dc.DrawArcStroke(line, new Point(3.8, -1.0), new Point(6.0, -.4), new Size(2.0, 1.5), true);
                dc.DrawArcStroke(line, new Point(-4.6, -.6), new Point(1.4, .4), new Size(5.0, 2.2), false);
                dc.DrawArcStroke(line, new Point(1.4, .4), new Point(-1.2, 2.4), new Size(2.4, 2.0), true);
                dc.DrawLine(softLine, new Point(-1.0, -13.2), new Point(1.0, -13.2));
                DrawWristCuff(dc, cuff, line, -4.0, 3.4, 8.0, 3.0);
                break;

            case "wave":
                dc.PushTransform(new RotateTransform(Math.Sin(breathPhase * 4.5) * 14, 0, 5));
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-3.4, -3.2, 2.5, 8.6, -16),
                    FingerShape(-1.2, -3.8, 2.6, 10.2, -4),
                    FingerShape(1.2, -3.8, 2.6, 10.0, 6),
                    FingerShape(3.5, -3.1, 2.4, 8.4, 17),
                    FingerShape(-4.4, -.4, 2.7, 6.8, -48),
                    new(-4.8, -4.0, 9.6, 8.4, 3.8)
                ]);
                // Open-palm perspective: only shallow clefts between digits and a single palm crease.
                dc.DrawLine(softLine, new Point(-2.4, -4.4), new Point(-2.1, -2.8));
                dc.DrawLine(softLine, new Point(0, -4.8), new Point(0, -3.0));
                dc.DrawLine(softLine, new Point(2.4, -4.4), new Point(2.1, -2.8));
                dc.DrawArcStroke(softLine, new Point(-3.6, .6), new Point(1.8, -.2), new Size(4.2, 2.8), false);
                DrawWristCuff(dc, cuff, line, -3.6, 3.2, 7.2, 3.0);
                dc.Pop();
                break;

            case "rock":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-3.2, -3.2, 3.0, 10.4, -15),
                    FingerShape(3.2, -3.2, 2.8, 9.8, 18),
                    new(-5.0, -4.0, 10.0, 8.4, 3.6)
                ]);
                // Front palm perspective: middle & ring folded edge + overlapping thumb line only.
                dc.DrawArcStroke(line, new Point(-1.8, -3.0), new Point(1.8, -3.0), new Size(2.6, 1.8), true);
                dc.DrawLine(softLine, new Point(0, -3.5), new Point(0, -1.6));
                dc.DrawArcStroke(line, new Point(-4.4, -.4), new Point(2.0, .6), new Size(4.8, 2.2), false);
                DrawWristCuff(dc, cuff, line, -3.6, 3.2, 7.2, 3.0);
                break;

            case "ok":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-3.6, -3.0, 2.5, 9.6, -24),
                    FingerShape(-1.6, -3.6, 2.6, 10.6, -10),
                    FingerShape(.4, -3.4, 2.5, 9.6, 5),
                    new(-4.8, -3.8, 9.8, 8.2, 3.6),
                    new(3.2, -3.4, 7.2, 7.2, 3.6, IsEllipse: true)
                ]);
                // 3/4 view: crisp finger separation ticks + hollow OK loop hole.
                dc.DrawLine(softLine, new Point(-2.7, -4.6), new Point(-2.3, -2.6));
                dc.DrawLine(softLine, new Point(-.6, -4.6), new Point(-.4, -2.6));
                dc.DrawEllipse(gloveShade, line, new Point(3.2, -3.4), 1.5, 1.5);
                DrawWristCuff(dc, cuff, line, -3.6, 3.2, 7.2, 3.0);
                break;

            case "heart":
            {
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-1.4, -3.0, 2.8, 7.4, 24),
                    FingerShape(1.5, -3.0, 2.8, 7.2, -26),
                    new(-4.8, -3.6, 9.6, 8.2, 3.6)
                ]);
                // Pinch perspective: crossed thumb-over-index seam + one tucked finger fold line.
                dc.DrawLine(line, new Point(-2.2, -4.0), new Point(1.6, -7.8));
                dc.DrawArcStroke(softLine, new Point(1.8, -2.2), new Point(4.6, -1.2), new Size(2.2, 1.6), true);
                DrawWristCuff(dc, cuff, line, -3.4, 3.4, 6.8, 3.0);
                double heartBob = Math.Sin(breathPhase * 2.8) * 1.4;
                DrawHeartShape(dc, .5, -13.5 + heartBob, 4.1, FrozenBrush(Color.FromRgb(0xF4, 0x3F, 0x5E)), FrozenPen(ink, 1.05));
                break;
            }

            case "point":
                dc.PushTransform(new RotateTransform(84, 0, 0));
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-1.8, -3.4, 3.2, 11.4, 0),
                    new(-4.8, -3.8, 9.6, 8.0, 3.6)
                ]);
                // Side-front perspective: top edge merges smoothly into pointing finger; folded knuckle lines only below.
                dc.DrawArcStroke(line, new Point(0, -2.6), new Point(4.2, -1.8), new Size(3.0, 1.8), true);
                dc.DrawLine(softLine, new Point(.8, -.2), new Point(4.4, .4));
                DrawWristCuff(dc, cuff, line, -3.6, 3.0, 7.2, 3.0);
                dc.Pop();
                break;

            case "fist":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    new(-5.4, -4.4, 10.8, 8.8, 3.6),
                    new(-4.5, -4.8, 2.6, 2.6, 1.3, IsEllipse: true),
                    new(-1.8, -5.0, 2.6, 2.6, 1.3, IsEllipse: true),
                    new(.9, -5.0, 2.6, 2.6, 1.3, IsEllipse: true),
                    new(3.4, -4.6, 2.4, 2.4, 1.2, IsEllipse: true)
                ]);
                // Front knuckle perspective: only partial divider ticks from top valleys + bottom thumb sweep.
                dc.DrawLine(line, new Point(-2.4, -4.2), new Point(-2.4, -1.8));
                dc.DrawLine(line, new Point(.2, -4.2), new Point(.2, -1.8));
                dc.DrawLine(line, new Point(2.6, -4.0), new Point(2.6, -1.8));
                dc.DrawArcStroke(line, new Point(-4.4, -.4), new Point(2.0, 1.0), new Size(5.0, 2.2), false);
                DrawWristCuff(dc, cuff, line, -3.8, 3.2, 7.6, 3.0);
                break;

            case "salute":
                dc.PushTransform(new RotateTransform(-32, 0, 0));
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    new(-4.6, -7.2, 9.2, 11.4, 3.8)
                ]);
                // Back-of-hand flat salute: subtle upper fingertip lines only.
                dc.DrawLine(softLine, new Point(-2.1, -6.5), new Point(-2.1, -2.4));
                dc.DrawLine(softLine, new Point(0, -7.0), new Point(0, -2.4));
                dc.DrawLine(softLine, new Point(2.1, -6.5), new Point(2.1, -2.4));
                DrawWristCuff(dc, cuff, line, -3.4, 3.0, 6.8, 3.0);
                dc.Pop();
                break;

            case "flex":
            {
                Brush armBrush = FrozenBrush(EffectPalette.Blend(surface, accent, .2));
                var armGeo = new StreamGeometry();
                using (var c = armGeo.Open())
                {
                    c.BeginFigure(new Point(-6.0, 3.4), true, true);
                    c.BezierTo(new Point(-1.5, 6.2), new Point(5.8, 4.8), new Point(5.8, -1.4), true, false);
                    c.LineTo(new Point(4.6, -6.2), true, false);
                    c.LineTo(new Point(1.2, -6.2), true, false);
                    c.QuadraticBezierTo(new Point(1.6, -.8), new Point(-.4, -2.0), true, false);
                    c.QuadraticBezierTo(new Point(-3.2, -2.6), new Point(-6.0, 3.4), true, false);
                }
                armGeo.Freeze();
                dc.DrawGeometry(armBrush, FrozenPen(ink, 1.1), armGeo);
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    new(.2, -11.4, 5.8, 4.6, 2.1)
                ]);
                dc.DrawLine(softLine, new Point(.8, -9.2), new Point(4.4, -9.2));
                DrawWristCuff(dc, cuff, line, 1.0, -7.2, 4.2, 2.1);
                break;
            }

            case "callme":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-3.8, -.6, 3.1, 7.8, -56),
                    FingerShape(3.6, -1.8, 2.6, 7.6, 42),
                    new(-4.6, -3.6, 9.2, 8.2, 3.6)
                ]);
                dc.DrawArcStroke(line, new Point(-2.2, -2.8), new Point(2.2, -2.6), new Size(3.0, 1.8), true);
                dc.DrawArcStroke(softLine, new Point(-1.4, -1.0), new Point(1.6, -.8), new Size(2.4, 1.5), true);
                DrawWristCuff(dc, cuff, line, -3.4, 3.4, 6.8, 3.0);
                break;

            case "snap":
            {
                dc.PushTransform(new RotateTransform(28, 0, 2));
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-2.0, -3.2, 3.0, 8.6, -24),
                    FingerShape(1.4, -3.2, 2.9, 10.6, 46),
                    new(-4.8, -3.6, 9.6, 7.8, 3.4)
                ]);
                dc.DrawArcStroke(line, new Point(0, -1.6), new Point(3.8, .4), new Size(2.8, 1.8), true);
                DrawWristCuff(dc, cuff, line, -3.4, 3.0, 6.8, 3.0);
                DrawStarShape(dc, 9.5, -12.0, 2.8, FrozenBrush(Color.FromRgb(0xFA, 0xCC, 0x15)), null);
                dc.Pop();
                break;
            }

            case "clap":
            {
                double gap = Math.Abs(Math.Sin(breathPhase * 5.2)) * 2.4;
                foreach (int s in new[] { -1, 1 })
                {
                    dc.PushTransform(new TranslateTransform(s * (2.6 + gap), 0));
                    dc.PushTransform(new RotateTransform(s * -14, 0, 4));
                    DrawHandSilhouette(dc, glove, inkFill, outline,
                    [
                        new(-3.2, -10.4, 6.4, 13.6, 3.0)
                    ]);
                    DrawWristCuff(dc, cuff, line, -2.6, 2.6, 5.2, 2.6);
                    dc.Pop();
                    dc.Pop();
                }
                dc.DrawLine(FrozenPen(accent, 1.2), new Point(-7.5, -9), new Point(-5.5, -6.5));
                dc.DrawLine(FrozenPen(accent, 1.2), new Point(7.5, -9), new Point(5.5, -6.5));
                break;
            }

            case "pray":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    new(-4.0, -11.4, 8.0, 14.6, 3.4)
                ]);
                dc.DrawLine(line, new Point(0, -11.0), new Point(0, 3.0));
                dc.DrawArcStroke(softLine, new Point(-3.0, -5.0), new Point(-.4, -4.6), new Size(2.2, 1.2), true);
                dc.DrawArcStroke(softLine, new Point(.4, -4.6), new Point(3.0, -5.0), new Size(2.2, 1.2), true);
                DrawWristCuff(dc, cuff, line, -3.6, 3.0, 7.2, 3.0);
                break;

            case "crossed":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-.8, -3.4, 2.8, 10.6, 10),
                    FingerShape(1.4, -3.2, 2.8, 10.0, -20),
                    new(-4.8, -3.8, 9.6, 8.2, 3.6)
                ]);
                dc.DrawLine(line, new Point(-.2, -8.8), new Point(1.6, -4.4));
                dc.DrawArcStroke(line, new Point(-3.8, -.6), new Point(2.4, .2), new Size(4.2, 2.0), false);
                DrawWristCuff(dc, cuff, line, -3.4, 3.4, 6.8, 3.0);
                break;

            case "vulcan":
                DrawHandSilhouette(dc, glove, inkFill, outline,
                [
                    FingerShape(-3.6, -3.2, 2.3, 9.2, -22),
                    FingerShape(-1.8, -3.6, 2.4, 10.0, -12),
                    FingerShape(1.8, -3.6, 2.4, 10.0, 12),
                    FingerShape(3.6, -3.2, 2.3, 9.0, 22),
                    FingerShape(-4.4, -.4, 2.5, 6.2, -48),
                    new(-4.8, -3.8, 9.6, 8.2, 3.6)
                ]);
                dc.DrawLine(softLine, new Point(-3.2, -4.6), new Point(-2.6, -2.6));
                dc.DrawLine(softLine, new Point(3.2, -4.6), new Point(2.6, -2.6));
                dc.DrawArcStroke(softLine, new Point(-3.4, .4), new Point(1.6, -.2), new Size(3.6, 2.2), false);
                DrawWristCuff(dc, cuff, line, -3.4, 3.2, 6.8, 3.0);
                break;
        }

        dc.Pop();
        dc.Pop();
    }

    private static HandShape FingerShape(double x, double baseY, double width, double length, double angleDeg) =>
        new(x - width * .5, baseY - length, width, length + 2.4, width * .5, angleDeg, x, baseY);

    private static void DrawHandSilhouette(DrawingContext dc, Brush fill, Brush inkFill, Pen outline, IReadOnlyList<HandShape> shapes)
    {
        DrawHandPass(dc, inkFill, outline, shapes);
        DrawHandPass(dc, fill, null, shapes);
    }

    private static void DrawHandPass(DrawingContext dc, Brush fill, Pen? pen, IReadOnlyList<HandShape> shapes)
    {
        foreach (var s in shapes)
        {
            if (s.AngleDeg != 0) dc.PushTransform(new RotateTransform(s.AngleDeg, s.PivotX, s.PivotY));
            if (s.IsEllipse)
                dc.DrawEllipse(fill, pen, new Point(s.X + s.W * .5, s.Y + s.H * .5), s.W * .5, s.H * .5);
            else
                dc.DrawRoundedRectangle(fill, pen, new Rect(s.X, s.Y, s.W, s.H), s.Radius, s.Radius);
            if (s.AngleDeg != 0) dc.Pop();
        }
    }

    private static void DrawWristCuff(DrawingContext dc, Brush cuff, Pen line, double x, double y, double w, double h) =>
        dc.DrawRoundedRectangle(cuff, line, new Rect(x, y, w, h), 1.3, 1.3);

    private static void DrawShrugHand(DrawingContext dc, Brush glove, Brush inkFill, Pen outline, Pen line, Brush cuff, double breathPhase)
    {
        dc.PushTransform(new RotateTransform(-22 + Math.Sin(breathPhase * 2.2) * 5, 0, 3));
        DrawHandSilhouette(dc, glove, inkFill, outline,
        [
            new(-4.5, -1.8, 9.6, 4.4, 2.2)
        ]);
        dc.DrawLine(line, new Point(-1.0, -1.0), new Point(2.4, -.2));
        DrawWristCuff(dc, cuff, line, -5.0, .6, 3.4, 4.0);
        dc.Pop();
    }
}

internal static class DrawingContextHandExtensions
{
    public static void DrawArcStroke(this DrawingContext dc, Pen pen, Point start, Point end, Size radius, bool clockwise)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(start, false, false);
            c.ArcTo(end, radius, 0, false, clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false);
        }
        g.Freeze();
        dc.DrawGeometry(null, pen, g);
    }
}
