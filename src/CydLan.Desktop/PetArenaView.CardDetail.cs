using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using CydLan.Core;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace CydLan.Desktop;

/// <summary>Right-click detail inspector showing a card's icon, stats, live pet scaling, element matchup, and tricks.</summary>
public partial class PetArenaView
{
    private Popup? cardDetailPopup;

    private void ShowCardDetail(PetCard card, UIElement? target = null, int unitIndex = -1)
    {
        if (cardDetailPopup is not null) cardDetailPopup.IsOpen = false;
        var panel = BuildCardDetailPanel(card, unitIndex);
        cardDetailPopup = new Popup
        {
            Child = panel,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
            PlacementTarget = target ?? this,
            Placement = target is not null ? PlacementMode.MousePoint : PlacementMode.Center,
            HorizontalOffset = 8,
            VerticalOffset = 8
        };
        cardDetailPopup.IsOpen = true;
    }

    private void ShowPetDetail(int side, int unitIndex, UIElement? target = null)
    {
        if (cardSession is null) return;
        if (cardDetailPopup is not null) cardDetailPopup.IsOpen = false;
        var panel = BuildPetDetailPanel(side, unitIndex);
        cardDetailPopup = new Popup
        {
            Child = panel,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
            PlacementTarget = target ?? this,
            Placement = target is not null ? PlacementMode.MousePoint : PlacementMode.Center,
            HorizontalOffset = 8,
            VerticalOffset = 8
        };
        cardDetailPopup.IsOpen = true;
    }

    private static Brush TargetBrush(string target) => target switch
    {
        PetCards.TargetBack => Frozen("#9333EA"),
        PetCards.TargetFastest => Frozen("#0284C7"),
        PetCards.TargetLowest => Frozen("#DC2626"),
        PetCards.TargetAll => Frozen("#EA580C"),
        PetCards.TargetAllyLowest => Frozen("#16A34A"),
        PetCards.TargetAllAllies => Frozen("#0D9488"),
        PetCards.TargetSelf => Frozen("#475569"),
        _ => Frozen("#64748B")
    };

    internal Border BuildCardDetailPanel(PetCard card, int unitIndex = -1)
    {
        int slot = unitIndex >= 0 ? Math.Clamp(unitIndex, 0, PetCards.SquadSize - 1) : (cardSession is null && DeckTab.IsVisible ? selectedDeckPetIndex : selectedPetIndex);
        var team = cardSession?.Me.Loadout ?? arena.MyLoadout;
        var loadout = team.Units[Math.Clamp(slot, 0, team.Units.Count - 1)];
        var foeUnit = cardSession is { } s ? s.Battle.ResolvePrimaryEnemy(1 - s.MySide, card.EffectiveTarget) : null;
        var foe = foeUnit?.Loadout;
        Brush kindBrush = KindBrush(card.Kind);
        Brush rarityBrush = RarityBrush(card.Rarity);
        Brush targetBrush = TargetBrush(card.EffectiveTarget);

        // Header: art + name + badges
        var artWrap = new Grid { Width = 54, Height = 54, Margin = new Thickness(0, 0, 10, 0) };
        artWrap.Children.Add(ArtWindow(card, 54, 44));
        var costGem = Gem(card.Cost.ToString(), 20);
        costGem.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
        costGem.VerticalAlignment = VerticalAlignment.Top;
        costGem.Margin = new Thickness(-4, -4, 0, 0);
        artWrap.Children.Add(costGem);

        var title = new TextBlock { Text = card.Name, FontSize = 14, FontWeight = FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis };
        title.SetResourceReference(TextBlock.ForegroundProperty, "Ink");

        var badges = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        badges.Children.Add(DetailChip(RarityName(card.Rarity), rarityBrush));
        badges.Children.Add(DetailChip(ElementName(card), card.Element.Length > 0 ? Frozen(PetGame.ElementOf(card.Element).Color) : Frozen("#64748B")));
        badges.Children.Add(DetailChip(char.ToUpperInvariant(card.Kind[0]) + card.Kind[1..], kindBrush));
        badges.Children.Add(DetailChip(card.TargetLabel, targetBrush));

        var headText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { title, badges } };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(artWrap, Dock.Left);
        header.Children.Add(artWrap);
        header.Children.Add(headText);

