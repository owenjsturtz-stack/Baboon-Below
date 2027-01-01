using System.Collections.Generic;
using Unity.Networking.Transport;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Multiplayer. One headset hosts and decides what enemies and rooms do; the others follow. A game has two doors: one for
    /// this Wi-Fi and one for the internet, where Unity's relay passes the messages on (Party finds the way there).
    /// Playing alone uses exactly the same path, just without sending anything.
    /// </summary>
    public static partial class MultiplayerManager
    {
        public enum Role
        {
            Solo,
            Host,
            Client
        }

        public static Role role = Role.Solo;
        public static int myId;
        public static bool IsHost => role != Role.Client;
        public static bool Online => role != Role.Solo;

        public const ushort Port = 47777;
        public const ushort FindPort = 47778;
        const byte Pass = 0x80;
        public static string status = "";
        public static bool joining;
        public static float ping;
        class Connection
        {
            public NetworkConnection link;
            public int driverIndex, load;
            public float outAt, loadAt, relAt;
            public int playerId = -1;
            public MessageBuffer reliable = new MessageBuffer();
            public MessageBuffer unreliable = new MessageBuffer();
        }

        static readonly NetworkDriver[] drivers = new NetworkDriver[2];
        static readonly NetworkPipeline[] pipe = new NetworkPipeline[2];
        static bool Live => drivers[0].IsCreated || drivers[1].IsCreated;

        static readonly List<Connection> conns = new List<Connection>();
        static readonly Stack<MessageBuffer> pool = new Stack<MessageBuffer>();
        static float offset;
        static bool offOk;
        static float joinAt;
        static byte[] scratch = new byte[8192];
        public static float Clock => role == Role.Client ? Time.time + offset : Time.time;

        public static int bytesOut, bytesIn, packsOut, packsIn, msgs;
        public static int Peers => conns.Count;

        /// <summary>Somebody in this game plays over the internet. Then the headsets talk 6 to 8 times a second instead of 20 and put everything into one parcel, because the envelope is bigger than what is inside.</summary>
        public static bool Wide
        {
            get
            {
                foreach (var connection in conns)
                {
                    if (connection.driverIndex == 1)
                        return true;
                }

                return false;
            }
        }

        /// <summary>True in the frames in which everybody tells where they are.</summary>
        public static bool Beat { get; private set; }

        public static int beats;
        static float beatAt;
        static void Pulse()
        {
            float now = Time.unscaledTime;
            float g = Wide ? 1f / (10 - Mathf.Clamp(Player.All.Count, 2, 4)) : 1 / 20f;
            Beat = now >= beatAt;
            if (!Beat)
                return;
            beats++;
            beatAt += g;
            if (beatAt < now)
                beatAt = now + g;
        }

        // ---------- sending
        public static MessageBuffer Begin(GameEvent gameEvent)
        {
            var message = pool.Count > 0 ? pool.Pop() : new MessageBuffer();
            message.length = message.readPosition = 0;
            message.Byte((int)gameEvent).Byte(myId);
            return message;
        }

        static void Free(MessageBuffer message)
        {
            if (pool.Count < 64)
                pool.Push(message);
        }

        /// <summary>Does it here and on every other headset.</summary>
        public static void SendToAll(MessageBuffer message)
        {
            Send(message, true);
            Exec(message, myId);
            Free(message);
        }

        /// <summary>Only the other headsets.</summary>
        public static void Others(MessageBuffer message, bool sure = true)
        {
            Send(message, sure);
            Free(message);
        }

        /// <summary>Only the headset that hosts.</summary>
        public static void ToHost(MessageBuffer message)
        {
            if (IsHost)
                Exec(message, myId);
            else if (conns.Count > 0)
                AppendMessage(conns[0].reliable, message, 0);
            Free(message);
        }

        public static void ToOne(int id, MessageBuffer message)
        {
            foreach (var connection in conns)
            {
                if (connection.playerId == id)
                    AppendMessage(connection.reliable, message, 0);
            }

            Free(message);
        }

        /// <summary>To one headset, wherever it is. Guests hand it to the host, who passes it on (only messages about the owner can do that).</summary>
        public static void SendTo(int id, MessageBuffer message)
        {
            if (id == myId)
            {
                Exec(message, myId);
                Free(message);
            }
            else if (role == Role.Host)
            {
                ToOne(id, message);
            }
            else
            {
                if (conns.Count > 0)
                    AppendMessage(conns[0].reliable, message, 0);
                Free(message);
            }
        }

        /// <summary>Which door a guest came through: 0 is the Wi-Fi, 1 the internet.</summary>
        public static int DoorOf(int id)
        {
            foreach (var connection in conns)
            {
                if (connection.playerId == id)
                    return connection.driverIndex;
            }

            return 0;
        }

        static void Send(MessageBuffer message, bool sure)
        {
            if (role == Role.Solo)
                return;
            if (role == Role.Client)
            {
                if (conns.Count > 0)
                {
                    if (sure)
                        AppendMessage(conns[0].reliable, message, Pass);
                    else
                        Fresh(conns[0].unreliable, message, Pass);
                }
            }
            else
            {
                foreach (var connection in conns)
                {
                    if (connection.playerId >= 0)
                    {
                        if (sure)
                            AppendMessage(connection.reliable, message, 0);
                        else
                            Fresh(connection.unreliable, message, 0);
                    }
                }
            }
        }

        static void AppendMessage(MessageBuffer messageBuffer, MessageBuffer message, byte flag)
        {
            if (messageBuffer.length + message.length > 60000)
                return;
            messageBuffer.Short(message.length);
            int at = messageBuffer.length;
            messageBuffer.RawBytes(message.data, 0, message.length);
            messageBuffer.data[at] |= flag;
            msgs++;
        }

        static string joinCode = "";
    }
}
