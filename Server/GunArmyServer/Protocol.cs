using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace GunArmy.Server;

internal sealed class ClientPacket
{
    public string Type { get; set; } = string.Empty;
    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string TargetPlayerId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public int Wave { get; set; } = 1;
    public float TotalDps { get; set; }
    public int Character { get; set; }
    public int DisplayTurretCount { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public int Facing { get; set; }
}

internal sealed class ServerPacket
{
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string PlayerId { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public int BaseIndex { get; set; } = -1;
    public RoomPlayer[] Players { get; set; } = Array.Empty<RoomPlayer>();
    public SocialPlayer[] Friends { get; set; } = Array.Empty<SocialPlayer>();
    public SocialPlayer[] FriendRequests { get; set; } = Array.Empty<SocialPlayer>();
    public ChatMessage? Chat { get; set; }
    public RoomPlayer? PlayerState { get; set; }
    public RoomInvite? RoomInvite { get; set; }
    public LeaderboardEntry[] Leaderboard { get; set; } = Array.Empty<LeaderboardEntry>();
}

internal sealed class LeaderboardEntry
{
    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool Online { get; set; }
    public int Wave { get; set; } = 1;
    public float TotalDps { get; set; }
    public int TurretCount { get; set; }
    public long UpdatedAtUnixMilliseconds { get; set; }
}

internal sealed class RoomInvite
{
    public string InviterPlayerId { get; set; } = string.Empty;
    public string InviterDisplayName { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public long ExpiresAtUnixMilliseconds { get; set; }
}

internal sealed class RoomPlayer
{
    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int BaseIndex { get; set; }
    public int Wave { get; set; } = 1;
    public float TotalDps { get; set; }
    public int Character { get; set; }
    public int DisplayTurretCount { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public int Facing { get; set; }
}

internal sealed class SocialPlayer
{
    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool Online { get; set; }
}

internal sealed class ChatMessage
{
    public long MessageId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string SenderPlayerId { get; set; } = string.Empty;
    public string SenderDisplayName { get; set; } = string.Empty;
    public string TargetPlayerId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public long SentAtUnixMilliseconds { get; set; }
}

internal static class GunArmyProtocol
{
    public const int HeaderSize = 4;
    public const int MaxPayloadSize = 64 * 1024;
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static byte[] Encode<T>(T packet)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(packet, JsonOptions);
        if (payload.Length > MaxPayloadSize)
        {
            throw new InvalidOperationException($"Packet exceeds {MaxPayloadSize} bytes.");
        }

        var frame = new byte[HeaderSize + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(0, HeaderSize), payload.Length);
        payload.CopyTo(frame.AsSpan(HeaderSize));
        return frame;
    }

    public static bool TryReadFrame(List<byte> buffer, out string json)
    {
        json = string.Empty;
        if (buffer.Count < HeaderSize)
        {
            return false;
        }

        Span<byte> header = stackalloc byte[HeaderSize];
        for (var index = 0; index < HeaderSize; index++)
        {
            header[index] = buffer[index];
        }

        var length = BinaryPrimitives.ReadInt32BigEndian(header);
        if (length < 1 || length > MaxPayloadSize)
        {
            throw new InvalidDataException($"Invalid packet length: {length}.");
        }
        if (buffer.Count < HeaderSize + length)
        {
            return false;
        }

        var payload = buffer.GetRange(HeaderSize, length).ToArray();
        buffer.RemoveRange(0, HeaderSize + length);
        json = Encoding.UTF8.GetString(payload);
        return true;
    }
}
