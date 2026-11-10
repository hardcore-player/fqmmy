using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;

namespace GunArmy.Server;

// Loopback-only WebSocket endpoint for a TLS-terminating WSS reverse proxy.
internal sealed class WebSocketRelay : IDisposable
{
    private const string WebSocketGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
    private readonly TcpListener listener;
    private readonly int tcpPort;

    public WebSocketRelay(int webSocketPort, int tcpPort)
    {
        this.tcpPort = tcpPort;
        listener = new TcpListener(IPAddress.Loopback, webSocketPort);
    }

    public async Task RunAsync(CancellationToken token)
    {
        listener.Start();
        Console.WriteLine($"GunArmy WebSocket relay listening on 127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/gunarmy/ (TLS proxy required)");
        while (!token.IsCancellationRequested)
        {
            TcpClient incoming;
            try { incoming = await listener.AcceptTcpClientAsync(token); }
            catch (OperationCanceledException) { break; }
            _ = HandleClientAsync(incoming, token);
        }
    }

    private async Task HandleClientAsync(TcpClient incoming, CancellationToken token)
    {
        using (incoming)
        {
            try
            {
                var webStream = incoming.GetStream();
                await HandshakeAsync(webStream, token);
                using var webSocket = WebSocket.CreateFromStream(webStream, true, null, TimeSpan.FromSeconds(30));
                using var core = new TcpClient();
                await core.ConnectAsync(IPAddress.Loopback, tcpPort, token);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
                var input = ForwardWebSocketToTcp(webSocket, core.GetStream(), linked.Token);
                var output = ForwardTcpToWebSocket(core.GetStream(), webSocket, linked.Token);
                await Task.WhenAny(input, output);
                linked.Cancel();
                core.Close();
                incoming.Close();
                try { await Task.WhenAll(input, output); } catch (OperationCanceledException) { }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception exception) when (exception is IOException or SocketException or WebSocketException or InvalidDataException)
            {
                Console.WriteLine($"WebSocket relay client closed: {exception.Message}");
            }
        }
    }

    private static async Task HandshakeAsync(NetworkStream stream, CancellationToken token)
    {
        var header = new List<byte>(1024);
        var one = new byte[1];
        while (header.Count < 8192)
        {
            if (await stream.ReadAsync(one, token) == 0) throw new IOException("WebSocket handshake closed.");
            header.Add(one[0]);
            var count = header.Count;
            if (count >= 4 && header[count - 4] == 13 && header[count - 3] == 10 &&
                header[count - 2] == 13 && header[count - 1] == 10) break;
        }
        if (header.Count >= 8192) throw new InvalidDataException("WebSocket header too large.");
        var request = Encoding.ASCII.GetString(header.ToArray());
        if (!request.StartsWith("GET /gunarmy/ HTTP/1.1\r\n", StringComparison.Ordinal))
            throw new InvalidDataException("Invalid WebSocket path.");
        var keyLine = request.Split("\r\n").FirstOrDefault(line =>
            line.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase));
        var key = keyLine?.Split(':', 2)[1].Trim();
        if (key == null || !request.Contains("Upgrade: websocket", StringComparison.OrdinalIgnoreCase) ||
            !Convert.TryFromBase64String(key, new byte[16], out var decoded) || decoded != 16)
            throw new InvalidDataException("Invalid WebSocket upgrade request.");
        var accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + WebSocketGuid)));
        var response = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\n" +
            "Upgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n");
        await stream.WriteAsync(response, token);
    }

    private static async Task ForwardWebSocketToTcp(WebSocket socket, NetworkStream tcp, CancellationToken token)
    {
        var buffer = new byte[8192];
        using var packet = new MemoryStream();
        while (!token.IsCancellationRequested)
        {
            var received = await socket.ReceiveAsync(buffer, token);
            if (received.MessageType == WebSocketMessageType.Close) return;
            if (received.MessageType != WebSocketMessageType.Text) throw new InvalidDataException("Expected JSON text frame.");
            packet.Write(buffer, 0, received.Count);
            if (packet.Length > GunArmyProtocol.MaxPayloadSize) throw new InvalidDataException("Packet too large.");
            if (!received.EndOfMessage) continue;
            var payload = packet.ToArray();
            var header = new byte[GunArmyProtocol.HeaderSize];
            BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);
            await tcp.WriteAsync(header, token);
            await tcp.WriteAsync(payload, token);
            packet.SetLength(0);
        }
    }

    private static async Task ForwardTcpToWebSocket(NetworkStream tcp, WebSocket socket, CancellationToken token)
    {
        var header = new byte[GunArmyProtocol.HeaderSize];
        while (!token.IsCancellationRequested)
        {
            await tcp.ReadExactlyAsync(header, token);
            var length = BinaryPrimitives.ReadInt32BigEndian(header);
            if (length < 1 || length > GunArmyProtocol.MaxPayloadSize) throw new InvalidDataException("Invalid packet size.");
            var payload = new byte[length];
            await tcp.ReadExactlyAsync(payload, token);
            await socket.SendAsync(payload, WebSocketMessageType.Text, true, token);
        }
    }

    public void Dispose() => listener.Stop();
}
