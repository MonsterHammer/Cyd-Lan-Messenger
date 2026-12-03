using System.Text;
using System.Text.Json;

namespace CydLan.Core;

/// <summary>A battle card. Every number is a base value; the pet's stats scale damage, block and healing.</summary>
public sealed record PetCard(string Id, string Name, int Cost, string Kind, string Element = "",
    int Damage = 0, int Hits = 1, int Block = 0, int Heal = 0, int Thorns = 0, int Burn = 0, int Weak = 0,
    int Draw = 0, int Energy = 0, bool Pierce = false, int Lifesteal = 0, bool Cleanse = false,
    string Rarity = PetCards.Common, string Art = "",
    int Parry = 0, bool Interrupt = false, int Punish = 0, bool Stun = false, bool Feint = false,
    int Poison = 0, int Sleep = 0, int Fear = 0, int Slow = 0, int Regen = 0, int Rage = 0,
    int NextEnergy = 0, int StealEnergy = 0, string OnHit = "", int Combo = 0, string Target = "")
{
    public bool TargetsEnemy => Damage > 0 || Interrupt || Burn > 0 || Weak > 0 || Poison > 0 || Sleep > 0 || Fear > 0 || Slow > 0 || StealEnergy > 0;

    public int BurnStrength => ReducedBurn(Burn);
    public int PoisonStrength => ReducedPoison(Poison);

    private static int ReducedBurn(int amount) => amount > 0 ? Math.Max(1, (int)(amount * 3L / 4)) : 0;
    private static int ReducedPoison(int amount) => amount > 0 ? Math.Max(1, amount / 2) : 0;

    public string EffectiveTarget => Target.Length > 0 ? Target : (TargetsEnemy ? PetCards.TargetFront : PetCards.TargetSelf);

    public string TargetLabel => EffectiveTarget switch
    {
        PetCards.TargetBack => "Back enemy",
        PetCards.TargetFastest => "Fastest enemy",
        PetCards.TargetLowest => "Lowest HP enemy",
        PetCards.TargetAll => "All enemies",
        PetCards.TargetAllyLowest => "Lowest HP ally",
        PetCards.TargetAllAllies => "All allies",
        PetCards.TargetSelf => "Self",
        _ => "Front enemy"
    };

    public string ShortTargetTag => EffectiveTarget switch
    {
        PetCards.TargetBack => "Back",
        PetCards.TargetFastest => "Fastest",
        PetCards.TargetLowest => "Lowest HP",
        PetCards.TargetAll => "All foes",
        PetCards.TargetAllyLowest => "Ally",
        PetCards.TargetAllAllies => "All allies",
        _ => ""
    };

    /// <summary>Short rules text built from the card's numbers.</summary>
    public string Text
    {
        get
        {
            var parts = new List<string>();
            if (ShortTargetTag.Length > 0) parts.Add(ShortTargetTag);
            if (Parry > 0) parts.Add($"Parry, hit back {Parry}");
            if (Interrupt) parts.Add("Cancel foe's non-attacks");
            if (Damage > 0) parts.Add(Hits > 1 ? $"Deal {Damage} ×{Hits}" : $"Deal {Damage}");
            if (Punish > 0) parts.Add($"+{Punish} vs block");
            if (Combo > 0) parts.Add($"Combo +{Combo}");
            if (Pierce) parts.Add("ignores block");
            if (Feint) parts.Add("can't be parried");
            if (Stun) parts.Add("Stun");
            if (Lifesteal > 0) parts.Add(Lifesteal >= 100 ? "heal that much" : $"heal {Lifesteal}% of it");
            if (Block > 0) parts.Add($"Block {Block}");
            if (Thorns > 0) parts.Add($"Thorns {Thorns}");
            if (Heal > 0) parts.Add($"Heal {Heal}");
            if (BurnStrength > 0) parts.Add($"Burn {BurnStrength}");
            if (Weak > 0) parts.Add(Weak > 1 ? $"Weaken {Weak} rounds" : "Weaken");
            if (PoisonStrength > 0) parts.Add($"Poison {PoisonStrength}");
            if (Sleep > 0) parts.Add(Sleep > 1 ? $"Sleep {Sleep} rounds" : "Sleep");
            if (Fear > 0) parts.Add(Fear > 1 ? $"Fear {Fear}" : "Fear");
            if (Slow > 0) parts.Add(Slow > 1 ? $"Slow {Slow} rounds" : "Slow");
            if (Regen > 0) parts.Add($"Regen {Regen}");
            if (Rage > 0) parts.Add(Rage > 1 ? $"Rage {Rage} rounds" : "Rage");
            if (Cleanse) parts.Add("Cleanse");
            if (Draw > 0) parts.Add(Draw > 1 ? $"Draw {Draw}" : "Draw 1");
            if (Energy > 0) parts.Add($"+{Energy} energy");
            if (NextEnergy > 0) parts.Add($"Next +{NextEnergy} energy");
            if (StealEnergy > 0) parts.Add($"Steal {StealEnergy} energy");
            if (OnHit.Length > 0) parts.Add("If hit: " + DescribeOnHit());
            return string.Join(" · ", parts);
        }
    }

    public static (string Kind, int Amount) ParseTrap(string spec)
    {
        int colon = spec.IndexOf(':');
        return colon > 0 && int.TryParse(spec.AsSpan(colon + 1), out int n) ? (spec[..colon], n) : (spec, 1);
    }

    public static (string Kind, int Amount) TrapEffect(string spec)
    {
        var (kind, amount) = ParseTrap(spec);
        return (kind, kind switch { "burn" => ReducedBurn(amount), "poison" => ReducedPoison(amount), _ => amount });
    }

    private string DescribeOnHit()
    {
        var (kind, amount) = TrapEffect(OnHit);
        return kind switch
        {
            "burn" => $"Burn {amount}",
            "poison" => $"Poison {amount}",
            "weak" => amount > 1 ? $"Weaken {amount}" : "Weaken",
            "slow" => amount > 1 ? $"Slow {amount}" : "Slow",
            "fear" => amount > 1 ? $"Fear {amount}" : "Fear",
            "energy" => $"+{amount} energy next",
            _ => OnHit
        };
    }

    /// <summary>The icon sheet and cell for <see cref="Art"/> ("fire:12" → ("fire", 12)).</summary>
    public (string Sheet, int Index) ArtCell
    {
        get
        {
            int colon = Art.IndexOf(':');
            return colon > 0 && int.TryParse(Art.AsSpan(colon + 1), out int i) ? (Art[..colon], i) : ("", -1);
        }
    }
}

/// <summary>Cards, collections, 3-pet squad decks, the daily shop and drops for 3v3 companion card battles.</summary>
public static partial class PetCards
{
    /// <summary>Most heal cards a world or tournament enemy unit carries.</summary>
    public const int EnemyHealCards = 2;

    public const string TargetFront = "front", TargetBack = "back", TargetFastest = "fastest", TargetLowest = "lowest", TargetAll = "all";
    public const string TargetSelf = "self", TargetAllyLowest = "ally_lowest", TargetAllAllies = "all_allies";

    public const int SquadSize = 3, PetDeckSize = 6, DeckSize = SquadSize * PetDeckSize;
    public const int StartEnergy = 3, EnergyPerRound = 3, MaxEnergy = 8, HandSize = 6, DrawPerRound = 3, MaxHand = 8, MaxRounds = 30;
    public const int MaxCopies = 2, MaxOwned = 9, ShopSlots = 6;
    /// <summary>Share (in percent) of rare-and-up cards that a given install can never get, so trading has a reason to exist.</summary>
    public const int NeverDropPercent = 20;

    private static readonly Dictionary<string, PetCard> CardById = Cards.ToDictionary(c => c.Id);

    public static PetCard CardOf(string id) => CardById.TryGetValue(id, out var c) ? c : CardById["strike"];
    public static bool IsCard(string? id) => id is not null && CardById.ContainsKey(id);
    public static int RarityRank(string rarity) => rarity switch { Legendary => 3, Epic => 2, Rare => 1, _ => 0 };
    public static int CopyLimit(PetCard card) => card.Rarity == Legendary ? 1 : MaxCopies;
    public static int Price(PetCard card) => card.Rarity switch { Legendary => 900, Epic => 320, Rare => 120, _ => 40 };

    private static ulong Mix(long seed, string text)
    {
        ulong h = 1469598103934665603UL ^ (ulong)seed;
        foreach (char ch in text) { h ^= ch; h *= 1099511628211UL; }
        return new BattleRng(h).Next();
    }

    /// <summary>Cards this install will never find in drops or the shop (only by trading). Commons are always obtainable.</summary>
    public static bool NeverDrops(PetProgress p, string id) =>
        CardById.TryGetValue(id, out var c) && c.Rarity != Common && (int)(Mix(p.Seed, "lock:" + id) % 100) < NeverDropPercent;

    public static IEnumerable<PetCard> Obtainable(PetProgress p) => Cards.Where(c => !NeverDrops(p, c.Id));

    public static int Owned(PetProgress p, string id) => p.Cards.TryGetValue(id, out int n) ? n : 0;
    public static int TotalOwned(PetProgress p) => p.Cards.Values.Sum();
    public static int InPetDeck(PetProgress p, int petIndex, string id) => PetAt(p, petIndex).Deck.Count(c => c == id);
    public static int InDeck(PetProgress p, string id) => p.Squad is { Count: > 0 } ? p.Squad.Sum(m => m.Deck.Count(c => c == id)) : p.Deck.Count(c => c == id);
    public static int TotalInDeck(PetProgress p) => p.Squad is { Count: > 0 } ? p.Squad.Sum(m => m.Deck.Count) : p.Deck.Count;
    public static int SellPrice(PetCard card) => Price(card) / 2;
    public static bool CanSell(PetProgress p, string id) => IsCard(id) && Owned(p, id) > 0 && TotalOwned(p) > DeckSize;

    public static bool AddCard(PetProgress p, string id)
    {
        if (!IsCard(id) || Owned(p, id) >= MaxOwned) return false;
        p.Cards[id] = Owned(p, id) + 1;
        return true;
    }

