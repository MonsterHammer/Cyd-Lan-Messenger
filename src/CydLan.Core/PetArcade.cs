namespace CydLan.Core;

/// <summary>
/// Fun coin-gambling mini-games for the Shop tab: 3-reel Slots, Over/7/Under Dice, and 3-Chest Mystery Pick.
/// Pure logic so payouts, card drops and odds are unit-testable.
/// </summary>
public static class PetArcade
{
    public static readonly int[] BetOptions = [25, 50, 100];
    public const int ChestPrice = 60;

    public sealed record SlotSymbol(int Id, string Name, string Glyph, string Color, int Weight, int TripleMult, double PairMult);

    public static IReadOnlyList<SlotSymbol> SlotSymbols { get; } =
    [
        new(0, "Berry", "🍒", "#EF4444", 24, 4, 1.5),
        new(1, "Blaze", "🔥", "#F97316", 22, 5, 1.6),
        new(2, "Tide",  "💧", "#3B82F6", 22, 5, 1.6),
        new(3, "Volt",  "⚡", "#FACC15", 18, 6, 1.8),
        new(4, "Gem",   "💎", "#38BDF8",  9, 9, 2.4),
        new(5, "Crown", "👑", "#EAB308",  5, 15, 2.8)
    ];

    public sealed record SlotResult(int Bet, int[] Reels, int Payout, string Label, PetCard? BonusCard, int DuplicateCoins);

    public static SlotResult? PlaySlots(PetProgress p, int bet, Random random)
    {
        if (bet <= 0 || p.Coins < bet) return null;
        p.Coins -= bet;

        int totalWeight = SlotSymbols.Sum(s => s.Weight);
        int[] reels = new int[3];
        for (int i = 0; i < 3; i++)
        {
            int roll = random.Next(totalWeight);
            int acc = 0;
            for (int k = 0; k < SlotSymbols.Count; k++)
            {
                acc += SlotSymbols[k].Weight;
                if (roll < acc) { reels[i] = k; break; }
            }
        }

        int payout = 0;
        string label = "No match";
        PetCard? bonusCard = null;
        int dupCoins = 0;

        if (reels[0] == reels[1] && reels[1] == reels[2])
        {
            var sym = SlotSymbols[reels[0]];
            payout = bet * sym.TripleMult;
            label = sym.Id >= 4 ? $"JACKPOT · {sym.Name} ×3" : $"{sym.Name} ×3";
            if (sym.Id >= 4)
            {
                string minRarity = sym.Id == 5 ? PetCards.Epic : PetCards.Rare;
                (bonusCard, dupCoins) = GrantBonusCard(p, random, minRarity);
            }
        }
        else if (reels[0] == reels[1] || reels[1] == reels[2] || reels[0] == reels[2])
        {
            int pairId = reels[0] == reels[1] ? reels[0] : reels[1] == reels[2] ? reels[1] : reels[0];
            var sym = SlotSymbols[pairId];
            payout = (int)Math.Round(bet * sym.PairMult);
            label = $"{sym.Name} ×2";
        }

        p.Coins += payout;
        return new SlotResult(bet, reels, payout, label, bonusCard, dupCoins);
    }

    public enum DicePick { Under, Seven, Over }

    public sealed record DiceResult(int Bet, DicePick Pick, int Die1, int Die2, int Payout, bool Won, bool Doubles, string Label);

    public static DiceResult? PlayDice(PetProgress p, int bet, DicePick pick, Random random)
    {
        if (bet <= 0 || p.Coins < bet) return null;
        p.Coins -= bet;

        int d1 = random.Next(1, 7);
        int d2 = random.Next(1, 7);
        int sum = d1 + d2;
        bool doubles = d1 == d2;

        bool won = pick switch
        {
            DicePick.Under => sum < 7,
            DicePick.Seven => sum == 7,
            DicePick.Over => sum > 7,
            _ => false
        };

        int payout = 0;
        if (won)
        {
            double mult = pick == DicePick.Seven ? 5.0 : 2.0;
            if (doubles) mult += 0.5;
            payout = (int)Math.Round(bet * mult);
        }

        p.Coins += payout;
        string label = won
            ? (pick == DicePick.Seven ? "Lucky 7!" : doubles ? $"Win · Doubles ({sum})" : $"Win ({sum})")
            : $"Rolled {sum}";
        return new DiceResult(bet, pick, d1, d2, payout, won, doubles, label);
    }

