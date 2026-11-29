using System.Globalization;

namespace CydLan.Core;

/// <summary>
/// Local time-based 3v3 tournament bracket so players can reliably grind coins, XP, and cards. Each local hour hosts
/// a themed 3-round bracket scaled to the player's own strength.
/// </summary>
public static class PetTournament
{
    public const int RoundsPerTournament = 3;

    public sealed record Contender(int Round, string RoundName, string Name, string Element, IReadOnlyList<PetWorld.EnemyUnit> Units, int LookSeed);
    public sealed record Event(string Slot, string Name, string Element, DateTime EndsLocal, IReadOnlyList<Contender> Bracket);

    private static readonly string[] RoundNames = ["Quarterfinal", "Semifinal", "Final"];
    private static readonly string[] Names = ["Ace", "Rookie", "Scout", "Spark", "Pip", "Clover", "Dash", "Pebble", "Mochi", "Breeze", "Comet", "Echo"];

    public static string SlotFor(DateTime localNow) => localNow.ToString("yyyy-MM-dd-HH", CultureInfo.InvariantCulture);

    public static DateTime SlotEndsLocal(DateTime localNow) => localNow.Date.AddHours(localNow.Hour + 1);

    public static TimeSpan TimeRemaining(DateTime localNow)
    {
        var left = SlotEndsLocal(localNow) - localNow;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private static ulong Hash(long seed, string text)
    {
        ulong h = 1469598103934665603UL ^ (ulong)seed;
        foreach (char ch in text) { h ^= ch; h *= 1099511628211UL; }
        return new BattleRng(h).Next();
    }

    private static string PeriodName(int hour) => hour switch
    {
        >= 5 and <= 11 => "Morning",
        >= 12 and <= 16 => "Midday",
        >= 17 and <= 20 => "Evening",
        _ => "Night"
    };

    public static Event EventFor(PetProgress p, DateTime localNow)
    {
        string slot = SlotFor(localNow);
        var rng = new BattleRng(Hash(p.Seed, "tourney:" + slot));
        string element = PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
        string cupName = $"{PeriodName(localNow.Hour)} {PetGame.ElementOf(element).Name} Cup";
        int playerBonus = Math.Clamp(PetGame.SpentPoints(p), 0, PetGame.MaxBonusPoints);

        var bracket = new List<Contender>(RoundsPerTournament);
        for (int r = 0; r < RoundsPerTournament; r++)
        {
            string e = r == RoundsPerTournament - 1 || rng.Below(100) < 60
                ? element
                : PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
            int bonus = r switch
            {
                0 => playerBonus - 4,
                1 => playerBonus - 2,
                _ => playerBonus
            };
            int cap = r switch
            {
                0 => 0,
                1 => playerBonus >= 6 ? 1 : 0,
                _ => p.Level >= 12 ? 2 : 1
            };
            var own = new BattleRng(Hash(p.Seed, $"tourney:{slot}:{r}"));
            string title = Names[own.Below(Names.Length)];
            var units = new List<PetWorld.EnemyUnit>(PetCards.SquadSize);
            for (int u = 0; u < PetCards.SquadSize; u++)
            {
                string ue = u == 0 || own.Below(100) < 55 ? e : PetGame.Wheel[own.Below(PetGame.Wheel.Count)];
                int lookSeed = (int)(own.Next() & 0x7FFFFFFF);
                var deck = DeckFor(own, ue, cap, basics: Math.Max(1, RoundsPerTournament - r));
                int[] stats = RollStats(own, bonus);
                string uName = u == 0 ? title : Names[own.Below(Names.Length)];
                units.Add(new PetWorld.EnemyUnit(u, uName, ue, stats[0], stats[1], stats[2], stats[3], deck, lookSeed));
            }
            bracket.Add(new Contender(r, RoundNames[r], title, e, units, units[0].LookSeed));
        }
        return new Event(slot, cupName, element, SlotEndsLocal(localNow), bracket);
    }

    private static int[] RollStats(BattleRng rng, int bonus)
    {
        int[] v = [PetGame.BaseStatMin, PetGame.BaseStatMin, PetGame.BaseStatMin, PetGame.BaseStatMin];
        for (int left = PetGame.BaseTotal - 4 * PetGame.BaseStatMin; left > 0;)
        {
            int i = rng.Below(4);
            if (v[i] >= PetGame.BaseStatMax) continue;
            v[i]++; left--;
        }
        for (int i = 0; i < bonus; i++) v[rng.Below(4)]++;
        for (int i = 0, tries = 0; i < -bonus && tries < 200; tries++)
        {
            int k = rng.Below(4);
            if (v[k] <= PetGame.BaseStatMin) continue;
            v[k]--; i++;
        }
        return v;
    }

    private static List<string> DeckFor(BattleRng rng, string element, int rarityCap, int basics)
    {
        var own = PetCards.Cards.Where(c => c.Element == element && PetCards.RarityRank(c.Rarity) <= rarityCap).ToList();
        var other = PetCards.Cards.Where(c => c.Element != element && PetCards.RarityRank(c.Rarity) <= rarityCap).ToList();
        var deck = new List<string>();
        string[] plain = ["strike", "guard", "focus"];
        for (int i = 0; i < Math.Min(basics, PetCards.PetDeckSize - 2); i++) deck.Add(plain[i % plain.Length]);
        for (int tries = 0; deck.Count < PetCards.PetDeckSize && tries < 300; tries++)
        {
            var pool = rng.Below(100) < 65 ? own : other;
            var card = pool[rng.Below(pool.Count)];
            if (deck.Count(c => c == card.Id) >= PetCards.CopyLimit(card)) continue;
            if (card.Kind == "heal" && deck.Count(c => PetCards.CardOf(c).Kind == "heal") >= PetCards.EnemyHealCards) continue;
            deck.Add(card.Id);
        }
        while (deck.Count < PetCards.PetDeckSize) deck.Add("strike");
        return deck;
    }

    public static PetCards.Loadout LoadoutOf(PetProgress p, Contender contender, string displayName, IReadOnlyList<string> petCodes)
    {
        var units = contender.Units.Select((u, i) => new PetCards.UnitLoadout(
            u.Name,
            i < petCodes.Count ? petCodes[i] : "",
            u.Element,
            PetCards.MaxHpFor(u.Vitality),
            u.Power, u.Guard, u.Speed, u.Deck, u.Vitality)).ToList();
        return new(displayName, Math.Max(1, p.Level), units);
    }

    public static void SyncSlot(PetProgress p, string slot)
    {
        if (p.TournamentSlot == slot) return;
        p.TournamentSlot = slot;
        p.TournamentRound = 0;
    }

    public static void Advance(PetProgress p, string slot, bool won, out bool champion, out bool firstClear)
    {
        SyncSlot(p, slot);
        champion = false;
        firstClear = false;
        if (!won) return;
        if (p.TournamentRound < RoundsPerTournament - 1)
        {
            p.TournamentRound++;
            return;
        }
        champion = true;
        firstClear = p.TournamentWonSlot != slot;
        p.TournamentWonSlot = slot;
        p.TournamentRound = 0;
        p.TournamentWins++;
    }

    public static PetGame.BattleReward Reward(PetProgress p, int outcome, int round, bool champion, bool firstClear, DateTime nowUtc)
    {
        int effectiveStage = Math.Clamp(round * 3 + 2, 1, PetWorld.MaxStage);
        var baseReward = PetGame.Reward(p, outcome, effectiveStage, friend: true, nowUtc, boss: round == RoundsPerTournament - 1);
        if (!champion) return baseReward;
        int bonusCoins = firstClear ? 70 : 40;
        int bonusXp = firstClear ? 45 : 25;
        p.Coins += bonusCoins;
        int extraLevels = PetGame.AddXp(p, bonusXp);
        return new PetGame.BattleReward(baseReward.Xp + bonusXp, baseReward.Coins + bonusCoins, baseReward.LevelsGained + extraLevels);
    }

    public static PetCard? RollChampionCard(PetProgress p, Random random, bool firstClear)
    {
        var pool = PetCards.Obtainable(p).Where(c => PetCards.Owned(p, c.Id) < PetCards.MaxOwned).ToList();
        if (pool.Count == 0) pool = PetCards.Obtainable(p).ToList();
        int roll = random.Next(100);
        string rarity = firstClear
            ? (roll < 8 ? PetCards.Legendary : roll < 38 ? PetCards.Epic : PetCards.Rare)
            : (roll < 4 ? PetCards.Legendary : roll < 22 ? PetCards.Epic : roll < 65 ? PetCards.Rare : PetCards.Common);
        var tier = pool.Where(c => c.Rarity == rarity).ToList();
        if (tier.Count == 0) tier = pool;
        return tier[random.Next(tier.Count)];
    }
}
