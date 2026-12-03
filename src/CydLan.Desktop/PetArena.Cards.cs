using System.Globalization;
using CydLan.Core;

namespace CydLan.Desktop;

/// <summary>A 3v3 card battle against a world squad, tournament contender, or LAN friend. Side 0 is the challenger (or player).</summary>
public sealed class CardBattleSession
{
    public string Id { get; init; } = "";
    /// <summary>The friend's peer id, or null for a world/tournament fight.</summary>
    public string? PeerId { get; init; }
    public int MySide { get; init; }
    public required CardBattle Battle { get; init; }
    public required string OpponentName { get; init; }
    public required IReadOnlyList<PetAppearance> MyLooks { get; init; }
    public required IReadOnlyList<PetAppearance> TheirLooks { get; init; }
    public PetAppearance MyLook => MyLooks[0];
    public PetAppearance TheirLook => TheirLooks[0];
    public PetWorld.Stage? Stage { get; init; }
    public PetWorld.Enemy? Enemy { get; init; }
    public PetTournament.Event? Tournament { get; init; }
    public PetTournament.Contender? TournamentContender { get; init; }
    public bool TournamentChampion { get; internal set; }
    public string? TournamentUnlockedPlace { get; internal set; }
    public bool IsLan => PeerId is not null;
    public bool IsTournament => Tournament is not null && TournamentContender is not null;
    public CardBattle.Side Me => Battle.Sides[MySide];
    public CardBattle.Side Them => Battle.Sides[1 - MySide];
    public List<int>? MyPicks { get; internal set; }
    internal List<int>? TheirPicks { get; set; }
    internal DateTime TurnDeadlineUtc { get; set; }
    internal DateTime? WaitingSinceUtc { get; set; }
    public bool WaitingForThem => MyPicks is not null && TheirPicks is null && !Finished;
    public int SecondsLeft => Math.Max(0, (int)Math.Ceiling((TurnDeadlineUtc - DateTime.UtcNow).TotalSeconds));
    public bool Finished { get; internal set; }
    /// <summary>1 win, 0 draw, -1 loss.</summary>
    public int Outcome { get; internal set; }
    public string EndReason { get; internal set; } = "";
    public PetGame.BattleReward? Reward { get; internal set; }
    public PetCard? Drop { get; internal set; }
    public bool StageCleared { get; internal set; }
    public IReadOnlyList<CardBattle.HandCard> TheirLastCards { get; internal set; } = [];
    public IReadOnlyList<CardBattle.HandCard> MyLastCards { get; internal set; } = [];
    public CardBattle.RoundSnapshot? LastRoundSnapshot { get; internal set; }

    public event Action<IReadOnlyList<CardEvent>>? RoundPlayed;
    public event Action? Ended;
    public event Action? StateChanged;
    internal void RaiseRound(IReadOnlyList<CardEvent> events) => RoundPlayed?.Invoke(events);
    internal void RaiseEnded() => Ended?.Invoke();
    internal void RaiseState() => StateChanged?.Invoke();
}

public sealed partial class PetArena
{
    private (string PeerId, string BattleId, string Seed, PetCards.Loadout Loadout, DateTime ExpiresUtc)? cardChallenge;

    public string? CardChallengePeerId => cardChallenge?.PeerId;

    public IReadOnlyList<PetAppearance> BattleLooks => [model.GetPetAppearance(0), model.GetPetAppearance(1), model.GetPetAppearance(2)];

    public PetAppearance BattleLook => model.GetPetAppearance(0);

    public PetCards.Loadout MyLoadout =>
        PetCards.LoadoutFor(Progress, model.Settings.DisplayName, BattleLooks.Select(l => l.ToWireCode()).ToList());

    /// <summary>Gives a new install its seed, starter cards, 3-pet squad and per-pet decks.</summary>
    public void EnsureStarted()
    {
        bool fresh = Progress.Seed == 0 || Progress.Cards.Count == 0 || Progress.Squad.Count < PetCards.SquadSize || Progress.Squad.All(m => m.Deck.Count == 0);
        PetCards.EnsureStarted(Progress, random);
        // Seed distinct default appearances for Pet 2 and Pet 3 when empty.
        for (int i = 1; i < PetCards.SquadSize; i++)
        {
            var m = Progress.Squad[i];
            if (string.IsNullOrWhiteSpace(m.PetCode))
            {
                m.PetCode = MainViewModel.DefaultCompanionAppearance(i).ToWireCode();
                fresh = true;
            }
        }
        if (fresh) Save();
    }

