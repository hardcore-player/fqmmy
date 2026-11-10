using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace GunArmy
{
    [Serializable]
    internal sealed class GunArmyWebSocketConfig
    {
        public string webSocketUrl;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // The JS adapter uses tt.connectSocket. Each WebSocket message is one JSON protocol packet.
    internal sealed class GunArmyWebSocketClientTransport : IGunArmyClientTransport
    {
        private readonly string receiverName;
        private readonly TaskCompletionSource<bool> connected = new TaskCompletionSource<bool>();
        private readonly TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>();
        private bool disposed;

        [DllImport("__Internal")] private static extern void GunArmyWsConnect(string url, string receiver);
        [DllImport("__Internal")] private static extern void GunArmyWsSend(string json);
        [DllImport("__Internal")] private static extern void GunArmyWsClose();

        public GunArmyWebSocketClientTransport(string receiverName) => this.receiverName = receiverName;
        public event Action<byte[]> PacketReceived;
        public Task Completion => completion.Task;

        public async Task ConnectAsync(string url, int unusedPort, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            GunArmyWsConnect(url, receiverName);
            using (cancellationToken.Register(() => connected.TrySetCanceled()))
            {
                await connected.Task;
            }
        }

        public Task SendAsync(byte[] frame, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!connected.Task.IsCompletedSuccessfully) throw new InvalidOperationException("WebSocket is not connected.");
            GunArmyWsSend(Encoding.UTF8.GetString(frame, GunArmyNetworkProtocol.HeaderSize,
                frame.Length - GunArmyNetworkProtocol.HeaderSize));
            return Task.CompletedTask;
        }

        public void NotifyOpen() => connected.TrySetResult(true);
        public void NotifyMessage(string json) => PacketReceived?.Invoke(Encoding.UTF8.GetBytes(json));
        public void NotifyError(string message)
        {
            var exception = new InvalidOperationException("WebSocket error: " + message);
            connected.TrySetException(exception);
            completion.TrySetException(exception);
        }
        public void NotifyClose(string reason)
        {
            connected.TrySetException(new InvalidOperationException("WebSocket closed before connecting: " + reason));
            completion.TrySetResult(true);
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            GunArmyWsClose();
        }
    }
#endif
}
