using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace GunArmy.Server;

internal sealed class SelectServer : IDisposable
{
    private readonly IPAddress address;
    private readonly int port;
    private readonly WorldState world = new();
    private readonly SocialStore social;
    private readonly Dictionary<Socket, ClientConnection> clients = new();
    private readonly Dictionary<string, PendingRoomInvite> roomInvites = new(StringComparer.Ordinal);
    private static readonly TimeSpan RoomInviteDuration = TimeSpan.FromSeconds(60);
    private Socket? listener;

    public SelectServer(IPAddress address, int port, string dataDirectory)
    {
        this.address = address;
        this.port = port;
        social = new SocialStore(dataDirectory);
    }

    public int BoundPort => listener is null ? 0 : ((IPEndPoint)listener.LocalEndPoint!).Port;

    public void Run(CancellationToken cancellationToken, Action<int>? onStarted = null)
    {
        listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        {
            Blocking = false,
            NoDelay = true
        };
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        listener.Bind(new IPEndPoint(address, port));
        listener.Listen(128);
        onStarted?.Invoke(BoundPort);
        Console.WriteLine($"GunArmy Select server listening on {address}:{BoundPort}");

        while (!cancellationToken.IsCancellationRequested)
        {
            var readable = clients.Keys.ToList();
            readable.Add(listener);
            var writable = clients.Values.Where(client => client.HasPendingSend)
                .Select(client => client.Socket).ToList();
            var errors = clients.Keys.ToList();

            try
            {
                Socket.Select(readable, writable, errors, 100_000);
            }
            catch (SocketException)
            {
                continue;
            }

            if (readable.Remove(listener))
            {
                AcceptPendingClients();
            }
            foreach (var socket in readable)
            {
                if (clients.TryGetValue(socket, out var client))
                {
                    Receive(client);
                }
            }
            foreach (var socket in writable)
            {
                if (clients.TryGetValue(socket, out var client))
                {
                    FlushSend(client);
                }
            }
            foreach (var socket in errors)
            {
                if (clients.TryGetValue(socket, out var client))
                {
                    client.MarkForClose();
                }
            }

            foreach (var client in clients.Values.Where(client => client.ShouldClose).ToArray())
            {
                Disconnect(client);
            }
        }

        foreach (var client in clients.Values.ToArray())
        {
            Disconnect(client);
        }
    }

    private void AcceptPendingClients()
    {
        while (true)
        {
            try
            {
                var socket = listener!.Accept();
                socket.Blocking = false;
                socket.NoDelay = true;
                clients.Add(socket, new ClientConnection(socket));
            }
            catch (SocketException exception) when (exception.SocketErrorCode == SocketError.WouldBlock)
            {
                return;
            }
        }
    }

    private void Receive(ClientConnection client)
    {
        try
        {
            var received = client.Socket.Receive(client.ReceiveScratch);
            if (received == 0)
            {
                client.MarkForClose();
                return;
            }
            client.AppendReceived(received);
            while (GunArmyProtocol.TryReadFrame(client.ReceiveBuffer, out var json))
            {
                HandlePacket(client, json);
            }
        }
        catch (Exception exception) when (exception is SocketException or InvalidDataException or JsonException)
        {
            client.MarkForClose();
        }
    }