    private static void TrimCardFromSquad(PetProgress p, string id)
    {
        EnsureSquad(p);
        int owned = Owned(p, id);
        int limit = CopyLimit(CardOf(id));
        for (int i = 0; i < p.Squad.Count; i++)
            while (p.Squad[i].Deck.Count(c => c == id) > limit) p.Squad[i].Deck.Remove(id);
        for (int i = p.Squad.Count - 1; i >= 0 && InDeck(p, id) > owned; i--)
            while (InDeck(p, id) > owned && p.Squad[i].Deck.Remove(id)) { }
        SyncFlatDeck(p);
    }

    /// <summary>Sells one copy of <paramref name="id"/> for half price, keeping at least <see cref="DeckSize"/> cards.</summary>
    public static int SellCard(PetProgress p, string id)
    {
        if (!CanSell(p, id)) return 0;
        var card = CardOf(id);
        int left = Owned(p, id) - 1;
        if (left <= 0) p.Cards.Remove(id); else p.Cards[id] = left;
        TrimCardFromSquad(p, id);
        int coins = SellPrice(card);
        p.Coins += coins;
        return coins;
    }

    /// <summary>Why a trade can't go ahead for this player, or null when it can.</summary>
    public static string? TradeProblem(PetProgress p, string? giveId, string? takeId)
    {
        if (giveId is null && takeId is null) return "No cards offered";
        if (giveId is not null && (!IsCard(giveId) || Owned(p, giveId) <= 0)) return "Card unavailable";
        if (takeId is not null && !IsCard(takeId)) return "Card unavailable";
        if (takeId is not null && takeId != giveId && Owned(p, takeId) >= MaxOwned) return "Cannot hold more than " + MaxOwned;
        if (giveId is not null && takeId is null && TotalOwned(p) <= DeckSize) return $"Need more than {DeckSize} cards to give one away";
        return null;
    }

    /// <summary>A trade needs at least one card; either side may offer nothing, making it a gift.</summary>
    public static bool CanTrade(PetProgress p, string? giveId, string? takeId) => TradeProblem(p, giveId, takeId) is null;

    /// <summary>Gives one owned copy of <paramref name="giveId"/> (if any) and receives one copy of <paramref name="takeId"/> (if any).</summary>
    public static bool TradeCards(PetProgress p, string? giveId, string? takeId)
    {
        if (!CanTrade(p, giveId, takeId)) return false;
        if (giveId == takeId) return true;
        if (giveId is not null)
        {
            int left = Owned(p, giveId) - 1;
            if (left <= 0) p.Cards.Remove(giveId); else p.Cards[giveId] = left;
            TrimCardFromSquad(p, giveId);
        }
        if (takeId is not null) p.Cards[takeId] = Owned(p, takeId) + 1;
        return true;
    }

    // ── Squad & starting collection ──────────────────────────────────────

    /// <summary>Returns squad slot 0..2, initializing a 3-pet squad if missing.</summary>
    public static PetMember PetAt(PetProgress p, int index)
    {
        EnsureSquad(p);
        return p.Squad[Math.Clamp(index, 0, SquadSize - 1)];
    }

    private static (int Power, int Guard, int Speed, int Vitality) RollSeededBase(BattleRng rng)
    {
        int[] v = [PetGame.BaseStatMin, PetGame.BaseStatMin, PetGame.BaseStatMin, PetGame.BaseStatMin];
        for (int left = PetGame.BaseTotal - 4 * PetGame.BaseStatMin; left > 0;)
        {
            int k = rng.Below(4);
            if (v[k] >= PetGame.BaseStatMax) continue;
            v[k]++; left--;
        }
        return (v[0], v[1], v[2], v[3]);
    }

    /// <summary>Guarantees the progress has exactly 3 valid <see cref="PetMember"/> slots.</summary>
    public static void EnsureSquad(PetProgress p)
    {
        p.Squad ??= [];
        long seed = p.Seed != 0 ? p.Seed : 1;
        int el0 = PetGame.Wheel.ToList().IndexOf(PetGame.NormalizeElement(p.Element));
        if (el0 < 0) el0 = 0;

        while (p.Squad.Count < SquadSize)
        {
            int i = p.Squad.Count;
            if (i == 0)
            {
                p.Squad.Add(new PetMember
                {
                    Name = PetGame.DefaultPetName(0),
                    Element = PetGame.NormalizeElement(p.Element),
                    BasePower = p.BasePower, BaseGuard = p.BaseGuard, BaseSpeed = p.BaseSpeed, BaseVitality = p.BaseVitality,
                    Power = p.Power, Guard = p.Guard, Speed = p.Speed, Vitality = p.Vitality,
                    OnScreen = true
                });
            }
            else
            {
                var rng = new BattleRng(Mix(seed, "member:" + i));
                var (bp, bg, bs, bv) = RollSeededBase(rng);
                string el = PetGame.Wheel[(el0 + i * 2) % PetGame.Wheel.Count];
                p.Squad.Add(new PetMember
                {
                    Name = PetGame.DefaultPetName(i),
                    Element = el,
                    BasePower = bp, BaseGuard = bg, BaseSpeed = bs, BaseVitality = bv,
                    OnScreen = false
                });
            }
        }
        if (p.Squad.Count > SquadSize) p.Squad.RemoveRange(SquadSize, p.Squad.Count - SquadSize);
        for (int i = 0; i < SquadSize; i++)
        {
            var m = p.Squad[i];
            if (string.IsNullOrWhiteSpace(m.Name)) m.Name = PetGame.DefaultPetName(i);
            m.Element = PetGame.NormalizeElement(m.Element);
            m.Power = Math.Max(0, m.Power); m.Guard = Math.Max(0, m.Guard); m.Speed = Math.Max(0, m.Speed); m.Vitality = Math.Max(0, m.Vitality);
            if (!PetGame.ValidBase(m.BasePower, m.BaseGuard, m.BaseSpeed, m.BaseVitality))
                m.BasePower = m.BaseGuard = m.BaseSpeed = m.BaseVitality = PetGame.EvenStat;
            if (PetGame.SpentPoints(m) > PetGame.PointBudget(p.Level)) m.Power = m.Guard = m.Speed = m.Vitality = 0;
            m.Deck ??= [];
            m.PetCode ??= "";
        }
    }

    public static void SyncFlatDeck(PetProgress p)
    {
        p.Deck = p.Squad.SelectMany(m => m.Deck).ToList();
    }

    /// <summary>The random starter set of <see cref="DeckSize"/> cards every install starts with.</summary>
    public static List<string> Starter(long seed)
    {
        var rng = new BattleRng(Mix(seed, "starter"));
        var deck = new List<string> { "strike", "strike", "guard", "guard" };
        var commons = Cards.Where(c => c.Rarity == Common && c.Id is not ("strike" or "guard")).ToList();
        var rares = Cards.Where(c => c.Rarity == Rare).ToList();
        void Take(List<PetCard> pool)
        {
            for (int tries = 0; tries < 200; tries++)
            {
                var card = pool[rng.Below(pool.Count)];
                if (deck.Count(c => c == card.Id) >= CopyLimit(card)) continue;
                deck.Add(card.Id);
                return;
            }
        }
        for (int i = 0; i < 2; i++) Take(rares);
        var attacks = commons.Where(c => c.Damage > 0).ToList();
        while (deck.Count(c => CardOf(c).Damage > 0) < 9) Take(attacks);
        while (deck.Count < DeckSize) Take(commons);
        return deck;
    }

    /// <summary>Gives a new install its seed, starter cards, 3-pet squad and per-pet decks.</summary>
    public static void EnsureStarted(PetProgress p, Random random)
    {
        if (p.Seed == 0)
        {
            p.Seed = random.NextInt64(1, long.MaxValue);
            if (p.Cards.Count == 0) p.Element = PetGame.RollElement(random);
        }
        if (p.Cards.Count == 0)
            foreach (var id in Starter(p.Seed)) p.Cards[id] = Owned(p, id) + 1;
        EnsureSquad(p);
        if (p.Squad.All(m => m.Deck.Count == 0))
            AutoSquadDecks(p);
        else
            SyncFlatDeck(p);
    }

