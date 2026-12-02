using System.Globalization;

namespace CydLan.Core;

/// <summary>
/// Default 3v3 tournament circuit shared across all users: 50 ordered map venues with escalating enemy stats and
/// card tiers, each hosting an 8-team single-elimination bracket refreshed hourly.
/// </summary>
public static class PetTournament
{
    public const int RoundsPerTournament = 3;
    private const long CircuitSeed = 0x544F55524E4559L;

    public sealed record Place(
        int Number,
        string Id,
        string Name,
        string Element,
        int BonusBase,
        int RarityCap,
        int RecommendedLevel,
        double MapX,
        double MapY);

    public sealed record Contender(int Round, string RoundName, string Name, string Element, IReadOnlyList<PetWorld.EnemyUnit> Units, int LookSeed);

    public sealed record Event(
        string Slot,
        string Name,
        string Element,
        DateTime EndsLocal,
        IReadOnlyList<Contender> Bracket,
        int PlaceNumber = 1,
        string PlaceId = "",
        string PlaceName = "",
        int RecommendedLevel = 1);

    /// <summary>One participant slot inside the visual 8-team single-elimination bracket.</summary>
    public sealed record BracketEntrant(string Name, string Element, int LookSeed, bool IsPlayer, bool Known = true);

    /// <summary>One match pairing in the 8-team bracket (WinnerIndex: 0 = Top, 1 = Bottom, -1 = undecided).</summary>
    public sealed record BracketMatch(int Round, int MatchIndex, BracketEntrant Top, BracketEntrant Bottom, int WinnerIndex, bool IsPlayerMatch, bool IsCurrent);

    /// <summary>Full 8-team single-elimination bracket: 4 Quarterfinals, 2 Semifinals, 1 Final, and Champion.</summary>
    public sealed record BracketTree(
        IReadOnlyList<BracketMatch> Quarterfinals,
        IReadOnlyList<BracketMatch> Semifinals,
        BracketMatch Final,
        BracketEntrant? Champion);

    private static readonly (string Name, string Element)[] DefaultVenues =
    [
        ("Clover Fairgrounds", "leaf"),
        ("Harbor Ring", "tide"),
        ("Lantern Pavilion", "light"),
        ("Spark Bowl", "volt"),
        ("Caldera Coliseum", "blaze"),
        ("Frostbite Rink", "frost"),
        ("Obsidian Sanctum", "shadow"),
        ("Willow Courtyard", "leaf"),
        ("Tidepool Stage", "tide"),
        ("Sunstone Plaza", "light"),
        ("Dynamo Yard", "volt"),
        ("Cinder Pit", "blaze"),
        ("Glacier Crest", "frost"),
        ("Moonlit Courtyard", "shadow"),
        ("Petal Pavilion", "leaf"),
        ("Coral Pier", "tide"),
        ("Golden Arch", "light"),
        ("Copper Circuit", "volt"),
        ("Ember Foundry", "blaze"),
        ("Crystal Icehall", "frost"),
        ("Velvet Hollow", "shadow"),
        ("Bramble Ring", "leaf"),
        ("Driftwood Arena", "tide"),
        ("Dawn Terrace", "light"),
        ("Thunder Spire", "volt"),
        ("Ash Crown", "blaze"),
        ("Aurora Ridge", "frost"),
        ("Eclipse Keep", "shadow"),
        ("Fern Citadel", "leaf"),
        ("Monsoon Dock", "tide"),
        ("Halo Atrium", "light"),
        ("Arc Reactor", "volt"),
        ("Magma Bridge", "blaze"),
        ("Permafrost Vault", "frost"),
        ("Midnight Bazaar", "shadow"),
        ("Elderwood Dome", "leaf"),
        ("Abyssal Reef", "tide"),
        ("Prism Gallery", "light"),
        ("Tesla Terrace", "volt"),
        ("Solar Kiln", "blaze"),
        ("Hailstone Peak", "frost"),
        ("Phantom Manor", "shadow"),
        ("Emerald Canopy", "leaf"),
        ("Maelstrom Quay", "tide"),
        ("Seraph Steps", "light"),
        ("Nimbus Grid", "volt"),
        ("Inferno Spire", "blaze"),
        ("Boreal Throne", "frost"),
        ("Void Bastion", "shadow"),
        ("Grand Apex", "light")
    ];

    /// <summary>Ordered 50-stop default tournament circuit for all users: win one venue's Final to unlock the next.</summary>
    public static IReadOnlyList<Place> Places { get; } = BuildPlaces();

