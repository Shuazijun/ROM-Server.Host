using System.Collections.Concurrent;
using CandideServer.ServerServices;
using ROMServer.Host.Util;

namespace ROMServer.Host.Commands;

internal enum TpaRequestType
{
    /// <summary>tpa:请求者传送到目标</summary>
    RequesterToTarget,
    /// <summary>tpahere:目标传送到请求者</summary>
    TargetToRequester
}

internal sealed class TpaRequest
{
    public required int RequesterId { get; init; }
    public required string RequesterName { get; init; }
    public required int TargetId { get; init; }
    public required string TargetName { get; init; }
    public required TpaRequestType Type { get; init; }
    public required DateTime ExpiresAt { get; init; }

    public bool IsExpired => LocalTime.Now >= ExpiresAt;
}

/// <summary>传送请求:tpa / tpahere / tpaccept / tpdeny / tpacancel</summary>
internal static class TpaService
{
    private static readonly ConcurrentDictionary<int, TpaRequest> IncomingByTarget = new();
    private static readonly ConcurrentDictionary<int, TpaRequest> OutgoingByRequester = new();

    public static bool TryCreateRequest(
        ServerJoinedPlayerModel requester,
        ServerJoinedPlayerModel target,
        TpaRequestType type,
        out string? error)
    {
        PurgeExpired();

        if (requester.Id == target.Id)
        {
            error = "不能对自己发起传送请求.";
            return false;
        }

        if (OutgoingByRequester.ContainsKey(requester.Id))
        {
            error = "你已有待处理的出站请求,请先 .tpac / .tpacancel 或等待对方回应.";
            return false;
        }

        if (IncomingByTarget.TryGetValue(target.Id, out var existing) && !existing.IsExpired)
        {
            error = $"{target.CharacterModel.Character.Name} 已有待处理的传送请求.";
            return false;
        }

        var request = new TpaRequest
        {
            RequesterId = requester.Id,
            RequesterName = requester.CharacterModel.Character.Name,
            TargetId = target.Id,
            TargetName = target.CharacterModel.Character.Name,
            Type = type,
            ExpiresAt = LocalTime.Now.Add(PlayerCommandConfig.TpaRequestTimeout)
        };

        IncomingByTarget[target.Id] = request;
        OutgoingByRequester[requester.Id] = request;
        error = null;
        return true;
    }

    public static string DescribeRequest(TpaRequest request) => request.Type switch
    {
        TpaRequestType.RequesterToTarget =>
            $"{request.RequesterName} 请求传送到你这里(.tpaccept / .tpdeny)",
        TpaRequestType.TargetToRequester =>
            $"{request.RequesterName} 请求你传送到他身边(.tpaccept / .tpdeny)",
        _ => $"{request.RequesterName} 发起了传送请求"
    };

    public static bool TryGetIncoming(int targetPlayerId, out TpaRequest? request)
    {
        PurgeExpired();
        if (IncomingByTarget.TryGetValue(targetPlayerId, out var r) && !r.IsExpired)
        {
            request = r;
            return true;
        }

        request = null;
        return false;
    }

    public static bool TryGetIncomingFrom(int targetPlayerId, string requesterName, out TpaRequest? request)
    {
        PurgeExpired();
        if (!IncomingByTarget.TryGetValue(targetPlayerId, out var r) || r.IsExpired)
        {
            request = null;
            return false;
        }

        if (!string.Equals(r.RequesterName, requesterName, StringComparison.OrdinalIgnoreCase))
        {
            request = null;
            return false;
        }

        request = r;
        return true;
    }

    public static bool TryRemove(TpaRequest request)
    {
        IncomingByTarget.TryRemove(request.TargetId, out _);
        OutgoingByRequester.TryRemove(request.RequesterId, out _);
        return true;
    }

    public static bool TryCancelOutgoing(int requesterId, out TpaRequest? request)
    {
        PurgeExpired();
        if (!OutgoingByRequester.TryRemove(requesterId, out var r))
        {
            request = null;
            return false;
        }

        IncomingByTarget.TryRemove(r.TargetId, out _);
        request = r;
        return true;
    }

    public static void PurgeExpired()
    {
        foreach (var kv in IncomingByTarget)
        {
            if (kv.Value.IsExpired)
            {
                IncomingByTarget.TryRemove(kv.Key, out _);
                OutgoingByRequester.TryRemove(kv.Value.RequesterId, out _);
            }
        }

        foreach (var kv in OutgoingByRequester)
        {
            if (kv.Value.IsExpired)
                OutgoingByRequester.TryRemove(kv.Key, out _);
        }
    }

    public static void ClearForPlayer(int playerId)
    {
        PurgeExpired();

        if (IncomingByTarget.TryRemove(playerId, out var incoming))
            OutgoingByRequester.TryRemove(incoming.RequesterId, out _);

        if (OutgoingByRequester.TryRemove(playerId, out var outgoing))
            IncomingByTarget.TryRemove(outgoing.TargetId, out _);
    }
}
