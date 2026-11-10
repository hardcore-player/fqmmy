using System.Text.Json;

namespace GunArmy.Server;

internal sealed class SocialStore
{
    private readonly string filePath;
    private SocialData data;
    private DateTime lastProfileSaveUtc = DateTime.MinValue;
    private bool profileDirty;

    public SocialStore(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        filePath = Path.Combine(dataDirectory, "social.json");
        data = Load();
    }

    public void UpsertPlayer(string playerId, string displayName)
    {
        var profile = data.Players.FirstOrDefault(player => player.PlayerId == playerId);
        if (profile == null)
        {
            data.Players.Add(new StoredPlayer { PlayerId = playerId, DisplayName = displayName });
            Save();
        }
        else if (profile.DisplayName != displayName)
        {
            profile.DisplayName = displayName;
            Save();
        }
    }

    public bool KnowsPlayer(string playerId) => data.Players.Any(player => player.PlayerId == playerId);

    public StoredPlayer GetPlayer(string playerId)
    {
        return data.Players.FirstOrDefault(player => player.PlayerId == playerId)
            ?? new StoredPlayer { PlayerId = playerId, DisplayName = playerId };
    }

    public void UpdateProfile(string playerId, string displayName, int wave, float totalDps, int turretCount)
    {
        var profile = data.Players.FirstOrDefault(player => player.PlayerId == playerId);
        if (profile == null)
        {
            profile = new StoredPlayer { PlayerId = playerId, DisplayName = displayName };
            data.Players.Add(profile);
        }

        profile.DisplayName = displayName;
        profile.Wave = Math.Clamp(wave, 1, 1_000_000);
        profile.TotalDps = float.IsFinite(totalDps) ? Math.Clamp(totalDps, 0f, 1_000_000_000f) : 0f;
        profile.TurretCount = Math.Clamp(turretCount, 0, 40);
        profile.UpdatedAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        profileDirty = true;
        if (DateTime.UtcNow - lastProfileSaveUtc >= TimeSpan.FromSeconds(5)) Save();
    }

    public LeaderboardEntry[] GetLeaderboard(Func<string, bool> isOnline)
    {
        return data.Players
            .Select(player =>
            {
                return new LeaderboardEntry
                {
                    PlayerId = player.PlayerId,
                    DisplayName = player.DisplayName,
                    Online = isOnline(player.PlayerId),
                    Wave = player.Wave,
                    TotalDps = player.TotalDps,
                    TurretCount = player.TurretCount,
                    UpdatedAtUnixMilliseconds = player.UpdatedAtUnixMilliseconds
                };
            })
            .OrderByDescending(entry => entry.Wave)
            .ThenByDescending(entry => entry.TotalDps)
            .ThenBy(entry => entry.PlayerId, StringComparer.Ordinal)
            .Take(50)
            .ToArray();
    }

    public void Flush()
    {
        if (profileDirty) Save();
    }