    public static void Normalize(PetProgress p)
    {
        p.Cards = (p.Cards ?? []).Where(kv => IsCard(kv.Key) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => Math.Min(kv.Value, MaxOwned));
        EnsureSquad(p);
        var usedTotal = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var m in p.Squad)
        {
            var clean = new List<string>();
            foreach (var id in m.Deck)
            {
                if (!IsCard(id) || clean.Count >= PetDeckSize) continue;
                int limit = CopyLimit(CardOf(id));
                int used = usedTotal.GetValueOrDefault(id);
                if (clean.Count(c => c == id) >= limit || used >= Owned(p, id)) continue;
                clean.Add(id);
                usedTotal[id] = used + 1;
            }
            m.Deck = clean;
        }
        // Migrate an old single-deck save into the 3-pet squad if all 3 pet decks are empty.
        if (p.Squad.All(m => m.Deck.Count == 0) && p.Cards.Count > 0)
            AutoSquadDecks(p);
        else
            SyncFlatDeck(p);
        p.ShopDay ??= "";
        p.ShopBought = (p.ShopBought ?? []).Where(i => i is >= 0 and < ShopSlots).Distinct().ToList();
        p.CardWins = Math.Max(0, p.CardWins); p.CardLosses = Math.Max(0, p.CardLosses);
    }

    // ── Deck building (per-pet 6-card decks) ─────────────────────────────

    public static bool PetDeckReady(PetProgress p, int petIndex) => PetAt(p, petIndex).Deck.Count == PetDeckSize;
    public static bool DeckReady(PetProgress p) => p.Squad is { Count: SquadSize } && p.Squad.All(m => m.Deck.Count == PetDeckSize);

    /// <summary>Copies of a card this pet can hold given the card's copy limit and copies unused by other pets.</summary>
    public static int PetDeckRoom(PetProgress p, int petIndex, string id)
    {
        if (!IsCard(id)) return 0;
        int here = InPetDeck(p, petIndex, id);
        int usedElsewhere = InDeck(p, id) - here;
        int available = Math.Max(0, Owned(p, id) - usedElsewhere);
        return Math.Min(available, CopyLimit(CardOf(id)));
    }

    public static int DeckRoom(PetProgress p, string id) => IsCard(id) ? Math.Min(Owned(p, id), CopyLimit(CardOf(id))) : 0;

    public static bool CanAddToPetDeck(PetProgress p, int petIndex, string id)
    {
        var pet = PetAt(p, petIndex);
        return IsCard(id) && pet.Deck.Count < PetDeckSize && InPetDeck(p, petIndex, id) < PetDeckRoom(p, petIndex, id);
    }

    public static bool AddToPetDeck(PetProgress p, int petIndex, string id)
    {
        if (!CanAddToPetDeck(p, petIndex, id)) return false;
        PetAt(p, petIndex).Deck.Add(id);
        SyncFlatDeck(p);
        return true;
    }

    public static bool RemoveFromPetDeck(PetProgress p, int petIndex, string id)
    {
        if (!PetAt(p, petIndex).Deck.Remove(id)) return false;
        SyncFlatDeck(p);
        return true;
    }

    public static bool SwapInPetDeck(PetProgress p, int petIndex, string outId, string inId)
    {
        var pet = PetAt(p, petIndex);
        if (outId == inId || InPetDeck(p, petIndex, outId) == 0 || !IsCard(inId) || InPetDeck(p, petIndex, inId) >= PetDeckRoom(p, petIndex, inId)) return false;
        pet.Deck[pet.Deck.IndexOf(outId)] = inId;
        SyncFlatDeck(p);
        return true;
    }

    public static bool CanAddToDeck(PetProgress p, string id) => Enumerable.Range(0, SquadSize).Any(i => CanAddToPetDeck(p, i, id));
    public static bool AddToDeck(PetProgress p, string id)
    {
        for (int i = 0; i < SquadSize; i++) if (AddToPetDeck(p, i, id)) return true;
        return false;
    }
    public static bool RemoveFromDeck(PetProgress p, string id)
    {
        for (int i = SquadSize - 1; i >= 0; i--) if (RemoveFromPetDeck(p, i, id)) return true;
        return false;
    }
    public static bool SwapInDeck(PetProgress p, string outId, string inId) => SwapInPetDeck(p, 0, outId, inId);

    /// <summary>Automatically builds balanced 6-card decks for all 3 pets from the shared collection.</summary>
    public static void AutoSquadDecks(PetProgress p)
    {
        EnsureSquad(p);
        foreach (var m in p.Squad) m.Deck.Clear();
        var remaining = p.Cards.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
        int Score(PetMember m, PetCard c, int role)
        {
            string el = PetGame.NormalizeElement(m.Element);
            int s = RarityRank(c.Rarity) * 10 + (c.Element == el ? 8 : c.Element.Length == 0 ? 3 : 0) - Math.Max(0, c.Cost - 2) * 3;
            // Front favours defence/thorns/heal; Back favours damage/combo.
            if (role == 0 && (c.Block > 0 || c.Thorns > 0 || c.Heal > 0 || c.Parry > 0)) s += 4;
            if (role == 2 && c.Damage > 0) s += 4;
            return s;
        }
        bool TryPick(int slot, Func<PetCard, bool> match)
        {
            var m = p.Squad[slot];
            if (m.Deck.Count >= PetDeckSize) return false;
            var best = remaining
                .Where(kv => kv.Value > 0 && IsCard(kv.Key))
                .Select(kv => CardOf(kv.Key))
                .Where(c => match(c) && m.Deck.Count(x => x == c.Id) < CopyLimit(c))
                .OrderByDescending(c => Score(m, c, slot) - m.Deck.Count(x => x == c.Id) * 3)
                .ThenBy(c => c.Cost)
                .ThenBy(c => c.Id, StringComparer.Ordinal)
                .FirstOrDefault();
            if (best is null) return false;
            m.Deck.Add(best.Id);
            remaining[best.Id]--;
            return true;
        }
        // Round-robin so all 3 pets get strong cards, attacks, and role coverage.
        for (int r = 0; r < 3; r++) for (int s = 0; s < SquadSize; s++) TryPick(s, c => c.Damage > 0);
        for (int s = 0; s < SquadSize; s++) TryPick(s, c => c.Kind is "defend" or "counter");
        for (int s = 0; s < SquadSize; s++) TryPick(s, c => c.Kind == "heal");
        for (int r = 0; r < PetDeckSize; r++) for (int s = 0; s < SquadSize; s++) TryPick(s, c => c.Kind != "heal");
        for (int r = 0; r < PetDeckSize; r++) for (int s = 0; s < SquadSize; s++) TryPick(s, _ => true);
        SyncFlatDeck(p);
    }

    public static List<string> AutoDeck(PetProgress p)
    {
        AutoSquadDecks(p);
        return p.Deck.ToList();
    }

    // ── Daily shop ───────────────────────────────────────────────────────

    public sealed record ShopOffer(int Slot, PetCard Card, int Price, bool Bought);

    private static PetCard RollRarity(BattleRng rng, IReadOnlyList<PetCard> pool, int luck)
    {
        int roll = rng.Below(100);
        int legendary = Math.Clamp(2 + luck / 10, 2, 8), epic = Math.Clamp(10 + luck / 4, 10, 22), rare = 32;
        string rarity = roll < legendary ? Legendary : roll < legendary + epic ? Epic : roll < legendary + epic + rare ? Rare : Common;
        var tier = pool.Where(c => c.Rarity == rarity).ToList();
        if (tier.Count == 0) tier = pool.ToList();
        return tier[rng.Below(tier.Count)];
    }

    /// <summary>Today's six offers. Same for the whole day on this install, never a card this install can't get.</summary>
    public static IReadOnlyList<ShopOffer> Shop(PetProgress p, string day)
    {
        if (p.ShopDay != day) { p.ShopDay = day; p.ShopBought.Clear(); }
        var pool = Obtainable(p).ToList();
        var rng = new BattleRng(Mix(p.Seed, "shop:" + day));
        var offers = new List<ShopOffer>();
        var seen = new HashSet<string>();
        for (int slot = 0; offers.Count < ShopSlots && slot < 60; slot++)
        {
            var card = RollRarity(rng, pool, Math.Min(p.Level, 100));
            if (!seen.Add(card.Id)) continue;
            int i = offers.Count;
            offers.Add(new ShopOffer(i, card, Price(card), p.ShopBought.Contains(i)));
        }
        return offers;
    }

    public static bool BuyFromShop(PetProgress p, string day, int slot)
    {
        var offers = Shop(p, day);
        if (slot < 0 || slot >= offers.Count || offers[slot].Bought || p.Coins < offers[slot].Price || Owned(p, offers[slot].Card.Id) >= MaxOwned) return false;
        p.Coins -= offers[slot].Price;
        AddCard(p, offers[slot].Card.Id);
        p.ShopBought.Add(slot);
        return true;
    }

    // ── Spin raffle ──────────────────────────────────────────────────────

    public const int SpinPrice = 80;
    public sealed record RaffleResult(PetCard Card, int DuplicateCoins);

    /// <summary>Spends <see cref="SpinPrice"/> coins to win a random card from the full catalog.</summary>
    public static RaffleResult? SpinRaffle(PetProgress p, Random random)
    {
        if (p.Coins < SpinPrice) return null;
        p.Coins -= SpinPrice;
        int roll = random.Next(100);
        string rarity = roll < 4 ? Legendary : roll < 17 ? Epic : roll < 50 ? Rare : Common;
        var tier = Cards.Where(c => c.Rarity == rarity && Owned(p, c.Id) < MaxOwned).ToList();
        if (tier.Count == 0) tier = Cards.Where(c => Owned(p, c.Id) < MaxOwned).ToList();
        if (tier.Count == 0) tier = Cards.Where(c => c.Rarity == rarity).ToList();
        var card = tier[random.Next(tier.Count)];
        if (AddCard(p, card.Id)) return new(card, 0);
        int refund = SellPrice(card);
        p.Coins += refund;
        return new(card, refund);
    }

    // ── Drops ────────────────────────────────────────────────────────────

    /// <summary>A card found after a world fight: likelier on wins and bosses, better on later stages.</summary>
    public static PetCard? RollDrop(PetProgress p, Random random, int stage, bool boss, bool won)
    {
        int chance = won ? (boss ? 80 : 30) : 8;
        if (random.Next(100) >= chance) return null;
        var pool = Obtainable(p).ToList();
        return RollRarity(new BattleRng((ulong)random.NextInt64()), pool, stage + (boss ? 20 : 0));
    }

    // ── 3-pet Loadouts ───────────────────────────────────────────────────

    public const int MaxLoadoutChars = 2048;

    public sealed record UnitLoadout(string Name, string PetCode, string Element, int MaxHp, int Power, int Guard, int Speed, IReadOnlyList<string> Deck, int Vitality = 0);

    public sealed record Loadout(string Name, int Level, IReadOnlyList<UnitLoadout> Units)
    {
        public string PetCode => Units.Count > 0 ? Units[0].PetCode : "";
        public string Element => Units.Count > 0 ? Units[0].Element : "blaze";
    }

    public static int TotalPower(PetMember m) => m.BasePower + m.Power;
    public static int TotalGuard(PetMember m) => m.BaseGuard + m.Guard;
    public static int TotalSpeed(PetMember m) => m.BaseSpeed + m.Speed;
    public static int TotalVitality(PetMember m) => m.BaseVitality + m.Vitality;

    public static int TotalPower(PetProgress p) => TotalPower(PetAt(p, 0));
    public static int TotalGuard(PetProgress p) => TotalGuard(PetAt(p, 0));
    public static int TotalSpeed(PetProgress p) => TotalSpeed(PetAt(p, 0));
    public static int TotalVitality(PetProgress p) => TotalVitality(PetAt(p, 0));

    /// <summary>Per-pet HP from vitality for 3v3 battles.</summary>
    public static int MaxHpFor(int vitality) => 42 + Math.Max(0, vitality) * 4;

    public static Loadout LoadoutFor(PetProgress p, string teamName, IReadOnlyList<string> petCodes)
    {
        EnsureSquad(p);
        var starter = Starter(p.Seed);
        var units = new List<UnitLoadout>(SquadSize);
        for (int i = 0; i < SquadSize; i++)
        {
            var m = p.Squad[i];
            int vit = TotalVitality(m);
            string code = i < petCodes.Count && petCodes[i].Length > 0 ? petCodes[i] : m.PetCode;
            var deck = m.Deck.Count == PetDeckSize
                ? m.Deck.ToList()
                : starter.Skip(i * PetDeckSize).Take(PetDeckSize).ToList();
            units.Add(new UnitLoadout(
                string.IsNullOrWhiteSpace(m.Name) ? PetGame.DefaultPetName(i) : m.Name,
                code,
                PetGame.NormalizeElement(m.Element),
                MaxHpFor(vit),
                TotalPower(m),
                TotalGuard(m),
                TotalSpeed(m),
                deck,
                vit));
        }
        return new(teamName, p.Level, units);
    }

    /// <summary>Stat-scaled value: each stat point adds 4%, rounded to the nearest integer (0 stat leaves value exact).</summary>
    public static int Scale(int value, int stat) => value <= 0 || stat <= 0 ? value : value + (value * stat + 12) / 25;

    private sealed class WireUnit
    {
        public string N { get; set; } = "";
        public string C { get; set; } = "";
        public string E { get; set; } = "blaze";
        public int P { get; set; }
        public int G { get; set; }
        public int S { get; set; }
        public int V { get; set; }
        public string D { get; set; } = "";
    }

    private sealed class WireLoadout
    {
        public string N { get; set; } = "";
        public int L { get; set; } = 1;
        public List<WireUnit> U { get; set; } = [];
    }

    public static UnitLoadout SanitizeUnit(UnitLoadout u, int slot)
    {
        string name = new string((u.Name ?? "").Trim().Where(ch => !char.IsControl(ch)).Take(24).ToArray());
        if (name.Length == 0) name = PetGame.DefaultPetName(slot);
        string code = CompanionProfileCodec.SanitizeWireCode(u.PetCode);
        int maxStat = PetGame.BaseStatMax + PetGame.MaxBonusPoints;
        int p = Math.Clamp(u.Power, PetGame.BaseStatMin, maxStat);
        int g = Math.Clamp(u.Guard, PetGame.BaseStatMin, maxStat);
        int s = Math.Clamp(u.Speed, PetGame.BaseStatMin, maxStat);
        int v = Math.Clamp(u.Vitality > 0 ? u.Vitality : Math.Max(PetGame.BaseStatMin, (u.MaxHp - 42) / 4), PetGame.BaseStatMin, maxStat);
        if (p + g + s + v > PetGame.BaseTotal + PetGame.MaxBonusPoints)
            p = g = s = v = PetGame.EvenStat;
        var deck = new List<string>();
        foreach (var id in u.Deck ?? [])
            if (IsCard(id) && deck.Count < PetDeckSize && deck.Count(c => c == id) < CopyLimit(CardOf(id))) deck.Add(id);
        if (deck.Count < PetDeckSize)
        {
            foreach (var fallback in Starter(slot + 1))
                if (deck.Count < PetDeckSize && deck.Count(c => c == fallback) < CopyLimit(CardOf(fallback))) deck.Add(fallback);
            while (deck.Count < PetDeckSize) deck.Add("strike");
        }
        return new(name, code, PetGame.NormalizeElement(u.Element), MaxHpFor(v), p, g, s, deck, v);
    }

    public static Loadout SanitizeLoadout(Loadout l)
    {
        string name = new string((l.Name ?? "").Trim().Where(ch => !char.IsControl(ch)).Take(40).ToArray());
        var units = new List<UnitLoadout>(SquadSize);
        for (int i = 0; i < SquadSize; i++)
        {
            var src = i < (l.Units?.Count ?? 0) ? l.Units![i] : new UnitLoadout(PetGame.DefaultPetName(i), "", PetGame.Wheel[i], MaxHpFor(PetGame.EvenStat), PetGame.EvenStat, PetGame.EvenStat, PetGame.EvenStat, Starter(i + 1).Take(PetDeckSize).ToList(), PetGame.EvenStat);
            units.Add(SanitizeUnit(src, i));
        }
        return new(name, Math.Clamp(l.Level, 1, PetGame.MaxLevel), units);
    }

    public static string EncodeLoadout(Loadout loadout)
    {
        var s = SanitizeLoadout(loadout);
        var wire = new WireLoadout
        {
            N = s.Name,
            L = s.Level,
            U = s.Units.Select(u => new WireUnit { N = u.Name, C = u.PetCode, E = u.Element, P = u.Power, G = u.Guard, S = u.Speed, V = u.Vitality, D = string.Join(',', u.Deck) }).ToList()
        };
        string json = JsonSerializer.Serialize(wire);
        if (json.Length > MaxLoadoutChars)
        {
            foreach (var u in wire.U) u.C = "";
            json = JsonSerializer.Serialize(wire);
        }
        return json;
    }

    public static Loadout? DecodeLoadout(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxLoadoutChars) return null;
        try
        {
            var w = JsonSerializer.Deserialize<WireLoadout>(json);
            if (w is null || w.U is not { Count: > 0 }) return null;
            var units = w.U.Select((u, i) => new UnitLoadout(
                u.N, u.C, u.E, MaxHpFor(u.V), u.P, u.G, u.S,
                (u.D ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries), u.V)).ToList();
            return SanitizeLoadout(new(w.N, w.L, units));
        }
        catch (JsonException) { return null; }
    }
}

