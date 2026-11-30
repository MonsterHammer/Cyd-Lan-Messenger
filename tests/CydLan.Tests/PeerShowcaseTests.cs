using System.Net;
using System.Text;
using System.Text.Json;
using CydLan.Core;

internal static class PeerShowcaseTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static async Task Until(Func<bool> predicate)
    {
        using var deadline = new CancellationTokenSource(8000);
        while (!predicate()) await Task.Delay(15, deadline.Token);
    }

    public static async Task RunAsync()
    {
        TestCodecRoundTrip();
        TestSanitizationAndRejection();
        await TestLiveLanShowcaseAndUpdateAsync();
    }

    private static void TestCodecRoundTrip()
    {
        var now = new DateTime(2026, 11, 30, 14, 15, 0, DateTimeKind.Local);
        var slot = PetTournament.SlotFor(now);
        var settings = new AppSettings
        {
            DisplayName = "Aria",
            Theme = "cyberpunk",
            CustomAccentColor = "#ff44aa",
            CustomSidebarColor = "#141824",
            CustomChatBackgroundColor = "#0f121a",
            CustomRailColor = "#0b0e14",
            CustomOutgoingBubbleColor = "#2c1e38",
            CustomIncomingBubbleColor = "#1a2030",
            ColorFinish = "pastel",
            ColorFinishIntensity = .75,
            UiFont = "Consolas",
            PetBody = "star",
            PetEars = "cat",
            PetAura = "ring",
            PetGame = new PetProgress
            {
                Seed = 42,
                Level = 18,
                Stage = 9,
                StageFight = 2,
                TournamentSlot = slot,
                TournamentRound = 1,
                TournamentWonSlot = slot,
                TournamentWins = 5,
                Squad =
                [
                    new() { Name = "Nova", Element = "light", PetCode = "" },
                    new() { Name = "Ripple", Element = "tide", PetCode = CompanionProfileCodec.Encode(new AppSettings { PetBody = "round", PetEyes = "happy", PetBodyColor = "#55AAFF" }) },
                    new() { Name = "Cinder", Element = "blaze", PetCode = CompanionProfileCodec.Encode(new AppSettings { PetBody = "mecha", PetHat = "crown" }) }
                ]
            }
        };

        string encoded = PeerShowcaseCodec.Encode(settings, now);
        Check(encoded.StartsWith(PeerShowcaseCodec.Prefix, StringComparison.Ordinal) && encoded.Length <= PeerShowcaseCodec.MaxLength,
            "Encoded showcase must stay compact with the CYDSHOW1 prefix.");
        if (!PeerShowcaseCodec.TryDecode(encoded, out var decoded) || decoded is null)
            throw new Exception("Encoded showcase must decode cleanly.");

        var s = decoded;
        var expectedStage = PetWorld.StageOf(42, 9);
        var expectedTourney = PetTournament.EventFor(settings.PetGame, now);
        Check(s.Level == 18 && s.WorldStage == 9 && s.WorldFight == 2 && s.WorldStageName == expectedStage.Name,
            "World level, stage, fight, and stage name must round-trip.");
        Check(s.TourneySlot == slot && s.TourneyName == expectedTourney.Name && s.TourneyRound == 1 && s.TourneyCleared && s.TourneyWins == 5,
            "Tournament cup, round, cleared state, and wins must round-trip.");
        Check(s.Pets.Count == 3 &&
            s.Pets[0].Name == "Nova" && s.Pets[0].Element == "light" && s.Pets[0].PetCode.Length > 0 &&
            s.Pets[1].Name == "Ripple" && s.Pets[1].Element == "tide" && CompanionProfileCodec.SanitizeWireCode(s.Pets[1].PetCode).Length > 0 &&
            s.Pets[2].Name == "Cinder" && s.Pets[2].Element == "blaze" && CompanionProfileCodec.SanitizeWireCode(s.Pets[2].PetCode).Length > 0,
            "All three pets (Front, Mid, Back) must round-trip with names, elements, and codes.");
        Check(s.Theme.Tag == "cyberpunk" && s.Theme.Accent == "#FF44AA" && s.Theme.Sidebar == "#141824" &&
            s.Theme.Canvas == "#0F121A" && s.Theme.Rail == "#0B0E14" && s.Theme.OutBubble == "#2C1E38" &&
            s.Theme.InBubble == "#1A2030" && s.Theme.Finish == "pastel" && Math.Abs(s.Theme.FinishIntensity - .75) < .01 &&
            s.Theme.UiFont == "Consolas",
            "Theme tag, custom colors, finish, and UI font must round-trip.");
    }

    private static void TestSanitizationAndRejection()
    {
        Check(!PeerShowcaseCodec.TryDecode("not-a-showcase", out _), "Unknown showcase prefix must be rejected.");
        Check(!PeerShowcaseCodec.TryDecode(PeerShowcaseCodec.Prefix + new string('A', PeerShowcaseCodec.MaxLength), out _),
            "Oversized showcase strings must be rejected.");

        string hostilePayload = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            l = 99999,
            ws = -4,
            wf = 99,
            wn = "Stage\n<script>Bad\t" + new string('X', 60),
            we = "invalid",
            tr = 44,
            tw = -12,
            p = new[]
            {
                new { n = "A\r\n" + new string('Z', 40), e = "unknown", c = "<bad>payload" }
            },
            th = new { t = "Dark!@#", ac = "nothex", cv = "#123456", fn = "viva!@#", ft = "Arial\n\tEvil" }
        }))).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        string sanitized = PeerShowcaseCodec.SanitizeWireCode(PeerShowcaseCodec.Prefix + hostilePayload);
        if (!PeerShowcaseCodec.TryDecode(sanitized, out var s) || s is null)
            throw new Exception("Hostile values must sanitize rather than crash.");
        Check(s.Level == PetGame.MaxLevel && s.WorldStage == 1 && s.WorldFight == PetWorld.FightsPerStage - 1,
            "Level, stage, and fight must clamp into game bounds.");
        Check(s.TourneyRound == PetTournament.RoundsPerTournament - 1 && s.TourneyWins == 0,
            "Tournament round and wins must clamp safely.");
        Check(s.Pets.Count == 3 && s.Pets[0].Name.Length <= 24 && !s.Pets[0].Name.Contains('\n') && s.Pets[0].PetCode == "",
            "Pets must pad to 3 slots, strip control characters, and drop bad pet codes.");
        Check(s.Theme.Tag == "dark" && s.Theme.Accent == "" && s.Theme.Canvas == "#123456" && !s.Theme.UiFont.Contains('\n'),
            "Theme tag, hex validation, and font must sanitize cleanly.");
    }

    private static async Task TestLiveLanShowcaseAndUpdateAsync()
    {
        var sA = new AppSettings
        {
            DisplayName = "Alice",
            Port = 0,
            Theme = "sakura",
            CustomAccentColor = "#E11D48",
            PetGame = new PetProgress
            {
                Seed = 7,
                Level = 12,
                Stage = 4,
                StageFight = 1,
                TournamentSlot = PetTournament.SlotFor(DateTime.Now),
                TournamentRound = 2,
                TournamentWins = 3,
                Squad =
                [
                    new() { Name = "Puff", Element = "light" },
                    new() { Name = "Bolt", Element = "volt", PetCode = CompanionProfileCodec.Encode(new AppSettings { PetBody = "star" }) },
                    new() { Name = "Moss", Element = "leaf", PetCode = CompanionProfileCodec.Encode(new AppSettings { PetBody = "pear" }) }
                ]
            }
        };
        var sB = new AppSettings { DisplayName = "Bob", Port = 0, Theme = "ocean" };
        PetCards.EnsureSquad(sA.PetGame);
        PetCards.EnsureSquad(sB.PetGame);

        await using var lanA = new LanService(sA);
        await using var lanB = new LanService(sB);

        var latestFromA = new TaskCompletionSource<Peer>(TaskCreationOptions.RunContinuationsAsynchronously);
        Peer? observedA = null;
        lanB.PeerOnline += p =>
        {
            if (p.Id != sA.UserId) return;
            observedA = p;
            if (!latestFromA.Task.IsCompleted) latestFromA.TrySetResult(p);
        };

        await lanA.StartAsync(false, IPAddress.Loopback);
        await lanB.StartAsync(false, IPAddress.Loopback);
        await lanA.ConnectAsync(sB.UserId, "127.0.0.1", lanB.ListeningPort);

        var initial = await latestFromA.Task.WaitAsync(TimeSpan.FromSeconds(5));
        if (!initial.HasShowcase || !PeerShowcaseCodec.TryDecode(initial.ShowcaseCode, out var sc1) || sc1 is null)
            throw new Exception("Connected CydLan peer must receive initial CYDSHOW1 showcase.");
        Check(sc1.Level == 12 && sc1.WorldStage == 4 && sc1.WorldFight == 1 && sc1.TourneyRound == 2 && sc1.TourneyWins == 3 &&
            sc1.Theme.Tag == "sakura" && sc1.Theme.Accent == "#E11D48" &&
            sc1.Pets.Select(x => x.Name).SequenceEqual(["Puff", "Bolt", "Moss"]),
            "Initial showcase over LAN must carry all 3 pets, World/Tournament progress, and theme.");

        // Progress + theme change pushed via UpdateProfileAsync reaches already-connected peer live
        sA.Theme = "midnight";
        sA.PetGame.Level = 13;
        sA.PetGame.Stage = 5;
        sA.PetGame.StageFight = 0;
        sA.PetGame.TournamentWins = 4;
        await lanA.UpdateProfileAsync();

        await Until(() =>
            observedA is not null &&
            PeerShowcaseCodec.TryDecode(observedA.ShowcaseCode, out var next) &&
            next is { Level: 13, WorldStage: 5, WorldFight: 0, TourneyWins: 4, Theme.Tag: "midnight" });

        // Legacy version peer must ignore ShowcaseCode
        var legacyPeer = new Peer { Id = "old1", Name = "Old", Version = "LAN Messenger 1.2.39", ShowcaseCode = encodedFallback() };
        Check(!legacyPeer.HasShowcase, "Legacy LAN Messenger peers must never report HasShowcase.");

        static string encodedFallback() => PeerShowcaseCodec.Encode(new AppSettings());
    }
}