    private static IReadOnlyList<Place> BuildPlaces()
    {
        var list = new List<Place>(DefaultVenues.Length);
        int count = DefaultVenues.Length;
        for (int i = 0; i < count; i++)
        {
            int n = i + 1;
            var (name, element) = DefaultVenues[i];
            string id = name.ToLowerInvariant().Replace(' ', '-');
            int bonusBase = (int)Math.Round(i * 13.0 / (count - 1));
            int rarityCap = n switch
            {
                <= 5 => 0,
                <= 16 => 1,
                <= 34 => 2,
                _ => 3
            };
            int recLevel = n == 1 ? 1 : (int)Math.Round(1 + Math.Pow(i / (double)(count - 1), 1.65) * 199);
            double mapX = i / (double)(count - 1);
            // Smooth wave across two clear horizontal bands so consecutive nodes alternate up and down cleanly.
            double mapY = (i % 2 == 0) ? 0.68 : 0.28;
            list.Add(new Place(n, id, name, element, bonusBase, rarityCap, recLevel, mapX, mapY));
        }
        return list;
    }

    private static readonly string[] RoundNames = ["Quarterfinal", "Semifinal", "Final"];
    private static readonly string[] Names = ["Ace", "Rookie", "Scout", "Spark", "Pip", "Clover", "Dash", "Pebble", "Mochi", "Breeze", "Comet", "Echo", "Flint", "Nimbus", "Sable", "Volt"];

    public static Place PlaceFor(int number) => Places[Math.Clamp(number, 1, Places.Count) - 1];

    public static Place? PlaceById(string? id) => string.IsNullOrWhiteSpace(id) ? null : Places.FirstOrDefault(p => p.Id == id);

    public static bool IsPlaceUnlocked(PetProgress p, int placeNumber) =>
        placeNumber >= 1 && placeNumber <= Math.Clamp(p.TournamentUnlocked, 1, Places.Count);

    public static bool IsPlaceCleared(PetProgress p, int placeNumber)
    {
        var place = PlaceFor(placeNumber);
        return placeNumber < p.TournamentUnlocked
            || (p.TournamentClearedPlaces?.Contains(place.Id, StringComparer.Ordinal) ?? false);
    }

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

    public static int BonusFor(Place place, int round)
    {
        int step = (int)Math.Round((place.Number - 1) * 42.0 / (Places.Count - 1));
        return (step + round) / 3 + round;
    }

    private static int RarityCapFor(Place place, int round) => round switch
    {
        0 => Math.Max(0, place.RarityCap - (place.Number is >= 6 and <= 10 or >= 17 and <= 24 or >= 35 and <= 41 ? 1 : 0)),
        1 => place.RarityCap,
        _ => Math.Min(3, place.RarityCap + (place.Number is <= 5 or >= 12 and <= 16 or >= 28 and <= 34 ? 1 : 0))
    };

    public static Event EventFor(PetProgress p, DateTime localNow) =>
        EventFor(p, localNow, Math.Clamp(p.TournamentPlace, 1, Math.Clamp(p.TournamentUnlocked, 1, Places.Count)));