public sealed record CardEvent(int Actor, string Kind, string Card, int Amount = 0, int TypePercent = 100, int Unit = 0, int SourceSide = -1, int SourceUnit = -1);

/// <summary>
/// A 3v3 Axie-style card battle. Each round all living pets act in Speed order (Fastest → Slowest); on each pet's
/// turn, its queued cards execute strictly in the exact 1 → 2 → 3 → 4 order the player lined them up, with zero
/// auto-aligning. Deterministic for a given seed and choices.
/// </summary>
public sealed class CardBattle
{
    public const string RulesVersion = "8";
    public const int BurnDecay = 2, PoisonDecay = 1;
    public const int FearDamagePercent = 50, WeakDamagePercent = 85;

    public sealed record HandCard(int Unit, string CardId);

    public sealed class Stack
    {
        public required string Source { get; init; }
        public int Amount { get; set; }
    }

    public sealed class UnitState
    {
        public required int Index { get; init; }
        public required PetCards.UnitLoadout Loadout { get; init; }
        public int Hp { get; set; }
        public bool Alive => Hp > 0;
        public int Block { get; set; }
        public int Thorns { get; set; }
        public List<Stack> Regens { get; } = [];
        internal Stack? BurnEffect, PoisonEffect;
        public int Burn { get => BurnEffect?.Amount ?? 0; set => BurnEffect = UnattributedStatus(value); }
        public int Weak { get; set; }
        public int Poison
        {
            get => PoisonEffect?.Amount ?? 0;
            set
            {
                PoisonEffect = UnattributedStatus(value);
                HitWhilePoisoned = false;
            }
        }
        public int Sleep { get; set; }
        public int Fear { get; set; }
        public int Slow { get; set; }
        public int Regen { get => Regens.Sum(x => x.Amount); set => Reset(Regens, value); }
        public int Rage { get; set; }
        public int Fatigue { get; set; }
        internal bool HealedThisRound, SleepFresh, SlowFresh, WeakFresh, RageFresh, HitWhilePoisoned;
        public List<string> Parries { get; } = [];
        public List<(string Card, string Spec)> Traps { get; } = [];

        private static void Reset(List<Stack> stacks, int total)
        {
            stacks.Clear();
            if (UnattributedStatus(total) is { } status) stacks.Add(status);
        }

        private static Stack? UnattributedStatus(int amount) => amount > 0 ? new Stack { Source = "", Amount = amount } : null;

        public static int From(List<Stack> stacks, string source) => stacks.FirstOrDefault(x => x.Source == source)?.Amount ?? 0;
        internal static void Refresh(List<Stack> stacks, string source, int amount)
        {
            if (amount <= 0) return;
            if (stacks.FirstOrDefault(x => x.Source == source) is { } own) own.Amount = Math.Max(own.Amount, amount);
            else stacks.Add(new Stack { Source = source, Amount = amount });
        }
    }

    public sealed class Side
    {
        public required PetCards.Loadout Loadout { get; init; }
        public required UnitState[] Units { get; init; }
        public int Energy { get; set; }
        public int NextEnergy { get; set; }
        public int EnergyDrain { get; set; }
        public List<HandCard> DrawPile { get; } = [];
        public List<HandCard> Hand { get; } = [];
        public List<HandCard> Discard { get; } = [];

        public UnitState? FrontAlive => Units.FirstOrDefault(u => u.Alive);
        public int AliveCount => Units.Count(u => u.Alive);
        public int TotalHp => Units.Sum(u => u.Hp);
        public int TotalMaxHp => Units.Sum(u => u.Loadout.MaxHp);
    }

    private readonly BattleRng rng;
    public Side[] Sides { get; }
    public int Round { get; private set; }
    public bool Over { get; private set; }
    public int Winner { get; private set; } = -1;
    /// <summary>Exact Speed turn order for the upcoming round so the UI can display it before cards are locked in.</summary>
    public IReadOnlyList<(int Side, int Unit)> TurnOrder { get; private set; } = [];

    public CardBattle(PetCards.Loadout first, PetCards.Loadout second, ulong seed)
    {
        rng = new BattleRng(seed);
        Sides = [Make(PetCards.SanitizeLoadout(first)), Make(PetCards.SanitizeLoadout(second))];
        foreach (var s in Sides)
        {
            Shuffle(s.DrawPile);
            s.Energy = PetCards.StartEnergy;
            Draw(s, PetCards.HandSize);
        }
        RollTurnOrder();
    }

    private static Side Make(PetCards.Loadout l)
    {
        var units = l.Units.Select((u, i) => new UnitState { Index = i, Loadout = u, Hp = u.MaxHp }).ToArray();
        var s = new Side { Loadout = l, Units = units };
        for (int i = 0; i < units.Length; i++)
            foreach (var id in units[i].Loadout.Deck)
                s.DrawPile.Add(new HandCard(i, id));
        return s;
    }