    public sealed record ChestSlot(int Index, string Kind, int Coins, PetCard? Card, int DuplicateCoins);
    public sealed record ChestResult(int Cost, int PickedIndex, IReadOnlyList<ChestSlot> Chests)
    {
        public ChestSlot Picked => Chests[PickedIndex];
    }

    /// <summary>Opens one of three shuffled mystery chests: one Jackpot, one Good prize, one Mimic (empty).</summary>
    public static ChestResult? PlayChest(PetProgress p, int pickedIndex, Random random)
    {
        if (pickedIndex < 0 || pickedIndex > 2 || p.Coins < ChestPrice) return null;
        p.Coins -= ChestPrice;

        // Assign roles: 0 = jackpot, 1 = good, 2 = mimic, then shuffle into the 3 chest positions.
        int[] roles = [0, 1, 2];
        for (int i = roles.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (roles[i], roles[j]) = (roles[j], roles[i]);
        }

        var slots = new ChestSlot[3];
        for (int i = 0; i < 3; i++)
        {
            bool chosen = i == pickedIndex;
            switch (roles[i])
            {
                case 0: // Jackpot: 55% big coins (145), 45% Rare+ card
                    if (random.Next(100) < 55)
                    {
                        if (chosen) p.Coins += 145;
                        slots[i] = new ChestSlot(i, "jackpot", 145, null, 0);
                    }
                    else
                    {
                        var (card, dup) = chosen ? GrantBonusCard(p, random, PetCards.Rare) : PeekBonusCard(p, random, PetCards.Rare);
                        slots[i] = new ChestSlot(i, "jackpot", 0, card, dup);
                    }
                    break;
                case 1: // Good: 60% small coins (55), 40% card
                    if (random.Next(100) < 60)
                    {
                        if (chosen) p.Coins += 55;
                        slots[i] = new ChestSlot(i, "good", 55, null, 0);
                    }
                    else
                    {
                        var (card, dup) = chosen ? GrantBonusCard(p, random, PetCards.Common) : PeekBonusCard(p, random, PetCards.Common);
                        slots[i] = new ChestSlot(i, "good", 0, card, dup);
                    }
                    break;
                default: // Mimic / Empty
                    slots[i] = new ChestSlot(i, "mimic", 0, null, 0);
                    break;
            }
        }

        return new ChestResult(ChestPrice, pickedIndex, slots);
    }

    private static PetCard PickCardOfMinRarity(PetProgress p, Random random, string minRarity)
    {
        int minRank = PetCards.RarityRank(minRarity);
        int roll = random.Next(100);
        string rarity = minRank >= 2
            ? (roll < 22 ? PetCards.Legendary : PetCards.Epic)
            : minRank == 1
                ? (roll < 8 ? PetCards.Legendary : roll < 34 ? PetCards.Epic : PetCards.Rare)
                : (roll < 3 ? PetCards.Legendary : roll < 16 ? PetCards.Epic : roll < 50 ? PetCards.Rare : PetCards.Common);

        var pool = PetCards.Obtainable(p).Where(c => c.Rarity == rarity).ToList();
        if (pool.Count == 0) pool = PetCards.Obtainable(p).Where(c => PetCards.RarityRank(c.Rarity) >= minRank).ToList();
        if (pool.Count == 0) pool = PetCards.Obtainable(p).ToList();
        return pool[random.Next(pool.Count)];
    }

    private static (PetCard Card, int DuplicateCoins) GrantBonusCard(PetProgress p, Random random, string minRarity)
    {
        var card = PickCardOfMinRarity(p, random, minRarity);
        int dup = 0;
        if (!PetCards.AddCard(p, card.Id))
        {
            dup = PetCards.SellPrice(card);
            p.Coins += dup;
        }
        return (card, dup);
    }

    private static (PetCard Card, int DuplicateCoins) PeekBonusCard(PetProgress p, Random random, string minRarity)
        => (PickCardOfMinRarity(p, random, minRarity), 0);
}