    private void HandlePacket(ClientConnection client, string json)
    {
        var packet = JsonSerializer.Deserialize<ClientPacket>(json, GunArmyProtocol.JsonOptions);
        if (packet == null)
        {
            throw new InvalidDataException("Packet body is empty.");
        }

        switch (packet.Type)
        {
            case "join":
                if (client.Session != null)
                {
                    SendError(client, "already_joined");
                    return;
                }
                client.Session = world.Join(client, packet.PlayerId, packet.DisplayName);
                world.UpdateProfile(client.Session, packet.Wave, packet.TotalDps, packet.Character,
                    packet.DisplayTurretCount);
                social.UpsertPlayer(client.Session.PlayerId, client.Session.DisplayName);
                social.UpdateProfile(client.Session.PlayerId, client.Session.DisplayName, packet.Wave,
                    packet.TotalDps, packet.DisplayTurretCount);
                client.Enqueue(new ServerPacket
                {
                    Type = "joined",
                    PlayerId = client.Session.PlayerId,
                    RoomId = string.Empty,
                    BaseIndex = -1
                });
                SendSocialState(client);
                RefreshSocialFor(social.GetFriendIds(client.Session.PlayerId));
                Console.WriteLine($"{client.Session.PlayerId} joined personal battle service");
                break;
            case "friend_request":
                HandleFriendRequest(client, packet.TargetPlayerId);
                break;
            case "friend_respond":
                HandleFriendResponse(client, packet.TargetPlayerId, packet.Accepted);
                break;
            case "friend_remove":
                HandleFriendRemove(client, packet.TargetPlayerId);
                break;
            case "room_invite":
                HandleRoomInvite(client, packet.TargetPlayerId);
                break;
            case "room_invite_respond":
                HandleRoomInviteResponse(client, packet.TargetPlayerId, packet.Accepted);
                break;
            case "social_get":
                RequireJoined(client);
                SendSocialState(client);
                break;
            case "profile_update":
                var profileSession = RequireJoined(client);
                world.UpdateProfile(profileSession, packet.Wave, packet.TotalDps, packet.Character,
                    packet.DisplayTurretCount);
                social.UpdateProfile(profileSession.PlayerId, profileSession.DisplayName, packet.Wave,
                    packet.TotalDps, packet.DisplayTurretCount);
                break;
            case "leaderboard_get":
                RequireJoined(client);
                client.Enqueue(new ServerPacket
                {
                    Type = "leaderboard",
                    Leaderboard = social.GetLeaderboard(playerId => world.FindOnlinePlayer(playerId) != null)
                });
                break;
            case "player_move":
                var movementSession = RequireJoined(client);
                if (world.TryUpdateMovement(movementSession, packet.X, packet.Y, packet.Facing, DateTime.UtcNow))
                {
                    BroadcastPlayerState(movementSession);
                }
                break;
            case "player_return_home":
                var returnSession = RequireJoined(client);
                world.ReturnHome(returnSession);
                BroadcastPlayerState(returnSession);
                break;
            case "room_chat":
                SendError(client, "room_features_removed");
                break;
            case "ping":
                client.Enqueue(new ServerPacket { Type = "pong" });
                break;
            default:
                SendError(client, "unknown_packet");
                break;
        }
    }

    private void HandleFriendRequest(ClientConnection client, string targetPlayerId)
    {
        var session = RequireJoined(client);
        var result = social.RequestFriend(session.PlayerId, targetPlayerId);
        if (result is not (SocialResult.Success or SocialResult.Accepted))
        {
            SendError(client, $"friend_request_{result.ToString().ToLowerInvariant()}");
            return;
        }
        RefreshSocialFor(session.PlayerId, targetPlayerId);
        var target = world.FindOnlinePlayer(targetPlayerId);
        if (target != null)
        {
            target.Connection.Enqueue(new ServerPacket { Type = "friend_request_received", PlayerId = session.PlayerId });
        }
    }

    private void HandleFriendResponse(ClientConnection client, string requesterPlayerId, bool accepted)
    {
        var session = RequireJoined(client);
        var result = social.RespondFriend(session.PlayerId, requesterPlayerId, accepted);
        if (result is not (SocialResult.Accepted or SocialResult.Rejected))
        {
            SendError(client, $"friend_response_{result.ToString().ToLowerInvariant()}");
            return;
        }
        RefreshSocialFor(session.PlayerId, requesterPlayerId);
    }

    private void HandleFriendRemove(ClientConnection client, string targetPlayerId)
    {
        var session = RequireJoined(client);
        var result = social.RemoveFriend(session.PlayerId, targetPlayerId);
        if (result != SocialResult.Success)
        {
            SendError(client, $"friend_remove_{result.ToString().ToLowerInvariant()}");
            return;
        }

        CancelRoomInvitesBetween(session.PlayerId, targetPlayerId);
        RefreshSocialFor(session.PlayerId, targetPlayerId);
    }

