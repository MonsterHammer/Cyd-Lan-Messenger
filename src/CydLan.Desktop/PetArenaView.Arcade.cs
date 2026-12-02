using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using CydLan.Core;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Point = System.Windows.Point;

namespace CydLan.Desktop;

/// <summary>Lucky Arcade gambling mini-games (Slots, Dice, Chests) and the 8-team Tournament Bracket renderer.</summary>
public partial class PetArenaView
{
    private static readonly string[] DieFaces = ["⚀", "⚁", "⚂", "⚃", "⚄", "⚅"];

    private int slotBet = 25;
    private int diceBet = 25;
    private bool arcadeBusy;
    private bool chestRevealed;

    private void RefreshArcade(bool battleBusy)
    {
        if (SlotSpinButton is null) return;
        int coins = arena.Progress.Coins;
        bool free = !battleBusy && !arcadeBusy;

        SlotSpinButton.Content = $"Spin · {slotBet}";
        SlotSpinButton.IsEnabled = free && coins >= slotBet;

        bool canDice = free && coins >= diceBet;
        DiceUnderButton.IsEnabled = canDice;
        DiceSevenButton.IsEnabled = canDice;
        DiceOverButton.IsEnabled = canDice;

        bool canChest = free && !chestRevealed && coins >= PetArcade.ChestPrice;
        ChestButton0.IsEnabled = canChest;
        ChestButton1.IsEnabled = canChest;
        ChestButton2.IsEnabled = canChest;
        ChestResetButton.IsEnabled = free && coins >= PetArcade.ChestPrice;
    }

