namespace CydLan.Core;

/// <summary>
/// The local world for grinding: an endless run of randomly generated stages, each with a biome element and three
/// 3v3 squad fights, the last one a boss squad. Stages come from the install's seed, so a stage is identical on retry.
/// </summary>
public static class PetWorld
{
    public const int MaxStage = 999, FightsPerStage = 3;

    public sealed record EnemyUnit(int Slot, string Name, string Element, int Power, int Guard, int Speed, int Vitality, IReadOnlyList<string> Deck, int LookSeed);
    public sealed record Enemy(int Index, string Name, string Element, bool Boss, IReadOnlyList<EnemyUnit> Units, int LookSeed);
    public sealed record Stage(int Number, string Name, string Element, IReadOnlyList<Enemy> Fights);

    private static readonly Dictionary<string, string[]> Places = new()
    {
        ["tide"] = ["Coral Shallows", "Misty Lagoon", "Tidepool Cove", "Sunken Pier", "Bubble Reef", "Rainy Delta"],
        ["blaze"] = ["Cinder Flats", "Ember Canyon", "Lava Steps", "Smoky Ridge", "Ash Hollow", "Kiln Peak"],
        ["frost"] = ["Snowdrift Pass", "Icicle Caves", "Frozen Lake", "Glacier Gate", "Hailstone Hill", "Polar Camp"],
        ["leaf"] = ["Mossy Grove", "Bramble Path", "Fern Valley", "Old Oak Wood", "Petal Meadow", "Vine Ruins"],
        ["light"] = ["Sunlit Plaza", "Halo Fields", "Crystal Spire", "Dawn Temple", "Golden Steps", "Lantern Road"],
        ["shadow"] = ["Gloom Marsh", "Night Market", "Raven Crypt", "Moonless Alley", "Hollow Manor", "Void Well"],
        ["volt"] = ["Storm Plateau", "Static Fields", "Thunder Tower", "Neon Yard", "Spark Mine", "Cloud Docks"]
    };

    private static readonly string[] Titles = ["Wild", "Feral", "Sneaky", "Grumpy", "Brave", "Sleepy", "Angry", "Shiny", "Tiny", "Mighty"];
    private static readonly string[] BossTitles = ["Chief", "Warden", "Overlord", "Champion", "Guardian", "King", "Queen"];
    private static readonly string[] UnitTitles = ["Vanguard", "Mystic", "Striker", "Bruiser", "Scout", "Trickster", "Brawler", "Spark"];

    private static ulong Hash(long seed, string text)
    {
        ulong h = 1469598103934665603UL ^ (ulong)seed;
        foreach (char ch in text) { h ^= ch; h *= 1099511628211UL; }
        return new BattleRng(h).Next();
    }

    public static Stage StageOf(long seed, int number)
    {
        number = Math.Clamp(number, 1, MaxStage);
        var rng = new BattleRng(Hash(seed, "stage:" + number));
        string element = PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
        var places = Places[element];
        string name = places[rng.Below(places.Length)];
        var fights = new List<Enemy>();
        for (int i = 0; i < FightsPerStage; i++)
        {
            bool boss = i == FightsPerStage - 1;
            string leadElement = boss || rng.Below(100) < 65 ? element : PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
            int bonus = Math.Min(PetGame.MaxBonusPoints, (number - 1) / 3 + i + (boss ? 2 : 0));
            string title = boss ? BossTitles[rng.Below(BossTitles.Length)] : Titles[rng.Below(Titles.Length)];
            var units = new List<EnemyUnit>(PetCards.SquadSize);
            for (int u = 0; u < PetCards.SquadSize; u++)
            {
                string ue = u == 0 || rng.Below(100) < 55 ? leadElement : PetGame.Wheel[rng.Below(PetGame.Wheel.Count)];
                int[] stats = RollStats(rng, bonus, u);
                int lookSeed = (int)(rng.Next() & 0x7FFFFFFF);
                string uName = u == 0 ? title : UnitTitles[rng.Below(UnitTitles.Length)];
                units.Add(new EnemyUnit(u, uName, ue, stats[0], stats[1], stats[2], stats[3], DeckFor(rng, ue, number, boss, u), lookSeed));
            }
            fights.Add(new Enemy(i, title, leadElement, boss, units, units[0].LookSeed));
        }
        return new Stage(number, name, element, fights);
    }

