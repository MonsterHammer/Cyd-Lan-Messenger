using System.Collections.Concurrent;
using System.Net;
using CydLan.Core;

/// <summary>Companion mini-game: rules, deterministic battles, and a full lockstep battle over real sockets.</summary>
internal static class PetGameTests
{
    private static void Check(bool condition, string description) { if (!condition) throw new Exception(description); }
    private static async Task Until(Func<bool> predicate, int ms = 8000) { using var deadline = new CancellationTokenSource(ms); while (!predicate()) await Task.Delay(10, deadline.Token); }

    public static async Task RunAsync()
    {
        Rules();
        Cards();
        Determinism();
        CardGame();
        HealingAndGrinding();
        await LanBattleAsync();
    }

    private static void Rules()
    {
        var now = new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc);
        var p = new PetProgress { FullnessAtUtc = now };
        PetGame.Normalize(p);
        Check(p.Level == 1 && p.Coins == PetGame.StartingCoins && PetGame.FoodCount(p, "berry") == 3, "New pets start at level 1 with coins and berries.");

        int need = PetGame.XpToNext(1);
        Check(PetGame.AddXp(p, need + 5) == 1 && p.Level == 2 && p.Xp == 5, "XP past the threshold levels up and carries over.");
        Check(PetGame.FreePoints(p) == 1, "Level 2 pays the first bonus point.");

        // Hunger drains with time and food refills it.
        Check(PetGame.CurrentFullness(p, now.AddHours(2)) == 70, "Fullness drops one point every 12 minutes.");
        Check(PetGame.Feed(p, "berry", now.AddHours(2), out _) == PetGame.FeedResult.Fed && PetGame.CurrentFullness(p, now.AddHours(2)) == 85 && PetGame.FoodCount(p, "berry") == 2,
            "Feeding uses one food and fills the pet.");
        Check(PetGame.Feed(p, "cake", now, out _) == PetGame.FeedResult.NoFood, "No food, no feeding.");
        p.Fullness = 100; p.FullnessAtUtc = now;
        Check(PetGame.Feed(p, "berry", now, out _) == PetGame.FeedResult.TooFull && PetGame.FoodCount(p, "berry") == 2, "A full pet refuses plain food without using it up.");

        // Shop, boosts and the star candy.
        int coins = p.Coins;
        Check(PetGame.Buy(p, "pepper") && p.Coins == coins - 35, "Buying spends coins.");
        Check(PetGame.Feed(p, "pepper", now, out _) == PetGame.FeedResult.Fed && p.Boost == "power", "Boost foods set a one-battle boost even when full.");
        p.Coins = 10;
        Check(!PetGame.Buy(p, "golden"), "Can't buy what you can't afford.");
        p.Food["candy"] = 1;
        int level = p.Level;
        Check(PetGame.Feed(p, "candy", now, out int gained) == PetGame.FeedResult.Fed && gained == 1 && p.Level == level + 1, "Star candy gives exactly one level.");

        // Daily bonus once per day, chat XP capped.
        var local = new DateTime(2026, 11, 27, 9, 0, 0);
        Check(PetGame.ClaimDaily(p, local) == 60 && PetGame.ClaimDaily(p, local.AddHours(5)) == 0 && PetGame.ClaimDaily(p, local.AddDays(1)) == 60, "Daily bonus is once per day.");
        int xpBefore = p.Xp + p.Level * 100000;
        for (int i = 0; i < 100; i++) PetGame.AddChatXp(p, local);
        Check(p.ChatXpToday == PetGame.ChatXpDailyCap, "Chat XP stops at the daily cap.");

        // Rewards: friends pay more than practice; hunger halves XP; record kept.
        var fed = new PetProgress { Fullness = 90, FullnessAtUtc = now };
        var hungry = new PetProgress { Fullness = 5, FullnessAtUtc = now };
        var friendWin = PetGame.Reward(fed, 1, 5, friend: true, now);
        var practiceWin = PetGame.Reward(new PetProgress { Fullness = 90, FullnessAtUtc = now }, 1, 5, friend: false, now);
        var hungryWin = PetGame.Reward(hungry, 1, 5, friend: true, now);
        Check(friendWin.Xp > practiceWin.Xp && friendWin.Coins > practiceWin.Coins, "Friend battles reward more than practice.");
        Check(hungryWin.Xp == friendWin.Xp / 2, "Hungry pets earn half XP.");
        Check(fed.Wins == 1 && PetGame.CurrentFullness(fed, now) == 90 - PetGame.BattleHunger, "Battles are recorded and make the pet hungrier.");

