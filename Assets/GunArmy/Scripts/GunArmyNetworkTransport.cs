using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace GunArmy
{
    public interface IGunArmyClientTransport : IDisposable
    {
        Task Completion { get; }
        Task ConnectAsync(string host, int port, CancellationToken cancellationToken);
        Task SendAsync(byte[] frame, CancellationToken cancellationToken);
        event Action<byte[]> PacketReceived;
    }

    public sealed class GunArmyTcpClientTransport : IGunArmyClientTransport
    {
        private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        private readonly TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>();
        private TcpClient client;
        private NetworkStream stream;
        private int disposed;

        public event Action<byte[]> PacketReceived;
        public Task Completion => completion.Task;

        public async Task ConnectAsync(string host, int port, CancellationToken cancellationToken)
        {
            client = new TcpClient { NoDelay = true };
            var connectTask = client.ConnectAsync(host, port);
            var cancelTask = Task.Delay(Timeout.Infinite, cancellationToken);
            if (await Task.WhenAny(connectTask, cancelTask) != connectTask)
            {
                throw new OperationCanceledException(cancellationToken);
            }
            await connectTask;
            stream = client.GetStream();
            _ = ReceiveLoopAsync(cancellationToken);
        }

        public async Task SendAsync(byte[] frame, CancellationToken cancellationToken)
        {
            if (stream == null)
            {
                throw new InvalidOperationException("Transport is not connected.");
            }

            await sendLock.WaitAsync(cancellationToken);
            try
            {
                await stream.WriteAsync(frame, 0, frame.Length, cancellationToken);
            }
            finally
            {
                sendLock.Release();
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                var header = new byte[GunArmyNetworkProtocol.HeaderSize];
                while (!cancellationToken.IsCancellationRequested)
                {
                    await ReadExactlyAsync(header, cancellationToken);
                    var payload = new byte[GunArmyNetworkProtocol.DecodeLength(header)];
                    await ReadExactlyAsync(payload, cancellationToken);
                    PacketReceived?.Invoke(payload);
                }
                completion.TrySetCanceled();
            }
            catch (OperationCanceledException)
            {
                completion.TrySetCanceled();
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        }

        private async Task ReadExactlyAsync(byte[] buffer, CancellationToken cancellationToken)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var count = await stream.ReadAsync(buffer, offset, buffer.Length - offset, cancellationToken);
                if (count == 0)
                {
                    throw new InvalidOperationException("Server closed the connection.");
                }
                offset += count;
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
            {
                return;
            }
            stream?.Dispose();
            client?.Close();
            sendLock.Dispose();
        }
    }
}