    private void HandleRoomInvite(ClientConnection client, string targetPlayerId)
    {
        RemoveExpiredRoomInvites();
        var inviter = RequireJoined(client);
        if (!social.AreFriends(inviter.PlayerId, targetPlayerId))
        {
            SendError(client, "room_invite_requires_friend");
            return;
        }
        var target = world.FindOnlinePlayer(targetPlayerId);
        if (target == null)
        {
            SendError(client, "room_invite_target_offline");
            return;
        }
        if (target.RoomId == inviter.RoomId)
        {
            SendError(client, "room_invite_already_together");
            return;
        }
        if (!world.RoomHasSpace(inviter.RoomId))
        {
            SendError(client, "room_invite_room_full");
            return;
        }

        var expiresAt = DateTime.UtcNow + RoomInviteDuration;
        roomInvites[target.PlayerId] = new PendingRoomInvite(
            inviter.PlayerId, target.PlayerId, inviter.RoomId, expiresAt);
        target.Connection.Enqueue(new ServerPacket
        {
            Type = "room_invite_received",
            RoomInvite = new RoomInvite
            {
                InviterPlayerId = inviter.PlayerId,
                InviterDisplayName = inviter.DisplayName,
                RoomId = inviter.RoomId,
                ExpiresAtUnixMilliseconds = new DateTimeOffset(expiresAt).ToUnixTimeMilliseconds()
            }
        });
        client.Enqueue(new ServerPacket { Type = "room_invite_status", Message = "invite_sent" });
    }

    private void HandleRoomInviteResponse(ClientConnection client, string inviterPlayerId, bool accepted)
    {
        RemoveExpiredRoomInvites();
        var invited = RequireJoined(client);
        if (!roomInvites.Remove(invited.PlayerId, out var invite) ||
            invite.InviterPlayerId != inviterPlayerId)
        {
            SendError(client, "room_invite_not_found");
            return;
        }
        var inviter = world.FindOnlinePlayer(invite.InviterPlayerId);
        if (inviter == null || inviter.RoomId != invite.RoomId)
        {
            SendError(client, "room_invite_expired");
            return;
        }
        if (!social.AreFriends(invited.PlayerId, inviter.PlayerId))
        {
            SendError(client, "room_invite_requires_friend");
            return;
        }
        if (!accepted)
        {
            client.Enqueue(new ServerPacket { Type = "room_invite_status", Message = "invite_declined" });
            inviter.Connection.Enqueue(new ServerPacket
                { Type = "room_invite_status", Message = "invite_declined_by_friend" });
            return;
        }
        if (!world.RoomHasSpace(invite.RoomId) ||
            !world.TryMoveToRoom(invited, invite.RoomId, out var previousRoomId))
        {
            SendError(client, "room_invite_room_full");
            return;
        }

        client.Enqueue(new ServerPacket
        {
            Type = "room_joined",
            PlayerId = invited.PlayerId,
            RoomId = invited.RoomId,
            BaseIndex = invited.BaseIndex,
            Message = "invite_accepted"
        });
        inviter.Connection.Enqueue(new ServerPacket { Type = "room_invite_status", Message = "invite_accepted" });
        BroadcastRoomSnapshot(previousRoomId);
        BroadcastRoomSnapshot(invited.RoomId);
        RefreshSocialFor(social.GetFriendIds(invited.PlayerId));
    }

    private void RemoveExpiredRoomInvites()
    {
        var now = DateTime.UtcNow;
        foreach (var playerId in roomInvites.Where(pair => pair.Value.ExpiresAtUtc <= now)
                     .Select(pair => pair.Key).ToArray())
        {
            roomInvites.Remove(playerId);
        }
    }