    /// <summary>Base spread of 20 plus bonus points, lightly tilted toward role (Front = tanky, Back = fast/power).</summary>
    private static int[] RollStats(BattleRng rng, int bonus, int slot)
    {
        int[] v = [PetGame.BaseStatMin, PetGame.BaseStatMin, PetGame.BaseStatMin, PetGame.BaseStatMin];
        for (int left = PetGame.BaseTotal - 4 * PetGame.BaseStatMin; left > 0;)
        {
            int i = rng.Below(100) < 25 ? (slot == 0 ? 1 + rng.Below(2) * 2 : slot == 2 ? rng.Below(2) * 2 : rng.Below(4)) : rng.Below(4);
            if (v[i] >= PetGame.BaseStatMax) continue;
            v[i]++; left--;
        }
        for (int i = 0; i < bonus; i++) v[rng.Below(4)]++;
        return v;
    }

    /// <summary>Highest card rarity enemies use on a stage: commons first, legendaries only deep in the world.</summary>
    public static int RarityCap(int stage, bool boss) => Math.Min(3, (stage >= 25 ? 3 : stage >= 10 ? 2 : stage >= 3 ? 1 : 0) + (boss ? 1 : 0));

    private static List<string> DeckFor(BattleRng rng, string element, int stage, bool boss, int slot)
    {
        int cap = RarityCap(stage, boss);
        var own = PetCards.Cards.Where(c => c.Element == element && PetCards.RarityRank(c.Rarity) <= cap).ToList();
        var other = PetCards.Cards.Where(c => c.Element != element && PetCards.RarityRank(c.Rarity) <= cap).ToList();
        var deck = new List<string> { slot == 0 ? "guard" : "strike" };
        for (int tries = 0; deck.Count < PetCards.PetDeckSize && tries < 300; tries++)
        {
            var pool = rng.Below(100) < 70 ? own : other;
            var card = pool[rng.Below(pool.Count)];
            if (deck.Count(c => c == card.Id) >= PetCards.CopyLimit(card)) continue;
            if (card.Kind == "heal" && deck.Count(c => PetCards.CardOf(c).Kind == "heal") >= PetCards.EnemyHealCards) continue;
            if (deck.Count == PetCards.PetDeckSize - 1 && deck.All(c => PetCards.CardOf(c).Damage == 0) && card.Damage == 0) continue;
            deck.Add(card.Id);
        }
        while (deck.Count < PetCards.PetDeckSize) deck.Add("strike");
        return deck;
    }

    public static PetCards.Loadout LoadoutOf(Stage stage, Enemy enemy, string displayName, IReadOnlyList<string> petCodes)
    {
        var units = enemy.Units.Select((u, i) => new PetCards.UnitLoadout(
            u.Name,
            i < petCodes.Count ? petCodes[i] : "",
            u.Element,
            PetCards.MaxHpFor(u.Vitality),
            u.Power, u.Guard, u.Speed, u.Deck, u.Vitality)).ToList();
        return new(displayName, stage.Number, units);
    }

    /// <summary>Moves the player on after a fight: wins advance to the next fight, beating the boss opens the next stage.</summary>
    public static bool Advance(PetProgress p, bool won)
    {
        if (!won) return false;
        if (p.StageFight < FightsPerStage - 1) { p.StageFight++; return false; }
        p.StageFight = 0;
        if (p.Stage < MaxStage) p.Stage++;
        return true;
    }
}