    private bool InBattle => CurrentCard is { Finished: false };

    // ── Stats ────────────────────────────────────────────────────────────

    public bool Reroll() => Reroll(0);

    public bool Reroll(int petIndex)
    {
        if (InBattle || !PetGame.Reroll(Progress, petIndex, random)) return false;
        Save();
        PetAction?.Invoke("spin", null);
        return true;
    }

    // ── Deck and collection (3 pets × 6 cards) ───────────────────────────

    public bool AddToDeck(string id) => AddToDeck(0, id);
    public bool AddToDeck(int petIndex, string id)
    {
        if (InBattle || !PetCards.AddToPetDeck(Progress, petIndex, id)) return false;
        Save();
        return true;
    }

    public bool RemoveFromDeck(string id) => RemoveFromDeck(0, id);
    public bool RemoveFromDeck(int petIndex, string id)
    {
        if (InBattle || !PetCards.RemoveFromPetDeck(Progress, petIndex, id)) return false;
        Save();
        return true;
    }

    public bool SwapInDeck(string outId, string inId) => SwapInDeck(0, outId, inId);
    public bool SwapInDeck(int petIndex, string outId, string inId)
    {
        if (InBattle || !PetCards.SwapInPetDeck(Progress, petIndex, outId, inId)) return false;
        Save();
        return true;
    }

    public void AutoBuildDeck()
    {
        if (InBattle) return;
        EnsureStarted();
        PetCards.AutoSquadDecks(Progress);
        Save();
    }

    public void ClearDeck()
    {
        if (InBattle || PetCards.TotalInDeck(Progress) == 0) return;
        foreach (var m in Progress.Squad) m.Deck.Clear();
        PetCards.SyncFlatDeck(Progress);
        Save();
    }

    public void ClearDeck(int petIndex)
    {
        if (InBattle) return;
        var m = PetCards.PetAt(Progress, petIndex);
        if (m.Deck.Count == 0) return;
        m.Deck.Clear();
        PetCards.SyncFlatDeck(Progress);
        Save();
    }

    public int SellCard(string id)
    {
        if (InBattle) return 0;
        int coins = PetCards.SellCard(Progress, id);
        if (coins <= 0) return 0;
        Save();
        return coins;
    }

    // ── Daily shop & raffle ──────────────────────────────────────────────

    public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public IReadOnlyList<PetCards.ShopOffer> ShopOffers => PetCards.Shop(Progress, Today);

    public bool BuyCard(int slot)
    {
        if (!PetCards.BuyFromShop(Progress, Today, slot)) return false;
        Save();
        PetAction?.Invoke("surprise", null);
        return true;
    }

    public PetCards.RaffleResult? SpinRaffle()
    {
        if (InBattle) return null;
        var result = PetCards.SpinRaffle(Progress, random);
        if (result is null) return null;
        Save();
        PetAction?.Invoke("spin", null);
        return result;
    }

    public PetArcade.SlotResult? PlaySlots(int bet)
    {
        if (InBattle) return null;
        var result = PetArcade.PlaySlots(Progress, bet, random);
        if (result is null) return null;
        Save();
        PetAction?.Invoke(result.Payout > bet ? "dance" : result.Payout > 0 ? "hop" : "surprise", null);
        return result;
    }

    public PetArcade.DiceResult? PlayDice(int bet, PetArcade.DicePick pick)
    {
        if (InBattle) return null;
        var result = PetArcade.PlayDice(Progress, bet, pick, random);
        if (result is null) return null;
        Save();
        PetAction?.Invoke(result.Won ? "flip" : "hop", null);
        return result;
    }

    public PetArcade.ChestResult? PlayChest(int pickedIndex)
    {
        if (InBattle) return null;
        var result = PetArcade.PlayChest(Progress, pickedIndex, random);
        if (result is null) return null;
        Save();
        PetAction?.Invoke(result.Picked.Kind == "jackpot" ? "dance" : result.Picked.Kind == "good" ? "hop" : "surprise", null);
        return result;
    }

    // ── World & local tournament ─────────────────────────────────────────

    public PetWorld.Stage CurrentStage => PetWorld.StageOf(Progress.Seed, Progress.Stage);

    public PetTournament.Event CurrentTournament => PetTournament.EventFor(Progress, DateTime.Now);

