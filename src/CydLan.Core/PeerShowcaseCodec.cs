using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CydLan.Core;

/// <summary>Sanitized snapshot of one squad pet shared on a peer's profile.</summary>
public sealed record PeerPetShowcase(string Name, string Element, string PetCode);

/// <summary>Sanitized read-only summary of a peer's active theme palette and font.</summary>
public sealed record PeerThemeShowcase(
    string Tag,
    bool SystemDark,
    string Accent,
    string Canvas,
    string Sidebar,
    string Rail,
    string OutBubble,
    string InBubble,
    string Finish,
    double FinishIntensity,
    string UiFont);

/// <summary>Sanitized profile showcase shared by CydLan peers (squad, World/Tournament progress, theme).</summary>
public sealed record PeerShowcase(
    int Level,
    int WorldStage,
    int WorldFight,
    string WorldStageName,
    string WorldElement,
    string TourneySlot,
    string TourneyName,
    string TourneyElement,
    int TourneyRound,
    bool TourneyCleared,
    int TourneyWins,
    IReadOnlyList<PeerPetShowcase> Pets,
    PeerThemeShowcase Theme);

/// <summary>Compact wire encoding so CydLan peers share squad, progression, and read-only theme summaries safely.</summary>
public static class PeerShowcaseCodec
{
    public const string Prefix = "CYDSHOW1:";
    public const int MaxLength = 4096;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };

    private sealed class WirePet
    {
        [JsonPropertyName("n")] public string? Name { get; set; }
        [JsonPropertyName("e")] public string? Element { get; set; }
        [JsonPropertyName("c")] public string? Code { get; set; }
    }

    private sealed class WireTheme
    {
        [JsonPropertyName("t")] public string? Tag { get; set; }
        [JsonPropertyName("sd")] public bool SystemDark { get; set; }
        [JsonPropertyName("ac")] public string? Accent { get; set; }
        [JsonPropertyName("cv")] public string? Canvas { get; set; }
        [JsonPropertyName("sb")] public string? Sidebar { get; set; }
        [JsonPropertyName("rl")] public string? Rail { get; set; }
        [JsonPropertyName("ob")] public string? OutBubble { get; set; }
        [JsonPropertyName("ib")] public string? InBubble { get; set; }
        [JsonPropertyName("fn")] public string? Finish { get; set; }
        [JsonPropertyName("fi")] public double FinishIntensity { get; set; }
        [JsonPropertyName("ft")] public string? UiFont { get; set; }
    }

    private sealed class WireShowcase
    {
        [JsonPropertyName("l")] public int Level { get; set; } = 1;
        [JsonPropertyName("ws")] public int WorldStage { get; set; } = 1;
        [JsonPropertyName("wf")] public int WorldFight { get; set; }
        [JsonPropertyName("wn")] public string? WorldStageName { get; set; }
        [JsonPropertyName("we")] public string? WorldElement { get; set; }
        [JsonPropertyName("ts")] public string? TourneySlot { get; set; }
        [JsonPropertyName("tn")] public string? TourneyName { get; set; }
        [JsonPropertyName("te")] public string? TourneyElement { get; set; }
        [JsonPropertyName("tr")] public int TourneyRound { get; set; }
        [JsonPropertyName("tc")] public bool TourneyCleared { get; set; }
        [JsonPropertyName("tw")] public int TourneyWins { get; set; }
        [JsonPropertyName("p")] public List<WirePet>? Pets { get; set; }
        [JsonPropertyName("th")] public WireTheme? Theme { get; set; }
    }

    public static string Encode(AppSettings settings, DateTime? localNow = null, bool? systemDark = null)
    {
        var p = CloneForShowcase(settings.PetGame);
        var now = localNow ?? DateTime.Now;
        var stage = PetWorld.StageOf(p.Seed, p.Stage);
        var tourney = PetTournament.EventFor(p, now);
        bool sameSlot = p.TournamentSlot == tourney.Slot && (p.TournamentRunPlace == 0 || p.TournamentRunPlace == tourney.PlaceNumber);
        int currentRound = sameSlot ? Math.Clamp(p.TournamentRound, 0, PetTournament.RoundsPerTournament - 1) : 0;
        bool clearedSlot = p.TournamentWonSlot == tourney.Slot && (p.TournamentWonPlace == 0 || p.TournamentWonPlace == tourney.PlaceNumber);

        string themeTag = NormalizeThemeTag(settings.Theme);
        string finish = CleanToken(settings.ColorFinish, 24).ToLowerInvariant();
        if (finish == "off") finish = "";

        var wire = new WireShowcase
        {
            Level = Math.Clamp(p.Level, 1, PetGame.MaxLevel),
            WorldStage = Math.Clamp(p.Stage, 1, PetWorld.MaxStage),
            WorldFight = Math.Clamp(p.StageFight, 0, PetWorld.FightsPerStage - 1),
            WorldStageName = CleanText(stage.Name, 40),
            WorldElement = PetGame.NormalizeElement(stage.Element),
            TourneySlot = CleanText(tourney.Slot, 24),
            TourneyName = CleanText(tourney.Name, 40),
            TourneyElement = PetGame.NormalizeElement(tourney.Element),
            TourneyRound = currentRound,
            TourneyCleared = clearedSlot,
            TourneyWins = Math.Max(0, p.TournamentWins),
            Pets = BuildWirePets(settings, p),
            Theme = new WireTheme
            {
                Tag = themeTag,
                SystemDark = themeTag == "system" && systemDark == true,
                Accent = CleanHex(settings.CustomAccentColor),
                Canvas = CleanHex(settings.CustomChatBackgroundColor),
                Sidebar = CleanHex(settings.CustomSidebarColor),
                Rail = CleanHex(settings.CustomRailColor),
                OutBubble = CleanHex(settings.CustomOutgoingBubbleColor),
                InBubble = CleanHex(settings.CustomIncomingBubbleColor),
                Finish = finish,
                FinishIntensity = finish.Length > 0 ? Math.Round(ClampUnit(settings.ColorFinishIntensity, .65), 2) : 0,
                UiFont = CleanText(settings.UiFont, 48)
            }
        };

        return EncodeWire(wire);
    }

    public static string EncodeShowcase(PeerShowcase showcase)
    {
        var s = SanitizeShowcase(showcase);
        var wire = new WireShowcase
        {
            Level = s.Level,
            WorldStage = s.WorldStage,
            WorldFight = s.WorldFight,
            WorldStageName = s.WorldStageName,
            WorldElement = s.WorldElement,
            TourneySlot = s.TourneySlot,
            TourneyName = s.TourneyName,
            TourneyElement = s.TourneyElement,
            TourneyRound = s.TourneyRound,
            TourneyCleared = s.TourneyCleared,
            TourneyWins = s.TourneyWins,
            Pets = s.Pets.Select(pet => new WirePet
            {
                Name = pet.Name,
                Element = pet.Element,
                Code = pet.PetCode
            }).ToList(),
            Theme = new WireTheme
            {
                Tag = s.Theme.Tag,
                SystemDark = s.Theme.SystemDark,
                Accent = s.Theme.Accent,
                Canvas = s.Theme.Canvas,
                Sidebar = s.Theme.Sidebar,
                Rail = s.Theme.Rail,
                OutBubble = s.Theme.OutBubble,
                InBubble = s.Theme.InBubble,
                Finish = s.Theme.Finish,
                FinishIntensity = Math.Round(s.Theme.FinishIntensity, 2),
                UiFont = s.Theme.UiFont
            }
        };
        return EncodeWire(wire);
    }

    public static string SanitizeWireCode(string? raw) =>
        TryDecode(raw, out var parsed) && parsed is not null ? EncodeShowcase(parsed) : "";

    public static bool TryDecode(string? code, out PeerShowcase? showcase)
    {
        showcase = null;
        if (string.IsNullOrWhiteSpace(code)) return false;
        string trimmed = code.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal) || trimmed.Length > MaxLength) return false;

        string payload = trimmed[Prefix.Length..].Replace('-', '+').Replace('_', '/');
        int mod = payload.Length % 4;
        if (mod == 1) return false;
        if (mod > 0) payload += new string('=', 4 - mod);

        try
        {
            byte[] json = Convert.FromBase64String(payload);
            var wire = JsonSerializer.Deserialize<WireShowcase>(json, JsonOptions);
            if (wire is null) return false;

            int stageNum = Math.Clamp(wire.WorldStage, 1, PetWorld.MaxStage);
            string stageName = CleanText(wire.WorldStageName, 40);
            if (stageName.Length == 0) stageName = $"Stage {stageNum}";

            var pets = new List<PeerPetShowcase>(PetCards.SquadSize);
            for (int i = 0; i < PetCards.SquadSize; i++)
            {
                var src = wire.Pets is not null && i < wire.Pets.Count ? wire.Pets[i] : null;
                string petName = CleanText(src?.Name, 24);
                if (petName.Length == 0) petName = PetGame.DefaultPetName(i);
                string element = PetGame.NormalizeElement(src?.Element);
                string petCode = CompanionProfileCodec.SanitizeWireCode(src?.Code);
                pets.Add(new PeerPetShowcase(petName, element, petCode));
            }

            var th = wire.Theme;
            var theme = new PeerThemeShowcase(
                NormalizeThemeTag(th?.Tag),
                th?.SystemDark == true,
                CleanHex(th?.Accent),
                CleanHex(th?.Canvas),
                CleanHex(th?.Sidebar),
                CleanHex(th?.Rail),
                CleanHex(th?.OutBubble),
                CleanHex(th?.InBubble),
                CleanToken(th?.Finish, 24),
                ClampUnit(th?.FinishIntensity ?? .65, .65),
                CleanText(th?.UiFont, 48));

            showcase = new PeerShowcase(
                Math.Clamp(wire.Level, 1, PetGame.MaxLevel),
                stageNum,
                Math.Clamp(wire.WorldFight, 0, PetWorld.FightsPerStage - 1),
                stageName,
                PetGame.NormalizeElement(wire.WorldElement),
                CleanText(wire.TourneySlot, 24),
                CleanText(wire.TourneyName, 40),
                PetGame.NormalizeElement(wire.TourneyElement),
                Math.Clamp(wire.TourneyRound, 0, PetTournament.RoundsPerTournament - 1),
                wire.TourneyCleared,
                Math.Max(0, wire.TourneyWins),
                pets,
                theme);
            return true;
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            return false;
        }
    }

    private static string EncodeWire(WireShowcase wire)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(wire, JsonOptions);
        string b64 = Convert.ToBase64String(json).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        string code = Prefix + b64;
        return code.Length <= MaxLength ? code : "";
    }

    private static PetProgress CloneForShowcase(PetProgress? source)
    {
        var copy = new PetProgress
        {
            Seed = source?.Seed ?? 1,
            Level = source?.Level ?? 1,
            Element = PetGame.NormalizeElement(source?.Element),
            BasePower = source?.BasePower ?? PetGame.EvenStat,
            BaseGuard = source?.BaseGuard ?? PetGame.EvenStat,
            BaseSpeed = source?.BaseSpeed ?? PetGame.EvenStat,
            BaseVitality = source?.BaseVitality ?? PetGame.EvenStat,
            Power = source?.Power ?? 0,
            Guard = source?.Guard ?? 0,
            Speed = source?.Speed ?? 0,
            Vitality = source?.Vitality ?? 0,
            Stage = source?.Stage ?? 1,
            StageFight = source?.StageFight ?? 0,
            TournamentSlot = source?.TournamentSlot ?? "",
            TournamentRound = source?.TournamentRound ?? 0,
            TournamentWonSlot = source?.TournamentWonSlot ?? "",
            TournamentWins = source?.TournamentWins ?? 0,
            TournamentPlace = source?.TournamentPlace ?? 1,
            TournamentUnlocked = source?.TournamentUnlocked ?? 1,
            TournamentRunPlace = source?.TournamentRunPlace ?? 0,
            TournamentWonPlace = source?.TournamentWonPlace ?? 0,
            TournamentClearedPlaces = source?.TournamentClearedPlaces?.ToList() ?? [],
            Squad = source?.Squad?.Select(m => new PetMember
            {
                Name = m.Name,
                Element = m.Element,
                BasePower = m.BasePower,
                BaseGuard = m.BaseGuard,
                BaseSpeed = m.BaseSpeed,
                BaseVitality = m.BaseVitality,
                Power = m.Power,
                Guard = m.Guard,
                Speed = m.Speed,
                Vitality = m.Vitality,
                PetCode = m.PetCode,
                OnScreen = m.OnScreen
            }).ToList() ?? []
        };
        PetGame.Normalize(copy);
        PetCards.EnsureSquad(copy);
        return copy;
    }

    private static List<WirePet> BuildWirePets(AppSettings settings, PetProgress progress)
    {
        string slot0Code = CompanionProfileCodec.Encode(settings);
        var result = new List<WirePet>(PetCards.SquadSize);
        for (int i = 0; i < PetCards.SquadSize; i++)
        {
            var m = progress.Squad[i];
            string code = i == 0 ? slot0Code : CompanionProfileCodec.SanitizeWireCode(m.PetCode);
            result.Add(new WirePet
            {
                Name = CleanText(m.Name, 24) is { Length: > 0 } n ? n : PetGame.DefaultPetName(i),
                Element = PetGame.NormalizeElement(m.Element),
                Code = code
            });
        }
        return result;
    }

    private static PeerShowcase SanitizeShowcase(PeerShowcase s)
    {
        var pets = new List<PeerPetShowcase>(PetCards.SquadSize);
        for (int i = 0; i < PetCards.SquadSize; i++)
        {
            var src = i < s.Pets.Count ? s.Pets[i] : null;
            string name = CleanText(src?.Name, 24);
            if (name.Length == 0) name = PetGame.DefaultPetName(i);
            pets.Add(new PeerPetShowcase(
                name,
                PetGame.NormalizeElement(src?.Element),
                CompanionProfileCodec.SanitizeWireCode(src?.PetCode)));
        }

        int stageNum = Math.Clamp(s.WorldStage, 1, PetWorld.MaxStage);
        string stageName = CleanText(s.WorldStageName, 40);
        if (stageName.Length == 0) stageName = $"Stage {stageNum}";

        return new PeerShowcase(
            Math.Clamp(s.Level, 1, PetGame.MaxLevel),
            stageNum,
            Math.Clamp(s.WorldFight, 0, PetWorld.FightsPerStage - 1),
            stageName,
            PetGame.NormalizeElement(s.WorldElement),
            CleanText(s.TourneySlot, 24),
            CleanText(s.TourneyName, 40),
            PetGame.NormalizeElement(s.TourneyElement),
            Math.Clamp(s.TourneyRound, 0, PetTournament.RoundsPerTournament - 1),
            s.TourneyCleared,
            Math.Max(0, s.TourneyWins),
            pets,
            new PeerThemeShowcase(
                NormalizeThemeTag(s.Theme.Tag),
                s.Theme.SystemDark,
                CleanHex(s.Theme.Accent),
                CleanHex(s.Theme.Canvas),
                CleanHex(s.Theme.Sidebar),
                CleanHex(s.Theme.Rail),
                CleanHex(s.Theme.OutBubble),
                CleanHex(s.Theme.InBubble),
                CleanToken(s.Theme.Finish, 24),
                ClampUnit(s.Theme.FinishIntensity, .65),
                CleanText(s.Theme.UiFont, 48)));
    }

    private static string NormalizeThemeTag(string? raw)
    {
        string clean = CleanToken(raw, 32).ToLowerInvariant();
        return clean.Length > 0 ? clean : "light";
    }

    private static string CleanToken(string? raw, int max)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var sb = new StringBuilder(Math.Min(raw.Length, max));
        foreach (char ch in raw.Trim())
        {
            if (char.IsLetterOrDigit(ch) || ch is '-' or '_')
            {
                sb.Append(ch);
                if (sb.Length == max) break;
            }
        }
        return sb.ToString();
    }

    private static string CleanText(string? raw, int max)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var sb = new StringBuilder(Math.Min(raw.Length, max));
        foreach (char ch in raw.Trim())
        {
            if (!char.IsControl(ch))
            {
                sb.Append(ch);
                if (sb.Length == max) break;
            }
        }
        return sb.ToString();
    }

    private static string CleanHex(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim().TrimStart('#').ToUpperInvariant();
        if (s.Length is not (6 or 8)) return "";
        foreach (char ch in s)
        {
            bool hex = (ch >= '0' && ch <= '9') || (ch >= 'A' && ch <= 'F');
            if (!hex) return "";
        }
        return "#" + s;
    }

    private static double ClampUnit(double value, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, .1, 1.0) : fallback;
}