    private void ArcadeTab_Checked(object sender, RoutedEventArgs e)
    {
        if (SlotsPanel is null) return;
        SlotsPanel.Visibility = SlotsTabButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        DicePanel.Visibility = DiceTabButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ChestsPanel.Visibility = ChestsTabButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SlotBet_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string raw } && int.TryParse(raw, out int bet))
        {
            slotBet = bet;
            RefreshArcade(arena.CurrentCard is { Finished: false });
        }
    }

    private void DiceBet_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string raw } && int.TryParse(raw, out int bet))
        {
            diceBet = bet;
            RefreshArcade(arena.CurrentCard is { Finished: false });
        }
    }

    private async void SlotSpin_Click(object sender, RoutedEventArgs e)
    {
        if (arcadeBusy) return;
        if (arena.PlaySlots(slotBet) is not { } result) return;

        arcadeBusy = true;
        RefreshArcade(battleBusy: false);
        SlotResultText.Text = "";

        Border[] boxes = [SlotReelBox0, SlotReelBox1, SlotReelBox2];
        TextBlock[] glyphs = [SlotReelGlyph0, SlotReelGlyph1, SlotReelGlyph2];
        TextBlock[] names = [SlotReelName0, SlotReelName1, SlotReelName2];
        ScaleTransform[] scales = [SlotReelScale0, SlotReelScale1, SlotReelScale2];
        var lineBrush = (Brush)FindResource("Line");
        foreach (var b in boxes) b.BorderBrush = lineBrush;

        int[] stopTicks = [7, 11, 15];
        for (int tick = 0; tick <= 15; tick++)
        {
            for (int r = 0; r < 3; r++)
            {
                if (tick < stopTicks[r])
                {
                    var sym = PetArcade.SlotSymbols[Random.Shared.Next(PetArcade.SlotSymbols.Count)];
                    glyphs[r].Text = sym.Glyph;
                    names[r].Text = sym.Name;
                }
                else if (tick == stopTicks[r])
                {
                    var sym = PetArcade.SlotSymbols[result.Reels[r]];
                    glyphs[r].Text = sym.Glyph;
                    names[r].Text = sym.Name;
                    boxes[r].BorderBrush = Frozen(sym.Color);
                    var pop = new DoubleAnimation(1.16, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = Spring };
                    scales[r].BeginAnimation(ScaleTransform.ScaleXProperty, pop);
                    scales[r].BeginAnimation(ScaleTransform.ScaleYProperty, pop);
                }
            }
            await Task.Delay(55);
        }

        if (result.Payout > 0)
        {
            string extra = result.BonusCard is { } card
                ? (result.DuplicateCoins > 0 ? $" · {card.Name} (+{result.DuplicateCoins})" : $" · +{card.Name}!")
                : "";
            SlotResultText.Text = $"+{result.Payout} · {result.Label}{extra}";
            SlotResultText.Foreground = Frozen("#22C55E");
        }
        else
        {
            SlotResultText.Text = $"-{result.Bet}";
            SlotResultText.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        }

        arcadeBusy = false;
        RefreshCards();
    }

    private async void DicePlay_Click(object sender, RoutedEventArgs e)
    {
        if (arcadeBusy || sender is not FrameworkElement { Tag: string raw }) return;
        var pick = raw switch
        {
            "under" => PetArcade.DicePick.Under,
            "seven" => PetArcade.DicePick.Seven,
            _ => PetArcade.DicePick.Over
        };
        if (arena.PlayDice(diceBet, pick) is not { } result) return;

        arcadeBusy = true;
        RefreshArcade(battleBusy: false);
        DiceResultText.Text = "";
        var lineBrush = (Brush)FindResource("Line");
        DieBox0.BorderBrush = lineBrush;
        DieBox1.BorderBrush = lineBrush;

        var spin0 = new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(520)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var spin1 = new DoubleAnimation(0, -360, TimeSpan.FromMilliseconds(520)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        DieRot0.BeginAnimation(RotateTransform.AngleProperty, spin0);
        DieRot1.BeginAnimation(RotateTransform.AngleProperty, spin1);

        for (int i = 0; i < 8; i++)
        {
            int f0 = Random.Shared.Next(6), f1 = Random.Shared.Next(6);
            DieGlyph0.Text = DieFaces[f0];
            DieGlyph1.Text = DieFaces[f1];
            DiceSumText.Text = (f0 + f1 + 2).ToString();
            await Task.Delay(62);
        }

        DieGlyph0.Text = DieFaces[result.Die1 - 1];
        DieGlyph1.Text = DieFaces[result.Die2 - 1];
        DiceSumText.Text = (result.Die1 + result.Die2).ToString();

        var pop = new DoubleAnimation(1.18, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = Spring };
        DieScale0.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        DieScale0.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
        DieScale1.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        DieScale1.BeginAnimation(ScaleTransform.ScaleYProperty, pop);

        var outcomeBrush = result.Won ? Frozen("#22C55E") : Frozen("#EF4444");
        DieBox0.BorderBrush = outcomeBrush;
        DieBox1.BorderBrush = outcomeBrush;
        DiceResultText.Text = result.Won ? $"+{result.Payout} · {result.Label}" : $"-{result.Bet} · {result.Label}";
        DiceResultText.Foreground = result.Won ? Frozen("#22C55E") : (Brush)FindResource("Muted");

        arcadeBusy = false;
        RefreshCards();
    }

    private void ChestPick_Click(object sender, RoutedEventArgs e)
    {
        if (arcadeBusy || chestRevealed || sender is not FrameworkElement { Tag: string raw } || !int.TryParse(raw, out int idx)) return;
        if (arena.PlayChest(idx) is not { } result) return;

        chestRevealed = true;
        System.Windows.Controls.Button[] btns = [ChestButton0, ChestButton1, ChestButton2];
        TextBlock[] icons = [ChestIcon0, ChestIcon1, ChestIcon2];
        TextBlock[] labels = [ChestLabel0, ChestLabel1, ChestLabel2];

        for (int i = 0; i < 3; i++)
        {
            var slot = result.Chests[i];
            bool chosen = i == result.PickedIndex;
            icons[i].Text = slot.Kind switch
            {
                "jackpot" => slot.Card is not null ? "🃏" : "💰",
                "good" => slot.Card is not null ? "🃏" : "🪙",
                _ => "💨"
            };
            labels[i].Text = slot.Card is not null
                ? slot.Card.Name
                : slot.Coins > 0 ? $"+{slot.Coins}" : "Empty";
            btns[i].Opacity = chosen ? 1 : .52;
            btns[i].BorderBrush = chosen
                ? (slot.Kind == "jackpot" ? Frozen("#EAB308") : slot.Kind == "good" ? Frozen("#22C55E") : Frozen("#EF4444"))
                : (Brush)FindResource("Line");
            btns[i].BorderThickness = new Thickness(chosen ? 2.2 : 1);
        }

        var pickedSlot = result.Picked;
        if (pickedSlot.Card is { } card)
        {
            ChestResultText.Text = pickedSlot.DuplicateCoins > 0
                ? $"{card.Name} (+{pickedSlot.DuplicateCoins})"
                : $"+{card.Name} ({RarityName(card.Rarity)})";
            ChestResultText.Foreground = RarityBrush(card.Rarity);
        }
        else if (pickedSlot.Coins > 0)
        {
            ChestResultText.Text = $"+{pickedSlot.Coins} coins";
            ChestResultText.Foreground = Frozen("#22C55E");
        }
        else
        {
            ChestResultText.Text = $"-{result.Cost}";
            ChestResultText.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        }

        ChestResetButton.Visibility = Visibility.Visible;
        RefreshCards();
    }

    private void ChestReset_Click(object sender, RoutedEventArgs e)
    {
        chestRevealed = false;
        System.Windows.Controls.Button[] btns = [ChestButton0, ChestButton1, ChestButton2];
        TextBlock[] icons = [ChestIcon0, ChestIcon1, ChestIcon2];
        TextBlock[] labels = [ChestLabel0, ChestLabel1, ChestLabel2];
        var lineBrush = (Brush)FindResource("Line");
        for (int i = 0; i < 3; i++)
        {
            icons[i].Text = "🎁";
            labels[i].Text = PetArcade.ChestPrice.ToString();
            btns[i].Opacity = 1;
            btns[i].BorderBrush = lineBrush;
            btns[i].BorderThickness = new Thickness(1);
        }
        ChestResultText.Text = "";
        ChestResetButton.Visibility = Visibility.Collapsed;
        RefreshArcade(arena.CurrentCard is { Finished: false });
    }

    // ── 8-Team Single-Elimination Tournament Bracket ─────────────────────

    private void RenderTournamentBracket(PetTournament.Event tourney)
    {
        if (TournamentBracketCanvas is null) return;
        TournamentBracketCanvas.Children.Clear();

        var p = arena.Progress;
        var tree = PetTournament.BuildTree(tourney, p, model.Settings.DisplayName);

        const double colW = 136;
        const double matchH = 50;
        const double headerH = 20;
        double[] colX = [4, 172, 340, 504];
        double[] qfY = [headerH + 4, headerH + 66, headerH + 132, headerH + 194];
        double[] sfY = [(qfY[0] + qfY[1]) / 2, (qfY[2] + qfY[3]) / 2];
        double finY = (sfY[0] + sfY[1]) / 2;

        TournamentBracketCanvas.Width = 636;
        TournamentBracketCanvas.Height = headerH + 252;

        var accentBrush = (Brush)FindResource("Accent");
        var lineBrush = (Brush)FindResource("Line");
        var mutedBrush = (Brush)FindResource("Muted");
        var surfaceBrush = (Brush)FindResource("Canvas");

        void AddColHeader(double x, double w, string title)
        {
            var tb = new TextBlock
            {
                Text = title,
                Width = w,
                TextAlignment = TextAlignment.Center,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = mutedBrush
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, 2);
            TournamentBracketCanvas.Children.Add(tb);
        }

        AddColHeader(colX[0], colW, "QUARTERFINALS");
        AddColHeader(colX[1], colW, "SEMIFINALS");
        AddColHeader(colX[2], colW, "FINAL");
        AddColHeader(colX[3], 124, "CHAMPION");

        void AddConnector(double x1, double y1, double x2, double y2, bool highlight)
        {
            double midX = (x1 + x2) / 2;
            var poly = new Polyline
            {
                Points = [new Point(x1, y1), new Point(midX, y1), new Point(midX, y2), new Point(x2, y2)],
                Stroke = highlight ? accentBrush : lineBrush,
                StrokeThickness = highlight ? 2 : 1.2,
                Opacity = highlight ? 1 : .75
            };
            TournamentBracketCanvas.Children.Add(poly);
        }

        // Draw connectors first so cards sit cleanly on top.
        AddConnector(colX[0] + colW, qfY[0] + matchH / 2, colX[1], sfY[0] + matchH / 2, tree.Quarterfinals[0].WinnerIndex >= 0);
        AddConnector(colX[0] + colW, qfY[1] + matchH / 2, colX[1], sfY[0] + matchH / 2, tree.Quarterfinals[1].WinnerIndex >= 0);
        AddConnector(colX[0] + colW, qfY[2] + matchH / 2, colX[1], sfY[1] + matchH / 2, tree.Quarterfinals[2].WinnerIndex >= 0);
        AddConnector(colX[0] + colW, qfY[3] + matchH / 2, colX[1], sfY[1] + matchH / 2, tree.Quarterfinals[3].WinnerIndex >= 0);

        AddConnector(colX[1] + colW, sfY[0] + matchH / 2, colX[2], finY + matchH / 2, tree.Semifinals[0].WinnerIndex >= 0);
        AddConnector(colX[1] + colW, sfY[1] + matchH / 2, colX[2], finY + matchH / 2, tree.Semifinals[1].WinnerIndex >= 0);

        AddConnector(colX[2] + colW, finY + matchH / 2, colX[3], finY + matchH / 2, tree.Champion is not null);

        PetAppearance LookOf(PetTournament.BracketEntrant entrant) =>
            entrant.IsPlayer ? model.GetPetAppearance(0) : PetArena.LookForSeed(entrant.LookSeed, out _);

        Border BuildMatchCard(PetTournament.BracketMatch m)
        {
            FrameworkElement Row(PetTournament.BracketEntrant entrant, int idx)
            {
                bool won = m.WinnerIndex == idx;
                bool lost = m.WinnerIndex >= 0 && !won;
                var row = new DockPanel
                {
                    Margin = new Thickness(4, 2, 4, 2),
                    Opacity = !entrant.Known ? .45 : lost ? .42 : 1
                };
                if (entrant.Known)
                {
                    var mini = new FloatingPetVisual { Width = 18, Height = 16, PetStyle = LookOf(entrant), Margin = new Thickness(0, 0, 4, 0) };
                    DockPanel.SetDock(mini, Dock.Left);
                    row.Children.Add(mini);
                    var el = ElementBadgeVisual(entrant.Element, 12);
                    el.Margin = new Thickness(0, 0, 4, 0);
                    el.VerticalAlignment = VerticalAlignment.Center;
                    DockPanel.SetDock(el, Dock.Left);
                    row.Children.Add(el);
                }
                if (won)
                {
                    var check = new TextBlock { Text = "✓", FontSize = 10, FontWeight = FontWeights.Black, Foreground = Frozen("#22C55E"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0) };
                    DockPanel.SetDock(check, Dock.Right);
                    row.Children.Add(check);
                }
                row.Children.Add(new TextBlock
                {
                    Text = entrant.Name,
                    FontSize = 10.5,
                    FontWeight = entrant.IsPlayer || won ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = entrant.IsPlayer ? accentBrush : (Brush)FindResource("Ink"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                });
                return row;
            }

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(Row(m.Top, 0));
            stack.Children.Add(new Border { Height = 1, Background = lineBrush, Margin = new Thickness(4, 1, 4, 1), Opacity = .6 });
            stack.Children.Add(Row(m.Bottom, 1));

            return new Border
            {
                Width = colW,
                Height = matchH,
                CornerRadius = new CornerRadius(8),
                Background = m.IsCurrent ? (Brush)FindResource("AccentSoft") : surfaceBrush,
                BorderBrush = m.IsCurrent ? accentBrush : (m.IsPlayerMatch ? Frozen("#22C55E") : lineBrush),
                BorderThickness = new Thickness(m.IsCurrent ? 2 : 1.2),
                Child = stack
            };
        }

        for (int i = 0; i < 4; i++)
        {
            var card = BuildMatchCard(tree.Quarterfinals[i]);
            Canvas.SetLeft(card, colX[0]);
            Canvas.SetTop(card, qfY[i]);
            TournamentBracketCanvas.Children.Add(card);
        }
        for (int i = 0; i < 2; i++)
        {
            var card = BuildMatchCard(tree.Semifinals[i]);
            Canvas.SetLeft(card, colX[1]);
            Canvas.SetTop(card, sfY[i]);
            TournamentBracketCanvas.Children.Add(card);
        }
        var finalCard = BuildMatchCard(tree.Final);
        Canvas.SetLeft(finalCard, colX[2]);
        Canvas.SetTop(finalCard, finY);
        TournamentBracketCanvas.Children.Add(finalCard);

        // Champion pedestal
        var champStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
        if (tree.Champion is { } champ)
        {
            champStack.Children.Add(new TextBlock { Text = "🏆", FontSize = 18, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            var champPet = new FloatingPetVisual { Width = 34, Height = 30, PetStyle = LookOf(champ), HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
            champStack.Children.Add(champPet);
            champStack.Children.Add(new TextBlock { Text = champ.Name, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Frozen("#EAB308"), HorizontalAlignment = System.Windows.HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 110 });
        }
        else
        {
            champStack.Children.Add(new TextBlock { Text = "🏆", FontSize = 22, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Opacity = .55 });
            champStack.Children.Add(new TextBlock { Text = "TBD", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = mutedBrush, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
        }

        var champCard = new Border
        {
            Width = 124,
            Height = 76,
            CornerRadius = new CornerRadius(10),
            Background = tree.Champion is not null ? Frozen("#22EAB308") : surfaceBrush,
            BorderBrush = tree.Champion is not null ? Frozen("#EAB308") : lineBrush,
            BorderThickness = new Thickness(tree.Champion is not null ? 2 : 1.2),
            Child = champStack
        };
        Canvas.SetLeft(champCard, colX[3]);
        Canvas.SetTop(champCard, finY + (matchH - 76) / 2);
        TournamentBracketCanvas.Children.Add(champCard);
    }

    // ── Mouse-wheel forwarding & Tournament Circuit Map ──────────────────

    private bool mapPointerDown, mapDragging;
    private Point mapDragOrigin;
    private double mapDragStartOffset;
    private int lastCenteredMapPlace;

    private void HorizontalScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not System.Windows.Controls.ScrollViewer nested) return;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift && nested.ScrollableWidth > 0)
        {
            nested.ScrollToHorizontalOffset(nested.HorizontalOffset - e.Delta * .45);
            e.Handled = true;
            return;
        }
        if (TournamentTab.ScrollableHeight > 0)
        {
            TournamentTab.ScrollToVerticalOffset(TournamentTab.VerticalOffset - e.Delta * .45);
            e.Handled = true;
            return;
        }
        if (nested.ScrollableWidth > 0)
        {
            nested.ScrollToHorizontalOffset(nested.HorizontalOffset - e.Delta * .45);
            e.Handled = true;
        }
    }

    private void TournamentMapScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (TournamentMapScroll is null) return;
        if (TournamentMapScroll.ScrollableWidth > 0)
        {
            TournamentMapScroll.ScrollToHorizontalOffset(TournamentMapScroll.HorizontalOffset - e.Delta * .75);
            e.Handled = true;
            return;
        }
        if (TournamentTab.ScrollableHeight > 0)
        {
            TournamentTab.ScrollToVerticalOffset(TournamentTab.VerticalOffset - e.Delta * .45);
            e.Handled = true;
        }
    }

    private void TournamentMapScroll_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (TournamentMapScroll is null) return;
        mapPointerDown = true;
        mapDragging = false;
        mapDragOrigin = e.GetPosition(TournamentMapScroll);
        mapDragStartOffset = TournamentMapScroll.HorizontalOffset;
    }

    private void TournamentMapScroll_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!mapPointerDown || TournamentMapScroll is null || e.LeftButton != MouseButtonState.Pressed) return;
        double dx = e.GetPosition(TournamentMapScroll).X - mapDragOrigin.X;
        if (!mapDragging && Math.Abs(dx) > 5)
        {
            mapDragging = true;
            TournamentMapScroll.CaptureMouse();
        }
        if (mapDragging)
        {
            TournamentMapScroll.ScrollToHorizontalOffset(mapDragStartOffset - dx);
            e.Handled = true;
        }
    }

    private void TournamentMapScroll_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!mapPointerDown) return;
        mapPointerDown = false;
        if (mapDragging && TournamentMapScroll is not null)
        {
            TournamentMapScroll.ReleaseMouseCapture();
            e.Handled = true;
        }
        mapDragging = false;
    }

    private void TournamentMapPrev_Click(object sender, RoutedEventArgs e)
    {
        if (TournamentMapScroll is null) return;
        double step = Math.Max(240, TournamentMapScroll.ViewportWidth * .65);
        TournamentMapScroll.ScrollToHorizontalOffset(Math.Max(0, TournamentMapScroll.HorizontalOffset - step));
    }

    private void TournamentMapNext_Click(object sender, RoutedEventArgs e)
    {
        if (TournamentMapScroll is null) return;
        double step = Math.Max(240, TournamentMapScroll.ViewportWidth * .65);
        TournamentMapScroll.ScrollToHorizontalOffset(Math.Min(TournamentMapScroll.ScrollableWidth, TournamentMapScroll.HorizontalOffset + step));
    }

    private void TournamentMapScroll_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (LobbyPanel.IsVisible && TournamentTab.IsVisible && TournamentMapCanvas.Children.Count == 0)
            RenderTournamentMap();
    }

    private void RenderTournamentMap()
    {
        if (TournamentMapCanvas is null || TournamentMapScroll is null) return;
        TournamentMapCanvas.Children.Clear();

        var p = arena.Progress;
        int count = PetTournament.Places.Count;
        int unlocked = Math.Clamp(p.TournamentUnlocked, 1, count);
        int selected = Math.Clamp(p.TournamentPlace, 1, unlocked);
        int clearedCount = PetTournament.Places.Count(pl => PetTournament.IsPlaceCleared(p, pl.Number));
        TourneyMapProgressText.Text = $"{clearedCount} / {count} cleared";

        const double nodeSpacing = 96;
        const double padX = 58;
        double w = padX * 2 + (count - 1) * nodeSpacing;
        const double h = 182;
        TournamentMapCanvas.Width = w;
        TournamentMapCanvas.Height = h;

        var accentBrush = (Brush)FindResource("Accent");
        var softBrush = (Brush)FindResource("AccentSoft");
        var lineBrush = (Brush)FindResource("Line");
        var mutedBrush = (Brush)FindResource("Muted");
        var inkBrush = (Brush)FindResource("Ink");
        var surfaceBrush = (Brush)FindResource("Surface");
        bool busy = arena.CurrentCard is { Finished: false };

        // Subtle cartographic grid lines across the full scrollable route.
        for (double gx = nodeSpacing; gx < w; gx += nodeSpacing * 2)
            TournamentMapCanvas.Children.Add(new Line { X1 = gx, Y1 = 0, X2 = gx, Y2 = h, Stroke = lineBrush, StrokeThickness = 1, StrokeDashArray = [2, 6], Opacity = .20 });
        for (int gy = 1; gy < 3; gy++)
        {
            double y = h * gy / 3.0;
            TournamentMapCanvas.Children.Add(new Line { X1 = 0, Y1 = y, X2 = w, Y2 = y, Stroke = lineBrush, StrokeThickness = 1, StrokeDashArray = [2, 6], Opacity = .20 });
        }

        // Compass mark in top-left corner.
        var compass = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Opacity = .48 };
        compass.Children.Add(new TextBlock { Text = "✦", FontSize = 10, Foreground = mutedBrush, Margin = new Thickness(0, 0, 3, 0) });
        compass.Children.Add(new TextBlock { Text = "N", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = mutedBrush });
        Canvas.SetLeft(compass, 10);
        Canvas.SetTop(compass, 7);
        TournamentMapCanvas.Children.Add(compass);

        Point PosOf(PetTournament.Place pl) => new(
            padX + (pl.Number - 1) * nodeSpacing,
            pl.MapY < 0.5 ? 36 : 114);

        // Elemental territory glow behind each venue.
        foreach (var pl in PetTournament.Places)
        {
            var pt = PosOf(pl);
            var elColor = (Color)ColorConverter.ConvertFromString(PetGame.ElementOf(pl.Element).Color);
            bool isUnlocked = pl.Number <= unlocked;
            var glow = new Ellipse
            {
                Width = 96,
                Height = 76,
                Fill = FrozenRadial(Color.FromArgb((byte)(isUnlocked ? 44 : 18), elColor.R, elColor.G, elColor.B), Color.FromArgb(0, elColor.R, elColor.G, elColor.B))
            };
            Canvas.SetLeft(glow, pt.X - 48);
            Canvas.SetTop(glow, pt.Y - 34);
            TournamentMapCanvas.Children.Add(glow);
        }

        // Winding connecting lines between all 50 venues (1 -> 2 -> ... -> 50).
        for (int i = 0; i < count - 1; i++)
        {
            var a = PetTournament.Places[i];
            var b = PetTournament.Places[i + 1];
            var p1 = PosOf(a);
            var p2 = PosOf(b);
            double midX = (p1.X + p2.X) / 2;
            var fig = new PathFigure { StartPoint = p1 };
            fig.Segments.Add(new BezierSegment(new Point(midX, p1.Y), new Point(midX, p2.Y), p2, true));
            var geo = new PathGeometry([fig]);
            geo.Freeze();

            bool pathUnlocked = b.Number <= unlocked;
            bool bothCleared = PetTournament.IsPlaceCleared(p, a.Number) && PetTournament.IsPlaceCleared(p, b.Number);

            if (pathUnlocked)
            {
                TournamentMapCanvas.Children.Add(new Path
                {
                    Data = geo,
                    Stroke = accentBrush,
                    StrokeThickness = 5.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = .22
                });
                var main = new Path
                {
                    Data = geo,
                    Stroke = accentBrush,
                    StrokeThickness = 2.6,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = bothCleared ? .95 : .85
                };
                if (!bothCleared) main.StrokeDashArray = [6, 3];
                TournamentMapCanvas.Children.Add(main);
            }
            else
            {
                TournamentMapCanvas.Children.Add(new Path
                {
                    Data = geo,
                    Stroke = lineBrush,
                    StrokeThickness = 3.2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = .45
                });
                TournamentMapCanvas.Children.Add(new Path
                {
                    Data = geo,
                    Stroke = mutedBrush,
                    StrokeThickness = 2.0,
                    StrokeDashArray = [5, 4],
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = .72
                });
            }
        }

        var nodeTemplate = new ControlTemplate(typeof(System.Windows.Controls.Button))
        {
            VisualTree = new FrameworkElementFactory(typeof(ContentPresenter))
        };

        // Venue nodes.
        foreach (var place in PetTournament.Places)
        {
            var pt = PosOf(place);
            bool isUnlocked = place.Number <= unlocked;
            bool isSelected = place.Number == selected;
            bool isCleared = PetTournament.IsPlaceCleared(p, place.Number);
            var el = PetGame.ElementOf(place.Element);

            var pin = new Grid { Width = 42, Height = 38, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
            if (isSelected)
            {
                pin.Children.Add(new Ellipse
                {
                    Width = 38,
                    Height = 38,
                    Fill = softBrush,
                    Stroke = accentBrush,
                    StrokeThickness = 2.2
                });
            }

            var medallion = ElementBadgeVisual(place.Element, 30);
            medallion.Opacity = isUnlocked ? 1 : .42;
            medallion.BorderBrush = isSelected ? accentBrush : isCleared ? Frozen("#22C55E") : lineBrush;
            medallion.BorderThickness = new Thickness(isSelected ? 1.8 : isCleared ? 1.5 : 1);
            pin.Children.Add(medallion);

            var tierBadge = new Border
            {
                Width = 15,
                Height = 15,
                CornerRadius = new CornerRadius(7.5),
                Background = surfaceBrush,
                BorderBrush = isSelected ? accentBrush : lineBrush,
                BorderThickness = new Thickness(1),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock
                {
                    Text = place.Number.ToString(),
                    FontSize = 8.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = isSelected ? accentBrush : inkBrush,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            pin.Children.Add(tierBadge);

            if (isCleared)
            {
                pin.Children.Add(new Border
                {
                    Width = 15,
                    Height = 15,
                    CornerRadius = new CornerRadius(7.5),
                    Background = Frozen("#22C55E"),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = new TextBlock
                    {
                        Text = "✓",
                        FontSize = 8.5,
                        FontWeight = FontWeights.Black,
                        Foreground = Brushes.White,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
            }
            else if (!isUnlocked)
            {
                pin.Children.Add(new Border
                {
                    Width = 15,
                    Height = 15,
                    CornerRadius = new CornerRadius(7.5),
                    Background = surfaceBrush,
                    BorderBrush = lineBrush,
                    BorderThickness = new Thickness(1),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = new TextBlock
                    {
                        Text = "🔒",
                        FontSize = 7.5,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
            }

            var content = new StackPanel { Width = 96 };
            content.Children.Add(pin);
            content.Children.Add(new TextBlock
            {
                Text = place.Name,
                FontSize = 10,
                FontWeight = isSelected ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = isSelected ? accentBrush : isUnlocked ? inkBrush : mutedBrush,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0)
            });
            content.Children.Add(new TextBlock
            {
                Text = isUnlocked ? $"Lv {place.RecommendedLevel}+ · {el.Name}" : $"Lv {place.RecommendedLevel}+ · Locked",
                FontSize = 8.8,
                Foreground = mutedBrush,
                Opacity = isUnlocked ? .9 : .6,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            int placeNumber = place.Number;
            var btn = new System.Windows.Controls.Button
            {
                Template = nodeTemplate,
                Content = content,
                IsEnabled = isUnlocked && !busy,
                Cursor = isUnlocked ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow
            };
            System.Windows.Automation.AutomationProperties.SetName(btn, $"{place.Name}, Lv {place.RecommendedLevel}+, {(isCleared ? "Cleared" : isUnlocked ? "Unlocked" : "Locked")}");
            btn.Click += (_, _) => arena.SelectTournamentPlace(placeNumber);

            Canvas.SetLeft(btn, pt.X - 48);
            Canvas.SetTop(btn, pt.Y - 19);
            TournamentMapCanvas.Children.Add(btn);
        }

        if (lastCenteredMapPlace != selected)
        {
            lastCenteredMapPlace = selected;
            var selPt = PosOf(PetTournament.PlaceFor(selected));
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
            {
                double vp = TournamentMapScroll.ViewportWidth;
                if (vp <= 0) return;
                double target = Math.Clamp(selPt.X - vp / 2, 0, TournamentMapScroll.ScrollableWidth);
                TournamentMapScroll.ScrollToHorizontalOffset(target);
            });
        }
    }
}