    public bool SelectTournamentPlace(int placeNumber)
    {
        if (InBattle || !PetTournament.IsPlaceUnlocked(Progress, placeNumber)) return false;
        if (Progress.TournamentPlace == placeNumber) return true;
        Progress.TournamentPlace = placeNumber;
        Save();
        return true;
    }

    public static PetAppearance LookForSeed(int lookSeed, out string kind)
    {
        var preset = FloatingPetStyle.Presets[Math.Abs(lookSeed) % FloatingPetStyle.Presets.Count];
        kind = preset.Name;
        return preset.Appearance;
    }

    public static PetAppearance EnemyLook(PetWorld.Enemy enemy, out string kind) => LookForSeed(enemy.LookSeed, out kind);

    public static PetAppearance ContenderLook(PetTournament.Contender contender, out string kind) => LookForSeed(contender.LookSeed, out kind);

    public static IReadOnlyList<PetAppearance> UnitLooks(IReadOnlyList<PetWorld.EnemyUnit> units) =>
        units.Select(u => LookForSeed(u.LookSeed, out _)).ToList();

    // ── 3v3 Card battles (World + Tournament + LAN Duels) ────────────────

    public CardBattleSession? CurrentCard { get; private set; }
    public event Action<CardBattleSession>? CardBattleStarted;

    /// <summary>Starts the next fight of the current world stage.</summary>
    public void StartCardBattle() => StartCardBattle(Progress.Stage, Progress.StageFight);

    public bool CanFightWorld(int stage, int fight) =>
        stage >= 1 && fight >= 0 && fight < PetWorld.FightsPerStage
        && (stage < Progress.Stage || (stage == Progress.Stage && fight <= Progress.StageFight));

    public void StartCardBattle(int stageNumber, int fight)
    {
        if (InBattle || Current is { Finished: false }) return;
        EnsureStarted();
        if (!CanFightWorld(stageNumber, fight)) return;
        if (!PetCards.DeckReady(Progress)) { SetStatus($"Need {PetCards.PetDeckSize} cards on each pet"); return; }
        _ = CancelCardChallengeAsync();
        SetStatus("");
        var stage = PetWorld.StageOf(Progress.Seed, stageNumber);
        var enemy = stage.Fights[fight];
        var looks = UnitLooks(enemy.Units);
        EnemyLook(enemy, out string kind);
        var foe = PetWorld.LoadoutOf(stage, enemy, $"{enemy.Name} {kind}", looks.Select(l => l.ToWireCode()).ToList());
        var mine = MyLoadout;
        CurrentCard = new CardBattleSession
        {
            Id = NewId(),
            MySide = 0,
            Battle = new CardBattle(mine, foe, (ulong)random.NextInt64()),
            OpponentName = foe.Name,
            MyLooks = BattleLooks,
            TheirLooks = looks,
            Stage = stage,
            Enemy = enemy
        };
        Changed(nameof(CurrentCard));
        CardBattleStarted?.Invoke(CurrentCard);
        PetAction?.Invoke("fired", null);
    }

    public void StartTournamentBattle()
    {
        if (InBattle || Current is { Finished: false }) return;
        EnsureStarted();
        if (!PetCards.DeckReady(Progress)) { SetStatus($"Need {PetCards.PetDeckSize} cards on each pet"); return; }
        _ = CancelCardChallengeAsync();
        SetStatus("");
        var ev = CurrentTournament;
        PetTournament.SyncSlot(Progress, ev.Slot, ev.PlaceNumber);
        var contender = ev.Bracket[Progress.TournamentRound];
        var looks = UnitLooks(contender.Units);
        ContenderLook(contender, out string kind);
        var foe = PetTournament.LoadoutOf(Progress, contender, $"{contender.Name} {kind}", looks.Select(l => l.ToWireCode()).ToList());
        var mine = MyLoadout;
        CurrentCard = new CardBattleSession
        {
            Id = NewId(),
            MySide = 0,
            Battle = new CardBattle(mine, foe, (ulong)random.NextInt64()),
            OpponentName = foe.Name,
            MyLooks = BattleLooks,
            TheirLooks = looks,
            Tournament = ev,
            TournamentContender = contender
        };
        Changed(nameof(CurrentCard));
        CardBattleStarted?.Invoke(CurrentCard);
        PetAction?.Invoke("fired", null);
    }

