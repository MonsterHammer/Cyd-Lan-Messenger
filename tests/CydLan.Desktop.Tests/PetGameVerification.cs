using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CydLan.Core;
using CydLan.Desktop;

internal static partial class Program
{
    private static void TestExpandedPetContent()
    {
        (string Slot, IReadOnlyList<StyleOption> Options, Func<PetAppearance, string, PetAppearance> Change)[] parts =
        [
            ("body", FloatingPetStyle.Bodies, (p, v) => p with { Body = v }),
            ("ears", FloatingPetStyle.Ears, (p, v) => p with { Ears = v }),
            ("eyes", FloatingPetStyle.Eyes, (p, v) => p with { Eyes = v }),
            ("brows", FloatingPetStyle.Brows, (p, v) => p with { Brows = v }),
            ("mark", FloatingPetStyle.Marks, (p, v) => p with { Mark = v }),
            ("mouth", FloatingPetStyle.Mouths, (p, v) => p with { Mouth = v }),
            ("cheeks", FloatingPetStyle.Cheeks, (p, v) => p with { Cheeks = v }),
            ("glasses", FloatingPetStyle.Glasses, (p, v) => p with { Glasses = v }),
            ("hat", FloatingPetStyle.Hats, (p, v) => p with { Hat = v }),
            ("outfit", FloatingPetStyle.Outfits, (p, v) => p with { Outfit = v }),
            ("back", FloatingPetStyle.Backs, (p, v) => p with { Back = v }),
            ("tail", FloatingPetStyle.Tails, (p, v) => p with { Tail = v }),
            ("prop", FloatingPetStyle.Props, (p, v) => p with { Prop = v }),
            ("gesture", FloatingPetStyle.Gestures, (p, v) => p with { Gesture = v }),
            ("aura", FloatingPetStyle.Auras, (p, v) => p with { Aura = v }),
            ("feet", FloatingPetStyle.Feet, (p, v) => p with { Feet = v }),
            ("pattern", FloatingPetStyle.Patterns, (p, v) => p with { Pattern = v }),
            ("outline", FloatingPetStyle.Outlines, (p, v) => p with { Outline = v }),
            ("vibe", FloatingPetStyle.Vibes, (p, v) => p with { Vibe = v }),
        ];

        var baseline = PetAppearance.Default with { Ears = "none", Hat = "none", Outfit = "none" };
        foreach (var (slot, options, change) in parts)
        {
            Check(options.Select(o => o.Value).Distinct().Count() == options.Count, $"Unique {slot} options.");
            var original = RenderPart(baseline, slot);
            var rendered = new HashSet<string> { original };
            foreach (var option in options.Where(o => o.Value != "none").TakeLast(10))
            {
                var look = change(baseline, option.Value);
                Check(PetAppearance.FromWireCode(look.ToWireCode()) == look, $"{slot} {option.Value} survives sharing.");
                Check(rendered.Add(RenderPart(look, slot)), $"{slot} {option.Value} draws distinct artwork or motion.");
            }
            Check(rendered.Count == 11, $"Ten additional {slot} options render.");
        }
        (string Name, string Body)[] dinosaurPresets =
        [
            ("Stegosaurus", "stegosaurus"), ("T. Rex", "trex"), ("Triceratops", "triceratops"),
            ("Brachiosaurus", "brachiosaurus"), ("Ankylosaurus", "ankylosaurus"), ("Spinosaurus", "spinosaurus"),
            ("Parasaurolophus", "parasaurolophus"), ("Carnotaurus", "carnotaurus"), ("Amber Raptor", "velociraptor"),
            ("Mochi Stego", "round"), ("Crystal Triceratops", "gem"), ("Cloud Spinosaurus", "cloud"), ("Voxel Raptor", "cube"),
        ];
        var dinosaurPreviews = new HashSet<string> { RenderPart(baseline, "presets") };
        foreach (var (name, body) in dinosaurPresets)
        {
            var preset = FloatingPetStyle.Presets.Single(p => p.Name == name);
            Check(preset.Appearance.Body == body, $"{name} uses the expected body.");
            Check(PetAppearance.FromWireCode(preset.Appearance.ToWireCode()) == preset.Appearance, $"{name} preset survives sharing.");
            Check(dinosaurPreviews.Add(RenderPart(preset.Appearance, "presets")), $"{name} has a distinct preset preview.");
        }
        foreach (var card in PetCards.Cards.TakeLast(50))
            Check(CardArt.For(card) is BitmapSource, $"{card.Name} has loadable artwork.");

        Console.WriteLine("PASS  Companion parts, 13 dinosaur and hybrid presets, and 50 expansion card icons");

        static string RenderPart(PetAppearance look, string slot)
        {
            const int size = 144;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
                FloatingPetVisual.RenderThumbnail(dc, size, size, look, slot,
                    Colors.CornflowerBlue, Colors.AliceBlue, Colors.Snow, Colors.SlateGray, Colors.Black);
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var pixels = new byte[size * size * 4];
            bitmap.CopyPixels(pixels, size * 4, 0);
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels));
        }
    }

    /// <summary>Pet designs, expressions and actions, free roaming, and the arena mini-game (see --pet-game-only).</summary>
    private static async Task RunPetGameVerificationAsync()
    {
        string artifacts = Path.GetFullPath("artifacts");
        Directory.CreateDirectory(artifacts);

        await TestPetPartsAndMoodsAsync(artifacts);
        Console.WriteLine("PASS  New bodies, ears, eyes, mouths, hats, wings, props, patterns and expressions draw");

        await TestPetActionsAndRoamAsync(artifacts);
        Console.WriteLine("PASS  Pet actions play and free roaming moves around the screen");

        await TestArenaPracticeAsync(artifacts);
        Console.WriteLine("PASS  Arena care, shop and a full practice battle");

        await TestArenaLockstepAsync(artifacts);
        Console.WriteLine("PASS  Two arenas battle in lockstep; desync, leaving and disconnects end cleanly");

        await TestRaffleSellTournamentAsync(artifacts);
        Console.WriteLine("PASS  Spin raffle, card selling with 20-card minimum, local tournament and uninstall stats reset");

        await TestWorldReplayAndTournamentRunAsync(artifacts);
        Console.WriteLine("PASS  Cleared world fights replay from the lobby, and a local tournament plays through to champion");

        await TestCardBattleAsync(artifacts);
        Console.WriteLine("PASS  Starter deck, deck building, stat re-roll, daily shop, right-click details, and a world card battle");

        await TestCardDuelLanAsync(artifacts);
        Console.WriteLine("PASS  Two CydLan users invite, accept and duel in card battle lockstep");

        await TestPetsModuleAsync(artifacts);
        Console.WriteLine("PASS  Pets is a module on the rail with its own sidebar and the arena inside the main window");
    }

    private static async Task RunPetPartsVerificationAsync()
    {
        string artifacts = Path.GetFullPath("artifacts");
        Directory.CreateDirectory(artifacts);

        await TestPetPartsAndMoodsAsync(artifacts);
        Console.WriteLine("PASS  New bodies, ears, eyes, mouths, hats, wings, props, patterns and expressions draw");

        await TestPetActionsAndRoamAsync(artifacts);
        Console.WriteLine("PASS  Pet actions play and free roaming moves around the screen");
    }

    private static async Task RunPetFeaturesVerificationAsync()
    {
        string artifacts = Path.GetFullPath("artifacts");
        Directory.CreateDirectory(artifacts);
        await TestRaffleSellTournamentAsync(artifacts);
        Console.WriteLine("PASS  Spin raffle, card selling with 20-card minimum, local tournament and uninstall stats reset");
        await TestWorldReplayAndTournamentRunAsync(artifacts);
        Console.WriteLine("PASS  Cleared world fights replay from the lobby, and a local tournament plays through to champion");
    }

    private static async Task TestWorldReplayAndTournamentRunAsync(string artifacts)
    {
        await using var model = new MainViewModel(preview: true);
        var arena = model.Arena;
        var p = arena.Progress;
        arena.EnsureStarted();
        var rnd = new Random(11);
        // Plays the current card fight to its end with the enemy brain picking the player's cards too.
        CardBattleSession Fight()
        {
            var s = arena.CurrentCard!;
            for (int guard = 0; !s.Finished && guard < 200; guard++) arena.PlayCards(s.Battle.ChooseAi(0, rnd));
            Check(s.Finished && s.Reward is not null, "A fight plays to a result.");
            return s;
        }

        // World: from stage 3, step back to stage 2 in the lobby, pick its first fight and replay it.
        p.Stage = 3; p.StageFight = 1;
        var (host, window) = OpenArenaView(model);
        await Task.Delay(300);
        var stageText = (TextBlock)window.FindName("StageNumberText");
        var prev = (Button)window.FindName("PrevStageButton");
        var next = (Button)window.FindName("NextStageButton");
        Check(stageText.Text == "Stage 3" && prev.IsEnabled && !next.IsEnabled, "The lobby opens on the current stage with only earlier stages to browse.");
        Check(arena.CanFightWorld(2, 2) && arena.CanFightWorld(3, 1) && !arena.CanFightWorld(3, 2) && !arena.CanFightWorld(4, 0), "Only reached fights are open.");
        prev.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(stageText.Text == "Stage 2" && next.IsEnabled, "Stepping back shows stage 2.");
        var fights = (ItemsControl)window.FindName("StageFights");
        var firstRow = (Border)VisualTreeHelper.GetChild((DependencyObject)fights.ItemContainerGenerator.ContainerFromIndex(0), 0);
        firstRow.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CaptureElement(window, Path.Combine(artifacts, "world-replay-pick.png"));
        ((Button)window.FindName("PracticeButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(arena.CurrentCard is { Stage.Number: 2, Enemy.Index: 0, Finished: false }, "Fight starts the picked stage-2 enemy.");
        int coins = p.Coins;
        var replay = Fight();
        Check(p.Stage == 3 && p.StageFight == 1 && !replay.StageCleared && p.Coins > coins, "A replay pays coins and leaves progress where it was.");
        // Rematch goes straight back to the same enemy, win or lose.
        var rematch = (Button)window.FindName("RematchButton");
        rematch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(100);
        Check(arena.CurrentCard is { Stage.Number: 2, Enemy.Index: 0, Finished: false }, "Rematch replays the same world enemy.");
        arena.LeaveCardBattle();
        arena.DismissCardBattle();
        window.Release(); host.Close();

        // Tournament: fight until a full Quarterfinal → Semifinal → Final run is won. A collected deck of rares and epics
        // (as a player who has been grinding would have) keeps this about the bracket rules rather than one hard matchup.
        p.TournamentRound = 0; p.TournamentSlot = ""; p.TournamentWonSlot = "";
        var strong = PetCards.Cards.Where(c => c.Rarity is PetCards.Rare or PetCards.Epic && c.Damage * Math.Max(1, c.Hits) >= 10 && c.Cost <= 2).Take(9).ToList();
        foreach (var c in strong) { PetCards.AddCard(p, c.Id); PetCards.AddCard(p, c.Id); }
        var flatStrong = strong.SelectMany(c => new[] { c.Id, c.Id }).ToList();
        PetCards.EnsureSquad(p);
        for (int u = 0; u < PetCards.SquadSize; u++)
            p.Squad[u].Deck = flatStrong.Skip(u * PetCards.PetDeckSize).Take(PetCards.PetDeckSize).ToList();
        PetCards.SyncFlatDeck(p);
        Check(PetCards.DeckReady(p), "The collected 3v3 squad deck is legal.");
        int wins = p.TournamentWins, fightsPlayed = 0;
        bool crowned = false;
        while (!crowned && fightsPlayed < 120)
        {
            int round = p.TournamentSlot == arena.CurrentTournament.Slot ? p.TournamentRound : 0;
            int coinsBefore = p.Coins, cardsBefore = PetCards.TotalOwned(p);
            arena.StartTournamentBattle();
            var s = arena.CurrentCard;
            Check(s is { IsTournament: true } && s.TournamentContender!.Round == round, $"Tournament starts round {round + 1}.");
            // The first matches are played straight; after that the foe starts on 1 HP so a hard hourly bracket can't stall the run.
            if (fightsPlayed >= 6) foreach (var u in s!.Them.Units) u.Hp = 1;
            Fight();
            fightsPlayed++;
            Check(p.Coins > coinsBefore, "Every tournament match pays coins.");
            if (s!.Outcome > 0 && round == PetTournament.RoundsPerTournament - 1)
            {
                Check(s.TournamentChampion && p.TournamentWins == wins + 1 && p.TournamentRound == 0 && p.TournamentWonSlot == s.Tournament!.Slot,
                    "Winning the Final crowns a champion and resets the bracket.");
                Check(s.Drop is not null && PetCards.TotalOwned(p) == cardsBefore + 1, "The champion gets a card.");
                crowned = true;
            }
            else if (s.Outcome > 0) Check(p.TournamentRound == round + 1 && !s.TournamentChampion, "A win moves up a round.");
            else Check(p.TournamentRound == round, "A loss or draw replays the same round.");
            arena.DismissCardBattle();
        }
        Check(crowned && fightsPlayed <= 20, $"A tournament run was won within {fightsPlayed} matches.");
        Console.WriteLine($"      tournament: champion after {fightsPlayed} matches");
    }

    private static async Task TestRaffleSellTournamentAsync(string artifacts)
    {
        await using var model = new MainViewModel(preview: true);
        var arena = model.Arena;
        var p = arena.Progress;
        p.Level = 5; p.Coins = 1000;
        arena.EnsureStarted();
        var (host, window) = OpenArenaView(model);
        await Task.Delay(300);
        void Tab(string name) { ((System.Windows.Controls.Primitives.ToggleButton)window.FindName(name + "TabButton")).IsChecked = true; window.UpdateLayout(); }
        var collection = (ItemsControl)window.FindName("CollectionList");

        // Spin raffle: spends SpinPrice, spins wheel, shows won card, increases total owned above 20.
        Tab("Shop");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        int coinsBeforeSpin = p.Coins, totalBeforeSpin = PetCards.TotalOwned(p);
        var spinBtn = (Button)window.FindName("SpinButton");
        Check(spinBtn.IsEnabled, "Spin button is enabled with enough coins.");
        spinBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var raffleCard = (FrameworkElement)window.FindName("RaffleResultCard");
        await WaitFor(() => raffleCard.Visibility == Visibility.Visible, 4000);
        Check(p.Coins == coinsBeforeSpin - PetCards.SpinPrice && PetCards.TotalOwned(p) == totalBeforeSpin + 1, "Spinning the raffle awards a card.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CaptureElement(window, Path.Combine(artifacts, "cards-raffle.png"));

        // Selling cards: allowed above 20 cards, blocked once back at 20.
        Tab("Deck");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        // Selling lives in a card's details on the Deck tab.
        Button SellButtonFor(string id) => FindAll<Button>(window.BuildCardDetailPanel(PetCards.CardOf(id))).First(b => (b.Content as string)?.StartsWith("Sell") == true);
        Check(SellButtonFor(p.Cards.Keys.First()).IsEnabled, "Cards can be sold when owning more than 20 cards.");
        CaptureElement(window, Path.Combine(artifacts, "cards-deck-sell.png"));
        while (PetCards.TotalOwned(p) > PetCards.DeckSize)
        {
            int beforeSell = p.Coins;
            SellButtonFor(p.Cards.Keys.First()).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(p.Coins > beforeSell, "Selling a card pays coins.");
        }
        Check(PetCards.TotalOwned(p) == PetCards.DeckSize && !SellButtonFor(p.Cards.Keys.First()).IsEnabled, "Selling stops at the squad-deck minimum.");
        if (!PetCards.DeckReady(p))
        {
            ((Button)window.FindName("AutoDeckButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        Check(PetCards.DeckReady(p), "Auto refills all 3 pets' decks after selling.");

        // Tournament tab shows the circuit map + 3-round local bracket, scrolls with mouse wheel over the bracket, and starts a fight.
        Tab("Tournament");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var mapCanvas = (Canvas)window.FindName("TournamentMapCanvas");
        var mapButtons = FindAll<Button>(mapCanvas);
        Check(mapButtons.Count == PetTournament.Places.Count && mapButtons[0].IsEnabled && mapButtons.Skip(1).All(b => !b.IsEnabled),
            "Tournament map renders all venues with only Place 1 unlocked at start.");
        var mapScroll = (ScrollViewer)window.FindName("TournamentMapScroll");
        Check(mapScroll.ScrollableWidth > 0, "50-place tournament map is horizontally scrollable.");
        var mapWheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent, Source = mapScroll };
        mapScroll.RaiseEvent(mapWheel);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(mapScroll.HorizontalOffset > 0, "Mouse wheel over the tournament map scrolls horizontally across all 50 venues.");
        mapScroll.ScrollToLeftEnd();
        var tourneyTab = (ScrollViewer)window.FindName("TournamentTab");
        var bracketScroll = (ScrollViewer)window.FindName("TournamentBracketScroll");
        double prevHostHeight = host.Height;
        host.Height = 460;
        window.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (tourneyTab.ScrollableHeight > 0)
        {
            var wheelArgs = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent, Source = bracketScroll };
            bracketScroll.RaiseEvent(wheelArgs);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(tourneyTab.VerticalOffset > 0, "Mouse wheel over the bracket scrolls the tournament tab.");
            tourneyTab.ScrollToTop();
        }
        host.Height = prevHostHeight;
        window.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var tourneyFights = (ItemsControl)window.FindName("TournamentFights");
        Check(tourneyFights.Items.Count == PetTournament.RoundsPerTournament, "Tournament tab displays the 3-round local bracket.");
        CaptureElement(window, Path.Combine(artifacts, "cards-tournament.png"));
        // Mid-circuit progression state: 3 cleared, Place 4 unlocked, click Place 3 on the map.
        p.TournamentClearedPlaces = [PetTournament.Places[0].Id, PetTournament.Places[1].Id, PetTournament.Places[2].Id];
        p.TournamentUnlocked = 4;
        arena.Save();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var unlockedButtons = FindAll<Button>(mapCanvas);
        Check(unlockedButtons.Count == PetTournament.Places.Count && unlockedButtons.Take(4).All(b => b.IsEnabled) && unlockedButtons.Skip(4).All(b => !b.IsEnabled),
            "Tournament map unlocks venues sequentially as earlier ones are cleared.");
        unlockedButtons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(arena.CurrentTournament.PlaceNumber == 3 && arena.CurrentTournament.Name == PetTournament.Places[2].Name,
            "Clicking a venue on the tournament map selects that venue's tournament.");
        CaptureElement(window, Path.Combine(artifacts, "cards-tournament-mid.png"));
        // Reset back to Place 1 before battle test.
        unlockedButtons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        p.TournamentClearedPlaces.Clear();
        p.TournamentUnlocked = 1;
        arena.Save();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        arena.StartTournamentBattle();
        Check(arena.CurrentCard is { IsTournament: true, Finished: false }, "Tournament fight starts cleanly.");
        await Task.Delay(350);
        CaptureElement(window, Path.Combine(artifacts, "cards-tournament-battle.png"));
        arena.LeaveCardBattle();
        arena.DismissCardBattle();

        // Reinstall preserves stats; uninstall reset (--reset-stats / ResetPetStats) resets stats while preserving display settings.
        string resetDir = Path.Combine(Path.GetTempPath(), "CydLan-reset-" + Guid.NewGuid().ToString("N"));
        try
        {
            var resetStore = new LocalStore(resetDir);
            var saved = new AppSettings { DisplayName = "Tester", Theme = "dark" };
            saved.PetGame.Level = 12; saved.PetGame.Coins = 444; saved.PetGame.TournamentWins = 3;
            resetStore.SaveSettings(saved);
            Check(resetStore.LoadSettings().PetGame.Level == 12, "Re-loading settings preserves PetGame stats.");
            Check(App.ResetPetStats(resetDir), "ResetPetStats finds and resets saved stats.");
            var afterReset = resetStore.LoadSettings();
            Check(afterReset.DisplayName == "Tester" && afterReset.Theme == "dark" && afterReset.PetGame.Level == 1 && afterReset.PetGame.Coins == PetGame.StartingCoins && afterReset.PetGame.TournamentWins == 0,
                "Uninstall reset clears PetGame stats while keeping profile settings.");
        }
        finally { if (Directory.Exists(resetDir)) Directory.Delete(resetDir, true); }

        window.Release(); host.Close();

        // Two CydLan users invite, accept, offer, lock and complete a 1-for-1 card trade over lockstep transport.
        await using var alexModel = new MainViewModel(preview: true);
        await using var jamieModel = new MainViewModel(preview: true);
        var alex = alexModel.Arena; var jamie = jamieModel.Arena;
        alex.EnsureStarted(); jamie.EnsureStarted();
        PetCards.AddCard(alex.Progress, "hellfire");
        PetCards.AddCard(jamie.Progress, "archangel");
        var jamieInAlex = alexModel.Peers.First(peer => peer.Id == "2");
        const string alexInJamie = "3";
        alex.Transport = (peer, op, bid, fields) => DeliverTrade(jamie, alexInJamie, op, bid, fields);
        jamie.Transport = (peer, op, bid, fields) => DeliverTrade(alex, jamieInAlex.Id, op, bid, fields);
        Task<bool> DeliverTrade(PetArena to, string from, string op, string bid, Dictionary<string, string>? fields)
        {
            var all = new Dictionary<string, string>(fields ?? []) { ["op"] = op, ["bid"] = bid };
            System.Windows.Application.Current.Dispatcher.BeginInvoke(() => to.OnMessage(from, all), DispatcherPriority.Background);
            return Task.FromResult(true);
        }

        PetInvite? tradeInvite = null;
        jamie.InviteReceived += inv => tradeInvite = inv;
        await alex.InviteTradeAsync(jamieInAlex);
        Check(alex.TradeChallengePeerId == "2", "Trade invite is pending.");
        await WaitFor(() => tradeInvite is not null);
        Check(tradeInvite!.IsTrade, "Jamie receives Alex's trade invite.");
        await jamie.AcceptAsync(tradeInvite);
        await WaitFor(() => alex.CurrentTrade is not null && jamie.CurrentTrade is not null);

        var (tradeHost, tradeView) = OpenArenaView(alexModel);
        await Task.Delay(250);
        await alex.SetTradeOfferAsync("hellfire");
        await jamie.SetTradeOfferAsync("archangel");
        await WaitFor(() => alex.CurrentTrade!.TheirOffer == "archangel" && jamie.CurrentTrade!.TheirOffer == "hellfire");
        CaptureElement(tradeView, Path.Combine(artifacts, "cards-trade.png"));
        await alex.ToggleTradeLockAsync();
        await jamie.ToggleTradeLockAsync();
        await WaitFor(() => alex.CurrentTrade!.Completed && jamie.CurrentTrade!.Completed);
        Check(PetCards.Owned(alex.Progress, "archangel") >= 1 && PetCards.Owned(alex.Progress, "hellfire") == 0
            && PetCards.Owned(jamie.Progress, "hellfire") >= 1 && PetCards.Owned(jamie.Progress, "archangel") == 0,
            "Both peers swap cards when both lock.");
        alex.DismissTrade(); jamie.DismissTrade();

        // A gift: Alex offers a card, Jamie offers nothing, both lock, and the card moves across.
        PetCards.AddCard(alex.Progress, "phoenix");
        int alexTotal = PetCards.TotalOwned(alex.Progress), jamieTotal = PetCards.TotalOwned(jamie.Progress), jamiePhoenix = PetCards.Owned(jamie.Progress, "phoenix");
        tradeInvite = null;
        await alex.InviteTradeAsync(jamieInAlex);
        await WaitFor(() => tradeInvite is not null);
        await jamie.AcceptAsync(tradeInvite!);
        await WaitFor(() => alex.CurrentTrade is { Finished: false } && jamie.CurrentTrade is { Finished: false });
        await alex.SetTradeOfferAsync("phoenix");
        await WaitFor(() => jamie.CurrentTrade!.TheirOffer == "phoenix");
        await Task.Delay(150);
        var lockButton = (Button)tradeView.FindName("TradeLockButton");
        Check(lockButton.IsEnabled && jamie.CurrentTrade!.MyOffer is null, "Lock is available with only one card on the table.");
        CaptureElement(tradeView, Path.Combine(artifacts, "cards-trade-gift.png"));
        await jamie.ToggleTradeLockAsync();
        await alex.ToggleTradeLockAsync();
        await WaitFor(() => alex.CurrentTrade!.Completed && jamie.CurrentTrade!.Completed);
        Check(PetCards.TotalOwned(alex.Progress) == alexTotal - 1 && PetCards.TotalOwned(jamie.Progress) == jamieTotal + 1
            && PetCards.Owned(jamie.Progress, "phoenix") == jamiePhoenix + 1 && alex.CurrentTrade!.Status == "Gave Phoenix Rise" && jamie.CurrentTrade!.Status == "Got Phoenix Rise",
            "A one-sided trade gives the card without anything back.");
        alex.DismissTrade(); jamie.DismissTrade();

        // Nothing on either side can't be locked.
        tradeInvite = null;
        await alex.InviteTradeAsync(jamieInAlex);
        await WaitFor(() => tradeInvite is not null);
        await jamie.AcceptAsync(tradeInvite!);
        await WaitFor(() => alex.CurrentTrade is { Finished: false } && jamie.CurrentTrade is { Finished: false });
        await alex.ToggleTradeLockAsync();
        Check(!alex.CurrentTrade!.MyLocked, "An empty trade can't be locked.");
        await alex.CancelTradeAsync();
        alex.DismissTrade();
        await WaitFor(() => jamie.CurrentTrade!.Finished);
        jamie.DismissTrade();
        tradeView.Release(); tradeHost.Close();

        // Sending a card directly through chat: CydLan peers only, accept/decline/cancel/no-duplication/offline.
        alexModel.SelectedPeer = alexModel.Peers.First(peer => peer.Id == "1");
        Check(!alexModel.CanSendCard, "Chat card sending is unavailable for legacy LAN Messenger peers.");
        alexModel.SelectedPeer = jamieInAlex;
        jamieModel.SelectedPeer = jamieModel.Peers.First(peer => peer.Id == alexInJamie);
        Check(alexModel.CanSendCard, "Chat card sending is available for online CydLan peers.");

        // Accept flow.
        PetCards.AddCard(alex.Progress, "phoenix");
        int alexPhoenixBefore = PetCards.Owned(alex.Progress, "phoenix");
        int jamiePhoenixBefore = PetCards.Owned(jamie.Progress, "phoenix");
        Check(await alexModel.SendCardAsync("phoenix"), "Alex sends a card gift through chat.");
        var sentGift = alexModel.Messages.Last();
        Check(sentGift.HasCard && sentGift.CardId == "phoenix" && sentGift.Delivery == "Waiting" && sentGift.CanCancel, "Outgoing chat card message shows Waiting and can be cancelled.");
        await WaitFor(() => jamieModel.Messages.Any(m => m.Id == sentGift.Id));
        var gotGift = jamieModel.Messages.First(m => m.Id == sentGift.Id);
        Check(gotGift.HasCard && gotGift.CardId == "phoenix" && gotGift.AwaitingCardAnswer, "Incoming chat card message awaits acceptance.");
        await jamieModel.AcceptMessageCardAsync(gotGift);
        await WaitFor(() => sentGift.Delivery == "Accepted" && gotGift.Delivery == "Received");
        Check(!sentGift.CanCancel && !gotGift.AwaitingCardAnswer
            && PetCards.Owned(alex.Progress, "phoenix") == alexPhoenixBefore - 1
            && PetCards.Owned(jamie.Progress, "phoenix") == jamiePhoenixBefore + 1,
            "Accepting a chat card gift moves exactly one copy across.");

        // Decline flow leaves counts unchanged.
        PetCards.AddCard(alex.Progress, "hellfire");
        int alexHellBefore = PetCards.Owned(alex.Progress, "hellfire"), jamieHellBefore = PetCards.Owned(jamie.Progress, "hellfire");
        Check(await alexModel.SendCardAsync("hellfire"), "Alex sends a second card gift.");
        var declinedSent = alexModel.Messages.Last();
        await WaitFor(() => jamieModel.Messages.Any(m => m.Id == declinedSent.Id));
        var declinedGot = jamieModel.Messages.First(m => m.Id == declinedSent.Id);
        await jamieModel.DeclineMessageCardAsync(declinedGot);
        await WaitFor(() => declinedSent.Delivery == "Declined" && declinedGot.Delivery == "Declined");
        Check(!declinedSent.CanCancel && PetCards.Owned(alex.Progress, "hellfire") == alexHellBefore && PetCards.Owned(jamie.Progress, "hellfire") == jamieHellBefore,
            "Declining a chat card gift keeps ownership unchanged.");

        // Cancel flow withdraws pending offer on both sides.
        Check(await alexModel.SendCardAsync("hellfire"), "Alex sends a card gift to cancel.");
        var cancelledSent = alexModel.Messages.Last();
        await WaitFor(() => jamieModel.Messages.Any(m => m.Id == cancelledSent.Id));
        var cancelledGot = jamieModel.Messages.First(m => m.Id == cancelledSent.Id);
        await alexModel.CancelMessageCardAsync(cancelledSent);
        await WaitFor(() => cancelledSent.Delivery == "Cancelled" && cancelledGot.Delivery == "Cancelled");
        Check(!cancelledSent.CanCancel && !cancelledGot.AwaitingCardAnswer, "Cancelling a chat card gift updates both peers.");

        // Double-offering the single spare copy cannot duplicate the card.
        Check(await alexModel.SendCardAsync("hellfire") && await alexModel.SendCardAsync("hellfire"), "Two offers of the same card can be queued.");
        var dup2 = alexModel.Messages[^1];
        var dup1 = alexModel.Messages[^2];
        await WaitFor(() => jamieModel.Messages.Any(m => m.Id == dup1.Id) && jamieModel.Messages.Any(m => m.Id == dup2.Id));
        var dupGot1 = jamieModel.Messages.First(m => m.Id == dup1.Id);
        var dupGot2 = jamieModel.Messages.First(m => m.Id == dup2.Id);
        await jamieModel.AcceptMessageCardAsync(dupGot1);
        await WaitFor(() => dup1.Delivery == "Accepted" && dupGot1.Delivery == "Received");
        await jamieModel.AcceptMessageCardAsync(dupGot2);
        await WaitFor(() => dup2.Delivery == "Unavailable" && dupGot2.Delivery == "Unavailable");
        Check(PetCards.Owned(jamie.Progress, "hellfire") == jamieHellBefore + 1, "Double-offering a single spare copy never duplicates cards.");

        // Going offline interrupts pending chat card offers cleanly.
        PetCards.AddCard(alex.Progress, "phoenix");
        Check(await alexModel.SendCardAsync("phoenix"), "Alex sends a gift before disconnect.");
        var dropSent = alexModel.Messages.Last();
        await WaitFor(() => jamieModel.Messages.Any(m => m.Id == dropSent.Id));
        var dropGot = jamieModel.Messages.First(m => m.Id == dropSent.Id);
        alex.OnPeerOffline(jamieInAlex.Id);
        jamie.OnPeerOffline(alexInJamie);
        Check(dropSent.Delivery == "Interrupted" && !dropSent.CanCancel && dropGot.Delivery == "Interrupted" && !dropGot.AwaitingCardAnswer,
            "Disconnecting interrupts pending chat card offers cleanly.");
    }

    private static FloatingPetVisual PetOf(PetAppearance look, string mood = "", double w = 150, double h = 136) =>
        new() { Width = w, Height = h, PetStyle = look };

    private static async Task TestPetPartsAndMoodsAsync(string artifacts)
    {
        var baseLook = PetAppearance.Default;
        var cases = new List<(string Label, PetAppearance Look, string Mood)>();
        foreach (var v in new[] { "slime", "egg", "mushroom", "octo", "drop", "chonk", "catloaf", "gem", "flame", "pudding", "onigiri", "phantom", "capsule", "chibi", "acorn", "prism" }) cases.Add(("body " + v, baseLook with { Body = v }, ""));
        foreach (var v in new[] { "mouse", "panda", "unicorn", "dragon", "sheep", "leaf", "wings", "ram", "frog", "bat", "wolf", "plume", "radar", "royal", "shiba" }) cases.Add(("ears " + v, baseLook with { Ears = v }, ""));
        foreach (var v in new[] { "anime", "uwu", "robot", "tiny", "glow", "smug", "cash", "dizzy_x", "hypno", "pixel", "happy_arc", "starburst", "target", "tired", "love_swirl", "laser" }) cases.Add(("eyes " + v, baseLook with { Eyes = v }, ""));
        foreach (var v in new[] { "raised", "scar", "lightning", "starry", "arch", "notch" }) cases.Add(("brows " + v, baseLook with { Brows = v }, ""));
        foreach (var v in new[] { "crown", "blossom", "stitch", "halodot" }) cases.Add(("mark " + v, baseLook with { Mark = v }, ""));
        foreach (var v in new[] { "buck", "tongue", "wide", "vampire", "grimace", "surprised", "chomp", "mask", "bubble", "snack", "whistle_note", "pacifier", "roar" }) cases.Add(("mouth " + v, baseLook with { Mouth = v }, ""));
        foreach (var v in new[] { "bandaid", "glow", "swirls" }) cases.Add(("cheeks " + v, baseLook with { Cheeks = v }, ""));
        foreach (var v in new[] { "holo", "heart_frames", "pixel_shades", "aviator", "nerd", "kamina", "swirl", "scouter", "domino" }) cases.Add(("glasses " + v, baseLook with { Glasses = v }, ""));
        foreach (var v in new[] { "pirate", "witch", "party", "headband", "cowboy", "viking", "propeller", "bucket", "tiara", "onigiri", "sharkfin", "helmet", "nurse", "santa", "cathood", "seraph_halo", "duckie" }) cases.Add(("hat " + v, baseLook with { Hat = v }, ""));
        foreach (var v in new[] { "collar", "overalls", "suit", "jersey", "sailor", "cloak", "frill", "track", "labcoat" }) cases.Add(("outfit " + v, baseLook with { Outfit = v }, ""));
        foreach (var v in new[] { "plug", "peacock", "scorp", "dino", "squirrel", "kitsune", "ribbon", "flame" }) cases.Add(("tail " + v, baseLook with { Tail = v }, ""));
        foreach (var v in new[] { "dragon", "butterfly", "backpack", "seraph", "swords", "bigbow", "cyber_wings", "phoenix", "halo_wheel", "scabbard", "leaf_cloak" }) cases.Add(("back " + v, baseLook with { Back = v }, ""));
        foreach (var v in new[] { "sword", "shield", "book", "bubbletea", "trophy", "mic", "camera", "flag", "skateboard", "ramen", "laptop", "rose", "shuriken", "plush", "umbrella" }) cases.Add(("prop " + v, baseLook with { Prop = v }, ""));
        foreach (var v in new[] { "glitch", "confetti", "fire_ring", "rainbow", "love_orbit", "pixels", "galaxy" }) cases.Add(("aura " + v, baseLook with { Aura = v }, ""));
        foreach (var v in new[] { "springs", "flippers", "claws", "skates", "slippers", "rockets" }) cases.Add(("feet " + v, baseLook with { Feet = v }, ""));
        foreach (var v in new[] { "hearts", "cow", "zigzag", "checker", "calico", "scanlines", "band", "polka", "panda", "camo", "circuit", "half" }) cases.Add(("pattern " + v, baseLook with { Pattern = v }, ""));
        foreach (var v in new[] { "sticker", "pastel", "rainbow" }) cases.Add(("outline " + v, baseLook with { Outline = v }, ""));
        foreach (var v in FloatingPetStyle.Gestures.Where(g => g.Value != FloatingPetStyle.None).Select(g => g.Value))
            cases.Add(("gesture " + v, baseLook with { Gesture = v }, ""));
        foreach (var v in new[] { PetMood.Crying, PetMood.Laughing, PetMood.Surprised, PetMood.Eating, PetMood.Yawning, PetMood.Nervous, PetMood.Fired, PetMood.Hurt })
            cases.Add(("mood " + v, baseLook, v));

        // Every new option is offered and normalizes to itself.
        Check(FloatingPetStyle.Bodies.Count >= 26 && FloatingPetStyle.Hats.Count >= 37 && FloatingPetStyle.Eyes.Count >= 32 &&
            FloatingPetStyle.Gestures.Count >= 19 && FloatingPetStyle.RoamStyles.Count == 4 &&
            FloatingPetStyle.RoamSpeeds.Count == 4 && FloatingPetStyle.CursorModes.Count == 4,
            "More design, gesture, and roaming options are offered.");
        foreach (var (label, look, _) in cases.Where(c => c.Mood == ""))
        {
            var temp = new AppSettings();
            FloatingPetStyle.Apply(look, temp);
            Check(PetAppearance.From(temp) == look && PetAppearance.FromWireCode(look.ToWireCode()) == look, $"{label} survives settings and sharing.");
        }

        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 10, Background = Brushes.White };
        var reference = PetOf(baseLook);
        grid.Children.Add(Labeled(reference, "default"));
        var visuals = new List<(string, FloatingPetVisual, string)>();
        foreach (var (label, look, mood) in cases)
        {
            var v = PetOf(look);
            v.SetMood(mood);
            if (mood == PetMood.Eating) v.SetHeldFood("cake");
            visuals.Add((label, v, mood));
            grid.Children.Add(Labeled(v, label));
        }
        var scroll = new ScrollViewer { Height = 760, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = grid };
        var host = new Window { Width = 10 * 150 + 20, Height = 780, WindowStyle = WindowStyle.None, ShowActivated = false, Left = -4000, Top = 0, Content = scroll };
        host.Show();
        await Task.Delay(120);
        foreach (var v in visuals.Select(x => x.Item2).Prepend(reference)) v.SetMotionState(1.2, 0, 0, 0, 1, false, false, false, true, false, "chat");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var basePixels = Pixels(reference);
        foreach (var (label, v, _) in visuals)
            Check(Differences(Pixels(v), basePixels) > 90, $"{label} changes the drawing.");
        CaptureElement(grid, Path.Combine(artifacts, "pet-parts-moods.png"));
        host.Close();

        // Dedicated zoomed showcase sheet for all hand signs and new presets.
        var gGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Background = Brushes.White };
        var gVisuals = new List<FloatingPetVisual>();
        foreach (var opt in FloatingPetStyle.Gestures.Where(g => g.Value != FloatingPetStyle.None))
        {
            var gv = PetOf(baseLook with { Gesture = opt.Value, Size = 1.2 }, w: 200, h: 180);
            gVisuals.Add(gv);
            gGrid.Children.Add(Labeled(gv, opt.Name));
        }
        foreach (var presetName in new[] { "Cool Rebel", "Peace Idol", "Champ", "Rock Starlet", "Duckie", "Astro Ace", "Gamer Gremlin", "Phoenix Mage", "Cozy Idol", "Street Skater" })
        {
            var presetLook = FloatingPetStyle.Presets.First(p => p.Name == presetName).Appearance;
            var pv = PetOf(presetLook, w: 200, h: 180);
            gVisuals.Add(pv);
            gGrid.Children.Add(Labeled(pv, presetName));
        }
        var gHost = new Window { Width = 4 * 200 + 20, Height = 900, WindowStyle = WindowStyle.None, ShowActivated = false, Left = -4000, Top = 0, Content = gGrid, SizeToContent = SizeToContent.Height };
        gHost.Show();
        await Task.Delay(120);
        foreach (var gv in gVisuals) gv.SetMotionState(1.2, 0, 0, 0, 1, false, false, false, true, false, "chat");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CaptureElement(gGrid, Path.Combine(artifacts, "pet-gestures-presets.png"));
        gHost.Close();

        static FrameworkElement Labeled(FrameworkElement v, string text) => new StackPanel
        {
            Margin = new Thickness(0, 0, 0, 8),
            Children = { v, new TextBlock { Text = text, FontSize = 11, MaxWidth = 142, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Brushes.Black } }
        };
    }

    private static async Task TestPetActionsAndRoamAsync(string artifacts)
    {
        TestRoamEngineLogic();
        await using var model = new MainViewModel(preview: true);
        using var controller = new FloatingPetController(model, () => { });
        model.UpdateFloatingState(enabled: true);
        controller.SyncVisibility();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var pet = controller.PetWindow!;
        var visual = (FloatingPetVisual)pet.FindName("PetVisual");

        foreach (var (action, mood) in new[] { ("laugh", PetMood.Laughing), ("cry", PetMood.Crying), ("dance", PetMood.Happy), ("spin", PetMood.Happy),
                     ("flip", PetMood.Happy), ("surprise", PetMood.Surprised), ("yawn", PetMood.Yawning), ("fired", PetMood.Fired), ("nervous", PetMood.Nervous) })
        {
            pet.PlayAction(action);
            Check(pet.CurrentAction == action && visual.Mood == mood, $"{action} shows its expression.");
        }
        pet.PlayAction("gesture:peace");
        Check(pet.CurrentAction == "gesture", "Quick gesture actions activate cleanly.");
        pet.PlayAction("cry");
        await Task.Delay(400);
        CaptureElement(pet, Path.Combine(artifacts, "pet-crying.png"));
        pet.PlayAction("laugh");
        await Task.Delay(400);
        CaptureElement(pet, Path.Combine(artifacts, "pet-laughing.png"));

        // Feeding from the game's inventory plays the eating action.
        int berries = PetGame.FoodCount(model.Arena.Progress, "berry");
        model.Arena.Progress.Fullness = 40; model.Arena.Progress.FullnessAtUtc = DateTime.UtcNow;
        Check(model.Arena.Feed("berry") == PetGame.FeedResult.Fed && PetGame.FoodCount(model.Arena.Progress, "berry") == berries - 1, "Feeding uses food.");
        Check(pet.CurrentAction == "eat" && visual.Mood == PetMood.Eating, "The floating pet eats.");
        await Task.Delay(3200);
        Check(pet.CurrentAction == "", "Actions end on their own.");

        // Free roaming moves in two dimensions.
        model.UpdateFloatingState(freeRoam: true);
        model.Settings.Status = "chat";
        double x0 = pet.Left, y0 = pet.Top;
        double maxDx = 0, maxDy = 0;
        var until = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < until && maxDx < 25 && maxDy < 25)
        {
            await Task.Delay(100);
            maxDx = Math.Max(maxDx, Math.Abs(pet.Left - x0));
            maxDy = Math.Max(maxDy, Math.Abs(pet.Top - y0));
        }
        Check(maxDx >= 25 || maxDy >= 25, $"Free roam moves the companion (dx {maxDx:0}, dy {maxDy:0}).");
        var work = SystemParameters.WorkArea;
        var rect = pet.PetScreenRectDip();
        Check(rect.Left >= work.Left - 2 && rect.Right <= work.Right + 2 && rect.Bottom <= work.Bottom + 2 && rect.Top >= work.Top - 2, "Roaming stays on screen.");
        model.UpdateFloatingState(freeRoam: false);
    }

    private static void TestRoamEngineLogic()
    {
        var single = new List<Rect> { new(0, 0, 1920, 1040) };
        var dual = new List<Rect> { new(0, 0, 1920, 1040), new(1920, 0, 1920, 1040) };
        const double winW = 260, winH = 300, hitW = 136, hitH = 124;

        // 1. Speed multipliers preserve monotonic pace order.
        Check(PetRoamEngine.SpeedMultiplier("bouncy", "chill", false, false) < PetRoamEngine.SpeedMultiplier("bouncy", "normal", false, false) &&
            PetRoamEngine.SpeedMultiplier("bouncy", "normal", false, false) < PetRoamEngine.SpeedMultiplier("bouncy", "fast", false, false) &&
            PetRoamEngine.SpeedMultiplier("bouncy", "fast", false, false) < PetRoamEngine.SpeedMultiplier("bouncy", "turbo", false, false),
            "Roam paces scale strictly from Chill to Turbo.");

        // 2. Dodge mode pushes pet away from cursor, and vaults out when cornered.
        var openBounds = PetRoamEngine.MovementBoundsForScreen(single[0], winW, winH, hitW, hitH);
        double midL = openBounds.Left + 500, midT = openBounds.Top + 400;
        var midHit = new Rect(midL + (winW - hitW) * .5, midT + winH - hitH - 4, hitW, hitH);
        var dodge = PetRoamEngine.TryComputeDodge(
            midHit, new Point(midHit.Left + hitW * .5 - 20, midHit.Top + hitH * .5),
            single, false, midL, midT, winW, winH, hitW, hitH, 1.0, allowVertical: true);
        Check(dodge.Dodged && dodge.NextLeft > midL, "Dodge cursor pushes the companion away horizontally and/or vertically.");

        var cornerHit = new Rect(openBounds.Left + (winW - hitW) * .5, openBounds.Top + winH - hitH - 4, hitW, hitH);
        var cornerDodge = PetRoamEngine.TryComputeDodge(
            cornerHit, new Point(cornerHit.Left + hitW * .5 + 10, cornerHit.Top + hitH * .5 + 10),
            single, false, openBounds.Left, openBounds.Top, winW, winH, hitW, hitH, 1.0, allowVertical: true);
        Check(cornerDodge.Dodged && cornerDodge.Leaped && cornerDodge.NextLeft > openBounds.Left + 200,
            "Cornered cursor dodge vaults past the cursor into open desktop space.");

        // 3. Multi-screen bounce glides cleanly across connected monitors rather than stopping at 1920.
        Check(PetRoamEngine.FindAdjacentScreen(dual, 0, +1) == 1 && PetRoamEngine.FindAdjacentScreen(dual, 1, -1) == 0,
            "Multi-screen lookup finds adjacent monitors accurately.");
        var cross = PetRoamEngine.StepBounce(
            dual, multiScreen: true, openBounds.Right - 1, midT, 1.0, 0.2, 12,
            winW, winH, hitW, hitH);
        Check(!cross.Bounced && cross.NextLeft > openBounds.Right,
            "Multi-screen DVD bounce crosses smoothly onto the neighboring display.");
        var blocked = PetRoamEngine.StepBounce(
            dual, multiScreen: false, openBounds.Right - 1, midT, 1.0, 0.2, 12,
            winW, winH, hitW, hitH);
        Check(blocked.Bounced && blocked.NextVx < 0,
            "Single-screen DVD bounce reflects at monitor borders.");

        // 4. Screen-edge patrol walks right edge -> top edge smoothly.
        var edge = PetRoamEngine.StepEdgePatrol(single, false, openBounds.Right - 2, openBounds.Bottom, 0, 1, 10, winW, winH, hitW, hitH);
        Check(edge.TurnedCorner && edge.NextEdge == 1, "Screen-edge patrol turns corners cleanly onto vertical edges.");

        // 5. Multi-screen wander target samples both screens across repeated picks.
        var rng = new Random(123);
        bool sawSecondScreen = false;
        for (int i = 0; i < 20; i++)
            if (PetRoamEngine.PickWanderTarget(dual, true, openBounds.Left + 100, openBounds.Bottom, winW, winH, hitW, hitH, rng).X > 1800)
                sawSecondScreen = true;
        Check(sawSecondScreen, "Multi-screen wander targets include connected secondary displays.");

        // 6. Orbit cursor steers the pet into orbital motion around cursor within bounds.
        var orb = PetRoamEngine.StepCursorOrbit(
            new Point(midL + 100, midT + 100), single, false,
            midL, midT, 0.5, 118, winW, winH, hitW, hitH, 1.0, allowVertical: true);
        Check(Math.Abs(orb.NextLeft - midL) > .5 || Math.Abs(orb.NextTop - midT) > .5,
            "Orbit cursor steers the companion smoothly along its orbital path.");
    }

    private static async Task TestArenaPracticeAsync(string artifacts)
    {
        await using var model = new MainViewModel(preview: true);
        var arena = model.Arena;
        var p = arena.Progress;
        p.Coins = 500;
        var (host, window) = OpenArenaView(model);
        await Task.Delay(300);
        Check(arena.BattleFriends.Any() && arena.BattleFriends.All(f => f.Version != "LAN Messenger 1.2.35"), "Only CydLan friends with battles are listed.");

        Check(arena.Buy("fish") && PetGame.FoodCount(p, "fish") == 2 && p.Coins == 475, "The shop sells food.");
        PetGame.AddXp(p, PetGame.XpToNext(1) + PetGame.XpToNext(2) + PetGame.XpToNext(3) + PetGame.XpToNext(4) + PetGame.XpToNext(5));
        Check(p.Level == 6 && PetGame.FreePoints(p) == 2, "Milestone levels give bonus points.");
        Check(arena.AddPoint("power") && arena.AddPoint("speed") && p.Power == 1 && p.Speed == 1, "Points go into stats.");
        arena.SetElement("volt");
        Check(p.Element == "volt", "Element can be chosen.");
        await Task.Delay(150);
        CaptureElement(window, Path.Combine(artifacts, "arena-lobby.png"));

        arena.StartPractice();
        var s = arena.Current!;
        Check(s.IsPractice && !s.Finished && ((FrameworkElement)window.FindName("BattlePanel")).Visibility == Visibility.Visible, "Practice opens the battle stage.");
        int turns = 0;
        bool captured = false;
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (!s.Finished && DateTime.UtcNow < deadline)
        {
            if (s.MyMove is null && ((System.Windows.Controls.Button)window.FindName("StrikeButton")).IsEnabled)
            {
                string move = s.Battle.CanUse(s.MySide, "ultimate") ? "ultimate" : s.Battle.CanUse(s.MySide, "special") ? "special" : turns % 4 == 3 ? "guard" : "strike";
                await arena.SubmitMoveAsync(move);
                turns++;
            }
            await Task.Delay(turns == 2 && !captured ? 700 : 120);
            if (turns == 2 && !captured) { CaptureElement(window, Path.Combine(artifacts, "arena-battle.png")); captured = true; }
        }
        Check(s.Finished && s.Reward is not null, "The practice battle finishes with a reward.");
        Check(p.Wins + p.Losses + p.Draws == 1, "The result is recorded.");
        var result = (FrameworkElement)window.FindName("ResultCard");
        await WaitFor(() => result.Visibility == Visibility.Visible, 8000);
        await Task.Delay(600);
        CaptureElement(window, Path.Combine(artifacts, "arena-result.png"));
        arena.Dismiss();
        Check(((FrameworkElement)window.FindName("LobbyPanel")).Visibility == Visibility.Visible, "Done returns to the lobby.");
        window.Release(); host.Close();
    }

    private static async Task TestArenaLockstepAsync(string artifacts)
    {
        await using var alexModel = new MainViewModel(preview: true);
        await using var jamieModel = new MainViewModel(preview: true);
        var alex = alexModel.Arena; var jamie = jamieModel.Arena;
        // Alex sees Jamie as sample peer "2"; Jamie sees Alex as sample peer "3".
        var jamieInAlex = alexModel.Peers.First(p => p.Id == "2");
        const string alexInJamie = "3";
        bool linkUp = true;
        var log = new List<string>();
        alex.Transport = (peer, op, bid, fields) => Deliver(jamie, alexInJamie, op, bid, fields);
        jamie.Transport = (peer, op, bid, fields) => Deliver(alex, jamieInAlex.Id, op, bid, fields);
        Task<bool> Deliver(PetArena to, string from, string op, string bid, Dictionary<string, string>? fields)
        {
            if (!linkUp) return Task.FromResult(false);
            log.Add(op);
            var all = new Dictionary<string, string>(fields ?? []) { ["op"] = op, ["bid"] = bid };
            // Arrives later on the UI thread, like the real LAN.
            System.Windows.Application.Current.Dispatcher.BeginInvoke(() => to.OnMessage(from, all), DispatcherPriority.Background);
            return Task.FromResult(true);
        }

        alex.Progress.Level = 7; alex.Progress.Element = "blaze";
        jamie.Progress.Level = 7; jamie.Progress.Element = "leaf";
        PetInvite? received = null;
        jamie.InviteReceived += i => received = i;
        await alex.ChallengeAsync(jamieInAlex);
        Check(alex.ChallengePeerId == "2", "Challenge is pending.");
        await WaitFor(() => received is not null);
        Check(received!.Card.Level == 7 && received.Card.Element == "blaze" && jamie.Invites.Count == 1, "Jamie gets Alex's challenge and card.");

        await jamie.AcceptAsync(received);
        await WaitFor(() => alex.Current is not null);
        var a = alex.Current!; var j = jamie.Current!;
        Check(a.MySide == 0 && j.MySide == 1 && a.Battle.Hash() == j.Battle.Hash(), "Both start the same battle.");

        var rnd = new Random(3);
        string[] moves = ["strike", "special", "guard", "heal", "ultimate"];
        while (!a.Finished)
        {
            await alex.SubmitMoveAsync(moves[rnd.Next(moves.Length)]);
            await jamie.SubmitMoveAsync(moves[rnd.Next(moves.Length)]);
            await WaitFor(() => (a.MyMove is null && j.MyMove is null) || a.Finished);
            Check(a.Battle.Hash() == j.Battle.Hash() && a.Battle.Turn == j.Battle.Turn, "Arenas stay in sync every turn.");
        }
        await WaitFor(() => j.Finished);
        Check(a.Outcome == -j.Outcome && a.Reward is not null && j.Reward is not null, "Both arenas agree on who won and both get rewards.");
        alex.Dismiss(); jamie.Dismiss();

        // A desync ends the battle without a winner instead of carrying on wrong.
        received = null;
        await alex.ChallengeAsync(jamieInAlex);
        await WaitFor(() => received is not null);
        await jamie.AcceptAsync(received!);
        await WaitFor(() => alex.Current is { Finished: false });
        a = alex.Current!; j = jamie.Current!;
        int alexRecord = alex.Progress.Wins + alex.Progress.Losses + alex.Progress.Draws;
        alex.OnMessage("2", new Dictionary<string, string> { ["op"] = "move", ["bid"] = a.Id, ["turn"] = "1", ["move"] = "strike", ["hash"] = "0000000000000000" });
        Check(a.Finished && a.EndReason == "Out of sync" && a.Reward is null, "A desync is caught.");
        await WaitFor(() => j.Finished);
        Check(j.EndReason == "Out of sync" && alex.Progress.Wins + alex.Progress.Losses + alex.Progress.Draws == alexRecord, "Both sides stop and nobody's record changes.");
        alex.Dismiss(); jamie.Dismiss();

        // Leaving forfeits: the one who stays wins.
        received = null;
        await alex.ChallengeAsync(jamieInAlex);
        await WaitFor(() => received is not null);
        await jamie.AcceptAsync(received!);
        await WaitFor(() => alex.Current is { Finished: false });
        a = alex.Current!; j = jamie.Current!;
        await jamie.LeaveAsync();
        await WaitFor(() => a.Finished);
        Check(j.Outcome == -1 && a.Outcome == 1, "Leaving loses and the opponent wins.");
        alex.Dismiss(); jamie.Dismiss();

        // A dropped connection ends the battle with no result.
        received = null;
        await alex.ChallengeAsync(jamieInAlex);
        await WaitFor(() => received is not null);
        await jamie.AcceptAsync(received!);
        await WaitFor(() => alex.Current is { Finished: false });
        a = alex.Current!;
        linkUp = false;
        alex.OnPeerOffline("2");
        Check(a.Finished && a.EndReason == "Connection lost" && a.Reward is null, "Disconnects end the battle without a result.");
        await alex.SubmitMoveAsync("strike");
        alex.Dismiss(); jamie.Dismiss();

        // Busy pets decline new challenges automatically; declines reach the challenger.
        linkUp = true;
        jamie.StartPractice();
        await alex.ChallengeAsync(jamieInAlex);
        await WaitFor(() => alex.ChallengePeerId is null);
        Check(alex.Status.Contains("busy"), "A busy friend auto-declines.");
        await jamie.LeaveAsync(); jamie.Dismiss();

        // Invites from the network open the toast while the arena is closed.
        using var controller = new FloatingPetController(jamieModel, () => { });
        received = null;
        await alex.ChallengeAsync(jamieInAlex);
        await WaitFor(() => received is not null);
        var toasts = System.Windows.Application.Current.Windows.OfType<Window>().Where(w => w.Title == "Battle challenge").ToList();
        Check(toasts.Count == 1, "An invite toast appears.");
        CaptureElement(toasts[0], Path.Combine(artifacts, "arena-invite.png"));
        await jamie.DeclineAsync(received!);
        await WaitFor(() => alex.ChallengePeerId is null);
        Check(alex.Status.Contains("declined"), "Declining tells the challenger.");
        PetInviteToast.CloseAll();
    }

    private static async Task TestCardBattleAsync(string artifacts)
    {
        await using var model = new MainViewModel(preview: true);
        var arena = model.Arena;
        var p = arena.Progress;
        p.Level = 5; p.Coins = 1000;
        arena.EnsureStarted();
        Check(p.Seed != 0 && PetCards.DeckReady(p) && p.Cards.Values.Sum() == PetCards.DeckSize, "A new install gets its random starter cards as a ready deck.");
        var (host, window) = OpenArenaView(model);
        await Task.Delay(300);

        // The account strip shows level and coins; the pet card shows element, stats and the matchup.
        Check(model.PetLevelText == "Level 5" && model.PetCoinsText == "1,000 coins" && model.PetDeckText == $"Deck {PetCards.DeckSize}/{PetCards.DeckSize}" && model.PetDeckReady,
            "The header shows level, coins and the deck.");
        Check(((TextBlock)window.FindName("MatchupText")).Text.StartsWith("Strong vs"), "Matchups show.");
        void Tab(string name) { ((System.Windows.Controls.Primitives.ToggleButton)window.FindName(name + "TabButton")).IsChecked = true; window.UpdateLayout(); }
        var deck = (ItemsControl)window.FindName("DeckList");
        var collection = (ItemsControl)window.FindName("CollectionList");
        var shop = (ItemsControl)window.FindName("ShopList");
        var fights = (ItemsControl)window.FindName("StageFights");
        Tab("Deck");
        Check(deck.Items.Count == p.Squad[0].Deck.Distinct().Count() && collection.Items.Count == p.Cards.Count && shop.Items.Count == PetCards.ShopSlots && fights.Items.Count == PetWorld.FightsPerStage,
            "Deck, collection, daily shop and the stage's fights show.");
        Check(CardArt.For(PetCards.CardOf("fireball")) is not null, "Card art loads from the icon sheets.");

        // Deck building through the UI: take a card out of Pet 1, the squad deck is short, put it back.
        var firstTile = FindAll<Button>(deck).First();
        string removed = (string)firstTile.Tag;
        firstTile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(p.Deck.Count == PetCards.DeckSize - 1 && p.Squad[0].Deck.Count == PetCards.PetDeckSize - 1 && !((Button)window.FindName("PracticeButton")).IsEnabled, "Removing a card leaves the squad deck short and fighting off.");
        Check(!model.PetDeckReady && model.PetDeckText == $"Deck {PetCards.DeckSize - 1}/{PetCards.DeckSize}"
            && ((FrameworkElement)window.FindName("DeckNeededButton")).Visibility == Visibility.Visible
            && ((TextBlock)window.FindName("DeckNeededText")).Text.StartsWith("Squad needs 1 more card"), "A short squad deck is called out and blocks fighting.");
        arena.StartCardBattle();
        Check(arena.CurrentCard is null, "No fight starts without a full squad deck.");
        Tab("World");
        ((Button)window.FindName("DeckNeededButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(((System.Windows.Controls.Primitives.ToggleButton)window.FindName("DeckTabButton")).IsChecked == true, "The notice opens the deck.");
        window.UpdateLayout();
        FindAll<Button>(collection).First(b => Equals(b.Tag, removed)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(PetCards.DeckReady(p) && ((Button)window.FindName("PracticeButton")).IsEnabled && model.PetDeckReady
            && ((FrameworkElement)window.FindName("DeckNeededButton")).Visibility == Visibility.Collapsed, "Adding it back readies the squad deck.");

        // One-click deck building: Clear, Auto, swapping into a full pet deck, and clicking an equipped card to take it out.
        Tab("Deck");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(deck.Items.Count == p.Squad[0].Deck.Distinct().Count() && deck.Items.Count <= PetCards.PetDeckSize, "Copies share one deck tile.");
        ((Button)window.FindName("ClearDeckButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(p.Squad[0].Deck.Count == 0 && p.Deck.Count == PetCards.DeckSize - PetCards.PetDeckSize, "Clear empties the selected pet's deck.");
        ((Button)window.FindName("AutoDeckButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(PetCards.DeckReady(p) && p.Squad.All(m => m.Deck.Count == PetCards.PetDeckSize), "Auto builds full, legal decks for all 3 pets.");
        PetCards.AddCard(p, "hellfire");
        arena.Save();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Button Tile(ItemsControl list, string id) => FindAll<Button>(list).First(b => Equals(b.Tag, id));
        Tile(collection, "hellfire").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(p.Squad[0].Deck.Count == PetCards.PetDeckSize && !p.Squad[0].Deck.Contains("hellfire")
            && FindAll<FrameworkElement>(deck).Count(f => f is Glyph && f.IsVisible) == deck.Items.Count, "With a full pet deck the card is held and the deck offers swaps.");
        CaptureElement(window, Path.Combine(artifacts, "cards-deck-swap.png"));
        string outgoing = (string)FindAll<Button>(deck).First().Tag;
        int outBefore = PetCards.InPetDeck(p, 0, outgoing);
        FindAll<Button>(deck).First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(PetCards.DeckReady(p) && PetCards.InPetDeck(p, 0, "hellfire") == 1 && PetCards.InPetDeck(p, 0, outgoing) == outBefore - 1
            && FindAll<FrameworkElement>(deck).All(f => f is not Glyph || !f.IsVisible), "Picking a deck card swaps it for the held card.");
        Tile(collection, "hellfire").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(PetCards.InPetDeck(p, 0, "hellfire") == 0 && p.Squad[0].Deck.Count == PetCards.PetDeckSize - 1, "Clicking an equipped card takes it out.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Tile(collection, "hellfire").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(PetCards.DeckReady(p) && PetCards.InPetDeck(p, 0, "hellfire") == 1, "Clicking it again puts it back.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CaptureElement(window, Path.Combine(artifacts, "cards-deck.png"));

        // Re-roll stats and buy from the daily shop.
        Tab("Pet");
        ((Button)window.FindName("RerollButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(p.Coins == 1000 - PetGame.RerollPrice && PetGame.ValidBase(p.BasePower, p.BaseGuard, p.BaseSpeed, p.BaseVitality), "Re-roll spends coins and keeps a valid spread.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(((TextBlock)window.FindName("ElementBadgeText")).Text == PetGame.ElementOf(p.Element).Name && window.FindName("ElementBox") is null,
            "The element shows as a badge and can't be picked by hand.");
        Tab("Shop");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var offer = arena.ShopOffers.First(o => o.Price <= p.Coins);
        int coins = p.Coins, have = PetCards.Owned(p, offer.Card.Id);
        FindAll<Button>(shop).First(b => Equals(b.Tag, offer.Slot)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(p.Coins == coins - offer.Price && PetCards.Owned(p, offer.Card.Id) == have + 1 && arena.ShopOffers[offer.Slot].Bought, "Buying from the daily shop adds the card.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Tab("World");
        CaptureElement(window, Path.Combine(artifacts, "cards-lobby.png"));

        arena.StartCardBattle();
        var s = arena.CurrentCard!;
        Check(((FrameworkElement)window.FindName("CardBar")).Visibility == Visibility.Visible, "The card hand shows.");
        Check(!arena.RemoveFromDeck(p.Deck[0]) && !arena.Reroll(), "The deck and stats are locked during a battle.");
        await Task.Delay(400);

        // Every element & weapon archetype VFX, icon palette, terrain tier, red enemy HP + white damage trail work cleanly.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var view = window;
        var pets = typeof(PetArenaView).GetField("left", flags)!.GetValue(view)!;
        var foePet = typeof(PetArenaView).GetField("right", flags)!.GetValue(view)!;
        var attack = typeof(PetArenaView).GetMethod("ElementAttack", flags)!;
        var supportFx = typeof(PetArenaView).GetMethod("SupportCardVfx", flags)!;
        var status = typeof(PetArenaView).GetMethod("StatusHit", flags)!;
        var updateCardBars = typeof(PetArenaView).GetMethod("UpdateCardBars", flags)!;
        var paintTerrain = typeof(PetArenaView).GetMethod("PaintTerrain", flags)!;

        // Verify red enemy HP bar and white minus-HP damage trail animation.
        var rightFill = (Border)window.FindName("RightHpFill");
        var rightTrail = (Border)window.FindName("RightHpTrail");
        var rightColor = ((SolidColorBrush)rightFill.Background).Color;
        Check(rightColor.R > 200 && rightColor.G < 90 && rightColor.B < 90, $"Enemy HP bar is red (got {rightColor}).");
        var shownHpProp = foePet.GetType().GetField("ShownHp")!;
        int fullFoeHp = (int)shownHpProp.GetValue(foePet)!;
        shownHpProp.SetValue(foePet, Math.Max(1, fullFoeHp / 2));
        updateCardBars.Invoke(view, [false]);
        await Task.Delay(80);
        Check(rightTrail.ActualWidth > rightFill.ActualWidth + 4, "Taking damage leaves a white trail bar that drains down.");
        CaptureElement(window, Path.Combine(artifacts, "vfx-hp-drain.png"));
        await Task.Delay(580);
        shownHpProp.SetValue(foePet, fullFoeHp);
        updateCardBars.Invoke(view, [true]);

        // Verify terrain draws distinct landmarks by biome, stage level and boss status.
        var terrainLayer = (Canvas)window.FindName("TerrainLayer");
        paintTerrain.Invoke(view, ["blaze", "Ember Canyon", 1, false]);
        int blazeStage1 = terrainLayer.Children.Count;
        paintTerrain.Invoke(view, ["blaze", "Kiln Peak", 32, true]);
        int blazeBoss32 = terrainLayer.Children.Count;
        Check(blazeStage1 > 4 && blazeBoss32 > blazeStage1, "Terrain scales up with stage level and boss encounters.");
        CaptureElement(window, Path.Combine(artifacts, "terrain-blaze-boss.png"));
        paintTerrain.Invoke(view, ["frost", "Glacier Gate", 18, false]);
        CaptureElement(window, Path.Combine(artifacts, "terrain-frost-18.png"));
        paintTerrain.Invoke(view, [s.Stage!.Element, s.Stage.Name, s.Stage.Number, s.Enemy!.Boss]);

        // Verify bespoke weapon/card VFX and icon palettes.
        foreach (var (label, sample) in new[] { ("sword", "strike"), ("meteor", "meteor"), ("wave", "tsunami"), ("glacier", "glacier"), ("whip", "leaf"), ("railgun", "railgun"), ("scythe", "reaper"), ("fangs", "vampire"), ("starfall", "starfall"), ("swarm", "batswarm") })
        {
            var play = (Task)attack.Invoke(view, [pets, foePet, PetCards.CardOf(sample), false])!;
            await Task.Delay(label is "sword" or "railgun" or "scythe" or "fangs" ? 90 : 160);
            CaptureElement(window, Path.Combine(artifacts, $"vfx-{label}.png"));
            await play;
        }
        foreach (var supportSample in new[] { "phoenix", "lullaby", "firewall", "iceprison", "archangel" })
        {
            supportFx.Invoke(view, [pets, foePet, PetCards.CardOf(supportSample)]);
            await Task.Delay(180);
            if (supportSample is "phoenix" or "lullaby") CaptureElement(window, Path.Combine(artifacts, $"vfx-{supportSample}.png"));
        }
        foreach (var kind in new[] { "poisoned", "sleep", "fear", "slow", "regen", "rage", "weak" })
        {
            status.Invoke(view, [foePet, kind]);
            await Task.Delay(260);
            CaptureElement(window, Path.Combine(artifacts, $"vfx-{kind}.png"));
        }
        s.Them.Units[0].Poison = 3; s.Them.Units[0].Sleep = 1; s.Me.Units[0].Rage = 2; s.Me.Units[0].Regen = 2; s.Me.NextEnergy = 1;
        updateCardBars.Invoke(view, [true]);
        Check(((TextBlock)window.FindName("LeftStatus")).Inlines.Count >= 3 && ((TextBlock)window.FindName("RightStatus")).Inlines.Count >= 2,
            "Active statuses show as chips on the HP cards.");
        await Task.Delay(1200);
        CaptureElement(window, Path.Combine(artifacts, "vfx-auras.png"));
        s.Them.Units[0].Poison = 0; s.Them.Units[0].Sleep = 0; s.Me.Units[0].Rage = 0; s.Me.Units[0].Regen = 0; s.Me.NextEnergy = 0;
        updateCardBars.Invoke(view, [true]);

        var playCardEvent = typeof(PetArenaView).GetMethod("PlayCardEventAsync", flags)!;
        var liveSnapshot = typeof(PetArenaView).GetField("liveSnapshot", flags)!;
        var snapshot = s.Battle.CaptureSnapshot();
        int foeSide = 1 - s.MySide;
        var shielded = snapshot.Sides[foeSide].Units[0];
        liveSnapshot.SetValue(view, snapshot);
        await (Task)playCardEvent.Invoke(view, [new CardEvent(foeSide, "block", "bulwark", 12)])!;
        await (Task)playCardEvent.Invoke(view, [new CardEvent(foeSide, "thorns", "bulwark", 4)])!;
        Check(shielded.Block == 12 && shielded.Thorns == 4, "Opening Bulwark events apply Block and Thorns to the live round before its play event.");
        shielded.Block = 1;
        shielded.Poison = 2;
        var fxLayer = (Canvas)window.FindName("FxLayer");
        var blockAnimation = (Task)playCardEvent.Invoke(view, [new CardEvent(foeSide, "blocked", "toxicspores", 1)])!;
        Check(fxLayer.Children.OfType<TextBlock>().Any(t => t.Text == "Blocked 1"), "Blocked Poison shows the block popup.");
        await blockAnimation;
        await (Task)playCardEvent.Invoke(view, [new CardEvent(foeSide, "poison", "toxicspores", 0)])!;
        Check(shielded.Block == 0 && shielded.Poison == 1 && shielded.Hp == fullFoeHp
            && fxLayer.Children.OfType<TextBlock>().All(t => t.Text != "-0"), "Blocked Poison decays without a damage popup or HP loss.");
        shielded.Fear = 1;
        int fearPenalty = 100 - CardBattle.FearDamagePercent;
        await (Task)playCardEvent.Invoke(view, [new CardEvent(foeSide, "fearattack", "strike", fearPenalty)])!;
        Check(shielded.Fear == 0 && fxLayer.Children.OfType<TextBlock>().Any(t => t.Text == $"−{fearPenalty}% damage"),
            "A feared attack consumes one Fear and displays its damage penalty.");
        liveSnapshot.SetValue(view, null);
        Console.WriteLine("PASS  Element attacks, bespoke card VFX, terrain tiers, red HP drain and status effects play");

        var hand = (StackPanel)window.FindName("HandPanel");
        var queue = (StackPanel)window.FindName("QueuePanel");
        var queueTray = (Border)window.FindName("QueueTray");
        var fight = (Button)window.FindName("FightButton");
        var battlePanel = (FrameworkElement)window.FindName("BattlePanel");
        var cardBar = (FrameworkElement)window.FindName("CardBar");

        // Right-clicking any card builds and displays its stat-scaled detail popup including Target info.
        var detailSample = PetCards.CardOf("sneak");
        var detailPanel = window.BuildCardDetailPanel(detailSample);
        var detailHost = new Window { Width = 310, Height = 340, Left = -3500, Top = 0, ShowActivated = false, WindowStyle = WindowStyle.None, SizeToContent = SizeToContent.Height, Content = detailPanel };
        detailHost.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var detailTexts = FindAll<TextBlock>(detailPanel).Select(t => t.Text).ToList();
        Check(detailTexts.Any(t => t.Contains("Sneak Stab")) && detailTexts.Any(t => t.Contains("Power")) && detailTexts.Any(t => t.Contains("Back enemy")), "Right-click detail shows card name, targeting and stat scaling.");
        CaptureElement(detailPanel, Path.Combine(artifacts, "card-detail-popup.png"));
        var weakDetail = window.BuildCardDetailPanel(PetCards.CardOf("pollen"));
        detailHost.Content = weakDetail;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(FindAll<TextBlock>(weakDetail).Any(t => t.Text.Contains($"(-{100 - CardBattle.WeakDamagePercent}% damage)", StringComparison.Ordinal)),
            "Weak card details display the damage reduction used by the battle rules.");
        detailHost.Close();

        // Right-clicking any ally or enemy pet during battle opens its stats + 6-card deck inspector.
        foreach (var (side, slot, label) in new[] { (s.MySide, 0, "ally"), (1 - s.MySide, 2, "enemy") })
        {
            var petPanel = window.BuildPetDetailPanel(side, slot);
            var petHost = new Window { Width = 320, Height = 460, Left = -3500, Top = 0, ShowActivated = false, WindowStyle = WindowStyle.None, SizeToContent = SizeToContent.Height, Content = petPanel };
            petHost.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var petTexts = FindAll<TextBlock>(petPanel).Select(t => t.Text).ToList();
            Check(petTexts.Any(t => t == "Power") && petTexts.Any(t => t == "Speed") && petTexts.Any(t => t.StartsWith("Cards (")),
                $"Right-click {label} pet inspector shows stats and 6-card deck.");
            if (label == "enemy") CaptureElement(petPanel, Path.Combine(artifacts, "pet-inspector-enemy.png"));
            petHost.Close();
        }

        // Dragging cards upward moves them out of the hand into the top execution tray; dragging back down returns them.
        await WaitFor(() => fight.IsEnabled && hand.Children.Count >= 2, 10000);
        int handBefore = hand.Children.Count;
        var firstAffordable = hand.Children.OfType<Border>().First(b => b.Opacity >= 1);
        int draggedIdx = (int)firstAffordable.Tag;
        window.DropCardAt(draggedIdx, fromQueue: false, new Point(battlePanel.ActualWidth / 2, 60));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(queueTray.Visibility == Visibility.Visible && queue.Children.Count == 1 && hand.Children.Count == handBefore - 1,
            "Dragging a card to the top moves it out of the hand into the execution tray.");
        var secondAffordable = hand.Children.OfType<Border>().FirstOrDefault(b => b.Opacity >= 1);
        if (secondAffordable is not null)
        {
            int secondIdx = (int)secondAffordable.Tag;
            window.DropCardAt(secondIdx, fromQueue: false, new Point(battlePanel.ActualWidth * .75, 60));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(queue.Children.Count == 2 && Equals(((Border)queue.Children[0]).Tag, draggedIdx) && Equals(((Border)queue.Children[1]).Tag, secondIdx),
                "A second dragged card lines up next in execution order.");
            // Dragging the second queued card to the left reorders it ahead of the first.
            window.DropCardAt(secondIdx, fromQueue: true, new Point(10, 60));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(Equals(((Border)queue.Children[0]).Tag, secondIdx) && Equals(((Border)queue.Children[1]).Tag, draggedIdx),
                "Dragging a queued card horizontally reorders execution.");
            // Dragging a queued card back down to the hand returns it and refunds energy.
            double handY = cardBar.TranslatePoint(new Point(0, 20), battlePanel).Y;
            window.DropCardAt(secondIdx, fromQueue: true, new Point(battlePanel.ActualWidth / 2, handY));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(queue.Children.Count == 1 && hand.Children.Count == handBefore - 1,
                "Dragging a queued card back down returns it to the hand.");
        }
        // Clicking a queued card also returns it to the hand.
        ((Border)queue.Children[0]).RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
            { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(queue.Children.Count == 0 && queueTray.Visibility == Visibility.Collapsed && hand.Children.Count == handBefore,
            "Returning all queued cards clears the top tray.");

        int rounds = 0;
        bool shot = false;
        var deadline = DateTime.UtcNow.AddSeconds(PetCards.MaxRounds * 8);
        while (!s.Finished && DateTime.UtcNow < deadline)
        {
            await WaitFor(() => fight.IsEnabled || s.Finished, 20000);
            if (s.Finished) break;
            // Pick affordable cards from the hand into the top execution tray while energy allows.
            while (hand.Children.OfType<Border>().FirstOrDefault(face => face.Opacity >= 1) is { } face)
            {
                face.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                    { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            }
            if (!shot && rounds == 1) { await Task.Delay(140); CaptureElement(window, Path.Combine(artifacts, "cards-hand.png")); }
            fight.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            rounds++;
            if (!shot && rounds == 2) { await Task.Delay(900); CaptureElement(window, Path.Combine(artifacts, "cards-battle.png")); shot = true; }
        }
        Check(s.Finished && rounds >= 2 && s.Reward is not null, $"The card battle finishes ({rounds} rounds).");
        Check(p.CardWins + p.CardLosses >= (s.Outcome == 0 ? 0 : 1), "The card record updates.");
        Check(s.Reward!.Xp > 0 && s.Reward.Coins > 0, "Win or lose, the fight pays XP and coins.");
        Check(s.Outcome > 0 ? p.StageFight == 1 : p.StageFight == 0, "Winning moves to the next fight of the stage.");
        var result = (FrameworkElement)window.FindName("ResultCard");
        await WaitFor(() => result.Visibility == Visibility.Visible, 15000);
        await Task.Delay(500);
        CaptureElement(window, Path.Combine(artifacts, "cards-result.png"));
        ((Button)window.FindName("RematchButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(arena.CurrentCard is { Finished: false } && arena.CurrentCard != s, "Rematch starts the next card battle.");
        arena.LeaveCardBattle();
        Check(arena.CurrentCard!.Finished && arena.CurrentCard.Outcome == -1, "Leaving counts as a loss.");
        await WaitFor(() => result.Visibility == Visibility.Visible, 15000);
        arena.DismissCardBattle();
        Check(((FrameworkElement)window.FindName("LobbyPanel")).Visibility == Visibility.Visible, "Back to the lobby.");
        window.Release(); host.Close();
    }

    private static async Task TestCardDuelLanAsync(string artifacts)
    {
        await using var alexModel = new MainViewModel(preview: true);
        await using var jamieModel = new MainViewModel(preview: true);
        var alex = alexModel.Arena; var jamie = jamieModel.Arena;
        alex.EnsureStarted(); jamie.EnsureStarted();
        var jamieInAlex = alexModel.Peers.First(p => p.Id == "2");
        const string alexInJamie = "3";
        alex.Transport = (peer, op, bid, fields) => Deliver(jamie, alexInJamie, op, bid, fields);
        jamie.Transport = (peer, op, bid, fields) => Deliver(alex, jamieInAlex.Id, op, bid, fields);
        Task<bool> Deliver(PetArena to, string from, string op, string bid, Dictionary<string, string>? fields)
        {
            var all = new Dictionary<string, string>(fields ?? []) { ["op"] = op, ["bid"] = bid };
            System.Windows.Application.Current.Dispatcher.BeginInvoke(() => to.OnMessage(from, all), DispatcherPriority.Background);
            return Task.FromResult(true);
        }

        PetInvite? received = null;
        jamie.InviteReceived += i => received = i;
        Dictionary<string, string>? decline = null;
        jamie.Transport = (_, op, _, fields) =>
        {
            if (op == "decline") decline = fields;
            return Task.FromResult(true);
        };
        jamie.OnMessage(alexInJamie, new Dictionary<string, string>
        {
            ["op"] = "invite", ["mode"] = "cards", ["bid"] = "oldRules", ["seed"] = "1", ["rules"] = "7",
            ["loadout"] = PetCards.EncodeLoadout(alex.MyLoadout)
        });
        Check(decline?.GetValueOrDefault("reason") == "rules" && received is null && jamie.Invites.Count == 0,
            "A card duel invite from a client with older rules is declined before the battle starts.");
        jamie.Transport = (peer, op, bid, fields) => Deliver(alex, jamieInAlex.Id, op, bid, fields);
        await alex.ChallengeCardDuelAsync(jamieInAlex);
        Check(alex.CardChallengePeerId == "2", "Card duel invite is pending.");
        await WaitFor(() => received is not null);
        Check(received!.IsCardDuel && received.CardLoadout is { Units.Count: PetCards.SquadSize } && received.CardLoadout.Units.All(u => u.Deck.Count == PetCards.PetDeckSize), "Jamie receives Alex's 3v3 card duel invite with squad loadout.");

        await jamie.AcceptAsync(received);
        await WaitFor(() => alex.CurrentCard is { IsLan: true } && jamie.CurrentCard is { IsLan: true });
        var a = alex.CurrentCard!; var j = jamie.CurrentCard!;
        Check(a.MySide == 0 && j.MySide == 1 && a.Battle.Hash() == j.Battle.Hash(), "Both peers start the exact same card duel.");

        var rnd = new Random(19);
        while (!a.Finished)
        {
            await alex.PlayCardsAsync(a.Battle.ChooseAi(a.MySide, rnd));
            await jamie.PlayCardsAsync(j.Battle.ChooseAi(j.MySide, rnd));
            await WaitFor(() => (a.MyPicks is null && j.MyPicks is null) || a.Finished);
            Check(a.Battle.Hash() == j.Battle.Hash() && a.Battle.Round == j.Battle.Round, "Card duel stays in lockstep every round.");
        }
        await WaitFor(() => j.Finished);
        Check(a.Outcome == -j.Outcome && a.Reward is not null && j.Reward is not null, "Both peers agree on the card duel winner.");
        alex.DismissCardBattle(); jamie.DismissCardBattle();
    }

    private static (Window Host, PetArenaView View) OpenArenaView(MainViewModel model)
    {
        var view = new PetArenaView(model);
        var host = new Window { Width = 860, Height = 600, Left = -3000, Top = 0, ShowActivated = false, WindowStyle = WindowStyle.None, Content = view };
        host.SetResourceReference(Window.BackgroundProperty, "Canvas");
        host.Show();
        return (host, view);
    }

    private static async Task TestPetsModuleAsync(string artifacts)
    {
        await using var model = new MainViewModel(preview: true);
        var window = new MainWindow(model) { Left = 40, Top = 40, Width = 1240, Height = 780, ShowActivated = false };
        window.Show();
        await Task.Delay(300);
        var nav = (Button)window.FindName("PetsNav");
        Check(nav is not null, "The rail has a Pets button.");
        nav!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(400);
        Check(model.PetsOpen && model.IsPetsSection && !model.ChatOpen && model.ChatTitle == "Pets", "Pets opens as its own section.");
        Check(window.PetsView is { IsVisible: true }, "The arena shows inside the main window.");
        Check(model.ChatSubtitle == "" && model.PetLevelText.StartsWith("Level") && model.PetCoinsText.EndsWith("coins") && model.PetDeckText.StartsWith("Deck"), "The header shows level, coins and deck as chips.");
        CaptureElement(window, Path.Combine(artifacts, "pets-module.png"));

        // Other sections close it, and it closes them.
        model.RemindersOpen = true;
        Check(!model.PetsOpen && window.PetsView!.IsVisible == false, "Opening another module leaves Pets.");
        model.PetsOpen = true;
        Check(!model.RemindersOpen && !model.MediaOpen && !model.TransfersOpen, "Pets replaces the other module.");

        // A card battle runs inside the module, started from the sidebar button like a user would.
        ((Button)window.FindName("PetsNav")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var sidebarBattle = FindAll<Button>(window).First(b => b.Content as string == "Card battle" && b.IsVisible && b.Name == "");
        sidebarBattle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(500);
        Check(model.Arena.CurrentCard is { Finished: false }, "The sidebar button starts a card battle.");

        // Waiting in a battle (lobby hidden) must leave the app idle: hidden bars once retried forever and swamped the app.
        double busy = await BusyFractionAsync(TimeSpan.FromSeconds(4));
        Check(busy < .6, $"The battle screen stays light on the CPU ({busy:P0} of one core).");
        model.PetsOpen = false;
        model.Arena.OnChatSent();
        double hiddenBusy = await BusyFractionAsync(TimeSpan.FromSeconds(3));
        Check(hiddenBusy < .4, $"A hidden Pets module stays idle ({hiddenBusy:P0} of one core).");
        model.PetsOpen = true;
        await Task.Delay(300);

        // A view whose bars have never been measured (not on screen yet) must not spin when the pet changes.
        var unmeasured = new PetArenaView(model);
        model.Arena.Save();
        model.Arena.OnChatSent();
        double unmeasuredBusy = await BusyFractionAsync(TimeSpan.FromSeconds(3));
        unmeasured.Release();
        Check(unmeasuredBusy < .4, $"Unmeasured progress bars don't retry in a loop ({unmeasuredBusy:P0} of one core).");
        Check(((FrameworkElement)window.PetsView!.FindName("CardBar")).IsVisible, "Card battles play inside the module.");
        CaptureElement(window, Path.Combine(artifacts, "pets-module-battle.png"));
        model.Arena.LeaveCardBattle();
        model.Arena.DismissCardBattle();
        model.PetsOpen = false;
        Check(model.ChatOpen, "Chats come back.");
        window.Close();
    }

    private static async Task<double> BusyFractionAsync(TimeSpan span)
    {
        var me = System.Diagnostics.Process.GetCurrentProcess();
        var before = me.TotalProcessorTime;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await Task.Delay(span);
        me.Refresh();
        return (me.TotalProcessorTime - before).TotalSeconds / clock.Elapsed.TotalSeconds;
    }

    private static async Task WaitFor(Func<bool> condition, int ms = 8000)
    {
        var until = DateTime.UtcNow.AddMilliseconds(ms);
        while (!condition())
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("Timed out waiting.");
            await Task.Delay(20);
        }
    }
}
