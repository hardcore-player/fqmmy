using System;
using System.Text;
using UnityEngine;

namespace GunArmy
{
    [Serializable]
    public sealed class GunArmyNetworkPlayer
    {
        public string playerId;
        public string displayName;
        public int baseIndex;
        public int wave;
        public float totalDps;
        public int character;
        public int displayTurretCount;
        public float x;
        public float y;
        public int facing;
    }

    [Serializable]
    public sealed class GunArmySocialPlayer
    {
        public string playerId;
        public string displayName;
        public bool online;
    }

    [Serializable]
    public sealed class GunArmyBattleRankEntry
    {
        public string playerId;
        public string displayName;
        public bool online;
        public int wave = 1;
        public float totalDps;
        public int turretCount;
        public long updatedAtUnixMilliseconds;
    }

    [Serializable]
    public sealed class GunArmyChatMessage
    {
        public long messageId;
        public string channel;
        public string senderPlayerId;
        public string senderDisplayName;
        public string targetPlayerId;
        public string text;
        public long sentAtUnixMilliseconds;
    }

    [Serializable]
    public sealed class GunArmyRoomInvite
    {
        public string inviterPlayerId;
        public string inviterDisplayName;
        public string roomId;
        public long expiresAtUnixMilliseconds;
    }

    [Serializable]
    public sealed class GunArmyClientPacket
    {
        public string type;
        public string playerId;
        public string displayName;
        public string targetPlayerId;
        public string text;
        public bool accepted;
        public int wave = 1;
        public float totalDps;
        public int character;
        public int displayTurretCount;
        public float x;
        public float y;
        public int facing;
    }

    [Serializable]
    public sealed class GunArmyServerPacket
    {
        public string type;
        public string message;
        public string playerId;
        public string roomId;
        public int baseIndex = -1;
        public GunArmyNetworkPlayer[] players;
        public GunArmySocialPlayer[] friends;
        public GunArmySocialPlayer[] friendRequests;
        public GunArmyChatMessage chat;
        public GunArmyNetworkPlayer playerState;
        public GunArmyRoomInvite roomInvite;
        public GunArmyBattleRankEntry[] leaderboard;
    }

    public static class GunArmyNetworkProtocol
    {
        public const int HeaderSize = 4;
        public const int MaxPayloadSize = 64 * 1024;

        public static byte[] Encode(GunArmyClientPacket packet)
        {
            var payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(packet));
            if (payload.Length < 1 || payload.Length > MaxPayloadSize)
            {
                throw new InvalidOperationException("Invalid GunArmy network packet length.");
            }

            var frame = new byte[HeaderSize + payload.Length];
            frame[0] = (byte)(payload.Length >> 24);
            frame[1] = (byte)(payload.Length >> 16);
            frame[2] = (byte)(payload.Length >> 8);
            frame[3] = (byte)payload.Length;
            Buffer.BlockCopy(payload, 0, frame, HeaderSize, payload.Length);
            return frame;
        }

        public static int DecodeLength(byte[] header)
        {
            if (header == null || header.Length != HeaderSize)
            {
                throw new ArgumentException("Network header must contain four bytes.", nameof(header));
            }

            var length = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
            if (length < 1 || length > MaxPayloadSize)
            {
                throw new InvalidOperationException("Invalid GunArmy network payload length.");
            }
            return length;
        }

        public static GunArmyServerPacket DecodeServerPacket(byte[] payload)
        {
            return JsonUtility.FromJson<GunArmyServerPacket>(Encoding.UTF8.GetString(payload));
        }
    }
}