        // Normalize repairs hand-edited saves.
        var bad = new PetProgress { Level = 5000, Xp = -4, BasePower = 30, Element = "lava", Power = 500, Boost = "god", Food = new() { ["berry"] = 2, ["rock"] = 9 } };
        PetGame.Normalize(bad);
        Check(bad.Level == PetGame.MaxLevel && bad.Xp == 0 && bad.Element == "blaze" && bad.Power == 0 && bad.BasePower == PetGame.EvenStat && bad.Boost == "" && !bad.Food.ContainsKey("rock"),
            "Invalid saved values are clamped.");

    }

    private static void Cards()
    {
        var card = new PetGame.FighterCard { Name = new string('x', 200) + "\u0007", PetCode = "not a pet", Level = 3, Element = "VOLT", Power = 50, Boost = "nuke" };
        var clean = PetGame.Sanitize(card);
        Check(clean.Name.Length == 40 && !clean.Name.Any(char.IsControl), "Names are trimmed and stripped of control characters.");
        Check(clean.PetCode == "" && clean.Element == "volt" && clean.Power == 0 && clean.Boost == "", "Unknown codes, boosts and over-budget points are dropped.");
        var round = PetGame.DecodeCard(PetGame.EncodeCard(new PetGame.FighterCard { Name = "Jamie", Level = 7, Element = "frost", Power = 1, Speed = 2 }));
        Check(round is { Name: "Jamie", Level: 7, Element: "frost", Power: 1, Speed: 2 }, "Cards survive the wire round trip.");
        Check(PetGame.DecodeCard("{oops") is null && PetGame.DecodeCard(new string('a', PetGame.MaxCardChars + 1)) is null, "Broken or oversized cards are rejected.");
        var boosted = PetGame.StatsFor(new PetGame.FighterCard { Level = 5, Boost = "power" });
        var plain = PetGame.StatsFor(new PetGame.FighterCard { Level = 5 });
        var starving = PetGame.StatsFor(new PetGame.FighterCard { Level = 5, Hungry = true });
        Check(boosted.Attack > plain.Attack && starving.Attack < plain.Attack, "Boosts help and hunger hurts.");
    }

    private static void Determinism()
    {
        var rnd = new Random(7);
        for (int game = 0; game < 300; game++)
        {
            var a = PetGame.WildCard(rnd.Next(1, 30), rnd, "A", "");
            var b = PetGame.WildCard(rnd.Next(1, 30), rnd, "B", "");
            ulong seed = (ulong)rnd.NextInt64();
            var one = new PetBattle(a, b, seed);
            var two = new PetBattle(PetGame.DecodeCard(PetGame.EncodeCard(a))!, PetGame.DecodeCard(PetGame.EncodeCard(b))!, seed);
            var picks = new Random(game);
            while (!one.Over)
            {
                Check(one.Hash() == two.Hash(), "Both peers hold the same state before every turn.");
                string[] all = ["strike", "special", "guard", "heal", "ultimate", "cheat"];
                string m0 = all[picks.Next(all.Length)], m1 = all[picks.Next(all.Length)];
                var e1 = one.Resolve(m0, m1);
                var e2 = two.Resolve(m0, m1);
                Check(e1.SequenceEqual(e2), "Both peers see the same events.");
                Check(one.Turn <= PetGame.MaxTurns, "Battles always end.");
                foreach (var f in one.Fighters) Check(f.Hp >= 0 && f.Hp <= f.Stats.MaxHp && f.Charge is >= 0 and <= PetGame.MaxCharge, "HP and charge stay in range.");
            }
            Check(two.Over && one.Winner == two.Winner && one.Hash() == two.Hash(), "Both peers agree on the winner.");
            Check(one.Winner == -1 || one.Fighters[1 - one.Winner].Hp == 0 || one.Turn == PetGame.MaxTurns, "The loser is out of HP unless time ran out.");
        }
        // Balance: equal pets trade blows for a while; nobody is one-shot.
        var ai = new Random(11);
        int totalTurns = 0, games = 0, biggestHitPct = 0;
        foreach (int level in new[] { 1, 6, 15, 30 })
            for (int i = 0; i < 60; i++)
            {
                var x = PetGame.WildCard(level, ai, "X", ""); var y = PetGame.WildCard(level, ai, "Y", "");
                x.Level = y.Level = level;
                var fight = new PetBattle(PetGame.Sanitize(x), PetGame.Sanitize(y), (ulong)ai.NextInt64());
                while (!fight.Over)
                    foreach (var ev in fight.Resolve(fight.ChooseAi(0, ai), fight.ChooseAi(1, ai)))
                        if (ev.Kind == "hit") biggestHitPct = Math.Max(biggestHitPct, ev.Amount * 100 / fight.Fighters[1 - ev.Actor].Stats.MaxHp);
                totalTurns += fight.Turn; games++;
            }
        double average = totalTurns / (double)games;
        Console.WriteLine($"      balance: {average:0.0} turns on average, biggest hit {biggestHitPct}% of max HP");
        Check(average is >= 5 and <= 18, $"Equal battles last a handful of turns ({average:0.0}).");
        Check(biggestHitPct < 75, "No single hit takes most of a pet's HP.");

        // Moves that aren't ready fall back to a strike.
        var fresh = new PetBattle(new PetGame.FighterCard { Level = 1 }, new PetGame.FighterCard { Level = 1 }, 1);
        Check(fresh.Sanitize(0, "heal") == "strike" && fresh.Sanitize(0, "ultimate") == "strike" && fresh.Sanitize(0, "special") == "special", "Locked moves are refused.");
    }

    private static void CardGame()
    {
        // The catalog has unique IDs and icons, with all four rarities in each element.
        Check(PetCards.Cards.Select(c => c.Id).Distinct().Count() == PetCards.Cards.Count, "Card ids are unique.");
        Check(PetCards.Cards.Count == 350 && PetCards.Cards.Count(c => c.Element.Length == 0) == 35,
            "Catalog has 350 cards, including 35 neutral cards.");
        Check(PetCards.Cards.All(c => c.ArtCell.Index is >= 0 and < 48 && c.ArtCell.Sheet.Length > 0), "Every card has an icon.");
        Check(PetCards.Cards.Select(c => c.Art).Distinct().Count() == PetCards.Cards.Count, "No two cards share an icon.");
        foreach (var e in PetGame.Wheel)
        {
            var mine = PetCards.Cards.Where(c => c.Element == e).ToList();
            Check(mine.Count == 45 && PetCards.CardRarities.All(r => mine.Any(c => c.Rarity == r)), $"{e} has 45 cards across every rarity.");
            Check(mine.Any(c => c.Parry > 0) && mine.Any(c => c.Interrupt) && mine.Any(c => c.Stun || c.Feint || c.Punish > 0), $"{e} has parry, interrupt and counter-attack cards.");
        }
        Check(PetCards.CardOf("hoodup").Id == "strike" && PetCards.CardOf("thornhide").Text == "Block 10 · Thorns 8", "Unknown ids fall back; text is built from numbers.");

        // The element wheel: every element beats two, loses to two, and is even with two.
        foreach (var e in PetGame.Wheel)
        {
            Check(PetGame.BeatenBy(e).Count() == 2 && PetGame.WeakTo(e).Count() == 2 && !PetGame.Beats(e, e), $"{e} has two counters and two prey.");
            foreach (var prey in PetGame.BeatenBy(e)) Check(!PetGame.Beats(prey, e), "No element beats its own counter.");
            foreach (var counter in PetGame.WeakTo(e)) Check(PetGame.WeakTo(counter).Any(), "Every counter has its own counter.");
        }
        Check(PetGame.TypePercent("tide", "blaze") == PetGame.AdvantagePercent && PetGame.TypePercent("blaze", "tide") == PetGame.DisadvantagePercent
            && PetGame.TypePercent("tide", "light") == 100, "The wheel sets the damage multiplier.");

        // Account level: up to 999, bonus points stop at 15.
        Check(PetGame.PointBudget(1) == 0 && PetGame.PointBudget(2) == 1 && PetGame.PointBudget(PetGame.MaxLevel) == PetGame.MaxBonusPoints
            && PetGame.BonusLevels.Count == PetGame.MaxBonusPoints, "Levels pay at most 15 bonus points, the last at level 999.");
        var lvl = new PetProgress { Level = PetGame.MaxLevel - 1 };
        PetGame.AddXp(lvl, 1_000_000);
        Check(lvl.Level == PetGame.MaxLevel && PetGame.FreePoints(lvl) == PetGame.MaxBonusPoints, "Level 999 is the cap.");

        // Base stats start even; re-rolling costs coins, keeps the total and leaves bonus points alone.
        var rnd = new Random(5);
        var p = new PetProgress { Level = 10, Power = 2, Coins = PetGame.RerollPrice * 40 };
        PetGame.Normalize(p);
        Check(p.BasePower == PetGame.EvenStat && PetGame.ValidBase(p.BasePower, p.BaseGuard, p.BaseSpeed, p.BaseVitality), "Every pet starts with even stats.");
        var spreads = new HashSet<(int, int, int, int)>();
        var elements = new HashSet<string>();
        for (int i = 0; i < 40; i++)
        {
            Check(PetGame.Reroll(p, rnd) && PetGame.ValidBase(p.BasePower, p.BaseGuard, p.BaseSpeed, p.BaseVitality) && p.Power == 2 && PetGame.Wheel.Contains(p.Element),
                "Re-rolls stay valid and keep bonus points.");
            spreads.Add((p.BasePower, p.BaseGuard, p.BaseSpeed, p.BaseVitality));
            elements.Add(p.Element);
        }
        Check(spreads.Count > 20 && elements.Count == PetGame.Wheel.Count && p.Coins == 0 && !PetGame.Reroll(p, rnd),
            "Re-rolls vary the element and stats, cost coins, and stop when broke.");
        var installs = Enumerable.Range(0, 60).Select(i => { var n = new PetProgress(); PetCards.EnsureStarted(n, new Random(i)); return n.Element; }).Distinct().Count();
        Check(installs >= 5, "New installs start with a random element.");
        var looks = new PetProgress { Level = 10, BasePower = 9, BaseGuard = 1, BaseSpeed = 5, BaseVitality = 5, Power = 3 };
        var lo = PetCards.LoadoutFor(looks, "A", ["", "", ""]);
        Check(lo.Units.Count == PetCards.SquadSize && lo.Units[0].Power == 12 && lo.Units[0].Guard == 1 && lo.Units[0].MaxHp == PetCards.MaxHpFor(5), "Stats are base plus bonus; level adds nothing.");
        Check(PetCards.LoadoutFor(new PetProgress { Level = 900 }, "A", ["", "", ""]).Units[0].Power == PetCards.LoadoutFor(new PetProgress { Level = 1 }, "A", ["", "", ""]).Units[0].Power,
            "A high level alone doesn't make a pet stronger.");

        // Starter cards: random per install, fixed per seed, always a legal 18-card squad deck (3 pets × 6 cards).
        var s1 = PetCards.Starter(11); var s2 = PetCards.Starter(11); var s3 = PetCards.Starter(12);
        Check(s1.SequenceEqual(s2) && !s1.SequenceEqual(s3), "The starter set is random per install and stable for one.");
        for (long seed = 1; seed < 60; seed++)
        {
            var st = PetCards.Starter(seed);
            Check(st.Count == PetCards.DeckSize && st.GroupBy(c => c).All(g => g.Count() <= PetCards.CopyLimit(PetCards.CardOf(g.Key)))
                && st.Count(c => PetCards.CardOf(c).Damage > 0) >= 9, "Starters are legal decks with enough attacks.");
        }
        var fresh = new PetProgress();
        PetCards.EnsureStarted(fresh, rnd);
        Check(fresh.Seed != 0 && fresh.Squad.Count == PetCards.SquadSize && fresh.Squad.All(m => m.Deck.Count == PetCards.PetDeckSize)
            && PetCards.DeckReady(fresh) && fresh.Cards.Values.Sum() == PetCards.DeckSize,
            "A new install owns its starter cards and fills all 3 pets' 6-card decks.");

        // Per-pet deck building respects ownership and copy limits across all 3 pets.
        string any = fresh.Squad[0].Deck[0];
        Check(!PetCards.AddToPetDeck(fresh, 0, any), "A full pet deck takes no more cards.");
        Check(PetCards.RemoveFromPetDeck(fresh, 0, any) && !PetCards.DeckReady(fresh) && PetCards.AddToPetDeck(fresh, 0, any) && PetCards.DeckReady(fresh), "Cards come out and go back in.");
        PetCards.RemoveFromPetDeck(fresh, 0, any);
        Check(!PetCards.AddToPetDeck(fresh, 0, "hellfire"), "Unowned cards can't go in the deck.");
        PetCards.AddCard(fresh, "hellfire"); PetCards.AddCard(fresh, "hellfire");
        Check(PetCards.AddToPetDeck(fresh, 0, "hellfire") && PetCards.InPetDeck(fresh, 0, "hellfire") == 1, "Owned cards go in.");
        PetCards.RemoveFromPetDeck(fresh, 0, fresh.Squad[0].Deck.First(c => c != "hellfire"));
        Check(!PetCards.AddToPetDeck(fresh, 0, "hellfire"), "Legendaries are one per pet deck.");
        fresh.Squad[0].Deck.Add("tsunami"); fresh.Squad[0].Deck.Add("tsunami");
        PetCards.Normalize(fresh);
        Check(!fresh.Squad[0].Deck.Contains("tsunami"), "A hand-edited deck loses cards it doesn't own.");

        // Some cards never drop for an install; the shop never offers them; the shop is fixed for the day.
        var shopper = new PetProgress { Seed = 77, Coins = 100_000, Level = 50 };
        PetCards.EnsureStarted(shopper, rnd);
        int never = PetCards.Cards.Count(c => PetCards.NeverDrops(shopper, c.Id));
        int rarePlus = PetCards.Cards.Count(c => c.Rarity != PetCards.Common);
        Check(never > rarePlus / 10 && never < rarePlus * 3 / 10 && PetCards.Cards.Where(c => c.Rarity == PetCards.Common).All(c => !PetCards.NeverDrops(shopper, c.Id)),
            $"About a fifth of rare-and-up cards are never obtainable for an install ({never} of {rarePlus}); commons always are.");
        Check(PetCards.Cards.Count(c => PetCards.NeverDrops(new PetProgress { Seed = 78 }, c.Id)) > 0
            && PetCards.Cards.Any(c => PetCards.NeverDrops(shopper, c.Id) != PetCards.NeverDrops(new PetProgress { Seed = 78 }, c.Id)), "Installs miss different cards.");
        for (int d = 1; d <= 60; d++)
        {
            string day = $"2026-12-{d % 28 + 1:00}";
            var offers = PetCards.Shop(shopper, day);
            Check(offers.Count == PetCards.ShopSlots && offers.Select(o => o.Card.Id).Distinct().Count() == offers.Count, "Six different offers a day.");
            Check(offers.All(o => !PetCards.NeverDrops(shopper, o.Card.Id)), "The shop never sells a card this install can't get.");
            Check(PetCards.Shop(shopper, day).Select(o => o.Card.Id).SequenceEqual(offers.Select(o => o.Card.Id)), "The shop is the same all day.");
        }
        var today = PetCards.Shop(shopper, "2026-12-01");
        int before = shopper.Coins, owned = PetCards.Owned(shopper, today[0].Card.Id);
        Check(PetCards.BuyFromShop(shopper, "2026-12-01", 0) && shopper.Coins == before - today[0].Price && PetCards.Owned(shopper, today[0].Card.Id) == owned + 1,
            "Buying spends coins and adds the card.");
        Check(!PetCards.BuyFromShop(shopper, "2026-12-01", 0) && PetCards.Shop(shopper, "2026-12-01")[0].Bought, "Each offer sells once a day.");
        Check(!PetCards.BuyFromShop(new PetProgress { Seed = 77, Coins = 0 }, "2026-12-01", 1), "No coins, no card.");
        for (int i = 0; i < 300; i++)
            if (PetCards.RollDrop(shopper, rnd, 30, true, true) is { } drop) Check(!PetCards.NeverDrops(shopper, drop.Id), "Drops never give a card this install can't get.");

        // The world: stages are random per install, fixed per seed, three 3v3 squad fights with a boss last.
        var w1 = PetWorld.StageOf(5, 3); var w2 = PetWorld.StageOf(5, 3);
        Check(w1.Name == w2.Name && w1.Fights[0].Units.Count == PetCards.SquadSize
            && w1.Fights[0].Units[0].Deck.SequenceEqual(w2.Fights[0].Units[0].Deck),
            "A stage is the same every time it is retried.");
        Check(Enumerable.Range(1, 30).Select(n => PetWorld.StageOf(5, n).Name).Distinct().Count() > 10, "Stages vary.");
        foreach (int n in new[] { 1, 2, 10, 50, 400, PetWorld.MaxStage })
        {
            var st = PetWorld.StageOf(9, n);
            Check(st.Fights.Count == PetWorld.FightsPerStage && st.Fights[^1].Boss && st.Fights.Count(f => f.Boss) == 1, "Three fights, the last one a boss.");
            foreach (var f in st.Fights)
            {
                Check(f.Units.Count == PetCards.SquadSize, "Each world fight fields 3 enemy pets.");
                foreach (var u in f.Units)
                {
                    int total = u.Power + u.Guard + u.Speed + u.Vitality;
                    Check(total <= PetGame.BaseTotal + PetGame.MaxBonusPoints && u.Deck.Count == PetCards.PetDeckSize
                        && u.Deck.All(c => PetCards.RarityRank(PetCards.CardOf(c).Rarity) <= PetWorld.RarityCap(n, f.Boss)), $"Stage {n} enemy units follow the player caps.");
                }
            }
        }
        var walker = new PetProgress();
        Check(!PetWorld.Advance(walker, false) && walker.StageFight == 0, "A loss stays on the same fight.");
        Check(!PetWorld.Advance(walker, true) && !PetWorld.Advance(walker, true) && walker.StageFight == 2, "Wins move through the stage.");
        Check(PetWorld.Advance(walker, true) && walker.Stage == 2 && walker.StageFight == 0, "Beating the boss opens the next stage.");
        var loser = new PetProgress { FullnessAtUtc = DateTime.UtcNow, Fullness = 90 };
        var lossReward = PetGame.Reward(loser, -1, 4, friend: true, DateTime.UtcNow);
        Check(lossReward.Xp > 0 && lossReward.Coins > 0, "Losing in the world still pays XP and coins.");
        var bossWin = PetGame.Reward(new PetProgress { Fullness = 90, FullnessAtUtc = DateTime.UtcNow }, 1, 4, friend: true, DateTime.UtcNow, boss: true);
        var plainWin = PetGame.Reward(new PetProgress { Fullness = 90, FullnessAtUtc = DateTime.UtcNow }, 1, 4, friend: true, DateTime.UtcNow);
        Check(bossWin.Coins == plainWin.Coins * 2, "Bosses pay double.");

        // 3v3 Deterministic rounds; valid picks only; battles end; balance.
        int totalRounds = 0, games = 0;
        for (int game = 0; game < 200; game++)
        {
            int n = 1 + game % 40;
            var stA = PetWorld.StageOf(game, n); var stB = PetWorld.StageOf(game + 1000, n);
            var a = PetWorld.LoadoutOf(stA, stA.Fights[game % 3], "A", ["", "", ""]);
            var b = PetWorld.LoadoutOf(stB, stB.Fights[(game + 1) % 3], "B", ["", "", ""]);
            ulong seed = (ulong)rnd.NextInt64();
            var one = new CardBattle(a, b, seed); var two = new CardBattle(a, b, seed);
            var ai = new Random(game);
            while (!one.Over)
            {
                Check(one.Hash() == two.Hash(), "3v3 card battles stay identical for the same choices.");
                var p0 = one.ChooseAi(0, ai); var p1 = one.ChooseAi(1, ai);
                int cost = p0.Sum(i => PetCards.CardOf(one.Sides[0].Hand[i].CardId).Cost);
                Check(cost <= one.Sides[0].Energy, "The AI never overspends.");
                var e1 = one.PlayRound(p0, p1); var e2 = two.PlayRound(p0, p1);
                Check(e1.SequenceEqual(e2), "Both copies see the same events.");
                foreach (var side in one.Sides)
                {
                    Check(side.Energy is >= 0 and <= PetCards.MaxEnergy && side.Hand.Count <= PetCards.MaxHand, "Team values stay in range.");
                    foreach (var u in side.Units) Check(u.Hp >= 0 && u.Hp <= u.Loadout.MaxHp, "Unit HP stays in range.");
                }
                Check(one.Round <= PetCards.MaxRounds, "Card battles end.");
            }
            totalRounds += one.Round; games++;
        }
        double avg = totalRounds / (double)games;
        Console.WriteLine($"      3v3 card balance: {avg:0.0} rounds on average");
        Check(avg is >= 4 and <= 20, $"3v3 card battles last a sensible number of rounds ({avg:0.0}).");

        // Helpers for 3v3 unit tests.
        PetCards.Loadout TeamOf(string name, string element, int pwr = 0, int grd = 0, int spd = 0, int vit = 5, IReadOnlyList<string>? deck = null)
        {
            var d = deck ?? PetCards.Starter(3).Take(PetCards.PetDeckSize).ToList();
            var units = Enumerable.Range(0, PetCards.SquadSize)
                .Select(i => new PetCards.UnitLoadout($"{name}{i + 1}", "", element, PetCards.MaxHpFor(vit), pwr, grd, spd, d, vit)).ToList();
            return new(name, 1, units);
        }

        // Counters matter more than levels: a countered element squad loses most fights against equal stats.
        int counterWins = 0;
        for (int game = 0; game < 200; game++)
        {
            var deckOf = (string e) => PetCards.Cards.Where(c => c.Element == e && c.Rarity is PetCards.Common or PetCards.Rare).SelectMany(c => new[] { c.Id, c.Id }).Take(PetCards.PetDeckSize).ToList();
            var tide = TeamOf("T", "tide", 5, 5, 5, 5, deckOf("tide"));
            var blaze = TeamOf("B", "blaze", 5, 5, 5, 5, deckOf("blaze")) with { Level = 999 };
            var fight = new CardBattle(tide, blaze, (ulong)rnd.NextInt64());
            var ai = new Random(game);
            while (!fight.Over) fight.PlayRound(fight.ChooseAi(0, ai), fight.ChooseAi(1, ai));
            if (fight.Winner == 0) counterWins++;
        }
        Console.WriteLine($"      3v3 counter wins: {counterWins}/200");
        Check(counterWins > 110, $"The counter element squad wins most even fights ({counterWins}/200).");

        // Cheating picks are ignored: cards not in hand, duplicates, more than the energy allows.
        var t = new CardBattle(TeamOf("X", "blaze"), TeamOf("Y", "leaf"), 9);
        var picks = t.Validate(0, [0, 0, 1, 2, 3, 4, 99, -1]);
        Check(picks.Distinct().Count() == picks.Count && picks.Sum(i => PetCards.CardOf(t.Sides[0].Hand[i].CardId).Cost) <= PetCards.StartEnergy, "Invalid picks are dropped.");

        CardBattle Duel(string[] mine, string[] theirs, int mySpeed = 5, int theirSpeed = 5, int myPower = 0, int myGuard = 0, int myVit = 0, string myElement = "leaf", string theirElement = "leaf")
        {
            var b = new CardBattle(TeamOf("A", myElement, myPower, myGuard, mySpeed, myVit), TeamOf("B", theirElement, 0, 0, theirSpeed, 0), 21);
            b.Sides[0].Hand.Clear(); b.Sides[0].Hand.AddRange(mine.Select(id => new CardBattle.HandCard(0, id)));
            b.Sides[1].Hand.Clear(); b.Sides[1].Hand.AddRange(theirs.Select(id => new CardBattle.HandCard(0, id)));
            b.Sides[0].Energy = b.Sides[1].Energy = PetCards.MaxEnergy;
            return b;
        }

        // Strict 1->4 positioning (NO auto-aligning!): order of Rage vs Attack strictly follows player order!
        var rageFirst = Duel(["ragepill", "mauler"], [], mySpeed: 9, theirSpeed: 1);
        var evRageFirst = rageFirst.PlayRound([0, 1], []);
        int dmgRageFirst = rageFirst.Sides[1].Units[0].Loadout.MaxHp - rageFirst.Sides[1].Units[0].Hp;
        var strikeFirst = Duel(["mauler", "ragepill"], [], mySpeed: 9, theirSpeed: 1);
        var evStrikeFirst = strikeFirst.PlayRound([0, 1], []);
        int dmgStrikeFirst = strikeFirst.Sides[1].Units[0].Loadout.MaxHp - strikeFirst.Sides[1].Units[0].Hp;
        Check(dmgRageFirst > dmgStrikeFirst && evStrikeFirst.First(e => e.Kind == "play").Card == "mauler" && evRageFirst.First(e => e.Kind == "play").Card == "ragepill",
            "Cards execute strictly in user order with no auto-aligning (Rage before attack boosts it; after does not).");

        // Committed defenses are ready before the fastest card acts.
        var thorny = Duel(["barkskin"], ["strike", "shadow"], mySpeed: 1, theirSpeed: 9, myElement: "leaf", theirElement: "shadow");
        int hp1 = thorny.Sides[1].Units[0].Hp;
        var ev = thorny.PlayRound([0], [0, 1]);
        Check(ev.Any(e => e.Kind == "blocked" && e.Actor == 0) && ev.Count(e => e.Kind == "thornhit" && e.Actor == 1) == 2 && thorny.Sides[1].Units[0].Hp == hp1 - 4, "Block absorbs and thorns hit back each time.");
        Check(ev.Any(e => e.Kind == "hit" && e.Card == "shadow" && e.Amount > 0), "Pierce goes through block.");

        var bulwark = Duel(["bulwark"], ["strike"], mySpeed: 1, theirSpeed: 9);
        bulwark.Sides[0].Units[0].Weak = 2;
        ev = bulwark.PlayRound([0], [0]);
        int bulwarkPlay = ev.FindIndex(e => e is { Kind: "play", Card: "bulwark" });
        int reflected = ev.FindIndex(e => e is { Kind: "thornhit", Actor: 1, Amount: 4 });
        Check(ev[0] is { Kind: "block", Card: "bulwark", Amount: 12 }
            && ev[1] is { Kind: "thorns", Card: "bulwark", Amount: 4 }
            && ev.Single(e => e is { Kind: "hit", Card: "strike" }).Amount == 0
            && reflected >= 0 && reflected < bulwarkPlay
            && ev.FindIndex(e => e is { Kind: "cleanse", Card: "bulwark" }) > bulwarkPlay,
            "Slow Bulwark blocks and reflects the first hit before the card plays and cleanses on its turn.");

        var unpaidDefense = Duel(["bulwark"], ["strike"], mySpeed: 1, theirSpeed: 9);
        unpaidDefense.Sides[0].Energy = 1;
        Check(unpaidDefense.PlayRound([0], [0]).All(e => e.Actor != 0 || e.Kind is not ("block" or "thorns")),
            "A defense card must be committed within the team's available energy.");

        var hybridDefense = Duel(["vanguard"], ["strike"], mySpeed: 1, theirSpeed: 9);
        ev = hybridDefense.PlayRound([0], [0]);
        Check(ev[0] is { Kind: "block", Card: "vanguard", Amount: 10 }
            && ev.Count(e => e is { Kind: "block", Card: "vanguard" }) == 1
            && ev.Any(e => e is { Kind: "hit", Card: "strike", Amount: 0 })
            && ev.Any(e => e is { Kind: "hit", Card: "vanguard", Amount: > 0 }),
            "An attack card's Block is granted once at round start and its attack still resolves on its turn.");

        // Axie-style targeting: Backdoor, Fastest, Lowest HP, All enemies, Lowest HP ally, and All allies.
        var backdoor = Duel(["sneak"], [], mySpeed: 9, theirSpeed: 1);
        backdoor.PlayRound([0], []);
        Check(backdoor.Sides[1].Units[2].Hp < backdoor.Sides[1].Units[2].Loadout.MaxHp
            && backdoor.Sides[1].Units[0].Hp == backdoor.Sides[1].Units[0].Loadout.MaxHp,
            "Back-targeting cards bypass Front and strike Back.");

        var fastTeam = new PetCards.Loadout("F", 1,
        [
            new("SlowFront", "", "leaf", 80, 5, 5, 3, Enumerable.Repeat("strike", PetCards.PetDeckSize).ToList(), 5),
            new("FastMid", "", "leaf", 80, 5, 5, 12, Enumerable.Repeat("strike", PetCards.PetDeckSize).ToList(), 5),
            new("MidBack", "", "leaf", 80, 5, 5, 5, Enumerable.Repeat("strike", PetCards.PetDeckSize).ToList(), 5)
        ]);
        var sniper = new CardBattle(TeamOf("A", "volt", 5, 5, 15, 5), fastTeam, 33);
        sniper.Sides[0].Hand.Clear(); sniper.Sides[0].Hand.Add(new CardBattle.HandCard(0, "railgun"));
        sniper.Sides[1].Hand.Clear(); sniper.Sides[0].Energy = PetCards.MaxEnergy;
        sniper.PlayRound([0], []);
        Check(sniper.Sides[1].Units[1].Hp < sniper.Sides[1].Units[1].Loadout.MaxHp
            && sniper.Sides[1].Units[0].Hp == sniper.Sides[1].Units[0].Loadout.MaxHp,
            "Fastest-targeting cards snipe the fastest living enemy.");

        var lowExec = Duel(["searingfist"], [], mySpeed: 9, theirSpeed: 1);
        lowExec.Sides[1].Units[2].Hp = 20;
        lowExec.PlayRound([0], []);
        Check(lowExec.Sides[1].Units[2].Hp < 20 && lowExec.Sides[1].Units[0].Hp == lowExec.Sides[1].Units[0].Loadout.MaxHp,
            "Lowest-HP targeting cards target the most injured enemy.");

        var aoe = Duel(["meteor"], [], mySpeed: 9, theirSpeed: 1);
        aoe.PlayRound([0], []);
        Check(aoe.Sides[1].Units.All(u => u.Hp < u.Loadout.MaxHp), "All-enemies cards damage every living enemy.");

        var allyHeal = Duel([], ["strike"], mySpeed: 1, theirSpeed: 9);
        allyHeal.Sides[0].Units[0].Hp = 20;
        allyHeal.Sides[0].Hand.Add(new CardBattle.HandCard(2, "deeproots"));
        ev = allyHeal.PlayRound([0], [0]);
        Check(allyHeal.Sides[0].Units[0].Regens.Count > 0 && ev[0] is { Kind: "block", Actor: 0, Unit: 0, Amount: 4 }
            && ev.Any(e => e is { Kind: "blocked", Actor: 0, Unit: 0, Amount: 4 }),
            "Lowest-HP ally cards let a backline pet shield and sustain an injured frontline tank.");

        var squadShield = Duel(["sanctuary"], ["meteor"], mySpeed: 1, theirSpeed: 9);
        ev = squadShield.PlayRound([0], [0]);
        Check(ev.Take(PetCards.SquadSize).All(e => e is { Kind: "block", Actor: 0, Amount: 7 })
            && ev.Count(e => e is { Kind: "blocked", Actor: 0, Amount: 7 }) == PetCards.SquadSize,
            "All-allies shields protect the whole team against the opening attack.");

        // Counters in strict speed order: faster Parry blocks slower attack; Feint bypasses Parry; faster Interrupt cancels slower supports; faster Stun stops slower pet.
        var parry = Duel(["parry"], ["strike"], mySpeed: 9, theirSpeed: 1);
        int pa = parry.Sides[0].Units[0].Hp;
        ev = parry.PlayRound([0], [0]);
        Check(ev.Any(e => e.Kind == "parried" && e.Actor == 1) && parry.Sides[0].Units[0].Hp == pa && ev.Any(e => e.Kind == "hit" && e.Actor == 1 && e.Card == "parry"),
            "A parry armed before an attack cancels it and hits back.");
        var feint = Duel(["parry"], ["feint"], mySpeed: 9, theirSpeed: 1);
        ev = feint.PlayRound([0], [0]);
        Check(!ev.Any(e => e.Kind == "parried") && ev.Any(e => e.Kind == "hit" && e.Actor == 0 && e.Card == "feint"), "A feint can't be parried.");
        var interrupt = Duel(["guard", "parry", "leafshield"], ["disrupt", "strike"], mySpeed: 1, theirSpeed: 9);
        ev = interrupt.PlayRound([0, 1, 2], [0, 1]);
        Check(ev.Count(e => e is { Kind: "interrupted", Actor: 0 }) == 3
            && ev.Any(e => e is { Kind: "blocked", Actor: 0, Card: "strike", Amount: > 0 })
            && ev.All(e => e.Kind is not ("parried" or "poisoned")),
            "Interrupt cancels active support and disarms traps while committed Block absorbs the hit.");
        var both = Duel(["disrupt"], ["disrupt"], mySpeed: 9, theirSpeed: 1);
        ev = both.PlayRound([0], [0]);
        Check(!ev.Any(e => e.Kind == "interrupted"), "Interrupts never cancel each other.");
        var punish = Duel(["guard"], ["shieldbash"], mySpeed: 1, theirSpeed: 9);
        ev = punish.PlayRound([0], [0]);
        var plain = Duel([], ["shieldbash"], mySpeed: 9, theirSpeed: 1);
        var ev2 = plain.PlayRound([], [0]);
        Check(ev.Any(e => e.Kind == "punish" && e.Actor == 0) && !ev2.Any(e => e.Kind == "punish"), "Punish only adds damage against active block.");
        var stun = Duel(["shieldbash"], ["strike", "jab"], mySpeed: 9, theirSpeed: 1);
        int sb = stun.Sides[0].Units[0].Hp;
        ev = stun.PlayRound([0], [0, 1]);
        Check(ev.Any(e => e.Kind == "stun" && e.Actor == 1) && ev.Count(e => e.Kind == "fizzle" && e.Actor == 1) == 2 && stun.Sides[0].Units[0].Hp == sb,
            "A faster stun stops the target's remaining cards this round.");
        var slow = Duel(["shieldbash"], ["strike"], mySpeed: 1, theirSpeed: 9);
        ev = slow.PlayRound([0], [0]);
        Check(!ev.Any(e => e.Kind == "fizzle"), "A slower stun is too late.");

        // Fainting front pet purges its cards and shifts targeting to pet 1 (Mid).
        var ko = Duel(["hellfire", "strike"], [], mySpeed: 9, theirSpeed: 1, myPower: 10);
        ko.Sides[1].Units[0].Hp = 5;
        ko.Sides[1].Hand.Add(new CardBattle.HandCard(0, "strike"));
        ko.Sides[1].Hand.Add(new CardBattle.HandCard(1, "strike"));
        ev = ko.PlayRound([0, 1], []);
        Check(!ko.Sides[1].Units[0].Alive && ko.Sides[1].FrontAlive == ko.Sides[1].Units[1]
            && ko.Sides[1].Units[1].Hp < ko.Sides[1].Units[1].Loadout.MaxHp
            && ko.Sides[1].Hand.All(h => h.Unit != 0),
            "KOing the front pet purges its cards and retargets attacks to Mid.");

        // Poison needs a damaging hit on the afflicted pet and loses a round of duration either way.
        var pois = Duel(["toxicspores"], [], mySpeed: 9, theirSpeed: 1);
        int ph = pois.Sides[1].Units[0].Hp;
        ev = pois.PlayRound([0], []);
        Check(ev.Count(e => e is { Kind: "poison", Amount: 0 }) == PetCards.SquadSize
            && pois.Sides[1].Units[0].Hp == ph && pois.Sides[1].Units[0].Poison == 1,
            "Poison applied by itself deals no damage and still loses a round of duration.");
        pois.Sides[0].Hand.Clear();
        pois.Sides[0].Hand.Add(new CardBattle.HandCard(0, "strike"));
        ev = pois.PlayRound([0], []);
        Check(ev.Single(e => e is { Actor: 1, Unit: 0, Kind: "poison" }).Amount == 1 && pois.Sides[1].Units[0].Poison == 0,
            "An attack on the following round triggers still-active Poison.");

        var attackFirst = Duel(["strike", "toxicspores"], [], mySpeed: 9, theirSpeed: 1);
        Check(attackFirst.PlayRound([0, 1], []).All(e => e.Kind != "poison" || e.Amount == 0),
            "Hitting a pet before poisoning it does not trigger Poison.");
        var poisonFirst = Duel(["toxicspores", "strike", "jab"], [], mySpeed: 9, theirSpeed: 1);
        ev = poisonFirst.PlayRound([0, 1, 2], []);
        Check(ev.Where(e => e.Kind == "poison" && e.Amount > 0).Single() is { Actor: 1, Unit: 0, Amount: 1 },
            "Two follow-up hits trigger one Poison tick on their target, even after an area application.");
        var venomAttack = Duel(["thornprick"], [], mySpeed: 9, theirSpeed: 1);
        Check(venomAttack.PlayRound([0], []).Single(e => e.Kind == "poison").Amount == 0,
            "A hit that applies Poison cannot also trigger its own application.");

        var shielded = Duel(["toxicspores", "shadow"], ["guard"], mySpeed: 9, theirSpeed: 1);
        ev = shielded.PlayRound([0, 1], [0]);
        var guardedUnit = shielded.Sides[1].Units[0];
        Check(ev.Any(e => e is { Actor: 1, Unit: 0, Kind: "blocked", Card: "toxicspores", Amount: 1 })
            && guardedUnit.Hp == guardedUnit.Loadout.MaxHp - ev.Single(e => e.Kind == "hit").Amount && guardedUnit.Poison == 1,
            "Remaining Block absorbs Poison damage and the Poison still wears off.");
        var blockedHit = Duel(["toxicspores", "strike"], ["ironwall"], mySpeed: 1, theirSpeed: 9);
        ev = blockedHit.PlayRound([0, 1], [0]);
        Check(ev.Single(e => e.Kind == "hit").Amount == 0 && ev.All(e => e.Kind != "poison" || e.Amount == 0)
            && ev.All(e => e is not { Kind: "blocked", Card: "toxicspores" }), "A fully blocked follow-up cannot trigger Poison.");

        var nap = Duel(["lullaby"], ["strike"], mySpeed: 9, theirSpeed: 1);
        ev = nap.PlayRound([0], [0]);
        Check(ev.Any(e => e.Kind == "snooze" && e.Actor == 1) && nap.Sides[1].Units[0].Sleep == 1, "A sleeping pet's attacks do nothing, and the sleep lasts into the next round.");
        nap.Sides[0].Hand.Clear(); nap.Sides[0].Hand.Add(new CardBattle.HandCard(0, "strike"));
        nap.Sides[1].Hand.Clear(); nap.Sides[1].Hand.Add(new CardBattle.HandCard(0, "strike"));
        ev = nap.PlayRound([0], [0]);
        Check(ev.Any(e => e.Kind == "snooze") || ev.Any(e => e.Kind == "wake"), "Sleep holds the next round unless a hit lands first.");
        var wake = Duel(["sleepdart", "strike"], ["guard"], mySpeed: 9, theirSpeed: 1);
        ev = wake.PlayRound([0, 1], [0]);
        Check(ev.Any(e => e.Kind == "sleep" && e.Actor == 1), "A sleep dart puts the foe to sleep.");
        string[] attacks = ["whirlwind", "strike", "jab"];
        var unfraid = Duel([], attacks, mySpeed: 9, theirSpeed: 1);
        var normalHits = unfraid.PlayRound([], [0, 1, 2]).Where(e => e.Kind == "hit").ToList();
        var fear = Duel(["blinding", "blinding"], attacks, mySpeed: 9, theirSpeed: 1);
        ev = fear.PlayRound([0, 1], [0, 1, 2]);
        Check(ev.Single(e => e.Kind == "fear") is { Actor: 1, Unit: 0, Amount: 1 }
            && ev.Single(e => e.Kind == "fearattack") is { Actor: 1, Unit: 0, Card: "whirlwind" }
            && fear.Sides[1].Units.All(u => u.Fear == 0),
            "Blinding Light applies Fear to the fastest enemy and repeated casts do not stack.");
        Check(ev.Where(e => e.Kind == "hit").Select(e => (e.Card, e.Unit, e.Amount)).SequenceEqual(
            normalHits.Select(e => (e.Card, e.Unit, e.Card == "whirlwind" ? Math.Max(1, e.Amount * CardBattle.FearDamagePercent / 100) : e.Amount))),
            "Fear weakens every hit of the affected attack while the rest of the queued cards run at full damage.");

        var fearFollowThrough = Duel(["blinding"], ["grappling"], mySpeed: 9, theirSpeed: 1);
        ev = fearFollowThrough.PlayRound([0], [0]);
        Check(ev.Any(e => e is { Kind: "fearattack", Card: "grappling" }) && ev.Any(e => e is { Kind: "slow", Card: "grappling" }),
            "A feared attack can still apply its status effects.");
        var fearTrap = Duel(["shade", "shade"], ["strike", "jab"], mySpeed: 9, theirSpeed: 1);
        ev = fearTrap.PlayRound([0, 1], [0, 1]);
        Check(ev.Single(e => e.Kind == "fear") is { Actor: 1, Unit: 0, Amount: 1 }
            && ev.Single(e => e.Kind == "fearattack") is { Actor: 1, Card: "jab" }, "Fear traps do not stack and affect the next attack.");

        var mist = Duel(["dreadmist"], ["strike", "jab"], mySpeed: 9, theirSpeed: 1);
        for (int unit = 1; unit < PetCards.SquadSize; unit++)
            mist.Sides[1].Hand.AddRange([new(unit, "strike"), new(unit, "jab")]);
        ev = mist.PlayRound([0], Enumerable.Range(0, mist.Sides[1].Hand.Count));
        Check(ev.Count(e => e is { Kind: "fearattack", Actor: 1 }) == PetCards.SquadSize
            && ev.Count(e => e is { Kind: "hit", Actor: 0 }) == 2 * PetCards.SquadSize,
            "Dread Mist weakens one attack per enemy and the whole squad still attacks.");
        var slowed = Duel(["frostbind"], [], mySpeed: 9, theirSpeed: 1);
        slowed.PlayRound([0], []);
        Check(slowed.Sides[1].Units[0].Slow == 2 && slowed.TurnOrder[^1] == (1, 0), "A slowed pet moves to the end of the next round's TurnOrder.");
        slowed.Sides[0].Hand.Clear();
        slowed.Sides[0].Hand.Add(new CardBattle.HandCard(0, "frostshard"));
        slowed.PlayRound([0], []);
        Check(slowed.Sides[1].Units[0].Slow == 1 && slowed.TurnOrder[^1] == (1, 0), "A one-round Slow cannot carry over two rounds of Slow.");
        slowed.PlayRound([], []);
        Check(slowed.Sides[1].Units[0].Slow == 0, "Slow ends after its remaining round.");
        var regen = Duel(["renewal"], ["strike"], mySpeed: 1, theirSpeed: 9);
        ev = regen.PlayRound([0], [0]);
        Check(ev.Any(e => e.Kind == "heal" && e.Actor == 0 && e.Card == "renewal") && regen.Sides[0].Units[0].Regen == 3, "Regen heals at the end of the round, tagged with its source card.");
        var clean = Duel(["rinse"], [], mySpeed: 9, theirSpeed: 1);
        clean.Sides[0].Units[0].Burn = 4; clean.Sides[0].Units[0].Poison = 5; clean.Sides[0].Units[0].Fear = 2; clean.Sides[0].Units[0].Slow = 2;
        clean.PlayRound([0], []);
        Check(clean.Sides[0].Units[0].Burn == 0 && clean.Sides[0].Units[0].Poison == 0
            && clean.Sides[0].Units[0].Fear == 0 && clean.Sides[0].Units[0].Slow == 0, "Cleanse clears burn, poison, fear and slow.");

        // Axie-style tricks: next-round energy, on-hit reactive traps, energy steal, combo bonus.
        var battery = Duel(["lantern"], [], mySpeed: 9, theirSpeed: 1);
        battery.Sides[0].Energy = 1;
        ev = battery.PlayRound([0], []);
        Check(ev.Any(e => e.Kind == "nextenergy" && e.Actor == 0 && e.Amount == 1) && battery.Sides[0].Energy == PetCards.EnergyPerRound + 1,
            "Next-round energy cards add bonus energy to the next refill.");

        var leadWire = Duel(["leadwire"], [], mySpeed: 9, theirSpeed: 1, myElement: "volt");
        leadWire.Sides[0].Energy = 1;
        Check(leadWire.Validate(0, [0]).Count == 0, "Lead Wire requires two energy before it can be selected.");
        leadWire.Sides[0].Energy = 2;
        ev = leadWire.PlayRound([0], []);
        Check(ev.Any(e => e is { Kind: "hit", Actor: 1, SourceSide: 0, Card: "leadwire", Amount: > 0 })
            && ev.Any(e => e is { Kind: "nextenergy", Actor: 0, Card: "leadwire", Amount: 1 })
            && leadWire.Sides[0].Energy == PetCards.EnergyPerRound + 1,
            "Lead Wire spends two energy to attack and refunds one on the next refill.");

        var trap = Duel(["leafshield"], ["strike", "jab"], mySpeed: 1, theirSpeed: 9);
        ev = trap.PlayRound([0], [0, 1]);
        int trapped = ev.FindIndex(e => e is { Kind: "poisoned", Actor: 1, Amount: 1 });
        Check(ev.Any(e => e is { Kind: "trap", Actor: 0 }) && trapped >= 0
            && trapped < ev.FindIndex(e => e is { Kind: "play", Card: "jab" })
            && ev.Count(e => e is { Kind: "poisoned", Actor: 1 }) == 1 && trap.Sides[0].Units[0].Traps.Count == 0,
            "A slow defender's trap reacts to the first hit and stays spent after the card plays.");

        var pyreWard = Duel(["pyreward"], ["strike"], mySpeed: 1, theirSpeed: 9);
        ev = pyreWard.PlayRound([0], [0]);
        Check(ev.Where(e => e.Kind == "burned").Select(e => e.Amount).SequenceEqual(new[] { 3 })
            && ev.Where(e => e.Kind == "burn").Select(e => e.Amount).SequenceEqual(new[] { 3 }),
            "Pyre Ward's trap applies its stronger Burn first and the target takes one Burn tick.");

        var carrot = Duel(["bubblewrap"], ["strike"], mySpeed: 9, theirSpeed: 1);
        carrot.Sides[0].Energy = 1;
        ev = carrot.PlayRound([0], [0]);
        Check(ev.Any(e => e.Kind == "nextenergy" && e.Actor == 0) && carrot.Sides[0].Energy == PetCards.EnergyPerRound + 1,
            "An on-hit energy trap pays bonus energy next round when hit.");

        var thief = Duel(["sap"], [], mySpeed: 9, theirSpeed: 1);
        thief.Sides[0].Energy = 2; thief.Sides[1].Energy = 1;
        ev = thief.PlayRound([0], []);
        Check(ev.Any(e => e.Kind == "stealenergy" && e.Actor == 0) && thief.Sides[0].Energy == PetCards.EnergyPerRound + 1 && thief.Sides[1].Energy == PetCards.EnergyPerRound,
            "Energy steal drains the foe and adds energy next round.");

        // StealEnergy still triggers when the attack connects into Block; Weak applied after a faster unit acted persists into next round.
        var blockedThief = Duel(["sap"], ["ironwall"], mySpeed: 1, theirSpeed: 9);
        blockedThief.Sides[0].Energy = 2; blockedThief.Sides[1].Energy = 3;
        ev = blockedThief.PlayRound([0], [0]);
        Check(ev.Any(e => e.Kind == "stealenergy" && e.Actor == 0) && blockedThief.Sides[0].Energy == PetCards.EnergyPerRound + 1,
            "Energy steal triggers even when enemy Block absorbs the damage.");

        var lateWeak = Duel(["strike"], ["pollen"], mySpeed: 9, theirSpeed: 1);
        lateWeak.PlayRound([0], [0]);
        Check(lateWeak.Sides[0].Units[0].Weak == 1, "Weak applied after a faster unit already acted persists into the next round.");
        var shortWeak = Duel(["strike"], ["pollen"], mySpeed: 9, theirSpeed: 1);
        shortWeak.Sides[0].Units[0].Weak = 3;
        shortWeak.PlayRound([0], [0]);
        Check(shortWeak.Sides[0].Units[0].Weak == 2, "One round of late Weak cannot preserve three rounds of Weak.");

        string[] weakAttacks = ["strike", "whirlwind", "jab"];
        var fullStrength = Duel([], weakAttacks, mySpeed: 9, theirSpeed: 1);
        var weakened = Duel(["pollen"], weakAttacks, mySpeed: 9, theirSpeed: 1);
        var fullHits = fullStrength.PlayRound([], [0, 1, 2]).Where(e => e.Kind == "hit").ToList();
        var weakHits = weakened.PlayRound([0], [0, 1, 2]).Where(e => e.Kind == "hit").ToList();
        Check(weakHits.Select(e => e.Amount).SequenceEqual(fullHits.Select(e => (e.Amount * CardBattle.WeakDamagePercent + 50) / 100))
            && weakHits.Last().Amount == fullHits.Last().Amount, "Weak reduces damage by 15% with nearest-HP rounding, including on multi-hit attacks.");

        var weakSlowTraps = Duel(["frostcoat", "frostguard"], ["strike"], mySpeed: 9, theirSpeed: 1);
        var attacker = weakSlowTraps.Sides[1].Units[0];
        attacker.Weak = 3;
        attacker.Slow = 2;
        weakSlowTraps.PlayRound([0, 1], [0]);
        Check(attacker.Weak == 2 && attacker.Slow == 1, "Short Weak and Slow traps do not carry over longer status durations.");

        var comboDuel = Duel(["focus", "sparkleshot"], [], mySpeed: 9, theirSpeed: 1);
        ev = comboDuel.PlayRound([0, 1], []);
        Check(ev.Any(e => e.Kind == "combo" && e.Actor == 0 && e.Amount == PetCards.Scale(3, 9)), "Playing 2+ cards on the same pet triggers combo bonus.");

        // Every skill scales with its matching stat.
        var powerBattle = Duel(["smolder", "toxicspores", "strike"], [], mySpeed: 9, theirSpeed: 1, myPower: 15, myElement: "blaze");
        ev = powerBattle.PlayRound([0, 1, 2], []);
        Check(ev.First(e => e.Kind == "burned").Amount == PetCards.Scale(3, 15) && ev.First(e => e.Kind == "poisoned").Amount == PetCards.Scale(2, 15),
            "Power scales the reduced Burn damage and Poison duration.");
        Check(ev.Where(e => e.Actor == 1 && e.Unit == 0 && e.Kind is "burn" or "poison").Select(e => (e.Kind, e.Amount))
            .SequenceEqual(new[] { ("burn", PetCards.Scale(3, 15)), ("poison", 1) }), "Burn and triggered Poison each deal damage when they coexist.");

        var guardBattle = Duel(["bramble"], ["strike"], mySpeed: 9, theirSpeed: 1, myGuard: 15);
        ev = guardBattle.PlayRound([0], [0]);
        Check(ev.First(e => e.Kind == "block").Amount == PetCards.Scale(9, 15) && ev.First(e => e.Kind == "thorns").Amount == PetCards.Scale(5, 15)
            && ev.First(e => e.Kind == "poisoned").Amount == PetCards.Scale(1, 15), "Guard scales Block, Thorns and reduced trap strength.");

        var vitBattle = Duel(["prayer", "renewal"], [], mySpeed: 9, theirSpeed: 1, myVit: 15, myElement: "light");
        vitBattle.Sides[0].Units[0].Hp = 30;
        ev = vitBattle.PlayRound([0, 1], []);
        Check(ev.First(e => e.Kind == "heal" && e.Card == "prayer").Amount == PetCards.Scale(5, 15)
            && ev.First(e => e.Kind == "regen").Amount == PetCards.Scale(4, 15) * CardBattle.HealPercent(1) / 100, "Vitality scales Heal and Regen (the second heal card is fatigued).");

        var speedBattle = Duel(["focus", "shieldbash", "sparkleshot"], ["guard"], mySpeed: 15, theirSpeed: 20, myElement: "light");
        ev = speedBattle.PlayRound([0, 1, 2], [0]);
        Check(ev.First(e => e.Kind == "combo").Amount == PetCards.Scale(3, 15)
            && ev.First(e => e.Kind == "punish").Amount == PetCards.Scale(4, 15), "Speed scales Combo and Punish bonuses.");

        // 3-pet loadout wire encoding round-trips and clamps forged values.
        var encoded = PetCards.EncodeLoadout(PetCards.LoadoutFor(fresh, "Alex", ["pet1:cat", "pet1:fox", "pet1:bot"]));
        var decoded = PetCards.DecodeLoadout(encoded);
        Check(decoded is { Name: "Alex", Units.Count: PetCards.SquadSize }
            && decoded.Units.All(u => u.Deck.Count == PetCards.PetDeckSize)
            && decoded.Units[0].Vitality == PetCards.TotalVitality(fresh.Squad[0]), "3-pet duel loadouts survive wire encoding.");
        var forgedUnit = new PetCards.UnitLoadout("Cheater", "bad", "lava", 9999, 99, 99, 99, ["hellfire", "hellfire", "hellfire"], 99);
        var forged = PetCards.SanitizeLoadout(new("Cheater", 9999, [forgedUnit]));
        Check(forged.Level == PetGame.MaxLevel && forged.Units.Count == PetCards.SquadSize && forged.Units[0].Power == PetGame.EvenStat
            && forged.Units[0].Deck.Count == PetCards.PetDeckSize && forged.Units[0].Deck.Count(c => c == "hellfire") == 1,
            "Forged duel loadouts are clamped to legal 3-pet squads, stats and copy limits.");

        // Selling cards: requires strictly more than DeckSize cards owned, pays half price, keeps squad legal.
        var seller = new PetProgress { Seed = 19, Coins = 0 };
        PetCards.EnsureStarted(seller, rnd);
        Check(PetCards.TotalOwned(seller) == PetCards.DeckSize && !PetCards.CanSell(seller, seller.Deck[0]) && PetCards.SellCard(seller, seller.Deck[0]) == 0,
            "Cannot sell cards when at the minimum squad size.");
        PetCards.AddCard(seller, "hellfire");
        Check(PetCards.TotalOwned(seller) == PetCards.DeckSize + 1 && PetCards.CanSell(seller, "hellfire"), "Can sell once above minimum squad size.");
        int earned = PetCards.SellCard(seller, "hellfire");
        Check(earned == PetCards.SellPrice(PetCards.CardOf("hellfire")) && seller.Coins == earned && PetCards.Owned(seller, "hellfire") == 0 && PetCards.TotalOwned(seller) == PetCards.DeckSize,
            "Selling removes one card, pays half price, and stops at minimum squad size.");

        // Trading cards: 1-for-1 swap works even at minimum size and keeps squad legal.
        string giveFromDeck = seller.Deck[0];
        Check(PetCards.TradeCards(seller, giveFromDeck, "hellfire") && PetCards.Owned(seller, "hellfire") == 1 && PetCards.TotalOwned(seller) == PetCards.DeckSize,
            "Trading swaps one owned card for another while keeping collection size legal.");
        // Auto squad decks: full 3×6, within owned copies and copy limits, with attacks; swapping keeps the pet deck legal.
        var builder = new PetProgress { Seed = 41, Element = "blaze" };
        PetCards.EnsureStarted(builder, rnd);
        foreach (var id in new[] { "hellfire", "phoenix", "archangel", "whirlwind", "whirlwind" }) PetCards.AddCard(builder, id);
        var auto = PetCards.AutoDeck(builder);
        Check(auto.Count == PetCards.DeckSize && PetCards.DeckReady(builder)
            && auto.GroupBy(x => x).All(g => g.Count() <= PetCards.Owned(builder, g.Key))
            && auto.Count(c => PetCards.CardOf(c).Damage > 0) >= 9 && auto.Contains("whirlwind"), "Auto builds full legal 3×6 squad decks led by strong cards.");
        string outCard = builder.Squad[0].Deck[0];
        string? spare = builder.Cards.Keys.FirstOrDefault(k => PetCards.InDeck(builder, k) < PetCards.Owned(builder, k) && PetCards.InPetDeck(builder, 0, k) < PetCards.CopyLimit(PetCards.CardOf(k)) && k != outCard);
        Check(spare is not null && PetCards.SwapInPetDeck(builder, 0, outCard, spare) && PetCards.DeckReady(builder), "Swapping one card for another keeps 6/6.");
        Check(!PetCards.SwapInPetDeck(builder, 0, builder.Squad[0].Deck[0], "nonsense") && !PetCards.SwapInPetDeck(builder, 0, "nonsense", builder.Squad[0].Deck[0]), "Bad swaps are refused.");

        // Gifts: one side may offer nothing, but a trade needs at least one card, and giving away keeps DeckSize cards.
        Check(!PetCards.CanTrade(seller, null, null), "A trade with no cards at all is refused.");
        Check(PetCards.TradeCards(seller, null, "archangel") && PetCards.Owned(seller, "archangel") == 1 && PetCards.TotalOwned(seller) == PetCards.DeckSize + 1,
            "Receiving a card for nothing adds it.");
        Check(PetCards.TradeCards(seller, "archangel", null) && PetCards.Owned(seller, "archangel") == 0 && PetCards.TotalOwned(seller) == PetCards.DeckSize,
            "Giving a card for nothing removes it.");
        Check(!PetCards.CanTrade(seller, seller.Deck[0], null) && PetCards.TradeProblem(seller, seller.Deck[0], null) is not null,
            "Giving a card away is refused at the minimum deck size.");

        // Spin raffle: spends SpinPrice coins and awards a card from the catalog.
        var spinner = new PetProgress { Seed = 23, Coins = PetCards.SpinPrice * 5 };
        PetCards.EnsureStarted(spinner, rnd);
        for (int i = 0; i < 5; i++)
        {
            var spin = PetCards.SpinRaffle(spinner, rnd);
            Check(spin is not null && PetCards.IsCard(spin.Card.Id), "Spin raffle awards a valid card.");
        }
        Check(spinner.Coins < PetCards.SpinPrice && PetCards.SpinRaffle(spinner, rnd) is null, "Cannot spin without enough coins.");

        // Balancing: OP cards cost 4 energy and heals are nerfed.
        Check(PetCards.CardOf("solarflare").Cost == 4 && PetCards.CardOf("hellfire").Cost == 4 && PetCards.CardOf("skyfall").Cost == 4
            && PetCards.CardOf("combo").Cost == 2 && PetCards.CardOf("vampire").Cost == 3 && PetCards.CardOf("archangel").Heal == 17,
            "Strong cards cost more energy and heals are toned down.");

        // Local 3v3 tournament: depends on local time slot, scales fairly to player bonus, crowns champion on round 3.
        var tProg = new PetProgress { Seed = 31, Level = 4, Power = 1, Guard = 1 };
        PetCards.EnsureStarted(tProg, rnd);
        var tMorning = new DateTime(2026, 11, 28, 9, 15, 0, DateTimeKind.Local);
        var tEvening = new DateTime(2026, 11, 28, 19, 15, 0, DateTimeKind.Local);
        var evMorning = PetTournament.EventFor(tProg, tMorning);
        var evEvening = PetTournament.EventFor(tProg, tEvening);
        Check(evMorning.Slot != evEvening.Slot && evMorning.Bracket.Count == PetTournament.RoundsPerTournament
            && evMorning.Bracket.All(c => c.Units.Count == PetCards.SquadSize && c.Units.All(u => u.Power + u.Guard + u.Speed + u.Vitality <= PetGame.BaseTotal + PetGame.SpentPoints(tProg) + 1)),
            "Local tournament depends on local time and keeps 3v3 enemy stats fair.");
        PetTournament.Advance(tProg, evMorning.Slot, false, out _, out _);
        Check(tProg.TournamentRound == 0 && tProg.TournamentSlot == evMorning.Slot, "A loss replays the round.");
        Check(evMorning.Bracket.All(c => c.Units.All(u => u.Deck.Count == PetCards.PetDeckSize && u.Deck.GroupBy(x => x).All(g => g.Count() <= PetCards.CopyLimit(PetCards.CardOf(g.Key)))))
            && evMorning.Bracket[0].Units.Sum(u => u.Power + u.Guard + u.Speed + u.Vitality) < evMorning.Bracket[2].Units.Sum(u => u.Power + u.Guard + u.Speed + u.Vitality),
            "Contender 3-pet decks follow deck rules and the Quarterfinal is weaker than the Final.");
        PetTournament.Advance(tProg, evMorning.Slot, true, out bool c0, out _);
        Check(!c0 && tProg.TournamentRound == 1, "Round 1 win advances to Semifinal.");
        PetTournament.Advance(tProg, evMorning.Slot, false, out _, out _);
        Check(tProg.TournamentRound == 1, "Losing the Semifinal keeps the run at the Semifinal.");
        PetTournament.Advance(tProg, evMorning.Slot, true, out bool c1, out _);
        Check(!c1 && tProg.TournamentRound == 2, "Round 2 win advances to Final.");
        PetTournament.Advance(tProg, evMorning.Slot, true, out bool c2, out bool first2);
        Check(c2 && first2 && tProg.TournamentRound == 0 && tProg.TournamentWins == 1 && tProg.TournamentWonSlot == evMorning.Slot,
            "Winning the Final crowns the champion and records the slot.");
        var champReward = PetTournament.Reward(tProg, 1, 2, champion: true, firstClear: true, DateTime.UtcNow);
        Check(champReward.Coins > 70 && champReward.Xp > 45 && PetTournament.RollChampionCard(tProg, rnd, true) is not null,
            "Tournament champion pays bonus coins, XP and a card.");

        // 8-team bracket tree reflects QF -> SF -> Final -> Champion progression.
        var treeChamp = PetTournament.BuildTree(evMorning, tProg, "Tester");
        Check(treeChamp.Quarterfinals.Count == 4 && treeChamp.Semifinals.Count == 2 && treeChamp.Champion is { IsPlayer: true },
            "Cleared tournament builds an 8-team bracket tree with the player crowned champion.");
        var freshTree = PetTournament.BuildTree(evEvening, tProg, "Tester");
        Check(freshTree.Quarterfinals[0].IsCurrent && freshTree.Quarterfinals[0].WinnerIndex == -1 && freshTree.Champion is null,
            "Fresh hourly tournament starts at Quarterfinal match 0 with no champion yet.");

        // Default progression circuit: 50 identical venues for all users, winning unlocks next venue with stronger foes.
        var otherSeedProg = new PetProgress { Seed = 9999 };
        PetCards.EnsureStarted(otherSeedProg, rnd);
        var evOther = PetTournament.EventFor(otherSeedProg, tMorning);
        Check(evOther.PlaceId == evMorning.PlaceId && evOther.Name == evMorning.Name && PetTournament.Places.Count == 50
            && PetTournament.Places.Select(pl => pl.Id).Distinct().Count() == 50,
            "Default tournament circuit has 50 unique venues starting at the same place for all users.");
        Check(tProg.TournamentUnlocked == 2 && PetTournament.IsPlaceCleared(tProg, 1) && !PetTournament.IsPlaceCleared(tProg, 2),
            "Winning Place 1 unlocks Place 2.");
        var evPlace2 = PetTournament.EventFor(tProg, tMorning, 2);
        var evPlace25 = PetTournament.EventFor(tProg, tMorning, 25);
        var evPlace50 = PetTournament.EventFor(tProg, tMorning, 50);
        int sum1 = evMorning.Bracket.Sum(c => c.Units.Sum(u => u.Power + u.Guard + u.Speed + u.Vitality));
        int sum2 = evPlace2.Bracket.Sum(c => c.Units.Sum(u => u.Power + u.Guard + u.Speed + u.Vitality));
        int sum25 = evPlace25.Bracket.Sum(c => c.Units.Sum(u => u.Power + u.Guard + u.Speed + u.Vitality));
        int sum50 = evPlace50.Bracket.Sum(c => c.Units.Sum(u => u.Power + u.Guard + u.Speed + u.Vitality));
        Check(sum1 < sum2 && sum2 < sum25 && sum25 < sum50
            && evPlace50.Bracket.All(c => c.Units.All(u => u.Power + u.Guard + u.Speed + u.Vitality <= PetGame.BaseTotal + PetGame.MaxBonusPoints + 2)),
            "Higher tournament places up to Place 50 field progressively stronger, fair squads.");

        // Lucky Arcade gambling games: Slots, Dice, Mystery Chests.
        var aProg = new PetProgress { Coins = 2000 };
        PetCards.EnsureStarted(aProg, rnd);
        int slotWins = 0, diceWins = 0, chestWins = 0;
        for (int i = 0; i < 60; i++)
        {
            if (PetArcade.PlaySlots(aProg, 25, rnd) is { Payout: > 0 }) slotWins++;
            if (PetArcade.PlayDice(aProg, 25, (PetArcade.DicePick)(i % 3), rnd) is { Won: true }) diceWins++;
        }
        aProg.Coins = 1000;
        for (int i = 0; i < 15; i++)
        {
            var cr = PetArcade.PlayChest(aProg, i % 3, rnd);
            Check(cr is not null && cr.Chests.Count == 3 && cr.Chests.Count(c => c.Kind == "jackpot") == 1 && cr.Chests.Count(c => c.Kind == "mimic") == 1,
                "Mystery chests always shuffle 1 jackpot, 1 good prize, and 1 mimic.");
            if (cr!.Picked.Kind != "mimic") chestWins++;
        }
        Check(slotWins > 0 && diceWins > 0 && chestWins > 0, "Slots, Dice and Mystery Chests all produce wins and payouts.");
        aProg.Coins = 10;
        Check(PetArcade.PlaySlots(aProg, 25, rnd) is null && PetArcade.PlayDice(aProg, 25, PetArcade.DicePick.Over, rnd) is null && PetArcade.PlayChest(aProg, 0, rnd) is null,
            "Arcade games reject bets when the player does not have enough coins.");
    }

    /// <summary>Heal fatigue, the enemy's healing sense, heal-light enemy decks, replayable stages and a stable tournament bracket.</summary>
    private static void HealingAndGrinding()
    {
        var rnd = new Random(5);
        PetCards.Loadout UniformTeam(string name, string el, int vit, string card)
        {
            var units = Enumerable.Range(0, PetCards.SquadSize)
                .Select(i => new PetCards.UnitLoadout($"{name}{i + 1}", "", el, 200, 5, 5, 5, Enumerable.Repeat(card, PetCards.PetDeckSize).ToList(), vit)).ToList();
            return new(name, 1, units);
        }
        var hitter = UniformTeam("H", "blaze", 5, "strike");
        var healer = UniformTeam("M", "tide", 15, "snack");
        var b = new CardBattle(hitter, healer, 3);
        b.Sides[1].Units[0].Hp = 60;
        b.Sides[1].Hand.Clear(); b.Sides[1].Hand.AddRange(Enumerable.Repeat(new CardBattle.HandCard(0, "snack"), 3));
        var heals = b.PlayRound([], [0, 1, 2]).Where(e => e.Actor == 1 && e.Unit == 0 && e.Kind == "heal").Select(e => e.Amount).ToList();
        int full = PetCards.Scale(6, 15);
        Check(heals.Count == 3 && heals[0] == full && heals[1] < heals[0] && heals[2] < heals[1],
            $"Stacked heals in one round lose strength ({string.Join(",", heals)}).");
        Check(b.Sides[1].Units[0].Fatigue == 3, "Each healing card adds a fatigue stack.");
        b.PlayRound([], []);
        Check(b.Sides[1].Units[0].Fatigue == 2, "A round without healing eases fatigue by one.");
        int before = b.Sides[1].Units[0].Hp;
        b.Sides[1].Hand.Clear(); b.Sides[1].Hand.Add(new CardBattle.HandCard(0, "snack"));
        b.PlayRound([], [0]);
        Check(b.Sides[1].Units[0].Hp - before == Math.Max(1, full * CardBattle.HealPercent(2) / 100), "Fatigue cuts the next heal.");
        for (int i = 0; i < 12; i++)
        {
            b.Sides[1].Hand.Clear(); b.Sides[1].Hand.AddRange(Enumerable.Repeat(new CardBattle.HandCard(0, "snack"), 3));
            b.PlayRound([], [0, 1, 2]);
        }
        Check(CardBattle.HealPercent(b.Sides[1].Units[0].Fatigue) == CardBattle.FatigueFloor, "Fatigue bottoms out at the floor rather than zero.");

        var regenHealer = UniformTeam("M", "tide", 15, "renewal");
        var rb = new CardBattle(hitter, regenHealer, 6);
        rb.Sides[1].Units[0].Hp = 40;
        rb.Sides[1].Hand.Clear(); rb.Sides[1].Hand.AddRange(Enumerable.Repeat(new CardBattle.HandCard(0, "renewal"), 3));
        int one = PetCards.Scale(4, 15);
        rb.PlayRound([], [0, 1, 2]);
        Check(rb.Sides[1].Units[0].Regen <= one, $"Stacked Regen stays capped at one card's worth (got {rb.Sides[1].Units[0].Regen}, one card {one}).");
        int regenTotal = 0;
        for (int i = 0; i < 12; i++) regenTotal += rb.PlayRound([], []).Where(e => e.Actor == 1 && e.Unit == 0 && e.Kind == "heal").Sum(e => e.Amount);
        Check(regenTotal <= one * (one + 1) / 2, $"Regen heals a bounded total ({regenTotal}).");

        // The strongest Burn and Poison tick once per pet and decay independently.
        var rawUnits = Enumerable.Range(0, PetCards.SquadSize)
            .Select(i => new PetCards.UnitLoadout($"R{i + 1}", "", "light", 200, 0, 0, 0, Enumerable.Repeat("strike", PetCards.PetDeckSize).ToList(), 0)).ToList();
        var raw = new PetCards.Loadout("R", 1, rawUnits);
        CardBattle Rig(params string[] hand)
        {
            var rig = new CardBattle(raw, raw, 8);
            rig.Sides[0].Hand.Clear(); rig.Sides[0].Hand.AddRange(hand.Select(c => new CardBattle.HandCard(0, c))); rig.Sides[0].Energy = PetCards.MaxEnergy;
            rig.Sides[1].Hand.Clear();
            return rig;
        }
        var burn = Rig("kindle", "smolder");
        int startHp = burn.Sides[1].Units[0].Hp;
        var ticks = burn.PlayRound([0, 1], []).Where(e => e.Kind == "burn" && e.Actor == 1 && e.Unit == 0).ToList();
        Check(ticks.Count == 1 && ticks[0] is { Card: "smolder", Amount: 3 }
            && burn.Sides[1].Units[0].Hp == startHp - 3 && burn.Sides[1].Units[0].Burn == 1,
            "The stronger Burn replaces the weaker one and decays by two after its tick.");
        ticks = burn.PlayRound([], []).Where(e => e.Kind == "burn").ToList();
        Check(ticks.Count == 1 && ticks[0] is { Card: "smolder", Amount: 1 }
            && burn.Sides[1].Units[0].Burn == 0 && burn.Sides[1].Units[0].Hp == startHp - 4,
            "The remaining Burn keeps its source and expires after the last tick.");
        burn.PlayRound([], []);
        Check(burn.Sides[1].Units[0].Hp == startHp - 4, "Expired Burn deals no damage.");

        var twice = Rig("smolder", "smolder", "kindle");
        int twiceHp = twice.Sides[1].Units[0].Hp;
        Check(twice.PlayRound([0, 1, 2], []).Count(e => e.Kind == "burned") == 1
            && twice.Sides[1].Units[0].Hp == twiceHp - 3, "Equal and weaker Burn applications add no damage.");
        twice.Sides[0].Hand.Clear();
        twice.Sides[0].Hand.Add(new CardBattle.HandCard(0, "smolder"));
        Check(twice.PlayRound([0], []).Single(e => e.Kind == "burn").Amount == 3
            && twice.Sides[1].Units[0].Hp == twiceHp - 6, "Replaying a Burn card can restore damage after the active Burn decays.");

        var venom = Rig("toxicspores", "nightmare");
        var pticks = venom.PlayRound([0, 1], []).Where(e => e.Kind == "poison" && e.Actor == 1 && e.Unit == 2).ToList();
        Check(pticks.Count == 1 && pticks[0] is { Card: "toxicspores", Amount: 0 }
            && venom.Sides[1].Units.All(u => u.Poison == 1 && u.Hp == u.Loadout.MaxHp),
            "An equal single-target Poison adds no damage to the existing area Poison.");
        venom.PlayRound([], []);
        Check(venom.Sides[1].Units.All(u => u.Poison == 0 && u.Hp == u.Loadout.MaxHp), "Poison decays even without a trigger and expires.");

        var mend = Rig("raindance", "renewal");
        mend.Sides[0].Units[0].Hp = 10;
        var rticks = mend.PlayRound([0, 1], []).Where(e => e.Kind == "heal" && e.Actor == 0 && e.Unit == 0).ToList();
        Check(rticks.Count == 2 && rticks.Select(e => e.Card).Distinct().Count() == 2 && mend.Sides[0].Units[0].Regens.Count == 2, "Regen from two cards heals as two separate stacks.");

        // The enemy brain doesn't heal at full HP or pile heals past what it is missing.
        var ai = new CardBattle(hitter, healer, 4);
        ai.Sides[1].Hand.Clear(); ai.Sides[1].Hand.AddRange(Enumerable.Repeat(new CardBattle.HandCard(0, "snack"), 3));
        Check(ai.ChooseAi(1, rnd).Count == 0, "A full-HP enemy keeps its heal cards.");
        ai.Sides[1].Units[0].Hp = ai.Sides[1].Units[0].Loadout.MaxHp - 5;
        ai.Sides[1].Hand.Clear(); ai.Sides[1].Hand.AddRange(Enumerable.Repeat(new CardBattle.HandCard(0, "snack"), 3));
        Check(ai.ChooseAi(1, rnd).Count == 1, "A lightly hurt enemy plays one heal, not its whole hand.");

        // Enemy unit decks carry a bounded number of heal cards.
        for (int st = 1; st <= 120; st++)
            foreach (var f in PetWorld.StageOf(77, st).Fights)
                foreach (var u in f.Units)
                    Check(u.Deck.Count(c => PetCards.CardOf(c).Kind == "heal") <= PetCards.EnemyHealCards, $"Stage {st} enemy unit deck is heal-light.");
        var tp = new PetProgress { Seed = 77, Level = 3 };
        PetCards.EnsureStarted(tp, rnd);
        for (int h = 0; h < 24; h++)
            foreach (var c in PetTournament.EventFor(tp, new DateTime(2026, 11, 28, h, 5, 0, DateTimeKind.Local)).Bracket)
                foreach (var u in c.Units)
                    Check(u.Deck.Count(id => PetCards.CardOf(id).Kind == "heal") <= PetCards.EnemyHealCards, "Tournament unit decks are heal-light.");

        // Replaying a beaten world fight pays but never moves progress.
        var wp = new PetProgress { Seed = 77, Stage = 4, StageFight = 1 };
        var replay = PetWorld.StageOf(wp.Seed, 2);
        int coins = wp.Coins;
        PetGame.Reward(wp, 1, replay.Number, friend: true, DateTime.UtcNow, boss: true);
        Check(wp.Coins > coins && wp.Stage == 4 && wp.StageFight == 1, "Replays pay coins without touching stage progress.");
        Check(PetWorld.StageOf(wp.Seed, 2).Fights.Select(f => f.Name + f.Element + f.LookSeed).SequenceEqual(replay.Fights.Select(f => f.Name + f.Element + f.LookSeed)),
            "A replayed stage has the same enemies.");

        // Levelling mid-run rescales the contenders but keeps who they are.
        var at = new DateTime(2026, 11, 28, 14, 20, 0, DateTimeKind.Local);
        var early = PetTournament.EventFor(tp, at);
        tp.Level = 9; tp.Squad[0].Power = 3; tp.Squad[0].Speed = 3;
        var later = PetTournament.EventFor(tp, at);
        Check(early.Bracket.Select(c => c.Name + c.Element + c.LookSeed).SequenceEqual(later.Bracket.Select(c => c.Name + c.Element + c.LookSeed)),
            "Tournament contenders stay the same within the hour.");
    }

    private static AppSettings Settings(string name) => new() { DisplayName = name, Port = 0, UserId = AppSettings.NewUserId() };

    private static async Task LanBattleAsync()
    {
        Check(LanService.SupportsPetBattles(LanService.DisplayVersion(LanService.WireVersion)), "This build advertises battles.");
        Check(!LanService.SupportsPetBattles("CydLan 0.1") && !LanService.SupportsPetBattles("LAN Messenger 1.2.35") && LanService.SupportsPetBattles("CydLan 1.0"),
            "Older CydLan builds and LAN Messenger are never challenged.");

        var a = Settings("Alex"); var b = Settings("Jamie");
        await using var one = new LanService(a);
        await using var two = new LanService(b);
        var inboxA = new ConcurrentQueue<IReadOnlyDictionary<string, string>>();
        var inboxB = new ConcurrentQueue<IReadOnlyDictionary<string, string>>();
        int online = 0; string versionSeen = "";
        one.PeerOnline += p => { versionSeen = p.Version; Interlocked.Increment(ref online); };
        two.PeerOnline += _ => Interlocked.Increment(ref online);
        one.GameMessageReceived += (id, f) => { if (id == b.UserId) inboxA.Enqueue(f); };
        two.GameMessageReceived += (id, f) => { if (id == a.UserId) inboxB.Enqueue(f); };
        await one.StartAsync(false, IPAddress.Loopback); await two.StartAsync(false, IPAddress.Loopback);
        await one.ConnectAsync(b.UserId, "127.0.0.1", two.ListeningPort);
        await Until(() => online >= 2);
        Check(LanService.SupportsPetBattles(versionSeen), "Peers see each other's battle support.");

        // Junk never reaches the game.
        await one.SendGameAsync(b.UserId, "invite", "bad id!");
        await one.SendGameAsync(b.UserId, "move", new string('a', 41));
        bool threw = false;
        try { await one.SendGameAsync(b.UserId, "explode", "abc"); } catch (ArgumentException) { threw = true; }
        Check(threw, "Unknown operations are refused before sending.");

        // Invite → accept.
        var cardA = new PetGame.FighterCard { Name = "Alex", Level = 6, Element = "blaze", Power = 6, Speed = 4 };
        var cardB = new PetGame.FighterCard { Name = "Jamie", Level = 7, Element = "tide", Guard = 6, Vitality = 6 };
        await one.SendGameAsync(b.UserId, "invite", "B1", new Dictionary<string, string> { ["card"] = PetGame.EncodeCard(cardA), ["seed"] = "00000000000000AA" });
        await Until(() => !inboxB.IsEmpty);
        inboxB.TryDequeue(out var invite);
        Check(invite!["op"] == "invite" && invite["bid"] == "B1" && PetGame.DecodeCard(invite["card"]) is { Name: "Alex" }, "Only the valid invite arrives.");
        await two.SendGameAsync(a.UserId, "accept", "B1", new Dictionary<string, string> { ["card"] = PetGame.EncodeCard(cardB), ["seed"] = "00000000000000BB" });
        await Until(() => !inboxA.IsEmpty);
        inboxA.TryDequeue(out var accept);
        Check(accept!["op"] == "accept", "Accept arrives.");

        ulong seed = 0xAA ^ (0xBBUL << 17);
        var battleA = new PetBattle(cardA, PetGame.DecodeCard(accept["card"])!, seed);
        var battleB = new PetBattle(PetGame.DecodeCard(invite["card"])!, cardB, seed);

        // Lockstep: each side sends its move with the state hash, resolves when both are in. Moves are sent
        // simultaneously so the test also covers crossing messages.
        var pickA = new Random(1); var pickB = new Random(2);
        string[] moves = ["strike", "special", "guard", "heal", "ultimate"];
        while (!battleA.Over)
        {
            int turn = battleA.Turn + 1;
            string mA = battleA.Sanitize(0, moves[pickA.Next(moves.Length)]), mB = battleB.Sanitize(1, moves[pickB.Next(moves.Length)]);
            await Task.WhenAll(
                one.SendGameAsync(b.UserId, "move", "B1", new Dictionary<string, string> { ["turn"] = turn.ToString(), ["move"] = mA, ["hash"] = battleA.Hash() }),
                two.SendGameAsync(a.UserId, "move", "B1", new Dictionary<string, string> { ["turn"] = turn.ToString(), ["move"] = mB, ["hash"] = battleB.Hash() }));
            await Until(() => !inboxA.IsEmpty && !inboxB.IsEmpty);
            inboxA.TryDequeue(out var fromB); inboxB.TryDequeue(out var fromA);
            Check(fromB!["turn"] == turn.ToString() && fromA!["turn"] == turn.ToString(), "Turns stay in order.");
            Check(fromB["hash"] == battleA.Hash() && fromA!["hash"] == battleB.Hash(), "Peers agree on the state every turn.");
            battleA.Resolve(mA, fromB["move"]);
            battleB.Resolve(fromA!["move"], mB);
        }
        Check(battleB.Over && battleA.Winner == battleB.Winner && battleA.Hash() == battleB.Hash(), "Both peers finish with the same result over the network.");

        await one.SendGameAsync(b.UserId, "leave", "B1");
        await Until(() => !inboxB.IsEmpty);
        inboxB.TryDequeue(out var leave);
        Check(leave!["op"] == "leave", "Leaving is delivered.");

        // Offline peers fail fast instead of hanging.
        await two.DisposeAsync();
        bool failed = false;
        try { await Until(() => false, 600); } catch (OperationCanceledException) { }
        try { await one.SendGameAsync(b.UserId, "move", "B1", new Dictionary<string, string> { ["turn"] = "1", ["move"] = "strike" }); } catch (IOException) { failed = true; }
        Check(failed, "Sending to a peer that left reports an error.");
    }
}