    private void CancelRoomInvitesBetween(string firstPlayerId, string secondPlayerId)
    {
        var cancelled = roomInvites.Where(pair =>
                (pair.Value.InviterPlayerId == firstPlayerId && pair.Value.TargetPlayerId == secondPlayerId) ||
                (pair.Value.InviterPlayerId == secondPlayerId && pair.Value.TargetPlayerId == firstPlayerId))
            .Select(pair => pair.Key)
            .ToArray();
        foreach (var invitedPlayerId in cancelled)
        {
            roomInvites.Remove(invitedPlayerId);
        }

        if (cancelled.Length == 0) return;
        var first = world.FindOnlinePlayer(firstPlayerId);
        var second = world.FindOnlinePlayer(secondPlayerId);
        first?.Connection.Enqueue(new ServerPacket
            { Type = "room_invite_status", Message = "invite_cancelled_friend_removed" });
        second?.Connection.Enqueue(new ServerPacket
            { Type = "room_invite_status", Message = "invite_cancelled_friend_removed" });
    }

    private void HandleRoomChat(ClientConnection client, string text)
    {
        var session = RequireJoined(client);
        if (!TryValidateChat(client, text, out var normalized, out var error))
        {
            SendError(client, error);
            return;
        }
        var packet = CreateChatPacket(session, "room", string.Empty, normalized);
        foreach (var player in world.PlayersInRoom(session.RoomId))
        {
            player.Connection.Enqueue(packet);
        }
    }

    private static bool TryValidateChat(ClientConnection client, string text, out string normalized, out string error)
    {
        normalized = string.Empty;
        error = string.Empty;
        if (!client.TryConsumeChatQuota(DateTime.UtcNow))
        {
            error = "chat_rate_limited";
            return false;
        }
        normalized = new string((text ?? string.Empty)
            .Where(character => !char.IsControl(character) || character == '\n')
            .ToArray()).Trim();
        if (normalized.Length is < 1 or > 120)
        {
            error = "chat_length_invalid";
            return false;
        }
        return true;
    }

    private static long nextChatMessageId;

    private static ServerPacket CreateChatPacket(PlayerSession sender, string channel, string targetPlayerId, string text)
    {
        return new ServerPacket
        {
            Type = "chat",
            Chat = new ChatMessage
            {
                MessageId = Interlocked.Increment(ref nextChatMessageId),
                Channel = channel,
                SenderPlayerId = sender.PlayerId,
                SenderDisplayName = sender.DisplayName,
                TargetPlayerId = targetPlayerId,
                Text = text,
                SentAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            }
        };
    }

    private void RefreshSocialFor(params string[] playerIds)
    {
        foreach (var playerId in playerIds.Distinct(StringComparer.Ordinal))
        {
            var player = world.FindOnlinePlayer(playerId);
            if (player != null) SendSocialState(player.Connection);
        }
    }

    private void SendSocialState(ClientConnection client)
    {
        var session = RequireJoined(client);
        client.Enqueue(new ServerPacket
        {
            Type = "social_state",
            Friends = social.GetFriendIds(session.PlayerId).Select(CreateSocialPlayer).ToArray(),
            FriendRequests = social.GetIncomingRequestIds(session.PlayerId).Select(CreateSocialPlayer).ToArray()
        });
    }

    private SocialPlayer CreateSocialPlayer(string playerId)
    {
        var profile = social.GetPlayer(playerId);
        return new SocialPlayer
        {
            PlayerId = profile.PlayerId,
            DisplayName = profile.DisplayName,
            Online = world.FindOnlinePlayer(playerId) != null
        };
    }

    private static PlayerSession RequireJoined(ClientConnection client)
    {
        return client.Session ?? throw new InvalidDataException("join_required");
    }

    private void BroadcastRoomSnapshot(string roomId)
    {
        var packet = new ServerPacket
        {
            Type = "room_snapshot",
            RoomId = roomId,
            Players = world.Snapshot(roomId)
        };
        foreach (var player in world.PlayersInRoom(roomId))
        {
            player.Connection.Enqueue(packet);
        }
    }

