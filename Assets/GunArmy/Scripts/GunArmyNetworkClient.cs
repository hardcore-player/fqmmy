using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace GunArmy
{
    public enum GunArmyNetworkState
    {
        Offline,
        Connecting,
        Connected,
        Joined
    }

    public sealed class GunArmyNetworkClient : MonoBehaviour
    {
        private const string PlayerIdKey = "GunArmy.Network.PlayerId.v1";
        private const string DefaultHost = "127.0.0.1";
        private const int DefaultPort = 19090;
        private const int ReconnectDelayMilliseconds = 3000;
        private const float MovementSendInterval = 0.1f;

        private readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();
        private readonly List<GunArmyNetworkPlayer> roomPlayers = new List<GunArmyNetworkPlayer>();
        private readonly List<GunArmySocialPlayer> friends = new List<GunArmySocialPlayer>();
        private readonly List<GunArmySocialPlayer> friendRequests = new List<GunArmySocialPlayer>();
        private readonly List<GunArmyChatMessage> chatMessages = new List<GunArmyChatMessage>();
        private readonly List<GunArmyBattleRankEntry> leaderboard = new List<GunArmyBattleRankEntry>();
        private CancellationTokenSource lifetime;
        private IGunArmyClientTransport transport;
        private string playerId;
        private string displayName;
        private string serverHost = DefaultHost;
        private int serverPort = DefaultPort;
        private bool persistPlayerId = true;
        private int localWave = 1;
        private float localTotalDps;
        private int localCharacter;
        private int localTurretCount;
        private float nextMovementSendTime;
        private Vector2 lastMovementPosition;
        private GunArmyFacing lastMovementFacing;
        private bool hasSentMovement;

        public GunArmyNetworkState State { get; private set; } = GunArmyNetworkState.Offline;
        public string PlayerId => playerId;
        public string DisplayName => displayName;
        public string ServerHost => serverHost;
        public int ServerPort => serverPort;
        public string RoomId { get; private set; } = string.Empty;
        public int AssignedBaseIndex { get; private set; } = -1;
        public IReadOnlyList<GunArmyNetworkPlayer> RoomPlayers => roomPlayers;
        public IReadOnlyList<GunArmySocialPlayer> Friends => friends;
        public IReadOnlyList<GunArmySocialPlayer> FriendRequests => friendRequests;
        public IReadOnlyList<GunArmyChatMessage> ChatMessages => chatMessages;
        public IReadOnlyList<GunArmyBattleRankEntry> Leaderboard => leaderboard;
        public GunArmyRoomInvite PendingRoomInvite { get; private set; }
        public string LastRoomInviteNotice { get; private set; } = string.Empty;
        public bool HasBaseAssignment => State == GunArmyNetworkState.Joined && AssignedBaseIndex >= 0;

        public event Action RoomChanged;
        public event Action SocialChanged;
        public event Action<GunArmyChatMessage> ChatReceived;
        public event Action<GunArmyNetworkPlayer> PlayerStateChanged;
        public event Action RoomInviteChanged;
        public event Action LeaderboardChanged;

        public void Initialize()
        {
            if (lifetime != null)
            {
                return;
            }

            serverHost = NormalizeHost(GetCommandLineArgument("-gunArmyHost"));
            serverPort = NormalizePort(GetCommandLineArgument("-gunArmyPort"));

            var commandLinePlayerId = NormalizePlayerId(GetCommandLineArgument("-gunArmyPlayerId"));
            persistPlayerId = string.IsNullOrEmpty(commandLinePlayerId);
            var storedPlayerId = string.Empty;
            if (persistPlayerId) GunArmyPlatformService.TryGetLocalString(PlayerIdKey, out storedPlayerId);
            playerId = persistPlayerId ? NormalizePlayerId(storedPlayerId) : commandLinePlayerId;
            if (string.IsNullOrEmpty(playerId))
            {
                playerId = $"guest-{Guid.NewGuid():N}";
                GunArmyPlatformService.SetLocalString(PlayerIdKey, playerId);
            }
            displayName = NormalizeDisplayName(GetCommandLineArgument("-gunArmyDisplayName"), playerId);
            lifetime = new CancellationTokenSource();

#if UNITY_WEBGL && !UNITY_EDITOR
#if GUNARMY_DOUYIN || MINIGAME_SUBPLATFORM_DOUYIN
            var networkConfig = Resources.Load<TextAsset>("GunArmyDouyinNetworkConfig");
            var webSocketUrl = networkConfig == null ? string.Empty :
                JsonUtility.FromJson<GunArmyWebSocketConfig>(networkConfig.text)?.webSocketUrl;
            if (string.IsNullOrEmpty(webSocketUrl) || !webSocketUrl.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
            {
                State = GunArmyNetworkState.Offline;
                if (!string.IsNullOrWhiteSpace(webSocketUrl))
                    Debug.LogWarning("GunArmy network: configured URL must use wss://; continuing offline.");
            }
            else
            {
                _ = ConnectLoopAsync(webSocketUrl, 0, lifetime.Token);
            }
#else
            State = GunArmyNetworkState.Offline;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("GunArmy network: no MiniGame WebSocket transport configured for this platform.");
#endif
#endif
#else
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"GunArmy network config: {serverHost}:{serverPort}, player {displayName} ({playerId}).");
#endif
            _ = ConnectLoopAsync(serverHost, serverPort, lifetime.Token);
#endif
        }

        private static string GetCommandLineArgument(string argumentName)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                var argument = arguments[index];
                if (string.Equals(argument, argumentName, StringComparison.OrdinalIgnoreCase))
                {
                    return index + 1 < arguments.Length ? arguments[index + 1] : string.Empty;
                }

                var prefix = argumentName + "=";
                if (argument.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return argument.Substring(prefix.Length);
                }
            }
            return string.Empty;
        }

        private static string NormalizeHost(string configuredHost)
        {
            var normalized = (configuredHost ?? string.Empty).Trim();
            if (normalized.Length == 0 || normalized.Length > 253 || normalized.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) >= 0)
            {
                return DefaultHost;
            }
            return normalized;
        }

        private static int NormalizePort(string configuredPort)
        {
            return int.TryParse(configuredPort, out var parsed) && parsed >= 1 && parsed <= 65535
                ? parsed
                : DefaultPort;
        }

        private static string NormalizePlayerId(string configuredPlayerId)
        {
            var characters = new List<char>(48);
            var source = configuredPlayerId ?? string.Empty;
            for (var index = 0; index < source.Length && characters.Count < 48; index++)
            {
                var character = source[index];
                if (char.IsLetterOrDigit(character) || character == '-' || character == '_')
                {
                    characters.Add(character);
                }
            }
            return characters.Count >= 6 ? new string(characters.ToArray()) : string.Empty;
        }

        private static string NormalizeDisplayName(string configuredDisplayName, string normalizedPlayerId)
        {
            var normalized = (configuredDisplayName ?? string.Empty).Trim();
            if (normalized.Length == 0)
            {
                normalized = $"玩家{normalizedPlayerId.Substring(normalizedPlayerId.Length - 6)}";
            }
            return normalized.Length <= 20 ? normalized : normalized.Substring(0, 20);
        }

        private void Update()
        {
            while (mainThreadActions.TryDequeue(out var action))
            {
                action();
            }
            if (PendingRoomInvite != null && PendingRoomInvite.expiresAtUnixMilliseconds > 0 &&
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= PendingRoomInvite.expiresAtUnixMilliseconds)
            {
                PendingRoomInvite = null;
                LastRoomInviteNotice = "房间邀请已过期";
                RoomInviteChanged?.Invoke();
            }
        }

        private async Task ConnectLoopAsync(string host, int port, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                QueueMainThread(() => State = GunArmyNetworkState.Connecting);
#if UNITY_WEBGL && !UNITY_EDITOR && (GUNARMY_DOUYIN || MINIGAME_SUBPLATFORM_DOUYIN)
                IGunArmyClientTransport currentTransport = new GunArmyWebSocketClientTransport(gameObject.name);
#else
                IGunArmyClientTransport currentTransport = new GunArmyTcpClientTransport();
#endif
                transport = currentTransport;
                currentTransport.PacketReceived += OnPacketReceived;
                try
                {
                    await currentTransport.ConnectAsync(host, port, cancellationToken);
                    QueueMainThread(() => State = GunArmyNetworkState.Connected);
                    await currentTransport.SendAsync(GunArmyNetworkProtocol.Encode(new GunArmyClientPacket
                    {
                        type = "join",
                        playerId = playerId,
                        displayName = displayName,
                        wave = localWave,
                        totalDps = localTotalDps,
                        character = localCharacter,
                        displayTurretCount = localTurretCount
                    }), cancellationToken);
                    await currentTransport.Completion;
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception exception)
                {
                    QueueMainThread(() => Debug.LogWarning($"GunArmy network disconnected: {exception.Message}"));
                }
                finally
                {
                    currentTransport.PacketReceived -= OnPacketReceived;
                    currentTransport.Dispose();
                    if (ReferenceEquals(transport, currentTransport))
                    {
                        transport = null;
                    }
                    QueueMainThread(SetOffline);
                }

                try
                {
                    await Task.Delay(ReconnectDelayMilliseconds, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private void OnPacketReceived(byte[] payload)
        {
            QueueMainThread(() => HandlePacket(GunArmyNetworkProtocol.DecodeServerPacket(payload)));
        }

#if UNITY_WEBGL && !UNITY_EDITOR && (GUNARMY_DOUYIN || MINIGAME_SUBPLATFORM_DOUYIN)
        [UnityEngine.Scripting.Preserve]
        public void OnGunArmyWebSocketOpen(string value) =>
            (transport as GunArmyWebSocketClientTransport)?.NotifyOpen();

        [UnityEngine.Scripting.Preserve]
        public void OnGunArmyWebSocketMessage(string json) =>
            (transport as GunArmyWebSocketClientTransport)?.NotifyMessage(json);

        [UnityEngine.Scripting.Preserve]
        public void OnGunArmyWebSocketError(string message) =>
            (transport as GunArmyWebSocketClientTransport)?.NotifyError(message);

        [UnityEngine.Scripting.Preserve]
        public void OnGunArmyWebSocketClose(string reason) =>
            (transport as GunArmyWebSocketClientTransport)?.NotifyClose(reason);
#endif

        private void HandlePacket(GunArmyServerPacket packet)
        {
            if (packet == null)
            {
                return;
            }

            switch (packet.type)
            {
                case "joined":
                case "room_joined":
                    playerId = packet.playerId;
                    RoomId = packet.roomId;
                    AssignedBaseIndex = packet.baseIndex;
                    State = GunArmyNetworkState.Joined;
                    PendingRoomInvite = null;
                    if (!string.IsNullOrEmpty(packet.message))
                        LastRoomInviteNotice = TranslateRoomInviteNotice(packet.message);
                    if (persistPlayerId)
                    {
                        GunArmyPlatformService.SetLocalString(PlayerIdKey, playerId);
                    }
                    RoomChanged?.Invoke();
                    RoomInviteChanged?.Invoke();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    Debug.Log($"GunArmy network joined {RoomId}, base {AssignedBaseIndex}.");
#endif
                    break;
                case "room_snapshot":
                    roomPlayers.Clear();
                    if (packet.players != null)
                    {
                        roomPlayers.AddRange(packet.players);
                    }
                    RoomChanged?.Invoke();
                    break;
                case "leaderboard":
                    leaderboard.Clear();
                    if (packet.leaderboard != null) leaderboard.AddRange(packet.leaderboard);
                    LeaderboardChanged?.Invoke();
                    break;
                case "social_state":
                    friends.Clear();
                    friendRequests.Clear();
                    if (packet.friends != null) friends.AddRange(packet.friends);
                    if (packet.friendRequests != null) friendRequests.AddRange(packet.friendRequests);
                    SocialChanged?.Invoke();
                    break;
                case "friend_request_received":
                    SendPacket(new GunArmyClientPacket { type = "social_get" });
                    break;
                case "chat":
                    if (packet.chat != null)
                    {
                        chatMessages.Add(packet.chat);
                        if (chatMessages.Count > 50) chatMessages.RemoveAt(0);
                        ChatReceived?.Invoke(packet.chat);
                    }
                    break;
                case "player_state":
                    if (packet.playerState != null && packet.playerState.playerId != playerId)
                    {
                        UpdateCachedPlayerState(packet.playerState);
                        PlayerStateChanged?.Invoke(packet.playerState);
                    }
                    break;
                case "room_invite_received":
                    PendingRoomInvite = packet.roomInvite;
                    LastRoomInviteNotice = packet.roomInvite == null
                        ? string.Empty
                        : $"{packet.roomInvite.inviterDisplayName} 邀请你加入房间";
                    RoomInviteChanged?.Invoke();
                    break;
                case "room_invite_status":
                    if (packet.message == "invite_cancelled_friend_removed")
                        PendingRoomInvite = null;
                    LastRoomInviteNotice = TranslateRoomInviteNotice(packet.message);
                    RoomInviteChanged?.Invoke();
                    break;
                case "error":
                    if (!string.IsNullOrEmpty(packet.message) && packet.message.StartsWith("room_invite"))
                    {
                        if (packet.message == "room_invite_not_found" || packet.message == "room_invite_expired" ||
                            packet.message == "room_invite_requires_friend")
                            PendingRoomInvite = null;
                        LastRoomInviteNotice = TranslateRoomInviteNotice(packet.message);
                        RoomInviteChanged?.Invoke();
                    }
                    Debug.LogWarning($"GunArmy server error: {packet.message}");
                    break;
            }
        }

        public bool IsFriend(string targetPlayerId)
        {
            for (var index = 0; index < friends.Count; index++)
            {
                if (friends[index].playerId == targetPlayerId) return true;
            }
            return false;
        }

        public bool SendFriendRequest(string targetPlayerId)
        {
            return SendPacket(new GunArmyClientPacket { type = "friend_request", targetPlayerId = targetPlayerId });
        }

        public bool RespondToFriendRequest(string requesterPlayerId, bool accepted)
        {
            return SendPacket(new GunArmyClientPacket
            {
                type = "friend_respond",
                targetPlayerId = requesterPlayerId,
                accepted = accepted
            });
        }

        public bool RemoveFriend(string targetPlayerId)
        {
            return SendPacket(new GunArmyClientPacket { type = "friend_remove", targetPlayerId = targetPlayerId });
        }

        public bool SendRoomChat(string text)
        {
            return SendPacket(new GunArmyClientPacket { type = "room_chat", text = text });
        }

        public bool SendRoomInvite(string targetPlayerId)
        {
            return SendPacket(new GunArmyClientPacket { type = "room_invite", targetPlayerId = targetPlayerId });
        }

        public bool RespondToRoomInvite(bool accepted)
        {
            if (PendingRoomInvite == null)
            {
                return false;
            }
            var inviterPlayerId = PendingRoomInvite.inviterPlayerId;
            var sent = SendPacket(new GunArmyClientPacket
            {
                type = "room_invite_respond",
                targetPlayerId = inviterPlayerId,
                accepted = accepted
            });
            if (sent)
            {
                PendingRoomInvite = null;
                LastRoomInviteNotice = accepted ? "正在加入好友房间…" : "已拒绝房间邀请";
                RoomInviteChanged?.Invoke();
            }
            return sent;
        }

        public void UpdateLocalProfile(GunArmyCharacter character, int wave, float totalDps, int turretCount)
        {
            localCharacter = (int)character;
            localWave = Mathf.Max(1, wave);
            localTotalDps = Mathf.Max(0f, totalDps);
            localTurretCount = Mathf.Clamp(turretCount, 0, GunArmyGame.TurretSlotCount);
            if (State == GunArmyNetworkState.Joined)
            {
                SendPacket(new GunArmyClientPacket
                {
                    type = "profile_update",
                    wave = localWave,
                    totalDps = localTotalDps,
                    character = localCharacter,
                    displayTurretCount = localTurretCount
                });
            }
        }

        public bool RequestLeaderboard()
        {
            return SendPacket(new GunArmyClientPacket { type = "leaderboard_get" });
        }

        public void UpdateLocalMovement(Vector2 position, GunArmyFacing facing)
        {
            if (State != GunArmyNetworkState.Joined || Time.unscaledTime < nextMovementSendTime)
            {
                return;
            }
            var changed = !hasSentMovement || (position - lastMovementPosition).sqrMagnitude >= 0.0025f ||
                facing != lastMovementFacing;
            if (!changed)
            {
                return;
            }

            nextMovementSendTime = Time.unscaledTime + MovementSendInterval;
            lastMovementPosition = position;
            lastMovementFacing = facing;
            hasSentMovement = true;
            SendPacket(new GunArmyClientPacket
            {
                type = "player_move",
                x = position.x,
                y = position.y,
                facing = (int)facing
            });
        }

        public void RequestReturnHome()
        {
            if (SendPacket(new GunArmyClientPacket { type = "player_return_home" }))
            {
                hasSentMovement = false;
            }
        }

        private void UpdateCachedPlayerState(GunArmyNetworkPlayer state)
        {
            for (var index = 0; index < roomPlayers.Count; index++)
            {
                if (roomPlayers[index].playerId != state.playerId) continue;
                roomPlayers[index].x = state.x;
                roomPlayers[index].y = state.y;
                roomPlayers[index].facing = state.facing;
                return;
            }
        }

        private static string TranslateRoomInviteNotice(string code)
        {
            switch (code)
            {
                case "invite_sent": return "房间邀请已发送";
                case "invite_accepted": return "已加入好友房间";
                case "invite_declined": return "已拒绝房间邀请";
                case "invite_declined_by_friend": return "好友拒绝了房间邀请";
                case "invite_cancelled_friend_removed": return "好友关系已解除，房间邀请已取消";
                case "room_invite_requires_friend": return "只能邀请好友加入房间";
                case "room_invite_target_offline": return "好友当前不在线";
                case "room_invite_already_together": return "你们已经在同一房间";
                case "room_invite_room_full": return "目标房间已满（8/8）";
                case "room_invite_not_found": return "房间邀请不存在或已过期";
                case "room_invite_expired": return "邀请者已离线或邀请已失效";
                default: return code ?? string.Empty;
            }
        }

        private bool SendPacket(GunArmyClientPacket packet)
        {
            var currentTransport = transport;
            if (State != GunArmyNetworkState.Joined || currentTransport == null)
            {
                return false;
            }
            _ = SendPacketAsync(currentTransport, packet, lifetime.Token);
            return true;
        }

        private async Task SendPacketAsync(
            IGunArmyClientTransport currentTransport,
            GunArmyClientPacket packet,
            CancellationToken cancellationToken)
        {
            try
            {
                await currentTransport.SendAsync(GunArmyNetworkProtocol.Encode(packet), cancellationToken);
            }
            catch (Exception exception) when (!(exception is OperationCanceledException))
            {
                QueueMainThread(() => Debug.LogWarning($"GunArmy network send failed: {exception.Message}"));
            }
        }

        private void SetOffline()
        {
            State = GunArmyNetworkState.Offline;
            RoomId = string.Empty;
            AssignedBaseIndex = -1;
            roomPlayers.Clear();
            friends.Clear();
            friendRequests.Clear();
            leaderboard.Clear();
            PendingRoomInvite = null;
            LastRoomInviteNotice = string.Empty;
            hasSentMovement = false;
            RoomChanged?.Invoke();
            SocialChanged?.Invoke();
            RoomInviteChanged?.Invoke();
            LeaderboardChanged?.Invoke();
        }

        private void QueueMainThread(Action action)
        {
            mainThreadActions.Enqueue(action);
        }

        private void OnDestroy()
        {
            lifetime?.Cancel();
            transport?.Dispose();
            lifetime?.Dispose();
            lifetime = null;
            transport = null;
        }
    }
}
