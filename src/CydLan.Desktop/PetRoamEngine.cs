using System.Windows;
using Point = System.Windows.Point;

namespace CydLan.Desktop;

/// <summary>Pure geometry and decision helpers for desktop pet roaming, multi-screen transitions, and cursor evasion.</summary>
internal static class PetRoamEngine
{
    internal readonly record struct DodgeResult(
        bool Dodged,
        bool Leaped,
        double NextLeft,
        double NextTop,
        double Facing);

    internal readonly record struct BounceStepResult(
        double NextLeft,
        double NextTop,
        double NextVx,
        double NextVy,
        bool Bounced);

    internal readonly record struct EdgeStepResult(
        double NextLeft,
        double NextTop,
        int NextEdge,
        int NextDir,
        double Facing,
        bool TurnedCorner);

    public static double SpeedMultiplier(string vibe, string roamSpeed, bool zoom, bool flyer)
    {
        double vibeFactor = zoom ? 1.9 : vibe switch
        {
            "hyper" => 1.68,
            "zoomies" => 1.45,
            "floaty" => .86,
            "calm" => .72,
            "sleepy" => .58,
            "tiptoe" => .74,
            "stroll" => .91,
            "waggle" => 1.09,
            "pogo" => 1.21,
            "shuffle" => .83,
            "sway" => .68,
            "drift" => .79,
            "jitter" => 1.57,
            "march" => 1.15,
            "glide" => 1.28,
            _ => 1.0
        };
        double paceFactor = roamSpeed switch
        {
            "chill" => .62,
            "fast" => 1.55,
            "turbo" => 2.35,
            _ => 1.0
        };
        return vibeFactor * paceFactor * (flyer ? 1.15 : 1.0);
    }

    public static Rect MovementBoundsForScreen(Rect work, double winWidth, double winHeight, double hitWidth, double hitHeight)
    {
        double sideMargin = (winWidth - hitWidth) * .5;
        double minLeft = work.Left - sideMargin + 6;
        double maxLeft = Math.Max(minLeft, work.Right - winWidth + sideMargin - 6);
        double minTop = work.Top - (winHeight - hitHeight) + 6;
        double maxTop = Math.Max(minTop, work.Bottom - winHeight - 6);
        return new Rect(minLeft, minTop, Math.Max(0, maxLeft - minLeft), Math.Max(0, maxTop - minTop));
    }