    public async Task ChallengeCardDuelAsync(Peer peer)
    {
        if (InBattle || Current is { Finished: false }) return;
        EnsureStarted();
        if (!PetCards.DeckReady(Progress)) { SetStatus($"Need {PetCards.PetDeckSize} cards on each pet"); return; }
        if (!peer.Online || !LanService.SupportsPetBattles(peer.Version)) { SetStatus("Unavailable"); return; }
        await CancelCardChallengeAsync();
        await CancelChallengeAsync();
        var loadout = MyLoadout;
        string id = NewId(), seed = NewSeed();
        cardChallenge = (peer.Id, id, seed, loadout, DateTime.UtcNow.AddSeconds(InviteSeconds));
        Changed(nameof(CardChallengePeerId));
        SetStatus($"Waiting for {peer.Name}…");
        clock.Start();
        if (!await SendAsync(peer.Id, "invite", id, new()
        {
            ["mode"] = "cards",
            ["rules"] = CardBattle.RulesVersion,
            ["loadout"] = PetCards.EncodeLoadout(loadout),
            ["seed"] = seed
        }))
        {
            cardChallenge = null;
            Changed(nameof(CardChallengePeerId));
            SetStatus("Couldn't reach " + peer.Name);
        }
    }

    public async Task CancelCardChallengeAsync()
    {
        if (cardChallenge is not { } c) return;
        cardChallenge = null;
        Changed(nameof(CardChallengePeerId));
        SetStatus("");
        await SendAsync(c.PeerId, "cancel", c.BattleId, new() { ["mode"] = "cards" });
    }

    public async Task AcceptCardDuelAsync(PetInvite invite)
    {
        Invites.Remove(invite);
        if (invite.CardLoadout is not { } theirLoadout) return;
        EnsureStarted();
        if (InBattle || Current is { Finished: false })
        {
            await SendAsync(invite.PeerId, "decline", invite.BattleId, new() { ["mode"] = "cards", ["reason"] = "busy" });
            return;
        }
        if (!PetCards.DeckReady(Progress))
        {
            SetStatus($"Need {PetCards.PetDeckSize} cards on each pet");
            await SendAsync(invite.PeerId, "decline", invite.BattleId, new() { ["mode"] = "cards", ["reason"] = "no" });
            return;
        }
        if (DateTime.UtcNow > invite.ExpiresUtc) { SetStatus("Challenge expired"); return; }
        await CancelCardChallengeAsync();
        await CancelChallengeAsync();
        var mine = MyLoadout;
        string seed = NewSeed();
        if (!await SendAsync(invite.PeerId, "accept", invite.BattleId, new()
        {
            ["mode"] = "cards",
            ["rules"] = CardBattle.RulesVersion,
            ["loadout"] = PetCards.EncodeLoadout(mine),
            ["seed"] = seed
        }))
        {
            SetStatus("Couldn't reach " + invite.PeerName);
            return;
        }
        StartLanCardDuel(invite.BattleId, invite.PeerId, PeerName(invite.PeerId, theirLoadout.Name), mySide: 1, theirLoadout, mine, CombineSeeds(invite.Seed, seed));
    }

    public async Task DeclineCardDuelAsync(PetInvite invite)
    {
        Invites.Remove(invite);
        await SendAsync(invite.PeerId, "decline", invite.BattleId, new() { ["mode"] = "cards", ["reason"] = "no" });
    }

    private void StartLanCardDuel(string bid, string peerId, string opponentName, int mySide, PetCards.Loadout side0, PetCards.Loadout side1, ulong seed)
    {
        var theirLoadout = mySide == 0 ? side1 : side0;
        var theirLooks = theirLoadout.Units.Select((u, i) => PetAppearance.FromWireCode(u.PetCode) ?? MainViewModel.DefaultCompanionAppearance(i)).ToList();
        var session = new CardBattleSession
        {
            Id = bid,
            PeerId = peerId,
            MySide = mySide,
            Battle = new CardBattle(side0, side1, seed),
            OpponentName = opponentName,
            MyLooks = BattleLooks,
            TheirLooks = theirLooks,
            TurnDeadlineUtc = DateTime.UtcNow.AddSeconds(TurnSeconds + 6)
        };
        CurrentCard = session;
        SetStatus("");
        Changed(nameof(CurrentCard));
        clock.Start();
        CardBattleStarted?.Invoke(session);
        PetAction?.Invoke("fired", null);
    }

