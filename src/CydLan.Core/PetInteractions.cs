namespace CydLan.Core;

public static class PetInteractionCategory
{
    public const string Pet = "pet";
    public const string Play = "play";
    public const string Feed = "feed";
    public const string Poke = "poke";
    public const string Hover = "hover";
    public const string Drag = "drag";
    public const string Drop = "drop";
    public const string Shake = "shake";
    public const string Dodge = "dodge";
    public const string Idle = "idle";
    public const string Wake = "wake";
    public const string Tuck = "tuck";
    public const string ChatClose = "chat_close";
    public const string Incoming = "incoming";
    public const string PeerOnline = "peer_online";
    public const string Trick = "trick";

    public static readonly string[] All =
    [
        Pet, Play, Feed, Poke, Hover, Drag, Drop, Shake, Dodge,
        Idle, Wake, Tuck, ChatClose, Incoming, PeerOnline, Trick
    ];
}

public sealed record PetInteraction(
    int Id,
    string Category,
    string Line,
    string Action,
    string Mood,
    bool Hop = false,
    bool Zoomies = false,
    string? TraitHint = null);

/// <summary>
/// Over 1,000 distinct companion interactions spanning reactions, tricks, skits, moods, and choreographed animations.
/// </summary>
public static partial class PetInteractionCatalog
{
    private static readonly Lazy<IReadOnlyList<PetInteraction>> LazyAll = new(BuildAll);
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<PetInteraction>>> LazyByCategory =
        new(() => All.GroupBy(x => x.Category, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PetInteraction>)g.ToArray(), StringComparer.Ordinal));

    public static IReadOnlyList<PetInteraction> All => LazyAll.Value;
    public static int TotalCount => All.Count;

    public static IReadOnlyList<PetInteraction> ForCategory(string category) =>
        LazyByCategory.Value.TryGetValue(category, out var list) ? list : All;

    private static IReadOnlyList<PetInteraction> BuildAll()
    {
        var list = new List<PetInteraction>(1400);
        var seenLines = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string category, string line, string action, string mood, bool hop = false, bool zoomies = false, string? trait = null)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (!seenLines.Add(line)) return;
            list.Add(new PetInteraction(list.Count, category, line, action, mood, hop, zoomies, trait));
        }

        void AddBatch(string category, string[] lines, string[] actions, string[] moods, bool hop = false, bool zoomies = false, string? trait = null)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                Add(
                    category,
                    lines[i],
                    actions[i % actions.Length],
                    moods[i % moods.Length],
                    hop,
                    zoomies,
                    trait);
            }
        }

        PopulateCoreCategories(Add, AddBatch);
        PopulateAmbientAndTrickCategories(Add, AddBatch);
        PopulateTraitAndThemedPacks(Add, AddBatch);

        return list;
    }
}

/// <summary>
/// Non-repeating shuffled interaction deck per category so the companion delivers a fresh reaction every time.
/// </summary>
public sealed class PetInteractionDeck
{
    private readonly Random random;
    private readonly Dictionary<string, Queue<PetInteraction>> decks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> lastIdByCategory = new(StringComparer.Ordinal);
    private readonly HashSet<int> seenIds = [];

    public PetInteractionDeck(Random? random = null)
    {
        this.random = random ?? Random.Shared;
    }

    public int SeenCount => seenIds.Count;

    public PetInteraction Next(string category, IReadOnlySet<string>? traits = null)
    {
        if (!decks.TryGetValue(category, out var queue) || queue.Count == 0)
        {
            queue = BuildShuffledQueue(category, traits);
            decks[category] = queue;
        }

        // If the pet has traits, gently prefer a trait-matching entry near the front without breaking non-repetition.
        if (traits is { Count: > 0 } && queue.Count > 1 && random.Next(100) < 60)
        {
            PetInteraction? preferred = null;
            int count = queue.Count;
            var buffer = new List<PetInteraction>(count);
            for (int i = 0; i < count; i++)
            {
                var item = queue.Dequeue();
                if (preferred is null && item.TraitHint is not null && traits.Contains(item.TraitHint))
                    preferred = item;
                else
                    buffer.Add(item);
            }
            foreach (var item in buffer) queue.Enqueue(item);
            if (preferred is not null)
            {
                Record(category, preferred);
                return preferred;
            }
        }

        var next = queue.Dequeue();
        Record(category, next);
        return next;
    }

    /// <summary>Picks a fresh interaction from across all playful/trick/idle categories for on-demand "Interact".</summary>
    public PetInteraction NextSurprise(IReadOnlySet<string>? traits = null)
    {
        string[] pool =
        [
            PetInteractionCategory.Trick,
            PetInteractionCategory.Trick,
            PetInteractionCategory.Idle,
            PetInteractionCategory.Play,
            PetInteractionCategory.Pet
        ];
        return Next(pool[random.Next(pool.Length)], traits);
    }

    public string FormatLine(PetInteraction interaction, string? name = null, string? extra = null)
    {
        string line = interaction.Line;
        if (!string.IsNullOrWhiteSpace(name))
            line = line.Replace("{name}", name.Trim(), StringComparison.Ordinal);
        if (!string.IsNullOrWhiteSpace(extra))
            line = line.Replace("{extra}", extra.Trim(), StringComparison.Ordinal);
        return line;
    }

    private void Record(string category, PetInteraction item)
    {
        lastIdByCategory[category] = item.Id;
        seenIds.Add(item.Id);
    }

    private Queue<PetInteraction> BuildShuffledQueue(string category, IReadOnlySet<string>? traits)
    {
        var source = PetInteractionCatalog.ForCategory(category);
        var arr = source.ToArray();

        // Fisher-Yates shuffle.
        for (int i = arr.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }

        // Guarantee no back-to-back repeat across reshuffles.
        if (arr.Length > 1 && lastIdByCategory.TryGetValue(category, out int lastId) && arr[0].Id == lastId)
        {
            int swap = 1 + random.Next(arr.Length - 1);
            (arr[0], arr[swap]) = (arr[swap], arr[0]);
        }

        _ = traits;
        return new Queue<PetInteraction>(arr);
    }
}
