namespace GunArmy.Server;

internal sealed class WorldState
{
    private const int BasesPerRoom = 8;
    private static readonly TimeSpan ReservationDuration = TimeSpan.FromSeconds(60);
    private readonly List<GameRoom> rooms = new();
    private readonly Dictionary<string, BaseReservation> reservations = new(StringComparer.Ordinal);
    private int nextRoomNumber = 1;

    public PlayerSession Join(ClientConnection connection, string playerId, string displayName)
    {
        RemoveExpiredReservations();
        playerId = NormalizePlayerId(playerId);
        displayName = NormalizeDisplayName(displayName, playerId);

        foreach (var room in rooms)
        {
            var duplicate = room.Players.FirstOrDefault(player => player.PlayerId == playerId);
            if (duplicate != null)
            {
                duplicate.Connection.MarkForClose();
                room.Players.Remove(duplicate);
                break;
            }
        }

        GameRoom targetRoom;
        int baseIndex;
        if (reservations.Remove(playerId, out var reservation) &&
            TryFindRoom(reservation.RoomId, out targetRoom!) &&
            targetRoom.Players.All(player => player.BaseIndex != reservation.BaseIndex))
        {
            baseIndex = reservation.BaseIndex;
        }
        else
        {
            targetRoom = rooms.FirstOrDefault(room => room.Players.Count < BasesPerRoom) ?? CreateRoom();
            baseIndex = Enumerable.Range(0, BasesPerRoom)
                .First(index => targetRoom.Players.All(player => player.BaseIndex != index));
        }

        var session = new PlayerSession(connection, playerId, displayName, targetRoom.RoomId, baseIndex);
        var angle = -Math.PI * 0.5 + baseIndex * Math.PI * 2.0 / BasesPerRoom;
        session.X = (float)(Math.Cos(angle) * 15.5 - Math.Cos(angle) * 1.7);
        session.Y = (float)(Math.Sin(angle) * 15.5 - Math.Sin(angle) * 1.7);
        targetRoom.Players.Add(session);
        return session;
    }

    public bool UpdateProfile(PlayerSession session, int wave, float totalDps, int character,
        int displayTurretCount)
    {
        var normalizedWave = Math.Clamp(wave, 1, 1_000_000);
        var normalizedDps = float.IsFinite(totalDps) ? Math.Clamp(totalDps, 0f, 1_000_000_000f) : 0f;
        var normalizedCharacter = Math.Clamp(character, 0, 1);
        var normalizedTurretCount = Math.Clamp(displayTurretCount, 0, 40);
        if (session.Wave == normalizedWave && Math.Abs(session.TotalDps - normalizedDps) < 0.01f &&
            session.Character == normalizedCharacter && session.DisplayTurretCount == normalizedTurretCount)
        {
            return false;
        }

        session.Wave = normalizedWave;
        session.TotalDps = normalizedDps;
        session.Character = normalizedCharacter;
        session.DisplayTurretCount = normalizedTurretCount;
        return true;
    }