    private void BroadcastPlayerState(PlayerSession session)
    {
        var packet = new ServerPacket
        {
            Type = "player_state",
            PlayerState = new RoomPlayer
            {
                PlayerId = session.PlayerId,
                DisplayName = session.DisplayName,
                BaseIndex = session.BaseIndex,
                Wave = session.Wave,
                TotalDps = session.TotalDps,
                Character = session.Character,
                DisplayTurretCount = session.DisplayTurretCount,
                X = session.X,
                Y = session.Y,
                Facing = session.Facing
            }
        };
        foreach (var player in world.PlayersInRoom(session.RoomId))
        {
            if (!ReferenceEquals(player, session)) player.Connection.Enqueue(packet);
        }
    }

    private static void SendError(ClientConnection client, string message)
    {
        client.Enqueue(new ServerPacket { Type = "error", Message = message });
    }

    private static void FlushSend(ClientConnection client)
    {
        try
        {
            client.FlushSend();
        }
        catch (SocketException)
        {
            client.MarkForClose();
        }
    }

    private void Disconnect(ClientConnection client)
    {
        if (!clients.Remove(client.Socket))
        {
            return;
        }
        var roomId = client.Session?.RoomId;
        var friendIds = client.Session == null
            ? Array.Empty<string>()
            : social.GetFriendIds(client.Session.PlayerId);
        if (client.Session != null)
        {
            roomInvites.Remove(client.Session.PlayerId);
            foreach (var targetId in roomInvites.Where(pair => pair.Value.InviterPlayerId == client.Session.PlayerId)
                         .Select(pair => pair.Key).ToArray())
            {
                roomInvites.Remove(targetId);
            }
            world.Leave(client.Session);
            social.Flush();
        }
        client.Dispose();
        if (!string.IsNullOrEmpty(roomId))
        {
            BroadcastRoomSnapshot(roomId);
        }
        RefreshSocialFor(friendIds);
    }

    public void Dispose()
    {
        foreach (var client in clients.Values.ToArray())
        {
            client.Dispose();
        }
        clients.Clear();
        social.Flush();
        listener?.Dispose();
        listener = null;
    }

    private sealed record PendingRoomInvite(
        string InviterPlayerId,
        string TargetPlayerId,
        string RoomId,
        DateTime ExpiresAtUtc);
}

internal sealed class ClientConnection : IDisposable
{
    private readonly Queue<byte[]> sendQueue = new();
    private int sendOffset;
    private readonly Queue<DateTime> chatSendTimes = new();

    public ClientConnection(Socket socket)
    {
        Socket = socket;
    }

    public Socket Socket { get; }
    public byte[] ReceiveScratch { get; } = new byte[8192];
    public List<byte> ReceiveBuffer { get; } = new();
    public PlayerSession? Session { get; set; }
    public bool ShouldClose { get; private set; }
    public bool HasPendingSend => sendQueue.Count > 0;

    public void AppendReceived(int count)
    {
        if (ReceiveBuffer.Count + count > GunArmyProtocol.MaxPayloadSize + GunArmyProtocol.HeaderSize)
        {
            throw new InvalidDataException("Receive buffer limit exceeded.");
        }
        ReceiveBuffer.AddRange(ReceiveScratch.AsSpan(0, count).ToArray());
    }

    public void Enqueue<T>(T packet)
    {
        sendQueue.Enqueue(GunArmyProtocol.Encode(packet));
    }

    public void FlushSend()
    {
        while (sendQueue.TryPeek(out var frame))
        {
            var sent = Socket.Send(frame, sendOffset, frame.Length - sendOffset, SocketFlags.None);
            if (sent == 0)
            {
                MarkForClose();
                return;
            }
            sendOffset += sent;
            if (sendOffset < frame.Length)
            {
                return;
            }
            sendQueue.Dequeue();
            sendOffset = 0;
        }
    }

    public void MarkForClose() => ShouldClose = true;

    public bool TryConsumeChatQuota(DateTime now)
    {
        while (chatSendTimes.Count > 0 && now - chatSendTimes.Peek() > TimeSpan.FromSeconds(10))
        {
            chatSendTimes.Dequeue();
        }
        if (chatSendTimes.Count >= 5) return false;
        chatSendTimes.Enqueue(now);
        return true;
    }

    public void Dispose()
    {
        try { Socket.Shutdown(SocketShutdown.Both); } catch { }
        Socket.Dispose();
    }
}