    /// <summary>Plays the chosen hand cards against the AI in a world or tournament battle.</summary>
    public IReadOnlyList<CardEvent> PlayCards(IEnumerable<int> handIndexes)
    {
        if (CurrentCard is not { Finished: false, IsLan: false } s) return [];
        var mine = s.Battle.Validate(0, handIndexes);
        var theirs = s.Battle.ChooseAi(1, random);
        s.TheirLastCards = theirs.Select(i => s.Them.Hand[i]).ToList();
        s.MyLastCards = mine.Select(i => s.Me.Hand[i]).ToList();
        int spent0 = s.MyLastCards.Sum(c => PetCards.CardOf(c.CardId).Cost);
        int spent1 = s.TheirLastCards.Sum(c => PetCards.CardOf(c.CardId).Cost);
        s.LastRoundSnapshot = s.Battle.CaptureSnapshot(spent0, spent1);
        var events = s.Battle.PlayRound(mine, theirs);
        s.RaiseRound(events);
        if (s.Battle.Over) FinishCard(s, s.Battle.Winner < 0 ? 0 : s.Battle.Winner == 0 ? 1 : -1, "");
        return events;
    }

    public async Task PlayCardsAsync(IEnumerable<int> handIndexes)
    {
        if (CurrentCard is not { Finished: false } s) return;
        if (!s.IsLan) { PlayCards(handIndexes); return; }
        if (s.MyPicks is not null) return;
        string hash = s.Battle.Hash();
        int round = s.Battle.Round + 1;
        var mine = s.Battle.Validate(s.MySide, handIndexes);
        s.MyPicks = mine;
        s.WaitingSinceUtc = DateTime.UtcNow;
        string wire = string.Join(',', mine.Select(i => i.ToString(CultureInfo.InvariantCulture)));
        if (!await SendAsync(s.PeerId!, "move", s.Id, new()
        {
            ["mode"] = "cards",
            ["turn"] = round.ToString(CultureInfo.InvariantCulture),
            ["picks"] = wire,
            ["hash"] = hash
        }))
        {
            EndCardNoResult(s, "Connection lost");
            return;
        }
        s.RaiseState();
        TryResolveCardRound(s);
    }

    public void RestartCardTurnTimer()
    {
        if (CurrentCard is { Finished: false, IsLan: true } s) s.TurnDeadlineUtc = DateTime.UtcNow.AddSeconds(TurnSeconds);
    }

    private void TryResolveCardRound(CardBattleSession s)
    {
        if (s.Finished || s.MyPicks is null || s.TheirPicks is null) return;
        var mine = s.MyPicks;
        var theirs = s.TheirPicks;
        s.MyPicks = null; s.TheirPicks = null; s.WaitingSinceUtc = null;
        s.MyLastCards = mine.Select(i => s.Me.Hand[i]).ToList();
        s.TheirLastCards = theirs.Select(i => s.Them.Hand[i]).ToList();
        var p0 = s.MySide == 0 ? mine : theirs;
        var p1 = s.MySide == 0 ? theirs : mine;
        int spent0 = p0.Sum(i => PetCards.CardOf(s.Battle.Sides[0].Hand[i].CardId).Cost);
        int spent1 = p1.Sum(i => PetCards.CardOf(s.Battle.Sides[1].Hand[i].CardId).Cost);
        s.LastRoundSnapshot = s.Battle.CaptureSnapshot(spent0, spent1);
        var events = s.Battle.PlayRound(p0, p1);
        s.TurnDeadlineUtc = DateTime.UtcNow.AddSeconds(TurnSeconds + 12);
        s.RaiseRound(events);
        if (s.Battle.Over)
        {
            int outcome = s.Battle.Winner < 0 ? 0 : s.Battle.Winner == s.MySide ? 1 : -1;
            FinishCard(s, outcome, "");
        }
        else s.RaiseState();
    }

    private static List<int> ParsePicks(string? raw)
    {
        var list = new List<int>();
        if (string.IsNullOrWhiteSpace(raw)) return list;
        foreach (var token in raw.Split(',', StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out int i)) list.Add(i);
        return list;
    }