    private void Shuffle(List<HandCard> cards)
    {
        for (int i = cards.Count - 1; i > 0; i--) { int j = rng.Below(i + 1); (cards[i], cards[j]) = (cards[j], cards[i]); }
    }

    private void RollTurnOrder()
    {
        var entries = new List<(int Side, int Unit, int Slowed, int Speed, int Hp, ulong Tie)>();
        for (int side = 0; side < 2; side++)
            for (int u = 0; u < Sides[side].Units.Length; u++)
            {
                var unit = Sides[side].Units[u];
                if (!unit.Alive) continue;
                entries.Add((side, u, unit.Slow > 0 ? 1 : 0, unit.Loadout.Speed, unit.Hp, rng.Next()));
            }
        TurnOrder = entries
            .OrderBy(e => e.Slowed)
            .ThenByDescending(e => e.Speed)
            .ThenByDescending(e => e.Hp)
            .ThenBy(e => e.Tie)
            .Select(e => (e.Side, e.Unit))
            .ToList();
    }

    private void Draw(Side s, int count)
    {
        for (int i = 0; i < count && s.Hand.Count < PetCards.MaxHand; i++)
        {
            if (s.DrawPile.Count == 0)
            {
                if (s.Discard.Count == 0) return;
                s.DrawPile.AddRange(s.Discard); s.Discard.Clear(); Shuffle(s.DrawPile);
            }
            while (s.DrawPile.Count > 0)
            {
                var card = s.DrawPile[^1];
                s.DrawPile.RemoveAt(s.DrawPile.Count - 1);
                if (!s.Units[card.Unit].Alive) continue;
                s.Hand.Add(card);
                break;
            }
        }
    }

    private void PurgeUnitCards(int side, int unitIndex)
    {
        var s = Sides[side];
        s.Hand.RemoveAll(c => c.Unit == unitIndex);
        s.DrawPile.RemoveAll(c => c.Unit == unitIndex);
        s.Discard.RemoveAll(c => c.Unit == unitIndex);
    }

    /// <summary>Keeps only cards in hand belonging to living pets that fit the team's energy, in exact picked order.</summary>
    public List<int> Validate(int side, IEnumerable<int> handIndexes)
    {
        var s = Sides[side];
        var picked = new List<int>();
        int energy = s.Energy;
        foreach (int i in handIndexes.Distinct())
        {
            if (i < 0 || i >= s.Hand.Count) continue;
            var hc = s.Hand[i];
            if (!s.Units[hc.Unit].Alive) continue;
            int cost = PetCards.CardOf(hc.CardId).Cost;
            if (cost > energy) continue;
            energy -= cost;
            picked.Add(i);
        }
        return picked;
    }

    public UnitState? ResolvePrimaryEnemy(int foeSide, string target)
    {
        var foe = Sides[foeSide];
        return target switch
        {
            PetCards.TargetBack => foe.Units.LastOrDefault(u => u.Alive),
            PetCards.TargetFastest => foe.Units.Where(u => u.Alive).OrderByDescending(u => u.Loadout.Speed).ThenBy(u => u.Index).FirstOrDefault(),
            PetCards.TargetLowest => foe.Units.Where(u => u.Alive).OrderBy(u => u.Hp).ThenBy(u => u.Index).FirstOrDefault(),
            _ => foe.FrontAlive
        };
    }

    public List<UnitState> ResolveEnemyTargets(int foeSide, string target)
    {
        var foe = Sides[foeSide];
        if (target == PetCards.TargetAll) return foe.Units.Where(u => u.Alive).ToList();
        return ResolvePrimaryEnemy(foeSide, target) is { } single ? [single] : [];
    }

    public List<UnitState> ResolveAllyTargets(int side, int casterUnit, string target)
    {
        var team = Sides[side];
        if (target == PetCards.TargetAllAllies) return team.Units.Where(u => u.Alive).ToList();
        if (target == PetCards.TargetAllyLowest)
        {
            var hurt = team.Units.Where(u => u.Alive && u.Hp < u.Loadout.MaxHp)
                .OrderBy(u => u.Hp * 1000 / Math.Max(1, u.Loadout.MaxHp))
                .ThenBy(u => u.Hp)
                .ThenBy(u => u.Index)
                .FirstOrDefault();
            if (hurt is not null) return [hurt];
            return team.Units[casterUnit].Alive ? [team.Units[casterUnit]] : (team.FrontAlive is { } f ? [f] : []);
        }
        return team.Units[casterUnit].Alive ? [team.Units[casterUnit]] : [];
    }

    public List<CardEvent> PlayRound(IEnumerable<int> picks0, IEnumerable<int> picks1)
    {
        var events = new List<CardEvent>();
        if (Over) return events;
        Round++;

        var perUnit = new List<string>[2, PetCards.SquadSize];
        for (int side = 0; side < 2; side++)
            for (int u = 0; u < PetCards.SquadSize; u++)
                perUnit[side, u] = [];

        for (int side = 0; side < 2; side++)
        {
            var s = Sides[side];
            var idx = Validate(side, side == 0 ? picks0 : picks1);
            foreach (int i in idx)
            {
                var hc = s.Hand[i];
                perUnit[side, hc.Unit].Add(hc.CardId);
            }
            foreach (int i in idx.OrderByDescending(i => i))
            {
                s.Discard.Add(s.Hand[i]);
                s.Hand.RemoveAt(i);
            }
            int spent = 0;
            for (int u = 0; u < PetCards.SquadSize; u++) spent += perUnit[side, u].Sum(c => PetCards.CardOf(c).Cost);
            s.Energy -= spent;
            foreach (var u in s.Units)
            {
                u.Block = 0;
                u.Thorns = 0;
                u.Parries.Clear();
                u.Traps.Clear();
                u.HitWhilePoisoned = false;
            }
        }

        foreach (var (side, unitIndex) in TurnOrder)
            foreach (var id in perUnit[side, unitIndex])
                ReadyDefense(side, unitIndex, PetCards.CardOf(id), events);

        // Execute living pets in exact Speed order; each pet runs its queued cards in exact 1→4 user order (NO auto-aligning).
        bool[,] stunned = new bool[2, PetCards.SquadSize];
        bool[,] interrupted = new bool[2, PetCards.SquadSize];
        bool[,] acted = new bool[2, PetCards.SquadSize];

        foreach (var (side, unitIndex) in TurnOrder)
        {
            if (Over) break;
            var me = Sides[side].Units[unitIndex];
            if (!me.Alive) continue;
            var queue = perUnit[side, unitIndex];
            if (queue.Count == 0) { acted[side, unitIndex] = true; continue; }
            bool comboReady = queue.Count >= 2;

            for (int q = 0; q < queue.Count; q++)
            {
                var id = queue[q];
                if (Over || !me.Alive) break;
                bool hasMoreAttacks = false;
                for (int r = q + 1; r < queue.Count; r++)
                    if (PetCards.CardOf(queue[r]).Damage > 0) { hasMoreAttacks = true; break; }
                var foeSide = Sides[1 - side];
                var card = PetCards.CardOf(id);
                var primaryTarget = ResolvePrimaryEnemy(1 - side, card.EffectiveTarget);
                if (primaryTarget is null) break;

                if (stunned[side, unitIndex])
                {
                    events.Add(new(side, "fizzle", id, Unit: unitIndex));
                    continue;
                }

                if (card.Damage == 0)
                {
                    if (!card.Interrupt && interrupted[side, unitIndex])
                    {
                        events.Add(new(side, "interrupted", id, Unit: unitIndex));
                        continue;
                    }
                    Support(side, unitIndex, 1 - side, card, interrupted, acted, !hasMoreAttacks, events);
                    continue;
                }

                // Attack card: strictly in its queued position.
                if (me.Sleep > 0) { events.Add(new(side, "snooze", id, Unit: unitIndex)); continue; }
                bool feared = me.Fear > 0;
                if (feared)
                {
                    me.Fear--;
                    events.Add(new(side, "fearattack", id, 100 - FearDamagePercent, Unit: unitIndex));
                }
                if (primaryTarget.Parries.Count > 0 && !card.Feint && card.EffectiveTarget != PetCards.TargetAll)
                {
                    var parry = PetCards.CardOf(primaryTarget.Parries[0]);
                    primaryTarget.Parries.RemoveAt(0);
                    events.Add(new(side, "parried", id, Unit: unitIndex, SourceSide: 1 - side, SourceUnit: primaryTarget.Index));
                    Strike(1 - side, primaryTarget.Index, side, unitIndex, parry, parry.Parry, 1, false, events);
                    continue;
                }

                events.Add(new(side, "play", card.Id, Unit: unitIndex));
                int punish = primaryTarget.Block > 0 && card.Punish > 0 ? PetCards.Scale(card.Punish, me.Loadout.Speed) : 0;
                int combo = comboReady && card.Combo > 0 ? PetCards.Scale(card.Combo, me.Loadout.Speed) : 0;
                if (combo > 0) events.Add(new(side, "combo", card.Id, combo, Unit: unitIndex));
                if (Attack(side, unitIndex, card, punish, combo, feared, acted, !hasMoreAttacks, events, out var hitUnits) && card.Stun && hitUnits.Count > 0 && !Over)
                {
                    foreach (int hitIdx in hitUnits.Distinct())
                    {
                        var hitUnit = Sides[1 - side].Units[hitIdx];
                        if (hitUnit.Alive && !stunned[1 - side, hitIdx])
                        {
                            stunned[1 - side, hitIdx] = true;
                            events.Add(new(1 - side, "stun", card.Id, Unit: hitIdx, SourceSide: side, SourceUnit: unitIndex));
                        }
                    }
                }
            }
            acted[side, unitIndex] = true;
        }

        // End of round: burns, poisons, regens tick on all living units.
        for (int side = 0; side < 2 && !Over; side++)
        {
            foreach (var u in Sides[side].Units)
            {
                if (Over || !u.Alive) continue;
                TickDamageStatus(side, u, ref u.BurnEffect, "burn", BurnDecay, events);
                TickDamageStatus(side, u, ref u.PoisonEffect, "poison", PoisonDecay, events);
                if (u.Alive)
                {
                    foreach (var rg in u.Regens.ToList())
                    {
                        if (Over || !u.Alive) break;
                        HealUnit(side, u.Index, rg.Amount, rg.Source, events);
                        rg.Amount--;
                    }
                }
                u.Regens.RemoveAll(x => x.Amount <= 0);
            }
        }

        foreach (var s in Sides)
        {
            foreach (var u in s.Units)
            {
                if (!u.Alive) continue;
                if (u.WeakFresh) u.WeakFresh = false; else if (u.Weak > 0) u.Weak--;
                if (u.RageFresh) u.RageFresh = false; else if (u.Rage > 0) u.Rage--;
                if (u.HealedThisRound) u.HealedThisRound = false; else if (u.Fatigue > 0) u.Fatigue--;
                if (u.SleepFresh) u.SleepFresh = false; else if (u.Sleep > 0) u.Sleep--;
                if (u.SlowFresh) u.SlowFresh = false; else if (u.Slow > 0) u.Slow--;
            }
            int gain = Math.Max(1, PetCards.EnergyPerRound + s.NextEnergy - s.EnergyDrain);
            s.NextEnergy = 0; s.EnergyDrain = 0;
            s.Energy = Math.Min(PetCards.MaxEnergy, s.Energy + gain);
            Draw(s, PetCards.DrawPerRound);
        }

        if (!Over && Round >= PetCards.MaxRounds)
        {
            Over = true;
            long a = (long)Sides[0].TotalHp * Sides[1].TotalMaxHp, b = (long)Sides[1].TotalHp * Sides[0].TotalMaxHp;
            Winner = a > b ? 0 : b > a ? 1 : -1;
            events.Add(new(Winner, "timeout", ""));
        }
        if (!Over) RollTurnOrder();
        return events;
    }