    public static int FindScreenIndex(IReadOnlyList<Rect> screens, double centerX, double centerY)
    {
        if (screens.Count <= 1) return 0;
        int best = 0;
        double bestDistSq = double.PositiveInfinity;
        for (int i = 0; i < screens.Count; i++)
        {
            var r = screens[i];
            if (r.Contains(centerX, centerY)) return i;
            double cx = Math.Clamp(centerX, r.Left, r.Right);
            double cy = Math.Clamp(centerY, r.Top, r.Bottom);
            double dx = centerX - cx, dy = centerY - cy;
            double dSq = dx * dx + dy * dy;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = i;
            }
        }
        return best;
    }

    public static int? FindAdjacentScreen(IReadOnlyList<Rect> screens, int currentIndex, int horizontalDir)
    {
        if (screens.Count <= 1 || currentIndex < 0 || currentIndex >= screens.Count || horizontalDir == 0) return null;
        var cur = screens[currentIndex];
        double curMidY = cur.Top + cur.Height * .5;
        int? best = null;
        double bestScore = double.PositiveInfinity;
        for (int i = 0; i < screens.Count; i++)
        {
            if (i == currentIndex) continue;
            var cand = screens[i];
            double gap = horizontalDir > 0 ? cand.Left - cur.Right : cur.Left - cand.Right;
            double dirDelta = horizontalDir > 0 ? cand.Left - cur.Left : cur.Left - cand.Left;
            if (dirDelta <= 10 || gap < -Math.Min(cur.Width, cand.Width) * .5 || gap > 140) continue;
            double candMidY = cand.Top + cand.Height * .5;
            double score = Math.Max(0, gap) + Math.Abs(candMidY - curMidY) * .35;
            if (score < bestScore)
            {
                bestScore = score;
                best = i;
            }
        }
        return best;
    }

    public static (double Left, double Top) ClampPosition(
        IReadOnlyList<Rect> screens, bool multiScreen,
        double targetLeft, double targetTop,
        double winWidth, double winHeight, double hitWidth, double hitHeight)
    {
        int idx = multiScreen ? FindScreenIndex(screens, targetLeft + winWidth * .5, targetTop + winHeight * .5) : 0;
        var b = MovementBoundsForScreen(screens[idx], winWidth, winHeight, hitWidth, hitHeight);
        return (Math.Clamp(targetLeft, b.Left, b.Right), Math.Clamp(targetTop, b.Top, b.Bottom));
    }

    public static Point PickWanderTarget(
        IReadOnlyList<Rect> screens, bool multiScreen,
        double currentLeft, double currentTop,
        double winWidth, double winHeight, double hitWidth, double hitHeight,
        Random? rng = null)
    {
        rng ??= Random.Shared;
        int screenIdx = multiScreen && screens.Count > 1 && rng.Next(5) < 2
            ? rng.Next(screens.Count)
            : FindScreenIndex(screens, currentLeft + winWidth * .5, currentTop + winHeight * .5);
        var b = MovementBoundsForScreen(screens[multiScreen ? screenIdx : 0], winWidth, winHeight, hitWidth, hitHeight);
        double minStep = Math.Min(120, Math.Max(b.Width, b.Height) * .28);
        for (int attempt = 0; attempt < 6; attempt++)
        {
            bool far = attempt >= 3 || rng.Next(4) == 0 || (multiScreen && screens.Count > 1);
            double tx = far
                ? b.Left + rng.NextDouble() * b.Width
                : Math.Clamp(currentLeft + (rng.NextDouble() * 2 - 1) * b.Width * .38, b.Left, b.Right);
            double ty = far
                ? b.Top + rng.NextDouble() * b.Height
                : Math.Clamp(currentTop + (rng.NextDouble() * 2 - 1) * b.Height * .38, b.Top, b.Bottom);
            if (rng.Next(4) == 0) ty = b.Bottom;
            double stepDist = Math.Sqrt(Math.Pow(tx - currentLeft, 2) + Math.Pow(ty - currentTop, 2));
            if (stepDist >= minStep || minStep <= 1)
                return new Point(tx, ty);
        }
        return new Point(
            currentLeft < b.Left + b.Width * .5 ? b.Right : b.Left,
            currentTop < b.Top + b.Height * .5 ? b.Bottom : b.Top);
    }

    public static DodgeResult TryComputeDodge(
        Rect petHitRect, Point cursorDip,
        IReadOnlyList<Rect> screens, bool multiScreen,
        double currentLeft, double currentTop,
        double winWidth, double winHeight, double hitWidth, double hitHeight,
        double speedMultiplier, bool allowVertical)
    {
        double hitCx = petHitRect.Left + petHitRect.Width * .5;
        double hitCy = petHitRect.Top + petHitRect.Height * .5;
        double dx = hitCx - cursorDip.X;
        double dy = allowVertical ? hitCy - cursorDip.Y : 0;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double triggerRadius = Math.Max(78, Math.Max(petHitRect.Width, petHitRect.Height) * .95);
        if (dist >= triggerRadius && !petHitRect.Contains(cursorDip))
            return new DodgeResult(false, false, currentLeft, currentTop, 1);

        double ux = dist > 1 ? dx / dist : (hitCx >= cursorDip.X ? 1 : -1);
        double uy = dist > 1 ? dy / dist : (allowVertical ? -.45 : 0);
        if (!allowVertical) uy = 0;

        double urgency = 1.0 + Math.Clamp(1.0 - dist / triggerRadius, 0, 1) * .9;
        double step = Math.Clamp(5.2 * speedMultiplier * urgency, 4.0, 22.0);
        double rawLeft = currentLeft + ux * step;
        double rawTop = currentTop + uy * step;
        var (clampedLeft, clampedTop) = ClampPosition(screens, multiScreen, rawLeft, rawTop, winWidth, winHeight, hitWidth, hitHeight);

        double moved = Math.Sqrt(Math.Pow(clampedLeft - currentLeft, 2) + Math.Pow(clampedTop - currentTop, 2));
        double dodgeFacing = Math.Abs(ux) > .15 ? (ux > 0 ? 1 : -1) : (hitCx >= cursorDip.X ? 1 : -1);
        if (moved >= step * .35)
            return new DodgeResult(true, false, clampedLeft, clampedTop, dodgeFacing);

        // Cornered against an edge or corner: vault past the cursor into open desktop space (or another monitor).
        int curIdx = multiScreen ? FindScreenIndex(screens, currentLeft + winWidth * .5, currentTop + winHeight * .5) : 0;
        int targetIdx = curIdx;
        if (multiScreen && screens.Count > 1)
            targetIdx = (curIdx + 1) % screens.Count;

        var b = MovementBoundsForScreen(screens[targetIdx], winWidth, winHeight, hitWidth, hitHeight);
        double leapLeft;
        double leapTop;
        if (targetIdx != curIdx)
        {
            leapLeft = b.Left + b.Width * .5;
            leapTop = allowVertical ? b.Top + b.Height * .5 : b.Bottom;
        }
        else
        {
            double cursorRelX = (cursorDip.X - winWidth * .5) - b.Left;
            double openLeft = cursorRelX > b.Width * .5 ? Math.Min(b.Left + 150, b.Left + b.Width * .28) : Math.Max(b.Right - 150, b.Left + b.Width * .72);
            leapLeft = Math.Clamp(openLeft, b.Left, b.Right);
            if (allowVertical)
            {
                double cursorRelY = (cursorDip.Y - winHeight * .5) - b.Top;
                double openTop = cursorRelY > b.Height * .5 ? Math.Min(b.Top + 130, b.Top + b.Height * .28) : Math.Max(b.Bottom - 130, b.Top + b.Height * .72);
                leapTop = Math.Clamp(openTop, b.Top, b.Bottom);
            }
            else
            {
                leapTop = currentTop;
            }
        }
        double leapFacing = Math.Abs(leapLeft - currentLeft) > 1 ? (leapLeft > currentLeft ? 1 : -1) : dodgeFacing;
        return new DodgeResult(true, true, leapLeft, leapTop, leapFacing);
    }

    public static BounceStepResult StepBounce(
        IReadOnlyList<Rect> screens, bool multiScreen,
        double currentLeft, double currentTop,
        double vx, double vy, double step,
        double winWidth, double winHeight, double hitWidth, double hitHeight)
    {
        if (Math.Abs(vx) < .05 && Math.Abs(vy) < .05) { vx = .78; vy = .62; }
        double len = Math.Sqrt(vx * vx + vy * vy);
        vx /= len; vy /= len;

        double nextLeft = currentLeft + vx * step;
        double nextTop = currentTop + vy * step;

        if (multiScreen && screens.Count > 1)
        {
            double nextCx = nextLeft + winWidth * .5;
            double nextCy = nextTop + winHeight * .5;
            int destIdx = FindScreenIndex(screens, nextCx, nextCy);
            var destBounds = MovementBoundsForScreen(screens[destIdx], winWidth, winHeight, hitWidth, hitHeight);
            if (nextLeft >= destBounds.Left && nextLeft <= destBounds.Right &&
                nextTop >= destBounds.Top && nextTop <= destBounds.Bottom)
            {
                return new BounceStepResult(nextLeft, nextTop, vx, vy, false);
            }
        }

        int idx = multiScreen ? FindScreenIndex(screens, currentLeft + winWidth * .5, currentTop + winHeight * .5) : 0;
        var b = MovementBoundsForScreen(screens[idx], winWidth, winHeight, hitWidth, hitHeight);
        bool bounced = false;
        double nvx = vx, nvy = vy;

        if (nextLeft < b.Left)
        {
            if (multiScreen && FindAdjacentScreen(screens, idx, -1) is int adj)
            {
                var ab = MovementBoundsForScreen(screens[adj], winWidth, winHeight, hitWidth, hitHeight);
                nextTop = Math.Clamp(nextTop, ab.Top, ab.Bottom);
                return new BounceStepResult(nextLeft, nextTop, nvx, nvy, false);
            }
            nextLeft = b.Left; nvx = Math.Abs(vx); bounced = true;
        }
        else if (nextLeft > b.Right)
        {
            if (multiScreen && FindAdjacentScreen(screens, idx, +1) is int adj)
            {
                var ab = MovementBoundsForScreen(screens[adj], winWidth, winHeight, hitWidth, hitHeight);
                nextTop = Math.Clamp(nextTop, ab.Top, ab.Bottom);
                return new BounceStepResult(nextLeft, nextTop, nvx, nvy, false);
            }
            nextLeft = b.Right; nvx = -Math.Abs(vx); bounced = true;
        }

        if (nextTop < b.Top) { nextTop = b.Top; nvy = Math.Abs(vy); bounced = true; }
        else if (nextTop > b.Bottom) { nextTop = b.Bottom; nvy = -Math.Abs(vy); bounced = true; }

        return new BounceStepResult(nextLeft, nextTop, nvx, nvy, bounced);
    }

    public static EdgeStepResult StepEdgePatrol(
        IReadOnlyList<Rect> screens, bool multiScreen,
        double currentLeft, double currentTop,
        int edgeIndex, int dir, double step,
        double winWidth, double winHeight, double hitWidth, double hitHeight)
    {
        int idx = multiScreen ? FindScreenIndex(screens, currentLeft + winWidth * .5, currentTop + winHeight * .5) : 0;
        var b = MovementBoundsForScreen(screens[idx], winWidth, winHeight, hitWidth, hitHeight);
        int edge = ((edgeIndex % 4) + 4) % 4;
        int d = dir >= 0 ? 1 : -1;

        // Edges: 0 = Bottom (y = b.Bottom), 1 = Right (x = b.Right), 2 = Top (y = b.Top), 3 = Left (x = b.Left).
        double x = currentLeft, y = currentTop;
        bool turned = false;
        double nextFacing = d >= 0 ? 1 : -1;

        switch (edge)
        {
            case 0: // Bottom edge: d > 0 moves right, d < 0 moves left.
                y = b.Bottom;
                x += d * step;
                if (x >= b.Right)
                {
                    if (multiScreen && FindAdjacentScreen(screens, idx, +1) is int adj)
                    {
                        var ab = MovementBoundsForScreen(screens[adj], winWidth, winHeight, hitWidth, hitHeight);
                        return new EdgeStepResult(Math.Max(ab.Left, x), ab.Bottom, 0, d, 1, false);
                    }
                    x = b.Right; edge = d > 0 ? 1 : 3; turned = true;
                }
                else if (x <= b.Left)
                {
                    if (multiScreen && FindAdjacentScreen(screens, idx, -1) is int adj)
                    {
                        var ab = MovementBoundsForScreen(screens[adj], winWidth, winHeight, hitWidth, hitHeight);
                        return new EdgeStepResult(Math.Min(ab.Right, x), ab.Bottom, 0, d, -1, false);
                    }
                    x = b.Left; edge = d > 0 ? 1 : 3; turned = true;
                }
                nextFacing = d > 0 ? 1 : -1;
                break;

            case 1: // Right edge: d > 0 moves up, d < 0 moves down.
                x = b.Right;
                y -= d * step;
                nextFacing = -1;
                if (y <= b.Top) { y = b.Top; edge = 2; turned = true; }
                else if (y >= b.Bottom) { y = b.Bottom; edge = 0; turned = true; }
                break;

            case 2: // Top edge: d > 0 moves left, d < 0 moves right.
                y = b.Top;
                x -= d * step;
                nextFacing = d > 0 ? -1 : 1;
                if (x <= b.Left)
                {
                    if (multiScreen && FindAdjacentScreen(screens, idx, -1) is int adj)
                    {
                        var ab = MovementBoundsForScreen(screens[adj], winWidth, winHeight, hitWidth, hitHeight);
                        return new EdgeStepResult(Math.Min(ab.Right, x), ab.Top, 2, d, -1, false);
                    }
                    x = b.Left; edge = d > 0 ? 3 : 1; turned = true;
                }
                else if (x >= b.Right)
                {
                    if (multiScreen && FindAdjacentScreen(screens, idx, +1) is int adj)
                    {
                        var ab = MovementBoundsForScreen(screens[adj], winWidth, winHeight, hitWidth, hitHeight);
                        return new EdgeStepResult(Math.Max(ab.Left, x), ab.Top, 2, d, 1, false);
                    }
                    x = b.Right; edge = d > 0 ? 3 : 1; turned = true;
                }
                break;

            case 3: // Left edge: d > 0 moves down, d < 0 moves up.
                x = b.Left;
                y += d * step;
                nextFacing = 1;
                if (y >= b.Bottom) { y = b.Bottom; edge = 0; turned = true; }
                else if (y <= b.Top) { y = b.Top; edge = 2; turned = true; }
                break;
        }

        return new EdgeStepResult(x, y, edge, d, nextFacing, turned);
    }

    public static (double NextLeft, double NextTop, double Facing) StepCursorOrbit(
        Point cursorDip,
        IReadOnlyList<Rect> screens, bool multiScreen,
        double currentLeft, double currentTop,
        double orbitPhase, double orbitRadius,
        double winWidth, double winHeight, double hitWidth, double hitHeight,
        double speedMultiplier, bool allowVertical)
    {
        double targetCenterX = cursorDip.X + Math.Cos(orbitPhase) * orbitRadius;
        double targetCenterY = cursorDip.Y + (allowVertical ? Math.Sin(orbitPhase) * orbitRadius * .75 : 0);
        double targetLeft = targetCenterX - winWidth * .5;
        double targetTop = allowVertical ? targetCenterY - winHeight * .5 : currentTop;
        double dx = targetLeft - currentLeft;
        double dy = targetTop - currentTop;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double maxStep = Math.Clamp(3.8 * speedMultiplier, 2.0, 14.0);
        double nextLeft = dist > maxStep && dist > 0.001 ? currentLeft + dx / dist * maxStep : targetLeft;
        double nextTop = dist > maxStep && dist > 0.001 ? currentTop + dy / dist * maxStep : targetTop;
        var clamped = ClampPosition(screens, multiScreen, nextLeft, nextTop, winWidth, winHeight, hitWidth, hitHeight);
        double facing = Math.Abs(dx) > 1 ? (dx >= 0 ? 1 : -1) : (cursorDip.X >= clamped.Left + winWidth * .5 ? 1 : -1);
        return (clamped.Left, clamped.Top, facing);
    }
}