    public static Event EventFor(PetProgress p, DateTime localNow, int placeNumber)
    {
        var place = PlaceFor(placeNumber);
        string slot = SlotFor(localNow);
        var rng = new BattleRng(Hash(CircuitSeed, $"tourney:{place.Id}:{slot}"));

        var bracket = new List<Contender>(RoundsPerTournament);
        for (int r = 0; r < RoundsPerTournament; r++)
        {
            string e = r == RoundsPerTournament - 1 || rng.Below(100) < 65
                ? place.Element
                : PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
            int bonus = BonusFor(place, r);
            int cap = RarityCapFor(place, r);
            int basics = Math.Max(0, 3 - r - (place.Number - 1) / 8);

            var own = new BattleRng(Hash(CircuitSeed, $"tourney:{place.Id}:{slot}:{r}"));
            string title = Names[own.Below(Names.Length)];
            var units = new List<PetWorld.EnemyUnit>(PetCards.SquadSize);
            for (int u = 0; u < PetCards.SquadSize; u++)
            {
                string ue = u == 0 || own.Below(100) < 60 ? e : PetGame.Wheel[own.Below(PetGame.Wheel.Count)];
                int lookSeed = (int)(own.Next() & 0x7FFFFFFF);
                var deck = DeckFor(own, ue, cap, basics);
                int[] stats = RollStats(own, bonus);
                string uName = u == 0 ? title : Names[own.Below(Names.Length)];
                units.Add(new PetWorld.EnemyUnit(u, uName, ue, stats[0], stats[1], stats[2], stats[3], deck, lookSeed));
            }
            bracket.Add(new Contender(r, RoundNames[r], title, e, units, units[0].LookSeed));
        }
        return new Event(slot, place.Name, place.Element, SlotEndsLocal(localNow), bracket, place.Number, place.Id, place.Name, place.RecommendedLevel);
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

    public static void SyncSlot(PetProgress p, string slot, int placeNumber = 1)
    {
        int place = Math.Clamp(placeNumber, 1, Places.Count);
        if (p.TournamentSlot == slot && (p.TournamentRunPlace == 0 || p.TournamentRunPlace == place))
        {
            p.TournamentRunPlace = place;
            return;
        }
        p.TournamentSlot = slot;
        p.TournamentRunPlace = place;
        p.TournamentRound = 0;
    }

    public static void Advance(PetProgress p, string slot, bool won, out bool champion, out bool firstClear) =>
        Advance(p, slot, p.TournamentPlace, won, out champion, out firstClear, out _);

    public static void Advance(PetProgress p, string slot, int placeNumber, bool won, out bool champion, out bool firstClear, out bool unlockedNext)
    {
        var place = PlaceFor(placeNumber);
        SyncSlot(p, slot, place.Number);
        champion = false;
        firstClear = false;
        unlockedNext = false;
        if (!won) return;
        if (p.TournamentRound < RoundsPerTournament - 1)
        {
            p.TournamentRound++;
            return;
        }
        champion = true;
        p.TournamentClearedPlaces ??= [];
        bool firstPlaceClear = !p.TournamentClearedPlaces.Contains(place.Id, StringComparer.Ordinal);
        if (firstPlaceClear) p.TournamentClearedPlaces.Add(place.Id);
        bool sameSlotWin = p.TournamentWonSlot == slot && (p.TournamentWonPlace == 0 || p.TournamentWonPlace == place.Number);
        firstClear = firstPlaceClear || !sameSlotWin;
        p.TournamentWonSlot = slot;
        p.TournamentWonPlace = place.Number;
        p.TournamentRound = 0;
        p.TournamentWins++;
        if (place.Number >= p.TournamentUnlocked && p.TournamentUnlocked < Places.Count)
        {
            p.TournamentUnlocked = place.Number + 1;
            unlockedNext = true;
        }
    }

    public static PetGame.BattleReward Reward(PetProgress p, int outcome, int round, bool champion, bool firstClear, DateTime nowUtc, int placeNumber = 1)
    {
        int place = Math.Clamp(placeNumber, 1, Places.Count);
        int effectiveStage = Math.Clamp(place + round * 2, 1, PetWorld.MaxStage);
        var baseReward = PetGame.Reward(p, outcome, effectiveStage, friend: true, nowUtc, boss: round == RoundsPerTournament - 1);
        if (!champion) return baseReward;
        int tierBonus = (place - 1) * 8;
        int bonusCoins = (firstClear ? 70 : 40) + tierBonus;
        int bonusXp = (firstClear ? 45 : 25) + (place - 1) * 5;
        p.Coins += bonusCoins;
        int extraLevels = PetGame.AddXp(p, bonusXp);
        return new PetGame.BattleReward(baseReward.Xp + bonusXp, baseReward.Coins + bonusCoins, baseReward.LevelsGained + extraLevels);
    }

    public static PetCard? RollChampionCard(PetProgress p, Random random, bool firstClear, int placeNumber = 1)
    {
        var pool = PetCards.Obtainable(p).Where(c => PetCards.Owned(p, c.Id) < PetCards.MaxOwned).ToList();
        if (pool.Count == 0) pool = PetCards.Obtainable(p).ToList();
        int roll = random.Next(100);
        int tierBoost = Math.Clamp((placeNumber - 1) / 3, 0, 16);
        string rarity = firstClear
            ? (roll < 8 + tierBoost ? PetCards.Legendary : roll < 38 + tierBoost * 2 ? PetCards.Epic : PetCards.Rare)
            : (roll < 4 + tierBoost / 2 ? PetCards.Legendary : roll < 22 + tierBoost ? PetCards.Epic : roll < 65 + tierBoost ? PetCards.Rare : PetCards.Common);
        var tier = pool.Where(c => c.Rarity == rarity).ToList();
        if (tier.Count == 0) tier = pool;
        return tier[random.Next(tier.Count)];
    }

    /// <summary>
    /// Builds an 8-team single-elimination bracket around the player's 3-round cup path.
    /// The 4 other seeded rivals are deterministic per venue and hourly cup slot and advance alongside the player.
    /// </summary>
    public static BracketTree BuildTree(Event ev, PetProgress p, string playerName, int playerLookSeed = 0)
    {
        string placeKey = ev.PlaceId.Length > 0 ? ev.PlaceId : PlaceFor(ev.PlaceNumber).Id;
        var rng = new BattleRng(Hash(CircuitSeed, $"tourney-tree:{placeKey}:{ev.Slot}"));
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { playerName };
        foreach (var c in ev.Bracket) used.Add(c.Name);

        BracketEntrant MakeRival()
        {
            string name = Names[rng.Below(Names.Length)];
            for (int tries = 0; tries < 24 && used.Contains(name); tries++)
                name = Names[rng.Below(Names.Length)];
            used.Add(name);
            string el = rng.Below(100) < 45 ? ev.Element : PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
            int look = (int)(rng.Next() & 0x7FFFFFFF);
            return new BracketEntrant(name, el, look, IsPlayer: false);
        }

        string playerEl = PetCards.PetAt(p, 0).Element;
        var player = new BracketEntrant(string.IsNullOrWhiteSpace(playerName) ? "You" : playerName, playerEl, playerLookSeed, IsPlayer: true);
        var qfFoe = new BracketEntrant(ev.Bracket[0].Name, ev.Bracket[0].Element, ev.Bracket[0].LookSeed, IsPlayer: false);
        var sfFoe = new BracketEntrant(ev.Bracket[1].Name, ev.Bracket[1].Element, ev.Bracket[1].LookSeed, IsPlayer: false);
        var finFoe = new BracketEntrant(ev.Bracket[2].Name, ev.Bracket[2].Element, ev.Bracket[2].LookSeed, IsPlayer: false);

        var rA = MakeRival();
        var rB = MakeRival();
        var rC = MakeRival();
        var rD = MakeRival();
        var tbd = new BracketEntrant("TBD", ev.Element, 0, IsPlayer: false, Known: false);

        bool sameRunPlace = p.TournamentRunPlace == 0 || p.TournamentRunPlace == ev.PlaceNumber;
        bool sameWonPlace = p.TournamentWonPlace == 0 || p.TournamentWonPlace == ev.PlaceNumber;
        bool clearedSlot = p.TournamentWonSlot == ev.Slot && sameWonPlace && (!sameRunPlace || p.TournamentRound == 0);
        int roundInPlace = p.TournamentSlot == ev.Slot && sameRunPlace
            ? Math.Clamp(p.TournamentRound, 0, RoundsPerTournament)
            : 0;
        int progress = clearedSlot && roundInPlace == 0 ? RoundsPerTournament : roundInPlace;

        int qfResolved = progress >= 1 ? 0 : -1;
        var qf = new BracketMatch[]
        {
            new(0, 0, player, qfFoe, progress >= 1 ? 0 : -1, IsPlayerMatch: true, IsCurrent: progress == 0),
            new(0, 1, sfFoe, rA, qfResolved, IsPlayerMatch: false, IsCurrent: false),
            new(0, 2, finFoe, rB, qfResolved, IsPlayerMatch: false, IsCurrent: false),
            new(0, 3, rC, rD, qfResolved, IsPlayerMatch: false, IsCurrent: false)
        };

        var sf0Top = progress >= 1 ? player : tbd;
        var sf0Bot = progress >= 1 ? sfFoe : tbd;
        var sf1Top = progress >= 1 ? finFoe : tbd;
        var sf1Bot = progress >= 1 ? rC : tbd;
        var sf = new BracketMatch[]
        {
            new(1, 0, sf0Top, sf0Bot, progress >= 2 ? 0 : -1, IsPlayerMatch: progress >= 1, IsCurrent: progress == 1),
            new(1, 1, sf1Top, sf1Bot, progress >= 2 ? 0 : -1, IsPlayerMatch: false, IsCurrent: false)
        };

        var finTop = progress >= 2 ? player : tbd;
        var finBot = progress >= 2 ? finFoe : tbd;
        var final = new BracketMatch(2, 0, finTop, finBot, progress >= 3 ? 0 : -1, IsPlayerMatch: progress >= 2, IsCurrent: progress == 2);

        return new BracketTree(qf, sf, final, progress >= 3 ? player : null);
    }
}
