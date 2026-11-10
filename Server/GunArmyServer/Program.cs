using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace GunArmy.Server;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
        {
            return await RunSelfTest();
        }

        var host = GetArgument(args, "--host") ?? "127.0.0.1";
        var portText = GetArgument(args, "--port") ?? "19090";
        var wsPortText = GetArgument(args, "--ws-port");
        if (!IPAddress.TryParse(host, out var address) || !int.TryParse(portText, out var port) || port is < 1 or > 65535)
        {
            Console.Error.WriteLine("Usage: GunArmyServer [--host 127.0.0.1] [--port 19090]");
            return 2;
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };
        var dataDirectory = GetArgument(args, "--data") ?? Path.Combine(AppContext.BaseDirectory, "Data");
        using var server = new SelectServer(address, port, dataDirectory);
        if (wsPortText != null)
        {
            if (!int.TryParse(wsPortText, out var wsPort) || wsPort is < 1 or > 65535 || wsPort == port)
            {
                Console.Error.WriteLine("--ws-port must be a different TCP port between 1 and 65535.");
                return 2;
            }
            using var relay = new WebSocketRelay(wsPort, port);
            var relayTask = relay.RunAsync(cancellation.Token);
            if (relayTask.IsFaulted) await relayTask;
            server.Run(cancellation.Token);
            await relayTask;
            return 0;
        }
        server.Run(cancellation.Token);
        return 0;
    }

    private static async Task<int> RunSelfTest()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var testDataDirectory = Path.Combine(Path.GetTempPath(), $"GunArmyServerSelfTest-{Guid.NewGuid():N}");
        using var server = new SelectServer(IPAddress.Loopback, 0, testDataDirectory);
        var started = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var serverTask = Task.Run(() => server.Run(cancellation.Token, port => started.TrySetResult(port)));
        TcpClient? first = null;
        TcpClient? second = null;
        try
        {
            var port = await started.Task.WaitAsync(cancellation.Token);
            first = await JoinTestClient(port, "self-test-player-01");
            second = await JoinTestClient(port, "self-test-player-02");
            var firstJoin = await ReadUntil(first.GetStream(), "joined", cancellation.Token);
            var secondJoin = await ReadUntil(second.GetStream(), "joined", cancellation.Token);
            if (firstJoin.BaseIndex != -1 || secondJoin.BaseIndex != -1 ||
                firstJoin.RoomId.Length != 0 || secondJoin.RoomId.Length != 0)
                throw new InvalidOperationException("Personal battle join must not allocate rooms or bases.");

            await SendTestPacket(first, new ClientPacket
            {
                Type = "profile_update", Wave = 18, TotalDps = 765.5f, DisplayTurretCount = 1
            });
            await Task.Delay(80, cancellation.Token);
            await SendTestPacket(second, new ClientPacket { Type = "leaderboard_get" });
            var leaderboard = await ReadUntil(second.GetStream(), "leaderboard", cancellation.Token,
                packet => packet.Leaderboard.Any(entry => entry.PlayerId == firstJoin.PlayerId));
            var rank = leaderboard.Leaderboard.First(entry => entry.PlayerId == firstJoin.PlayerId);
            if (rank.Wave != 18 || Math.Abs(rank.TotalDps - 765.5f) > 0.01f || !rank.Online)
                throw new InvalidOperationException("Leaderboard profile assertion failed.");

            await SendTestPacket(first, new ClientPacket
                { Type = "friend_request", TargetPlayerId = secondJoin.PlayerId });
            await ReadUntil(second.GetStream(), "friend_request_received", cancellation.Token);
            await SendTestPacket(second, new ClientPacket
                { Type = "friend_respond", TargetPlayerId = firstJoin.PlayerId, Accepted = true });
            await ReadUntil(first.GetStream(), "social_state", cancellation.Token,
                packet => packet.Friends.Any(friend => friend.PlayerId == secondJoin.PlayerId));
            Console.WriteLine("SELF_TEST_OK personal_battle=ok leaderboard=ok friends=ok no_spectator");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"SELF_TEST_FAILED {exception.Message}");
            return 1;
        }
        finally
        {
            first?.Dispose();
            second?.Dispose();
            cancellation.Cancel();
            try { await serverTask; } catch (OperationCanceledException) { }
            if (Directory.Exists(testDataDirectory)) Directory.Delete(testDataDirectory, true);
        }
    }

    private static async Task<int> RunLegacySelfTest()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var testDataDirectory = Path.Combine(Path.GetTempPath(), $"GunArmyServerSelfTest-{Guid.NewGuid():N}");
        using var server = new SelectServer(IPAddress.Loopback, 0, testDataDirectory);
        var started = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var serverTask = Task.Run(() => server.Run(cancellation.Token, port => started.TrySetResult(port)));
        try
        {
            var port = await started.Task.WaitAsync(cancellation.Token);
            var clients = new List<TcpClient>();
            var joins = new List<ServerPacket>();
            try
            {
                for (var index = 0; index < 9; index++)
                {
                    var client = await JoinTestClient(port, $"self-test-{index + 1:00}");
                    clients.Add(client);
                    joins.Add(await ReadUntil(client.GetStream(), "joined", cancellation.Token));
                }

                var firstRoom = joins[0].RoomId;
                var firstRoomBases = joins.Take(8).Select(join => join.BaseIndex).OrderBy(index => index).ToArray();
                if (joins.Take(8).Any(join => join.RoomId != firstRoom) ||
                    !firstRoomBases.SequenceEqual(Enumerable.Range(0, 8)) ||
                    joins[8].RoomId == firstRoom || joins[8].BaseIndex != 0)
                {
                    throw new InvalidOperationException("Eight-base room assignment assertion failed.");
                }

                await Task.Delay(70, cancellation.Token);
                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "profile_update",
                    Wave = 12,
                    TotalDps = 345.5f,
                    Character = 1,
                    DisplayTurretCount = 9
                });
                await ReadUntil(clients[1].GetStream(), "room_snapshot", cancellation.Token,
                    packet => packet.Players.Any(player => player.PlayerId == joins[0].PlayerId &&
                        player.Wave == 12 && Math.Abs(player.TotalDps - 345.5f) < 0.01f &&
                        player.Character == 1 && player.DisplayTurretCount == 9));

                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "player_move",
                    X = 0.35f,
                    Y = -13.55f,
                    Facing = 1
                });
                await ReadUntil(clients[1].GetStream(), "player_state", cancellation.Token,
                    packet => packet.PlayerState?.PlayerId == joins[0].PlayerId &&
                        Math.Abs(packet.PlayerState.X - 0.35f) < 0.01f &&
                        Math.Abs(packet.PlayerState.Y + 13.55f) < 0.01f && packet.PlayerState.Facing == 1);
                await SendTestPacket(clients[0], new ClientPacket { Type = "player_return_home" });
                await ReadUntil(clients[1].GetStream(), "player_state", cancellation.Token,
                    packet => packet.PlayerState?.PlayerId == joins[0].PlayerId &&
                        Math.Abs(packet.PlayerState.X) < 0.01f &&
                        Math.Abs(packet.PlayerState.Y + 13.8f) < 0.01f);

                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "friend_request",
                    TargetPlayerId = joins[1].PlayerId
                });
                await ReadUntil(clients[1].GetStream(), "friend_request_received", cancellation.Token);
                await SendTestPacket(clients[1], new ClientPacket
                {
                    Type = "friend_respond",
                    TargetPlayerId = joins[0].PlayerId,
                    Accepted = true
                });
                await ReadUntil(clients[0].GetStream(), "social_state", cancellation.Token,
                    packet => packet.Friends.Any(friend => friend.PlayerId == joins[1].PlayerId));

                await SendTestPacket(clients[0], new ClientPacket { Type = "room_chat", Text = "room hello" });
                await ReadUntil(clients[2].GetStream(), "chat", cancellation.Token,
                    packet => packet.Chat?.Channel == "room" && packet.Chat.Text == "room hello");
                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "friend_request",
                    TargetPlayerId = joins[8].PlayerId
                });
                await ReadUntil(clients[8].GetStream(), "friend_request_received", cancellation.Token);
                await SendTestPacket(clients[8], new ClientPacket
                {
                    Type = "friend_respond",
                    TargetPlayerId = joins[0].PlayerId,
                    Accepted = true
                });
                await ReadUntil(clients[0].GetStream(), "social_state", cancellation.Token,
                    packet => packet.Friends.Any(friend => friend.PlayerId == joins[8].PlayerId));

                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "room_invite",
                    TargetPlayerId = joins[8].PlayerId
                });
                await ReadUntil(clients[0].GetStream(), "error", cancellation.Token,
                    packet => packet.Message == "room_invite_room_full");

                await SendTestPacket(clients[8], new ClientPacket
                {
                    Type = "room_invite",
                    TargetPlayerId = joins[0].PlayerId
                });
                await ReadUntil(clients[0].GetStream(), "room_invite_received", cancellation.Token,
                    packet => packet.RoomInvite?.InviterPlayerId == joins[8].PlayerId);
                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "room_invite_respond",
                    TargetPlayerId = joins[8].PlayerId,
                    Accepted = true
                });
                var invitedJoin = await ReadUntil(clients[0].GetStream(), "room_joined", cancellation.Token);
                if (invitedJoin.RoomId != joins[8].RoomId || invitedJoin.BaseIndex != 1)
                {
                    throw new InvalidOperationException("Invited room assignment assertion failed.");
                }
                await ReadUntil(clients[8].GetStream(), "room_snapshot", cancellation.Token,
                    packet => packet.Players.Any(player => player.PlayerId == joins[0].PlayerId &&
                        player.BaseIndex == 1 && player.Wave == 12 &&
                        Math.Abs(player.TotalDps - 345.5f) < 0.01f && player.DisplayTurretCount == 9));

                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "room_invite",
                    TargetPlayerId = joins[1].PlayerId
                });
                await ReadUntil(clients[1].GetStream(), "room_invite_received", cancellation.Token,
                    packet => packet.RoomInvite?.InviterPlayerId == joins[0].PlayerId);
                await SendTestPacket(clients[0], new ClientPacket
                {
                    Type = "friend_remove",
                    TargetPlayerId = joins[1].PlayerId
                });
                await ReadUntil(clients[0].GetStream(), "social_state", cancellation.Token,
                    packet => packet.Friends.All(friend => friend.PlayerId != joins[1].PlayerId));
                await ReadUntil(clients[1].GetStream(), "social_state", cancellation.Token,
                    packet => packet.Friends.All(friend => friend.PlayerId != joins[0].PlayerId));
                await SendTestPacket(clients[1], new ClientPacket
                {
                    Type = "room_invite_respond",
                    TargetPlayerId = joins[0].PlayerId,
                    Accepted = true
                });
                await ReadUntil(clients[1].GetStream(), "error", cancellation.Token,
                    packet => packet.Message == "room_invite_not_found");
                Console.WriteLine($"SELF_TEST_OK room={firstRoom} bases={string.Join(',', firstRoomBases)} next={joins[8].RoomId}:0 profiles=ok movement=ok friends=ok friend_remove=ok room_chat=ok invites=ok personal_progress=ok");
                return 0;
            }
            finally
            {
                foreach (var client in clients)
                {
                    client.Dispose();
                }
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"SELF_TEST_FAILED {exception.Message}");
            return 1;
        }
        finally
        {
            cancellation.Cancel();
            try { await serverTask; } catch (OperationCanceledException) { }
            if (Directory.Exists(testDataDirectory)) Directory.Delete(testDataDirectory, true);
        }
    }

    private static async Task<TcpClient> JoinTestClient(int port, string playerId)
    {
        var client = new TcpClient { NoDelay = true };
        await client.ConnectAsync(IPAddress.Loopback, port);
        var packet = GunArmyProtocol.Encode(new ClientPacket
        {
            Type = "join",
            PlayerId = playerId,
            DisplayName = playerId
        });
        await client.GetStream().WriteAsync(packet);
        return client;
    }

    private static async Task SendTestPacket(TcpClient client, ClientPacket packet)
    {
        await client.GetStream().WriteAsync(GunArmyProtocol.Encode(packet));
    }

    private static async Task<ServerPacket> ReadUntil(
        NetworkStream stream,
        string type,
        CancellationToken cancellationToken,
        Func<ServerPacket, bool>? predicate = null)
    {
        while (true)
        {
            var header = new byte[GunArmyProtocol.HeaderSize];
            await stream.ReadExactlyAsync(header, cancellationToken);
            var length = BinaryPrimitives.ReadInt32BigEndian(header);
            if (length < 1 || length > GunArmyProtocol.MaxPayloadSize)
            {
                throw new InvalidDataException($"Invalid response length: {length}.");
            }
            var payload = new byte[length];
            await stream.ReadExactlyAsync(payload, cancellationToken);
            var packet = JsonSerializer.Deserialize<ServerPacket>(payload, GunArmyProtocol.JsonOptions)
                ?? throw new InvalidDataException("Empty response.");
            if (packet.Type == type && (predicate == null || predicate(packet)))
            {
                return packet;
            }
        }
    }

    private static string? GetArgument(string[] args, string name)
    {
        for (var index = 0; index + 1 < args.Length; index++)
        {
            if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[index + 1];
            }
        }
        return null;
    }
}

