using CydLan.Core;

namespace CydLan.Desktop;

public sealed partial class PetArena
{
    private readonly Dictionary<string, (string PeerId, string CardId)> outgoingGifts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string PeerId, string CardId, bool Claiming)> incomingGifts = new(StringComparer.Ordinal);

    /// <summary>A contact offered a pet battle card in chat: (peer id, gift id, card id).</summary>
    public event Action<string, string, string>? CardGiftReceived;
    /// <summary>A chat card gift's delivery state changed: (gift id, delivery text, can cancel).</summary>
    public event Action<string, string, bool>? CardGiftUpdated;

    /// <summary>Offers one owned copy of <paramref name="cardId"/> to an online CydLan peer through chat.</summary>
    public async Task<(string? GiftId, string? Error)> SendCardGiftAsync(Peer peer, string cardId)
    {
        EnsureStarted();
        if (InBattle) return (null, "Finish battle first");
        if (!peer.Online || !LanService.SupportsPetBattles(peer.Version)) return (null, "Unavailable");
        if (PetCards.TradeProblem(Progress, cardId, null) is { } problem) return (null, problem);

        string id = NewId();
        outgoingGifts[id] = (peer.Id, cardId);
        if (!await SendAsync(peer.Id, "invite", id, new() { ["mode"] = "gift", ["offer"] = cardId }))
        {
            outgoingGifts.Remove(id);
            return (null, "Couldn't reach " + peer.Name);
        }
        return (id, null);
    }

    /// <summary>Accepts a pending chat card gift from the sender.</summary>
    public async Task<(bool Missing, string? Error)> AcceptCardGiftAsync(string giftId)
    {
        EnsureStarted();
        if (!incomingGifts.TryGetValue(giftId, out var g)) return (true, null);
        if (g.Claiming) return (false, null);
        if (InBattle) return (false, "Finish battle first");
        if (PetCards.TradeProblem(Progress, null, g.CardId) is { } problem) return (false, problem);

        incomingGifts[giftId] = (g.PeerId, g.CardId, true);
        CardGiftUpdated?.Invoke(giftId, "Claiming…", false);
        if (!await SendAsync(g.PeerId, "accept", giftId, new() { ["mode"] = "gift", ["offer"] = g.CardId }))
        {
            incomingGifts.Remove(giftId);
            CardGiftUpdated?.Invoke(giftId, "Interrupted", false);
            return (false, "Connection lost");
        }
        return (false, null);
    }

    /// <summary>Declines a pending chat card gift.</summary>
    public async Task DeclineCardGiftAsync(string giftId)
    {
        if (!incomingGifts.Remove(giftId, out var g))
        {
            CardGiftUpdated?.Invoke(giftId, "Declined", false);
            return;
        }
        CardGiftUpdated?.Invoke(giftId, "Declined", false);
        await SendAsync(g.PeerId, "decline", giftId, new() { ["mode"] = "gift", ["reason"] = "no" });
    }

    /// <summary>Withdraws an outgoing pending chat card gift.</summary>
    public async Task CancelCardGiftAsync(string giftId)
    {
        if (!outgoingGifts.Remove(giftId, out var g))
        {
            CardGiftUpdated?.Invoke(giftId, "Cancelled", false);
            return;
        }
        CardGiftUpdated?.Invoke(giftId, "Cancelled", false);
        await SendAsync(g.PeerId, "cancel", giftId, new() { ["mode"] = "gift" });
    }

    private bool HandleGiftMessage(string peerId, IReadOnlyDictionary<string, string> f)
    {
        string op = f.GetValueOrDefault("op", ""), bid = f.GetValueOrDefault("bid", "");
        bool isGift = f.GetValueOrDefault("mode") == "gift"
            || (outgoingGifts.TryGetValue(bid, out var og) && og.PeerId == peerId)
            || (incomingGifts.TryGetValue(bid, out var ig) && ig.PeerId == peerId);
        if (!isGift) return false;

        switch (op)
        {
            case "invite":
            {
                string cardId = f.GetValueOrDefault("offer", "");
                if (!PetCards.IsCard(cardId)) return true;
                if (incomingGifts.ContainsKey(bid)) return true;
                incomingGifts[bid] = (peerId, cardId, false);
                CardGiftReceived?.Invoke(peerId, bid, cardId);
                return true;
            }
            case "accept":
            {
                if (!outgoingGifts.TryGetValue(bid, out var pending) || pending.PeerId != peerId)
                {
                    _ = SendAsync(peerId, "decline", bid, new() { ["mode"] = "gift", ["reason"] = "unavailable" });
                    return true;
                }
                outgoingGifts.Remove(bid);
                if (!InBattle && PetCards.TradeCards(Progress, pending.CardId, null))
                {
                    Save();
                    CardGiftUpdated?.Invoke(bid, "Accepted", false);
                    PetAction?.Invoke("laugh", null);
                    _ = SendAsync(peerId, "move", bid, new() { ["mode"] = "gift", ["offer"] = pending.CardId, ["reason"] = "ok" });
                }
                else
                {
                    CardGiftUpdated?.Invoke(bid, "Unavailable", false);
                    _ = SendAsync(peerId, "decline", bid, new() { ["mode"] = "gift", ["reason"] = "unavailable" });
                }
                return true;
            }
            case "move":
            {
                if (!incomingGifts.TryGetValue(bid, out var pending) || pending.PeerId != peerId || !pending.Claiming) return true;
                incomingGifts.Remove(bid);
                EnsureStarted();
                if (f.GetValueOrDefault("reason") == "ok" && PetCards.AddCard(Progress, pending.CardId))
                {
                    Save();
                    CardGiftUpdated?.Invoke(bid, "Received", false);
                    PetAction?.Invoke("laugh", null);
                }
                else
                {
                    CardGiftUpdated?.Invoke(bid, "Unavailable", false);
                }
                return true;
            }
            case "decline":
            {
                if (outgoingGifts.TryGetValue(bid, out var sent) && sent.PeerId == peerId)
                {
                    outgoingGifts.Remove(bid);
                    CardGiftUpdated?.Invoke(bid, "Declined", false);
                }
                else if (incomingGifts.TryGetValue(bid, out var rec) && rec.PeerId == peerId)
                {
                    incomingGifts.Remove(bid);
                    string state = f.GetValueOrDefault("reason") == "unavailable" ? "Unavailable" : "Declined";
                    CardGiftUpdated?.Invoke(bid, state, false);
                }
                return true;
            }
            case "cancel":
            {
                if (incomingGifts.TryGetValue(bid, out var rec) && rec.PeerId == peerId)
                {
                    incomingGifts.Remove(bid);
                    CardGiftUpdated?.Invoke(bid, "Cancelled", false);
                }
                return true;
            }
        }
        return true;
    }

    private void OnGiftPeerOffline(string peerId)
    {
        foreach (var id in outgoingGifts.Where(kv => kv.Value.PeerId == peerId).Select(kv => kv.Key).ToList())
        {
            outgoingGifts.Remove(id);
            CardGiftUpdated?.Invoke(id, "Interrupted", false);
        }
        foreach (var id in incomingGifts.Where(kv => kv.Value.PeerId == peerId).Select(kv => kv.Key).ToList())
        {
            incomingGifts.Remove(id);
            CardGiftUpdated?.Invoke(id, "Interrupted", false);
        }
    }
}