    private bool HandleCardMessage(string peerId, IReadOnlyDictionary<string, string> f)
    {
        string op = f.GetValueOrDefault("op", ""), bid = f.GetValueOrDefault("bid", "");
        bool isCard = f.GetValueOrDefault("mode") == "cards"
            || (CurrentCard is { IsLan: true } cur && cur.Id == bid && cur.PeerId == peerId)
            || (cardChallenge is { } ch && ch.BattleId == bid && ch.PeerId == peerId)
            || Invites.Any(i => i.IsCardDuel && i.BattleId == bid && i.PeerId == peerId);
        if (!isCard) return false;

        switch (op)
        {
            case "invite":
            {
                if (PetCards.DecodeLoadout(f.GetValueOrDefault("loadout")) is not { } loadout || f.GetValueOrDefault("seed", "") is not { Length: > 0 } seed) return true;
                if (f.GetValueOrDefault("rules") != CardBattle.RulesVersion)
                {
                    _ = SendAsync(peerId, "decline", bid, new() { ["mode"] = "cards", ["reason"] = "rules" });
                    return true;
                }
                if (InBattle || Current is { Finished: false } || Invites.Count >= 5)
                {
                    _ = SendAsync(peerId, "decline", bid, new() { ["mode"] = "cards", ["reason"] = "busy" });
                    return true;
                }
                if (Invites.Any(i => i.BattleId == bid)) return true;
                foreach (var old in Invites.Where(i => i.PeerId == peerId).ToList()) Invites.Remove(old);
                var stub = new PetGame.FighterCard { Name = loadout.Name, PetCode = loadout.PetCode, Level = loadout.Level, Element = loadout.Element };
                var invite = new PetInvite(peerId, PeerName(peerId, loadout.Name), bid, stub, seed, DateTime.UtcNow.AddSeconds(InviteSeconds), loadout);
                Invites.Add(invite);
                clock.Start();
                InviteReceived?.Invoke(invite);
                return true;
            }
            case "cancel":
                foreach (var i in Invites.Where(i => i.BattleId == bid && i.PeerId == peerId).ToList()) Invites.Remove(i);
                return true;
            case "decline":
                if (cardChallenge is { } pending && pending.BattleId == bid && pending.PeerId == peerId)
                {
                    cardChallenge = null;
                    Changed(nameof(CardChallengePeerId));
                    SetStatus(f.GetValueOrDefault("reason") switch
                    {
                        "busy" => PeerName(peerId, "They") + " is busy",
                        "rules" => "Card rules differ",
                        _ => PeerName(peerId, "They") + " declined"
                    });
                }
                return true;
            case "accept":
            {
                if (cardChallenge is not { } mine || mine.BattleId != bid || mine.PeerId != peerId) return true;
                if (f.GetValueOrDefault("rules") != CardBattle.RulesVersion)
                {
                    cardChallenge = null;
                    Changed(nameof(CardChallengePeerId));
                    SetStatus("Card rules differ");
                    _ = SendAsync(peerId, "leave", bid, new() { ["mode"] = "cards", ["reason"] = "desync" });
                    return true;
                }
                if (PetCards.DecodeLoadout(f.GetValueOrDefault("loadout")) is not { } theirLoadout || f.GetValueOrDefault("seed", "") is not { Length: > 0 } seed) return true;
                cardChallenge = null;
                Changed(nameof(CardChallengePeerId));
                StartLanCardDuel(bid, peerId, PeerName(peerId, theirLoadout.Name), mySide: 0, mine.Loadout, theirLoadout, CombineSeeds(mine.Seed, seed));
                return true;
            }
            case "move":
            {
                if (CurrentCard is not { Finished: false, IsLan: true } s || s.Id != bid || s.PeerId != peerId) return true;
                if (!int.TryParse(f.GetValueOrDefault("turn"), NumberStyles.None, CultureInfo.InvariantCulture, out int round)) return true;
                if (round <= s.Battle.Round) return true;
                if (round != s.Battle.Round + 1 || f.GetValueOrDefault("hash") != s.Battle.Hash())
                {
                    _ = SendAsync(peerId, "leave", s.Id, new() { ["mode"] = "cards", ["reason"] = "desync" });
                    EndCardNoResult(s, "Out of sync");
                    return true;
                }
                s.TheirPicks = s.Battle.Validate(1 - s.MySide, ParsePicks(f.GetValueOrDefault("picks")));
                s.RaiseState();
                TryResolveCardRound(s);
                return true;
            }
            case "leave":
            {
                if (CurrentCard is not { Finished: false, IsLan: true } s || s.Id != bid || s.PeerId != peerId) return true;
                if (f.GetValueOrDefault("reason") == "desync") EndCardNoResult(s, "Out of sync");
                else FinishCard(s, 1, s.OpponentName + " left");
                return true;
            }
        }
        return true;
    }