    public string[] GetFriendIds(string playerId)
    {
        return data.Friendships
            .Where(pair => pair.FirstPlayerId == playerId || pair.SecondPlayerId == playerId)
            .Select(pair => pair.FirstPlayerId == playerId ? pair.SecondPlayerId : pair.FirstPlayerId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    public string[] GetIncomingRequestIds(string playerId)
    {
        return data.PendingRequests.Where(request => request.TargetPlayerId == playerId)
            .Select(request => request.RequesterPlayerId).Distinct(StringComparer.Ordinal).ToArray();
    }

    public bool AreFriends(string firstPlayerId, string secondPlayerId)
    {
        NormalizePair(firstPlayerId, secondPlayerId, out var first, out var second);
        return data.Friendships.Any(pair => pair.FirstPlayerId == first && pair.SecondPlayerId == second);
    }

    public SocialResult RequestFriend(string requesterPlayerId, string targetPlayerId)
    {
        if (requesterPlayerId == targetPlayerId) return SocialResult.InvalidTarget;
        if (!KnowsPlayer(targetPlayerId)) return SocialResult.PlayerNotFound;
        if (AreFriends(requesterPlayerId, targetPlayerId)) return SocialResult.AlreadyFriends;
        if (data.PendingRequests.Any(request => request.RequesterPlayerId == requesterPlayerId &&
            request.TargetPlayerId == targetPlayerId)) return SocialResult.AlreadyPending;

        var reverse = data.PendingRequests.FirstOrDefault(request =>
            request.RequesterPlayerId == targetPlayerId && request.TargetPlayerId == requesterPlayerId);
        if (reverse != null)
        {
            data.PendingRequests.Remove(reverse);
            AddFriendship(requesterPlayerId, targetPlayerId);
            Save();
            return SocialResult.Accepted;
        }

        data.PendingRequests.Add(new StoredFriendRequest
        {
            RequesterPlayerId = requesterPlayerId,
            TargetPlayerId = targetPlayerId
        });
        Save();
        return SocialResult.Success;
    }

    public SocialResult RespondFriend(string targetPlayerId, string requesterPlayerId, bool accepted)
    {
        var request = data.PendingRequests.FirstOrDefault(candidate =>
            candidate.RequesterPlayerId == requesterPlayerId && candidate.TargetPlayerId == targetPlayerId);
        if (request == null) return SocialResult.RequestNotFound;
        data.PendingRequests.Remove(request);
        if (accepted)
        {
            AddFriendship(requesterPlayerId, targetPlayerId);
        }
        Save();
        return accepted ? SocialResult.Accepted : SocialResult.Rejected;
    }

    public SocialResult RemoveFriend(string requesterPlayerId, string targetPlayerId)
    {
        if (requesterPlayerId == targetPlayerId) return SocialResult.InvalidTarget;
        if (!KnowsPlayer(targetPlayerId)) return SocialResult.PlayerNotFound;

        NormalizePair(requesterPlayerId, targetPlayerId, out var first, out var second);
        var friendship = data.Friendships.FirstOrDefault(pair =>
            pair.FirstPlayerId == first && pair.SecondPlayerId == second);
        if (friendship == null) return SocialResult.NotFriends;

        data.Friendships.Remove(friendship);
        data.PendingRequests.RemoveAll(request =>
            (request.RequesterPlayerId == requesterPlayerId && request.TargetPlayerId == targetPlayerId) ||
            (request.RequesterPlayerId == targetPlayerId && request.TargetPlayerId == requesterPlayerId));
        Save();
        return SocialResult.Success;
    }

    private void AddFriendship(string firstPlayerId, string secondPlayerId)
    {
        NormalizePair(firstPlayerId, secondPlayerId, out var first, out var second);
        if (!data.Friendships.Any(pair => pair.FirstPlayerId == first && pair.SecondPlayerId == second))
        {
            data.Friendships.Add(new StoredFriendship { FirstPlayerId = first, SecondPlayerId = second });
        }
    }

    private SocialData Load()
    {
        if (!File.Exists(filePath)) return new SocialData();
        try
        {
            return JsonSerializer.Deserialize<SocialData>(File.ReadAllText(filePath), GunArmyProtocol.JsonOptions)
                ?? new SocialData();
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            Console.Error.WriteLine($"Social data could not be loaded: {exception.Message}");
            return new SocialData();
        }
    }

    private void Save()
    {
        var temporaryPath = filePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(data, GunArmyProtocol.JsonOptions));
        File.Move(temporaryPath, filePath, true);
        profileDirty = false;
        lastProfileSaveUtc = DateTime.UtcNow;
    }

    private static void NormalizePair(string firstPlayerId, string secondPlayerId, out string first, out string second)
    {
        if (string.CompareOrdinal(firstPlayerId, secondPlayerId) <= 0)
        {
            first = firstPlayerId;
            second = secondPlayerId;
        }
        else
        {
            first = secondPlayerId;
            second = firstPlayerId;
        }
    }
}

internal enum SocialResult
{
    Success,
    Accepted,
    Rejected,
    InvalidTarget,
    PlayerNotFound,
    AlreadyFriends,
    NotFriends,
    AlreadyPending,
    RequestNotFound
}

internal sealed class SocialData
{
    public List<StoredPlayer> Players { get; set; } = new();
    public List<StoredFriendship> Friendships { get; set; } = new();
    public List<StoredFriendRequest> PendingRequests { get; set; } = new();
}

internal sealed class StoredPlayer
{
    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Wave { get; set; } = 1;
    public float TotalDps { get; set; }
    public int TurretCount { get; set; }
    public long UpdatedAtUnixMilliseconds { get; set; }
}

internal sealed class StoredFriendship
{
    public string FirstPlayerId { get; set; } = string.Empty;
    public string SecondPlayerId { get; set; } = string.Empty;
}

internal sealed class StoredFriendRequest
{
    public string RequesterPlayerId { get; set; } = string.Empty;
    public string TargetPlayerId { get; set; } = string.Empty;
}