    public bool TryUpdateMovement(PlayerSession session, float x, float y, int facing, DateTime utcNow)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || Math.Abs(x) > 27f || Math.Abs(y) > 27f ||
            facing is < 0 or > 3)
        {
            return false;
        }

        var elapsed = (utcNow - session.LastMovementUtc).TotalSeconds;
        if (elapsed < 0.045)
        {
            return false;
        }
        var deltaX = x - session.X;
        var deltaY = y - session.Y;
        var maximumDistance = 1.0 + Math.Min(1.0, Math.Max(0.0, elapsed)) * 8.0;
        if (deltaX * deltaX + deltaY * deltaY > maximumDistance * maximumDistance)
        {
            return false;
        }

        session.X = x;
        session.Y = y;
        session.Facing = facing;
        session.LastMovementUtc = utcNow;
        return true;
    }

    public void ReturnHome(PlayerSession session)
    {
        var angle = -Math.PI * 0.5 + session.BaseIndex * Math.PI * 2.0 / BasesPerRoom;
        session.X = (float)(Math.Cos(angle) * 13.8);
        session.Y = (float)(Math.Sin(angle) * 13.8);
        session.LastMovementUtc = DateTime.UtcNow;
    }

    public bool TryMoveToRoom(PlayerSession session, string targetRoomId, out string previousRoomId)
    {
        previousRoomId = session.RoomId;
        if (!TryFindRoom(targetRoomId, out var targetRoom))
        {
            return false;
        }
        if (targetRoom.RoomId == session.RoomId)
        {
            return true;
        }
        if (targetRoom.Players.Count >= BasesPerRoom || !TryFindRoom(session.RoomId, out var previousRoom))
        {
            return false;
        }

        previousRoom.Players.Remove(session);
        session.RoomId = targetRoom.RoomId;
        session.BaseIndex = Enumerable.Range(0, BasesPerRoom)
            .First(index => targetRoom.Players.All(player => player.BaseIndex != index));
        reservations.Remove(session.PlayerId);
        ReturnHome(session);
        targetRoom.Players.Add(session);
        return true;
    }

    public bool RoomHasSpace(string roomId)
    {
        return TryFindRoom(roomId, out var room) && room.Players.Count < BasesPerRoom;
    }

    public void Leave(PlayerSession session)
    {
        if (!TryFindRoom(session.RoomId, out var room))
        {
            return;
        }

        room.Players.Remove(session);
        reservations[session.PlayerId] = new BaseReservation(
            session.RoomId,
            session.BaseIndex,
            DateTime.UtcNow + ReservationDuration);
    }

    public RoomPlayer[] Snapshot(string roomId)
    {
        return TryFindRoom(roomId, out var room)
            ? room.Players.OrderBy(player => player.BaseIndex).Select(player => new RoomPlayer
            {
                PlayerId = player.PlayerId,
                DisplayName = player.DisplayName,
                BaseIndex = player.BaseIndex,
                Wave = player.Wave,
                TotalDps = player.TotalDps,
                Character = player.Character,
                DisplayTurretCount = player.DisplayTurretCount,
                X = player.X,
                Y = player.Y,
                Facing = player.Facing
            }).ToArray()
            : Array.Empty<RoomPlayer>();
    }

    public IEnumerable<PlayerSession> PlayersInRoom(string roomId)
    {
        return TryFindRoom(roomId, out var room) ? room.Players.ToArray() : Array.Empty<PlayerSession>();
    }

    public PlayerSession? FindOnlinePlayer(string playerId)
    {
        return rooms.SelectMany(room => room.Players).FirstOrDefault(player => player.PlayerId == playerId);
    }

    private GameRoom CreateRoom()
    {
        var room = new GameRoom($"room-{nextRoomNumber++:0000}");
        rooms.Add(room);
        return room;
    }

    private bool TryFindRoom(string roomId, out GameRoom room)
    {
        room = rooms.FirstOrDefault(candidate => candidate.RoomId == roomId)!;
        return room != null;
    }

    private void RemoveExpiredReservations()
    {
        var now = DateTime.UtcNow;
        foreach (var playerId in reservations.Where(pair => pair.Value.ExpiresAt <= now)
                     .Select(pair => pair.Key).ToArray())
        {
            reservations.Remove(playerId);
        }
    }

    private static string NormalizePlayerId(string playerId)
    {
        var normalized = new string((playerId ?? string.Empty)
            .Where(character => char.IsLetterOrDigit(character) || character is '-' or '_')
            .Take(48).ToArray());
        return normalized.Length >= 6 ? normalized : $"guest-{Guid.NewGuid():N}";
    }

    private static string NormalizeDisplayName(string displayName, string playerId)
    {
        var normalized = (displayName ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            normalized = $"玩家{playerId[^6..]}";
        }
        return normalized.Length <= 20 ? normalized : normalized[..20];
    }

    private sealed class GameRoom(string roomId)
    {
        public string RoomId { get; } = roomId;
        public List<PlayerSession> Players { get; } = new();
    }

    private sealed record BaseReservation(string RoomId, int BaseIndex, DateTime ExpiresAt);
}

internal sealed class PlayerSession(
    ClientConnection connection,
    string playerId,
    string displayName,
    string roomId,
    int baseIndex)
{
    public ClientConnection Connection { get; } = connection;
    public string PlayerId { get; } = playerId;
    public string DisplayName { get; } = displayName;
    public string RoomId { get; set; } = roomId;
    public int BaseIndex { get; set; } = baseIndex;
    public int Wave { get; set; } = 1;
    public float TotalDps { get; set; }
    public int Character { get; set; }
    public int DisplayTurretCount { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public int Facing { get; set; }
    public DateTime LastMovementUtc { get; set; } = DateTime.UtcNow;
}