        var rows = new StackPanel();
        void AddRow(string label, string value, string note = "", Brush? accent = null)
        {
            var dp = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var lbl = new TextBlock { Text = label, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 10, 0) };
            lbl.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
            DockPanel.SetDock(lbl, Dock.Left);
            var val = new TextBlock { Text = note.Length > 0 ? $"{value}  ({note})" : value, FontSize = 11.5, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap };
            if (accent is not null) val.Foreground = accent;
            else val.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
            dp.Children.Add(lbl);
            dp.Children.Add(val);
            rows.Children.Add(dp);
        }

        string targetNote = "";
        if (card.EffectiveTarget == PetCards.TargetAll && card.Damage > 0) targetNote = "80% vs 2 · 70% vs 3";
        else if (card.EffectiveTarget == PetCards.TargetAllAllies && (card.Block > 0 || card.Heal > 0)) targetNote = "75% each vs 2+";
        else if (card.TargetsEnemy && foeUnit is not null) targetNote = $"{foeUnit.Loadout.Name} · {PetGame.RoleLabel(foeUnit.Index)}";
        else if (card.EffectiveTarget == PetCards.TargetAllyLowest && cardSession is { } cs)
        {
            var ally = cs.Battle.ResolveAllyTargets(cs.MySide, slot, card.EffectiveTarget).FirstOrDefault();
            if (ally is not null) targetNote = $"{ally.Loadout.Name} · {PetGame.RoleLabel(ally.Index)}";
        }
        AddRow("Target", card.TargetLabel, targetNote, targetBrush);

        static string Scaled(int baseVal, int scaledVal, string statName, int stat) =>
            scaledVal != baseVal ? $"{baseVal} → {scaledVal} ({statName} {stat}, +{stat * 4}%)" : $"{baseVal} ({statName} {stat})";

        if (card.Damage > 0)
        {
            int scaled = PetCards.Scale(card.Damage, loadout.Power);
            string hits = card.Hits > 1 ? $" ×{card.Hits}" : "";
            AddRow("Damage", $"{card.Damage}{hits} → {scaled}{hits}", $"Power {loadout.Power}, +{loadout.Power * 4}%", Frozen("#EF4444"));
        }
        if (card.Parry > 0)
        {
            int scaled = PetCards.Scale(card.Parry, loadout.Power);
            AddRow("Parry", $"Counter {card.Parry} → {scaled}", $"Power {loadout.Power}, +{loadout.Power * 4}%", Frozen("#14B8A6"));
        }
        if (card.Combo > 0)
        {
            int scaled = PetCards.Scale(card.Combo, loadout.Speed);
            AddRow("Combo", $"+{card.Combo} → +{scaled}", $"Speed {loadout.Speed}, 2+ cards", Frozen("#F59E0B"));
        }
        if (card.Punish > 0)
        {
            int scaled = PetCards.Scale(card.Punish, loadout.Speed);
            AddRow("Punish", $"+{card.Punish} → +{scaled} vs block", $"Speed {loadout.Speed}", Frozen("#EA580C"));
        }
        if (card.Element.Length > 0 && (card.Damage > 0 || card.Parry > 0))
        {
            var bonusParts = new List<string>();
            if (card.Element == loadout.Element) bonusParts.Add($"Same element +{PetGame.SameElementPercent - 100}%");
            if (foe is not null)
            {
                int pct = PetGame.TypePercent(card.Element, foe.Element);
                if (pct != 100) bonusParts.Add($"vs {PetGame.ElementOf(foe.Element).Name} {pct}%");
            }
            if (bonusParts.Count > 0) AddRow("Element", string.Join(" · ", bonusParts));
        }
        if (card.Block > 0) AddRow("Block", Scaled(card.Block, PetCards.Scale(card.Block, loadout.Guard), "Guard", loadout.Guard), "", Frozen("#3B82F6"));
        if (card.Thorns > 0) AddRow("Thorns", Scaled(card.Thorns, PetCards.Scale(card.Thorns, loadout.Guard), "Guard", loadout.Guard), "", Frozen("#16A34A"));
        if (card.Heal > 0) AddRow("Heal", Scaled(card.Heal, PetCards.Scale(card.Heal, loadout.Vitality), "Vitality", loadout.Vitality), "", Frozen("#16A34A"));
        if (card.Regen > 0) AddRow("Regen", Scaled(card.Regen, PetCards.Scale(card.Regen, loadout.Vitality), "Vitality", loadout.Vitality), "/ round", Frozen("#16A34A"));
        if (card.BurnStrength > 0) AddRow("Burn", Scaled(card.BurnStrength, PetCards.Scale(card.BurnStrength, loadout.Power), "Power", loadout.Power), "/ round", Frozen("#EA580C"));
        if (card.PoisonStrength > 0) AddRow("Poison", Scaled(card.PoisonStrength, PetCards.Scale(card.PoisonStrength, loadout.Power), "Power", loadout.Power), "rounds", Frozen("#4D7C0F"));
        if (card.Weak > 0) AddRow("Weaken", $"{card.Weak} round{(card.Weak == 1 ? "" : "s")}", $"-{100 - CardBattle.WeakDamagePercent}% damage", Frozen("#7C3AED"));
        if (card.Sleep > 0) AddRow("Sleep", $"{card.Sleep} round{(card.Sleep == 1 ? "" : "s")}", "wakes on HP hit", Frozen("#6366F1"));
        if (card.Fear > 0) AddRow("Fear", $"{card.Fear} attack{(card.Fear == 1 ? "" : "s")}", $"−{100 - CardBattle.FearDamagePercent}% damage", Frozen("#9333EA"));
        if (card.Slow > 0) AddRow("Slow", $"{card.Slow} round{(card.Slow == 1 ? "" : "s")}", "acts last", Frozen("#0284C7"));
        if (card.Rage > 0) AddRow("Rage", $"{card.Rage} round{(card.Rage == 1 ? "" : "s")}", "+30% damage", Frozen("#EF4444"));
        if (card.Lifesteal > 0) AddRow("Lifesteal", $"{card.Lifesteal}% of damage");
        if (card.Pierce) AddRow("Pierce", "Ignores block");
        if (card.Feint) AddRow("Feint", "Cannot be parried");
        if (card.Stun) AddRow("Stun", "Cancels slower attacks");
        if (card.Interrupt) AddRow("Interrupt", "Cancels non-attacks");
        if (card.Cleanse) AddRow("Cleanse", "Clears ailments");
        if (card.Draw > 0) AddRow("Draw", $"+{card.Draw} card{(card.Draw == 1 ? "" : "s")}");
        if (card.Energy > 0) AddRow("Energy", $"+{card.Energy} now", "", Frozen("#D97706"));
        if (card.NextEnergy > 0) AddRow("Next round", $"+{card.NextEnergy} energy", "", Frozen("#D97706"));
        if (card.StealEnergy > 0) AddRow("Steal", $"{card.StealEnergy} energy", "", Frozen("#D97706"));
        if (card.OnHit.Length > 0)
        {
            var (tk, ta) = PetCard.TrapEffect(card.OnHit);
            string trapDesc = tk switch
            {
                "burn" => $"Burn {Scaled(ta, PetCards.Scale(ta, loadout.Guard), "Guard", loadout.Guard)}",
                "poison" => $"Poison {Scaled(ta, PetCards.Scale(ta, loadout.Guard), "Guard", loadout.Guard)}",
                "weak" => "Weaken",
                "slow" => "Slow",
                "fear" => "Fear",
                "energy" => $"+{ta} energy next",
                _ => card.OnHit
            };
            AddRow("If hit", trapDesc, "", Frozen("#9333EA"));
        }

        var divider = new Border { Height = 1, Margin = new Thickness(0, 0, 0, 6) };
        divider.SetResourceReference(Border.BackgroundProperty, "Line");

        var content = new StackPanel { Children = { header, divider, rows } };
        if (cardSession is null && DeckTab.IsVisible && PetCards.Owned(arena.Progress, card.Id) > 0)
        {
            int price = PetCards.SellPrice(card);
            var sell = new System.Windows.Controls.Button
            {
                Content = $"Sell · {price}",
                Tag = card.Id,
                Padding = new Thickness(10, 3, 10, 3),
                FontSize = 11,
                Margin = new Thickness(0, 8, 0, 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                IsEnabled = PetCards.CanSell(arena.Progress, card.Id)
            };
            sell.SetResourceReference(StyleProperty, "Secondary");
            System.Windows.Automation.AutomationProperties.SetName(sell, $"Sell {card.Name} for {price} coins");
            sell.Click += SellCard_Click;
            content.Children.Add(sell);
        }
        var box = new Border
        {
            Width = 286,
            Padding = new Thickness(12, 10, 12, 10),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1.6),
            BorderBrush = rarityBrush,
            Child = content,
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Opacity = .32 }
        };
        box.SetResourceReference(Border.BackgroundProperty, "Surface");
        System.Windows.Automation.AutomationProperties.SetName(box, $"{card.Name} details");
        return box;
    }

    internal Border BuildPetDetailPanel(int side, int unitIndex)
    {
        var s = cardSession!;
        int uIdx = Math.Clamp(unitIndex, 0, PetCards.SquadSize - 1);
        var unit = s.Battle.Sides[side].Units[uIdx];
        var lo = unit.Loadout;
        bool mine = side == s.MySide;
        var look = mine ? s.MyLooks[uIdx] : s.TheirLooks[uIdx];
        var elem = PetGame.ElementOf(lo.Element);
        Brush elemBrush = Frozen(elem.Color);
        Brush sideBrush = mine ? PetSlotBrush(uIdx) : Frozen("#EF4444");

        int turnRank = 0;
        int pos = 1;
        foreach (var (ts, tu) in s.Battle.TurnOrder)
        {
            if (!s.Battle.Sides[ts].Units[tu].Alive) continue;
            if (ts == side && tu == uIdx) { turnRank = pos; break; }
            pos++;
        }

        // Header: portrait + name + team/role/element/turn chips
        var portraitVisual = new FloatingPetVisual { Width = 50, Height = 46, PetStyle = look };
        portraitVisual.SetMotionState(0, 0, 0, 0, mine ? 1 : -1, false, false, false, true, false, "chat");
        var portrait = new Border
        {
            Width = 56, Height = 52, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 10, 0),
            BorderBrush = sideBrush, BorderThickness = new Thickness(1.5),
            Child = portraitVisual
        };
        portrait.SetResourceReference(Border.BackgroundProperty, "Canvas");

        var nameText = new TextBlock { Text = lo.Name, FontSize = 14, FontWeight = FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis };
        nameText.SetResourceReference(TextBlock.ForegroundProperty, "Ink");

        var chips = new WrapPanel { Margin = new Thickness(0, 3, 0, 0) };
        chips.Children.Add(DetailChip($"{(mine ? "Ally" : "Enemy")} · {PetGame.RoleLabel(uIdx)}", sideBrush));
        chips.Children.Add(DetailChip(elem.Name, elemBrush));
        if (turnRank > 0) chips.Children.Add(DetailChip($"Turn #{turnRank}", Frozen("#475569")));
        else chips.Children.Add(DetailChip("Fainted", Frozen("#64748B")));

        var matchup = new TextBlock
        {
            Text = $"Strong vs {Names(PetGame.BeatenBy(lo.Element))} · Weak to {Names(PetGame.WeakTo(lo.Element))}",
            FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0)
        };
        matchup.SetResourceReference(TextBlock.ForegroundProperty, "Muted");

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(portrait, Dock.Left);
        header.Children.Add(portrait);
        header.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { nameText, chips, matchup } });

        // Live HP bar + Block + Statuses
        double hpFrac = lo.MaxHp > 0 ? Math.Clamp(unit.Hp / (double)lo.MaxHp, 0, 1) : 0;
        var hpBar = new Border
        {
            Height = 8, CornerRadius = new CornerRadius(4), Background = Frozen("#1E293B"), Margin = new Thickness(0, 0, 0, 4),
            Child = new Border
            {
                Width = 266 * hpFrac, Height = 8, CornerRadius = new CornerRadius(4), HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                Background = !mine ? Frozen("#EF4444") : (hpFrac > .5 ? Frozen("#22C55E") : hpFrac > .25 ? Frozen("#F59E0B") : Frozen("#EF4444"))
            }
        };
        var hpRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var hpLabel = new TextBlock { Text = $"HP {unit.Hp} / {lo.MaxHp}", FontSize = 11.5, FontWeight = FontWeights.Bold };
        hpLabel.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        DockPanel.SetDock(hpLabel, Dock.Left);
        hpRow.Children.Add(hpLabel);
        if (unit.Block > 0)
        {
            var blk = DetailChip($"Block {unit.Block}", Frozen("#2563EB"));
            blk.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
            DockPanel.SetDock(blk, Dock.Right);
            hpRow.Children.Add(blk);
        }

        var statusWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        if (unit.Thorns > 0) statusWrap.Children.Add(DetailChip($"Thorns {unit.Thorns}", Frozen("#16A34A")));
        if (unit.Parries.Count > 0) statusWrap.Children.Add(DetailChip($"Parry ×{unit.Parries.Count}", Frozen("#0D9488")));
        if (unit.Traps.Count > 0) statusWrap.Children.Add(DetailChip($"Trap ×{unit.Traps.Count}", Frozen("#9333EA")));
        if (unit.Burn > 0) statusWrap.Children.Add(DetailChip($"Burn {unit.Burn}", Frozen("#EA580C")));
        if (unit.Poison > 0) statusWrap.Children.Add(DetailChip($"Poison {unit.Poison}", Frozen("#4D7C0F")));
        if (unit.Sleep > 0) statusWrap.Children.Add(DetailChip($"Sleep {unit.Sleep}", Frozen("#6366F1")));
        if (unit.Fear > 0) statusWrap.Children.Add(DetailChip($"Fear {unit.Fear}", Frozen("#9333EA")));
        if (unit.Slow > 0) statusWrap.Children.Add(DetailChip($"Slow {unit.Slow}", Frozen("#0284C7")));
        if (unit.Regen > 0) statusWrap.Children.Add(DetailChip($"Regen {unit.Regen}", Frozen("#16A34A")));
        if (unit.Rage > 0) statusWrap.Children.Add(DetailChip($"Rage {unit.Rage}", Frozen("#EF4444")));
        if (unit.Weak > 0) statusWrap.Children.Add(DetailChip($"Weak {unit.Weak}", Frozen("#7C3AED")));
        if (unit.Fatigue > 0) statusWrap.Children.Add(DetailChip($"Heal {CardBattle.HealPercent(unit.Fatigue)}%", Frozen("#64748B")));

        // 4-Stat Grid (Power, Guard, Speed, Vitality)
        var statGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Margin = new Thickness(0, 2, 0, 8) };
        Border StatPill(string label, int val, string hex)
        {
            var pill = new Border
            {
                CornerRadius = new CornerRadius(8), Padding = new Thickness(4, 5, 4, 5), Margin = new Thickness(2, 0, 2, 0),
                BorderThickness = new Thickness(1),
                Child = new StackPanel
                {
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = label, FontSize = 9.5, FontWeight = FontWeights.SemiBold, Foreground = Frozen(hex), HorizontalAlignment = System.Windows.HorizontalAlignment.Center },
                        new TextBlock { Text = val.ToString(), FontSize = 14, FontWeight = FontWeights.Bold, HorizontalAlignment = System.Windows.HorizontalAlignment.Center }
                    }
                }
            };
            pill.SetResourceReference(Border.BackgroundProperty, "Canvas");
            pill.SetResourceReference(Border.BorderBrushProperty, "Line");
            ((TextBlock)((StackPanel)pill.Child).Children[1]).SetResourceReference(TextBlock.ForegroundProperty, "Ink");
            return pill;
        }
        statGrid.Children.Add(StatPill("Power", lo.Power, "#EF4444"));
        statGrid.Children.Add(StatPill("Guard", lo.Guard, "#3B82F6"));
        statGrid.Children.Add(StatPill("Speed", lo.Speed, "#F59E0B"));
        statGrid.Children.Add(StatPill("Vitality", lo.Vitality, "#16A34A"));

        var divider = new Border { Height = 1, Margin = new Thickness(0, 0, 0, 6) };
        divider.SetResourceReference(Border.BackgroundProperty, "Line");

        var deckHeader = new TextBlock { Text = $"Cards ({lo.Deck.Count})", FontSize = 11, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) };
        deckHeader.SetResourceReference(TextBlock.ForegroundProperty, "Muted");

        var deckStack = new StackPanel();
        foreach (var grp in lo.Deck.GroupBy(id => id).Select(g => (Card: PetCards.CardOf(g.Key), Count: g.Count())).OrderBy(x => x.Card.Cost).ThenBy(x => x.Card.Name))
        {
            var c = grp.Card;
            var rowBtn = new Border
            {
                CornerRadius = new CornerRadius(7), Padding = new Thickness(5, 3, 6, 3), Margin = new Thickness(0, 0, 0, 3),
                BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand
            };
            rowBtn.SetResourceReference(Border.BackgroundProperty, "Canvas");
            rowBtn.SetResourceReference(Border.BorderBrushProperty, "Line");

            var dp = new DockPanel();
            var art = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(5), Background = KindBrush(c.Kind), Margin = new Thickness(0, 0, 6, 0),
                Child = CardArt.Image(c, 18)
            };
            DockPanel.SetDock(art, Dock.Left);
            dp.Children.Add(art);

            var cost = Gem(c.Cost.ToString(), 16);
            cost.Margin = new Thickness(0, 0, 6, 0);
            DockPanel.SetDock(cost, Dock.Left);
            dp.Children.Add(cost);

            var rightMeta = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            rightMeta.Children.Add(DetailChip(c.TargetLabel, TargetBrush(c.EffectiveTarget)));
            if (grp.Count > 1)
            {
                var cnt = new TextBlock { Text = $"×{grp.Count}", FontSize = 10.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0) };
                cnt.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                rightMeta.Children.Add(cnt);
            }
            DockPanel.SetDock(rightMeta, Dock.Right);
            dp.Children.Add(rightMeta);

            var cName = new TextBlock { Text = c.Name, FontSize = 11, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            cName.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
            dp.Children.Add(cName);

            rowBtn.Child = dp;
            rowBtn.ToolTip = $"{c.Name} · {c.TargetLabel} · {c.Text}";
            rowBtn.MouseLeftButtonUp += (_, e) => { e.Handled = true; ShowCardDetail(c, rowBtn, mine ? uIdx : -1); };
            rowBtn.MouseRightButtonUp += (_, e) => { e.Handled = true; ShowCardDetail(c, rowBtn, mine ? uIdx : -1); };
            deckStack.Children.Add(rowBtn);
        }

        var content = new StackPanel { Children = { header, hpRow, hpBar } };
        if (statusWrap.Children.Count > 0) content.Children.Add(statusWrap);
        content.Children.Add(statGrid);
        content.Children.Add(divider);
        content.Children.Add(deckHeader);
        content.Children.Add(deckStack);

        var box = new Border
        {
            Width = 294,
            Padding = new Thickness(12, 10, 12, 10),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1.8),
            BorderBrush = sideBrush,
            Child = content,
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Opacity = .32 }
        };
        box.SetResourceReference(Border.BackgroundProperty, "Surface");
        System.Windows.Automation.AutomationProperties.SetName(box, $"{lo.Name} stats");
        return box;
    }

    private static Border DetailChip(string text, Brush background) => new()
    {
        Background = background,
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(6, 1, 6, 1),
        Margin = new Thickness(0, 0, 4, 2),
        Child = new TextBlock { Text = text, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White }
    };

    private void CardTile_RightClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string id } fe && PetCards.IsCard(id))
        {
            e.Handled = true;
            ShowCardDetail(PetCards.CardOf(id), fe);
        }
    }
}