    private void ReadyDefense(int side, int unitIndex, PetCard card, List<CardEvent> events)
    {
        var me = Sides[side].Units[unitIndex];
        if (card.Block > 0 || card.Thorns > 0)
        {
            string target = card.Damage > 0 ? PetCards.TargetSelf : card.EffectiveTarget;
            var allies = ResolveAllyTargets(side, unitIndex, target);
            if (card.Block > 0)
            {
                int block = PetCards.Scale(card.Block, me.Loadout.Guard);
                if (allies.Count > 1) block = Math.Max(1, block * 75 / 100);
                foreach (var ally in allies)
                {
                    ally.Block += block;
                    events.Add(new(side, "block", card.Id, block, Unit: ally.Index));
                }
            }
            if (card.Thorns > 0)
            {
                int thorns = PetCards.Scale(card.Thorns, me.Loadout.Guard);
                foreach (var ally in allies)
                {
                    ally.Thorns += thorns;
                    events.Add(new(side, "thorns", card.Id, thorns, Unit: ally.Index));
                }
            }
        }
        if (card.OnHit.Length > 0)
        {
            me.Traps.Add((card.Id, card.OnHit));
            events.Add(new(side, "trap", card.Id, Unit: unitIndex));
        }
    }

    private void Support(int side, int unitIndex, int foeSide, PetCard card, bool[,] interrupted, bool[,] acted, bool casterDoneAttacking, List<CardEvent> events)
    {
        var team = Sides[side];
        var me = team.Units[unitIndex];
        string tgt = card.EffectiveTarget;
        var allies = ResolveAllyTargets(side, unitIndex, tgt);
        var foes = ResolveEnemyTargets(foeSide, tgt);
        events.Add(new(side, "play", card.Id, Unit: unitIndex));

        if (card.Parry > 0) { me.Parries.Add(card.Id); events.Add(new(side, "parry", card.Id, card.Parry, Unit: unitIndex)); }
        if (card.Interrupt)
        {
            foreach (var foe in foes)
            {
                interrupted[foeSide, foe.Index] = true;
                foe.Parries.Clear();
                foe.Traps.Clear();
                events.Add(new(side, "interrupt", card.Id, Unit: unitIndex, SourceSide: foeSide, SourceUnit: foe.Index));
            }
        }
        if (card.Cleanse)
        {
            foreach (var a in allies)
            {
                if (a.Burn > 0 || a.Weak > 0 || a.Poison > 0 || a.Sleep > 0 || a.Fear > 0 || a.Slow > 0)
                {
                    a.Burn = 0; a.Weak = 0; a.Poison = 0; a.Sleep = 0; a.Fear = 0; a.Slow = 0;
                    a.SleepFresh = false; a.SlowFresh = false; a.WeakFresh = false;
                    events.Add(new(side, "cleanse", card.Id, Unit: a.Index));
                }
            }
        }
        if (card.Heal > 0)
        {
            int rawHeal = PetCards.Scale(card.Heal, me.Loadout.Vitality);
            if (tgt == PetCards.TargetAllAllies && allies.Count > 1) rawHeal = Math.Max(1, rawHeal * 75 / 100);
            foreach (var a in allies) HealUnit(side, a.Index, Mend(a, rawHeal), card.Id, events);
        }
        foreach (var foe in foes)
            AfflictEnemy(side, unitIndex, foeSide, foe.Index, card, acted[foeSide, foe.Index], events);
        foreach (var a in allies) AfflictAlly(side, a.Index, me, card, a.Index == unitIndex ? casterDoneAttacking : acted[side, a.Index], events);
        foreach (var a in allies) Tire(a, card);
        if (card.Energy > 0) { team.Energy = Math.Min(PetCards.MaxEnergy, team.Energy + card.Energy); events.Add(new(side, "energy", card.Id, card.Energy, Unit: unitIndex)); }
        if (card.NextEnergy > 0) { team.NextEnergy += card.NextEnergy; events.Add(new(side, "nextenergy", card.Id, card.NextEnergy, Unit: unitIndex)); }
        if (card.StealEnergy > 0 && foes.Count > 0) Steal(side, unitIndex, foeSide, foes[0].Index, card, events);
        if (card.Draw > 0) { Draw(team, card.Draw); events.Add(new(side, "draw", card.Id, card.Draw, Unit: unitIndex)); }
    }

    private void Steal(int side, int unitIndex, int foeSide, int targetUnit, PetCard card, List<CardEvent> events)
    {
        var me = Sides[side];
        var foe = Sides[foeSide];
        int amt = card.StealEnergy;
        int fromNow = Math.Min(foe.Energy, amt);
        foe.Energy -= fromNow;
        foe.EnergyDrain += amt - fromNow;
        me.NextEnergy += amt;
        events.Add(new(side, "stealenergy", card.Id, amt, Unit: unitIndex, SourceSide: foeSide, SourceUnit: targetUnit));
    }

    private void TriggerTraps(int defSide, int defUnit, int atkSide, int atkUnit, List<CardEvent> events)
    {
        var def = Sides[defSide].Units[defUnit];
        var atk = Sides[atkSide].Units[atkUnit];
        if (def.Traps.Count == 0 || Over || !atk.Alive) return;
        var armed = def.Traps.ToList();
        def.Traps.Clear();
        foreach (var (cardId, spec) in armed)
        {
            var (kind, amount) = PetCard.TrapEffect(spec);
            switch (kind)
            {
                case "burn":
                    ApplyDamageStatus(ref atk.BurnEffect, new(atkSide, "burned", cardId, PetCards.Scale(amount, def.Loadout.Guard), Unit: atkUnit, SourceSide: defSide, SourceUnit: defUnit), events);
                    break;
                case "poison":
                    ApplyDamageStatus(ref atk.PoisonEffect, new(atkSide, "poisoned", cardId, PetCards.Scale(amount, def.Loadout.Guard), Unit: atkUnit, SourceSide: defSide, SourceUnit: defUnit), events);
                    break;
                case "weak":
                    ApplyWeak(atk, new(atkSide, "weak", cardId, amount, Unit: atkUnit, SourceSide: defSide, SourceUnit: defUnit), true, events);
                    break;
                case "slow":
                    ApplySlow(atk, new(atkSide, "slow", cardId, amount, Unit: atkUnit, SourceSide: defSide, SourceUnit: defUnit), events);
                    break;
                case "fear":
                    ApplyFear(atk, new(atkSide, "fear", cardId, amount, Unit: atkUnit, SourceSide: defSide, SourceUnit: defUnit), events);
                    break;
                case "energy": Sides[defSide].NextEnergy += amount; events.Add(new(defSide, "nextenergy", cardId, amount, Unit: defUnit)); break;
            }
        }
    }

    private static bool ExtendsStatus(int duration, bool fresh, int incoming, bool startsNextRound)
    {
        int remaining = startsNextRound && !fresh ? Math.Max(0, duration - 1) : duration;
        return incoming > remaining;
    }

    private static void ApplyWeak(UnitState target, CardEvent applied, bool startsNextRound, List<CardEvent> events)
    {
        if (!ExtendsStatus(target.Weak, target.WeakFresh, applied.Amount, startsNextRound)) return;
        target.Weak = applied.Amount;
        target.WeakFresh = startsNextRound;
        events.Add(applied);
    }

    private static void ApplySlow(UnitState target, CardEvent applied, List<CardEvent> events)
    {
        if (!ExtendsStatus(target.Slow, target.SlowFresh, applied.Amount, startsNextRound: true)) return;
        target.Slow = applied.Amount;
        target.SlowFresh = true;
        events.Add(applied);
    }

    private static void ApplyFear(UnitState target, CardEvent applied, List<CardEvent> events)
    {
        if (applied.Amount <= target.Fear) return;
        target.Fear = applied.Amount;
        events.Add(applied);
    }

    private static void ApplyDamageStatus(ref Stack? status, CardEvent applied, List<CardEvent> events)
    {
        if (applied.Amount <= (status?.Amount ?? 0)) return;
        status = new Stack { Source = applied.Card, Amount = applied.Amount };
        events.Add(applied);
    }

    private void TickDamageStatus(int side, UnitState unit, ref Stack? status, string kind, int decay, List<CardEvent> events)
    {
        if (status is not { } effect || Over || !unit.Alive) return;
        int damage = effect.Amount;
        if (kind == "poison")
        {
            damage = unit.HitWhilePoisoned ? 1 : 0;
            if (damage > 0 && unit.Block > 0)
            {
                unit.Block--;
                damage = 0;
                events.Add(new(side, "blocked", effect.Source, 1, Unit: unit.Index));
            }
        }
        unit.Hp = Math.Max(0, unit.Hp - damage);
        events.Add(new(side, kind, effect.Source, damage, Unit: unit.Index));
        effect.Amount -= decay;
        if (effect.Amount <= 0) status = null;
        CheckUnitFaint(side, unit.Index, events);
    }