    private void OnCardPeerOffline(string peerId)
    {
        if (cardChallenge is { } c && c.PeerId == peerId) { cardChallenge = null; Changed(nameof(CardChallengePeerId)); SetStatus(""); }
        if (CurrentCard is { Finished: false, IsLan: true } s && s.PeerId == peerId) EndCardNoResult(s, "Connection lost");
    }

    private void TickCardDuel(DateTime now)
    {
        if (cardChallenge is { } c && now > c.ExpiresUtc)
        {
            cardChallenge = null;
            Changed(nameof(CardChallengePeerId));
            SetStatus("No answer");
            _ = SendAsync(c.PeerId, "cancel", c.BattleId, new() { ["mode"] = "cards" });
        }
        if (CurrentCard is { Finished: false, IsLan: true } s)
        {
            if (s.MyPicks is null && now > s.TurnDeadlineUtc) _ = PlayCardsAsync([]);
            else if (s.WaitingSinceUtc is { } since && (now - since).TotalSeconds > SilenceSeconds) EndCardNoResult(s, "Connection lost");
            s.RaiseState();
        }
    }

    public void LeaveCardBattle()
    {
        if (CurrentCard is not { Finished: false } s) return;
        if (s.IsLan) _ = SendAsync(s.PeerId!, "leave", s.Id, new() { ["mode"] = "cards" });
        FinishCard(s, -1, "You left");
    }

    public void DismissCardBattle()
    {
        if (InBattle) return;
        CurrentCard = null;
        Changed(nameof(CurrentCard));
    }

    private void EndCardNoResult(CardBattleSession s, string reason)
    {
        if (s.Finished) return;
        s.Finished = true;
        s.Outcome = 0;
        s.EndReason = reason;
        s.RaiseEnded();
        s.RaiseState();
        PetAction?.Invoke("nervous", null);
    }

    private void FinishCard(CardBattleSession s, int outcome, string reason)
    {
        if (s.Finished) return;
        s.Finished = true;
        s.Outcome = outcome;
        s.EndReason = reason;
        int opponentLevel = s.Stage?.Number ?? s.Them.Loadout.Level;
        bool boss = s.Enemy?.Boss == true;
        Progress.Fullness = 100; Progress.FullnessAtUtc = DateTime.UtcNow;
        if (s.IsTournament && reason.Length == 0 && s.Tournament is { } tev && s.TournamentContender is { } tc)
        {
            PetTournament.Advance(Progress, tev.Slot, tev.PlaceNumber, outcome > 0, out bool champion, out bool firstClear, out bool unlockedNext);
            s.TournamentChampion = champion;
            if (unlockedNext) s.TournamentUnlockedPlace = PetTournament.PlaceFor(tev.PlaceNumber + 1).Name;
            s.Reward = PetTournament.Reward(Progress, outcome, tc.Round, champion, firstClear, DateTime.UtcNow, tev.PlaceNumber);
            if (champion && PetTournament.RollChampionCard(Progress, random, firstClear, tev.PlaceNumber) is { } drop && PetCards.AddCard(Progress, drop.Id))
                s.Drop = drop;
        }
        else
        {
            s.Reward = reason == "You left" ? new PetGame.BattleReward(0, 0, 0) : PetGame.Reward(Progress, outcome, opponentLevel, friend: true, DateTime.UtcNow, boss);
            if (!s.IsLan && reason.Length == 0 && s.Stage is { } st && s.Enemy is { } en)
            {
                if (PetCards.RollDrop(Progress, random, st.Number, en.Boss, outcome > 0) is { } drop && PetCards.AddCard(Progress, drop.Id))
                    s.Drop = drop;
                if (st.Number == Progress.Stage && en.Index == Progress.StageFight) s.StageCleared = PetWorld.Advance(Progress, outcome > 0);
            }
        }
        if (outcome > 0) Progress.CardWins++; else if (outcome < 0) Progress.CardLosses++;
        Save();
        s.RaiseEnded();
        s.RaiseState();
        PetAction?.Invoke(outcome > 0 ? "laugh" : outcome < 0 ? "cry" : "surprise", null);
        if (s.Reward.LevelsGained > 0) PetLine?.Invoke($"Level {Progress.Level}!");
    }
}