    private void AfflictEnemy(int side, int unitIndex, int foeSide, int targetUnit, PetCard card, bool targetActed, List<CardEvent> events)
    {
        var me = Sides[side].Units[unitIndex];
        var foe = Sides[foeSide].Units[targetUnit];
        if (!foe.Alive) return;
        if (card.Weak > 0)
            ApplyWeak(foe, new(foeSide, "weak", card.Id, card.Weak, Unit: targetUnit, SourceSide: side, SourceUnit: unitIndex), targetActed, events);
        if (card.BurnStrength > 0)
            ApplyDamageStatus(ref foe.BurnEffect, new(foeSide, "burned", card.Id, PetCards.Scale(card.BurnStrength, me.Loadout.Power), Unit: targetUnit, SourceSide: side, SourceUnit: unitIndex), events);
        if (card.PoisonStrength > 0)
            ApplyDamageStatus(ref foe.PoisonEffect, new(foeSide, "poisoned", card.Id, PetCards.Scale(card.PoisonStrength, me.Loadout.Power), Unit: targetUnit, SourceSide: side, SourceUnit: unitIndex), events);
        if (card.Sleep > 0) { foe.Sleep = Math.Max(foe.Sleep, card.Sleep); foe.SleepFresh = true; events.Add(new(foeSide, "sleep", card.Id, card.Sleep, Unit: targetUnit, SourceSide: side, SourceUnit: unitIndex)); }
        if (card.Fear > 0)
            ApplyFear(foe, new(foeSide, "fear", card.Id, card.Fear, Unit: targetUnit, SourceSide: side, SourceUnit: unitIndex), events);
        if (card.Slow > 0)
            ApplySlow(foe, new(foeSide, "slow", card.Id, card.Slow, Unit: targetUnit, SourceSide: side, SourceUnit: unitIndex), events);
    }

    private void AfflictAlly(int side, int allyIndex, UnitState caster, PetCard card, bool freshRage, List<CardEvent> events)
    {
        var ally = Sides[side].Units[allyIndex];
        if (!ally.Alive) return;
        if (card.Regen > 0) { int rg = Mend(ally, PetCards.Scale(card.Regen, caster.Loadout.Vitality)); UnitState.Refresh(ally.Regens, card.Id, rg); events.Add(new(side, "regen", card.Id, UnitState.From(ally.Regens, card.Id), Unit: allyIndex)); }
        if (card.Rage > 0) { ally.Rage = Math.Max(ally.Rage, card.Rage); if (freshRage) ally.RageFresh = true; events.Add(new(side, "rage", card.Id, card.Rage, Unit: allyIndex)); }
    }

    public const int FatiguePercent = 20, FatigueFloor = 30;
    public static int HealPercent(int fatigue) => Math.Max(FatigueFloor, 100 - FatiguePercent * Math.Max(0, fatigue));
    private static int Mend(UnitState u, int amount) => amount <= 0 ? 0 : Math.Max(1, amount * HealPercent(u.Fatigue) / 100);

    private static void Tire(UnitState u, PetCard card)
    {
        if (card.Heal <= 0 && card.Regen <= 0) return;
        u.Fatigue++;
        u.HealedThisRound = true;
    }

    private void HealUnit(int side, int unitIndex, int amount, string card, List<CardEvent> events)
    {
        var u = Sides[side].Units[unitIndex];
        if (!u.Alive) return;
        int heal = Math.Min(amount, u.Loadout.MaxHp - u.Hp);
        if (heal <= 0) return;
        u.Hp += heal;
        events.Add(new(side, "heal", card, heal, Unit: unitIndex));
    }

    private bool Attack(int side, int unitIndex, PetCard card, int punish, int combo, bool feared, bool[,] acted, bool casterDoneAttacking, List<CardEvent> events, out List<int> hitUnits)
    {
        int foeSide = 1 - side;
        var me = Sides[side].Units[unitIndex];
        hitUnits = [];
        string tgt = card.EffectiveTarget;
        int totalDealt = 0;
        for (int hit = 0; hit < Math.Max(1, card.Hits) && !Over && me.Alive; hit++)
        {
            var targets = ResolveEnemyTargets(foeSide, tgt);
            if (targets.Count == 0) break;
            int aoePct = tgt == PetCards.TargetAll ? (targets.Count >= 3 ? 70 : targets.Count == 2 ? 80 : 100) : 100;
            foreach (var target in targets)
            {
                if (Over || !me.Alive || !target.Alive) continue;
                hitUnits.Add(target.Index);
                if (hit == 0 && punish > 0 && target.Block > 0) events.Add(new(foeSide, "punish", card.Id, punish, Unit: target.Index, SourceSide: side, SourceUnit: unitIndex));
                int dealt = Strike(side, unitIndex, foeSide, target.Index, card, card.Damage, 1, card.Pierce, events, punish + combo, aoePct, feared);
                totalDealt += dealt;
                if (!Over && me.Alive) TriggerTraps(foeSide, target.Index, side, unitIndex, events);
            }
        }

        if (Over || !me.Alive) return totalDealt > 0;
        if (card.Lifesteal > 0 && totalDealt > 0) HealUnit(side, unitIndex, Mend(me, Math.Max(1, totalDealt * card.Lifesteal / 100)), card.Id, events);
        if (card.Heal > 0) HealUnit(side, unitIndex, Mend(me, PetCards.Scale(card.Heal, me.Loadout.Vitality)), card.Id, events);

        var afflicted = hitUnits.Distinct().Select(idx => Sides[foeSide].Units[idx]).Where(u => u.Alive).ToList();
        if (afflicted.Count == 0 && ResolvePrimaryEnemy(foeSide, tgt) is { } fallback) afflicted.Add(fallback);
        foreach (var t in afflicted)
            AfflictEnemy(side, unitIndex, foeSide, t.Index, card, acted[foeSide, t.Index], events);
        AfflictAlly(side, unitIndex, me, card, casterDoneAttacking, events);

        Tire(me, card);
        if (card.NextEnergy > 0) { Sides[side].NextEnergy += card.NextEnergy; events.Add(new(side, "nextenergy", card.Id, card.NextEnergy, Unit: unitIndex)); }
        if (card.StealEnergy > 0 && hitUnits.Count > 0) Steal(side, unitIndex, foeSide, hitUnits[0], card, events);
        if (card.Draw > 0) { Draw(Sides[side], card.Draw); events.Add(new(side, "draw", card.Id, card.Draw, Unit: unitIndex)); }
        return totalDealt > 0;
    }

    private int Strike(int atkSide, int atkUnit, int defSide, int defUnit, PetCard card, int damage, int hits, bool pierce, List<CardEvent> events, int speedBonus = 0, int aoePercent = 100, bool feared = false)
    {
        var me = Sides[atkSide].Units[atkUnit];
        var foe = Sides[defSide].Units[defUnit];
        int typePct = card.Element.Length == 0 ? 100 : PetGame.TypePercent(card.Element, foe.Loadout.Element);
        if (card.Element.Length > 0 && card.Element == me.Loadout.Element) typePct = typePct * PetGame.SameElementPercent / 100;
        int dealt = 0;
        for (int hit = 0; hit < Math.Max(1, hits) && !Over && me.Alive && foe.Alive && damage > 0; hit++)
        {
            int dmg = (PetCards.Scale(damage, me.Loadout.Power) + speedBonus) * typePct / 100;
            if (aoePercent != 100) dmg = dmg * aoePercent / 100;
            dmg = dmg * (90 + rng.Below(21)) / 100;
            if (me.Weak > 0) dmg = (dmg * WeakDamagePercent + 50) / 100;
            if (me.Rage > 0) dmg = dmg * 130 / 100;
            if (feared) dmg = dmg * FearDamagePercent / 100;
            dmg = Math.Max(1, dmg);
            int absorbed = pierce ? 0 : Math.Min(foe.Block, dmg);
            foe.Block -= absorbed;
            int taken = dmg - absorbed;
            foe.Hp = Math.Max(0, foe.Hp - taken);
            if (taken > 0 && foe.PoisonEffect is not null) foe.HitWhilePoisoned = true;
            dealt += taken;
            events.Add(new(defSide, "hit", card.Id, taken, typePct, Unit: defUnit, SourceSide: atkSide, SourceUnit: atkUnit));
            if (absorbed > 0) events.Add(new(defSide, "blocked", card.Id, absorbed, Unit: defUnit, SourceSide: atkSide, SourceUnit: atkUnit));
            if (taken > 0 && foe.Sleep > 0 && foe.Hp > 0) { foe.Sleep = 0; foe.SleepFresh = false; events.Add(new(defSide, "wake", card.Id, Unit: defUnit)); }
            int thorns = foe.Thorns;
            if (thorns > 0 && foe.Hp > 0)
            {
                me.Hp = Math.Max(0, me.Hp - thorns);
                events.Add(new(atkSide, "thornhit", card.Id, thorns, Unit: atkUnit, SourceSide: defSide, SourceUnit: defUnit));
                CheckUnitFaint(atkSide, atkUnit, events);
            }
            CheckUnitFaint(defSide, defUnit, events);
        }
        return dealt;
    }

    private void CheckUnitFaint(int side, int unitIndex, List<CardEvent> events)
    {
        var u = Sides[side].Units[unitIndex];
        if (u.Hp > 0) return;
        if (events.Any(e => e.Kind == "faint" && e.Actor == side && e.Unit == unitIndex)) return;
        events.Add(new(side, "faint", "", Unit: unitIndex));
        PurgeUnitCards(side, unitIndex);
        CheckOver();
    }

    private void CheckOver()
    {
        if (Over) return;
        bool a = Sides[0].AliveCount == 0, b = Sides[1].AliveCount == 0;
        if (!a && !b) return;
        Over = true;
        Winner = a && b ? -1 : a ? 1 : 0;
    }

    public sealed class UnitSnapshot
    {
        public int Hp, Block, Thorns, Burn, Weak, Poison, Sleep, Fear, Slow, Regen, Rage, ParryCount;
        public bool Alive => Hp > 0;
    }

    public sealed class SideSnapshot
    {
        public int Energy, NextEnergy, EnergyDrain;
        public required UnitSnapshot[] Units { get; init; }
        public int AliveCount => Units.Count(u => u.Alive);
        public UnitSnapshot? FrontAlive => Units.FirstOrDefault(u => u.Alive);
    }

    public sealed class RoundSnapshot
    {
        public required SideSnapshot[] Sides { get; init; }
        public required IReadOnlyList<(int Side, int Unit)> TurnOrder { get; init; }
    }

    /// <summary>Captures a mutable display copy of both teams' energy, statuses, and turn order before a round resolves.</summary>
    public RoundSnapshot CaptureSnapshot(int spent0 = 0, int spent1 = 0)
    {
        int[] spent = [spent0, spent1];
        var sides = new SideSnapshot[2];
        for (int s = 0; s < 2; s++)
        {
            var src = Sides[s];
            sides[s] = new SideSnapshot
            {
                Energy = Math.Max(0, src.Energy - spent[s]),
                NextEnergy = src.NextEnergy,
                EnergyDrain = src.EnergyDrain,
                Units = src.Units.Select(u => new UnitSnapshot
                {
                    Hp = u.Hp, Block = 0, Thorns = 0,
                    Burn = u.Burn, Weak = u.Weak, Poison = u.Poison, Sleep = u.Sleep,
                    Fear = u.Fear, Slow = u.Slow, Regen = u.Regen, Rage = u.Rage, ParryCount = 0
                }).ToArray()
            };
        }
        return new RoundSnapshot { Sides = sides, TurnOrder = TurnOrder.ToList() };
    }

    private static string Stacks(List<Stack> stacks) => string.Join('.', stacks.Select(x => x.Source + ":" + x.Amount));

    public string Hash()
    {
        var sb = new StringBuilder().Append(Round).Append('|').Append(rng.State)
            .Append('|').Append(string.Join('.', TurnOrder.Select(t => t.Side + ":" + t.Unit)));
        foreach (var s in Sides)
        {
            sb.Append('|').Append(s.Energy).Append(',').Append(s.NextEnergy).Append(',').Append(s.EnergyDrain)
              .Append(',').Append(string.Join('.', s.Hand.Select(h => h.Unit + ":" + h.CardId))).Append(',').Append(s.DrawPile.Count);
            foreach (var u in s.Units)
                sb.Append(';').Append(u.Hp).Append(',').Append(u.Burn).Append(',').Append(u.Weak).Append(',').Append(u.Poison)
                  .Append(',').Append(u.Sleep).Append(',').Append(u.Fear).Append(',').Append(u.Slow).Append(',').Append(u.Regen)
                  .Append(',').Append(u.Rage).Append(',').Append(u.Fatigue)
                  .Append(',').Append(u.BurnEffect?.Source).Append(',').Append(u.PoisonEffect?.Source).Append(',').Append(Stacks(u.Regens));
        }
        ulong h = 1469598103934665603UL;
        foreach (char ch in sb.ToString()) { h ^= ch; h *= 1099511628211UL; }
        return h.ToString("x16");
    }

    /// <summary>3v3 AI brain: defends front tank when threatened, finishes low-HP foes, and orders buffs/block before attacks per pet.</summary>
    public List<int> ChooseAi(int side, Random random)
    {
        var team = Sides[side];
        var foeTeam = Sides[1 - side];
        var front = team.FrontAlive;
        var foeFront = foeTeam.FrontAlive;
        if (front is null || foeFront is null) return [];

        bool foeAttacks = foeTeam.Hand.Any(h => foeTeam.Units[h.Unit].Alive && PetCards.CardOf(h.CardId) is { Damage: > 0 } c && c.Cost <= foeTeam.Energy);
        bool foeSupports = foeTeam.Hand.Any(h => foeTeam.Units[h.Unit].Alive && PetCards.CardOf(h.CardId) is { Damage: 0, Block: > 0 } or { Damage: 0, Heal: > 0 });

        int Healing(UnitState caster, UnitState target, PetCard c, int fatigue) => c.Heal <= 0 ? 0 : Math.Max(1, PetCards.Scale(c.Heal, caster.Loadout.Vitality) * HealPercent(fatigue) / 100);
        int Score(HandCard hc)
        {
            var u = team.Units[hc.Unit];
            if (!u.Alive) return -999;
            var c = PetCards.CardOf(hc.CardId);
            string tgt = c.EffectiveTarget;
            var foeTarget = ResolvePrimaryEnemy(1 - side, tgt) ?? foeFront;
            var allyTarget = ResolveAllyTargets(side, hc.Unit, tgt).FirstOrDefault() ?? u;
            bool isFront = u == front;
            int missing = allyTarget.Loadout.MaxHp - allyTarget.Hp;
            bool hurt = allyTarget.Hp * 100 / allyTarget.Loadout.MaxHp < 55;
            int enemyCount = tgt == PetCards.TargetAll ? foeTeam.AliveCount : 1;
            int score = c.Damage * Math.Max(1, c.Hits) * (enemyCount > 1 ? 3 : 2) + c.Weak * 2 * enemyCount + c.Draw * 3 + c.Energy * 4;
            if (c.Element.Length > 0 && c.Damage > 0)
                score = score * PetGame.TypePercent(c.Element, foeTarget.Loadout.Element) / 100;
            if (c.Damage > 0 || c.BurnStrength > 0 || c.PoisonStrength > 0 || c.Fear > 0)
            {
                int burn = PetCards.Scale(c.BurnStrength, u.Loadout.Power);
                int poison = PetCards.Scale(c.PoisonStrength, u.Loadout.Power);
                foreach (var target in ResolveEnemyTargets(1 - side, tgt))
                {
                    score += 2 * Math.Max(0, burn - target.Burn) + Math.Max(0, poison - target.Poison)
                        + 3 * Math.Max(0, c.Fear - target.Fear);
                    if (c.Damage > 0 && target.Poison > 0) score++;
                }
            }
            if (c.Parry > 0) score += isFront && foeAttacks ? c.Parry * 2 + 8 : 0;
            if (c.Interrupt) score += foeSupports ? 12 : 0;
            if (c.Punish > 0 && foeSupports) score += c.Punish * Math.Max(1, c.Hits);
            if (c.Stun) score += 6;
            score += c.Sleep * (foeTarget.Sleep > 0 ? 0 : 12) + c.Slow * 4;
            score += Math.Max(0, PetCards.Scale(c.Regen, u.Loadout.Vitality) * HealPercent(allyTarget.Fatigue) / 100 - UnitState.From(allyTarget.Regens, c.Id)) * (hurt ? 3 : 1);
            score += c.NextEnergy * 5 + c.StealEnergy * 7 + c.Combo * Math.Max(1, c.Hits);
            if (c.OnHit.Length > 0 && isFront && foeAttacks) score += 7;
            if (c.Rage > 0) score += team.Hand.Count(h => h.Unit == hc.Unit && PetCards.CardOf(h.CardId).Damage > 0) * 4;
            if (c.Feint) score += 2;
            score += (c.Block + c.Thorns * 2) * (isFront || tgt == PetCards.TargetAllAllies ? (hurt ? 3 : 2) : 0);
            score += Math.Min(missing, Healing(u, allyTarget, c, allyTarget.Fatigue)) * (hurt ? 3 : 1);
            if (c.Damage * Math.Max(1, c.Hits) >= foeTarget.Hp) score += 50;
            return score * 10 / Math.Max(1, c.Cost * 10) + random.Next(4);
        }

        var order = Enumerable.Range(0, team.Hand.Count)
            .Where(i => team.Units[team.Hand[i].Unit].Alive)
            .OrderByDescending(i => Score(team.Hand[i]))
            .ToList();
        order = order.OrderBy(i => PetCards.CardOf(team.Hand[i].CardId).Cost == 0 ? 0 : 1).ToList();

        int[] plannedHeal = new int[PetCards.SquadSize];
        int[] fatigue = team.Units.Select(u => u.Fatigue).ToArray();
        int energy = team.Energy;
        var picks = new List<int>();
        foreach (int i in order)
        {
            var hc = team.Hand[i];
            var u = team.Units[hc.Unit];
            var c = PetCards.CardOf(hc.CardId);
            if (c.Cost > energy) continue;
            string tgt = c.EffectiveTarget;
            if (c.Heal > 0 || c.Regen > 0)
            {
                bool pureHeal = c.Damage == 0 && c.Block == 0 && !c.Interrupt && c.Parry == 0 && c.Draw == 0;
                var healTargets = ResolveAllyTargets(side, hc.Unit, tgt);
                int totalMissing = healTargets.Sum(a => Math.Max(0, a.Loadout.MaxHp - a.Hp - plannedHeal[a.Index]));
                if (pureHeal && totalMissing <= 0) continue;
                if (pureHeal && c.Heal <= 0 && healTargets.All(a => PetCards.Scale(c.Regen, u.Loadout.Vitality) * HealPercent(fatigue[a.Index]) / 100 <= UnitState.From(a.Regens, c.Id))) continue;
                foreach (var a in healTargets)
                {
                    plannedHeal[a.Index] += Healing(u, a, c, fatigue[a.Index]) + PetCards.Scale(c.Regen, u.Loadout.Vitality) * HealPercent(fatigue[a.Index]) / 100;
                    fatigue[a.Index]++;
                }
            }
            // Don't waste pure single-target block on a protected backline pet.
            if (c.Damage == 0 && c.Block > 0 && c.Heal == 0 && c.Draw == 0 && tgt != PetCards.TargetAllAllies && u != front) continue;
            energy -= c.Cost;
            picks.Add(i);
        }
        // Put active buffs, cleanse, and interrupts before attacks in each pet's queue.
        static int AiOrderRank(PetCard c) => c.Interrupt ? 0 : c.Rage > 0 || c.Cleanse ? 1 : c.Damage == 0 ? 2 : 3;
        picks = picks.OrderBy(i => team.Hand[i].Unit).ThenBy(i => AiOrderRank(PetCards.CardOf(team.Hand[i].CardId))).ToList();
        return Validate(side, picks);
    }
}
