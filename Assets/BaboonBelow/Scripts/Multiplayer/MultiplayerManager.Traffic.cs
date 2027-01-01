using System;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

namespace BB
{
    /// <summary>Sends and receives the messages.</summary>
    public static partial class MultiplayerManager
    {
        // ---------- every frame
        public static void Poll()
        {
            Pulse();
            FriendsManager.Tick();
            OnlineLobby.Tick();
            if (!Live)
                return;
            for (int direction = 0; direction < 2; direction++)
            {
                if (!drivers[direction].IsCreated)
                    continue;
                drivers[direction].ScheduleUpdate().Complete();
                if (role != Role.Host)
                    continue;
                NetworkConnection networkConnection;
                while ((networkConnection = drivers[direction].Accept()) != default)
                    conns.Add(new Connection { link = networkConnection, driverIndex = direction });
            }

            for (int i = conns.Count - 1; i >= 0; i--)
            {
                if (i >= conns.Count)
                    continue;
                var connection = conns[i];
                NetworkEvent.Type t;
                while (drivers[connection.driverIndex].IsCreated && conns.Contains(connection)
                    && (t = drivers[connection.driverIndex].PopEventForConnection(connection.link, out var reader))
                    != NetworkEvent.Type.Empty)
                {
                    if (t == NetworkEvent.Type.Connect)
                    {
                        status = "Connected";
                        var settings = SaveSystem.Data;
                        var message = Player.WriteLook(Begin(GameEvent.Hello).Text(GameConstants.Version), settings.name, settings.fur,
                            settings.hat, settings.level, settings.uid, settings.worn).Text(joinCode);
                        Moderators.Hello(message);
                        AppendMessage(connection.reliable, message, 0);
                        Free(message);
                    }
                    else if (t == NetworkEvent.Type.Data)
                    {
                        int count = reader.Length;
                        bytesIn += count;
                        packsIn++;
                        if (scratch.Length < count)
                            scratch = new byte[count];
                        var bytes = new NativeArray<byte>(count, Allocator.Temp);
                        reader.ReadBytes(bytes);
                        NativeArray<byte>.Copy(bytes, scratch, count);
                        bytes.Dispose();
                        if (role == Role.Host && Flood(connection, count))
                            break;
                        var copy = pool.Count > 0 ? pool.Pop() : new MessageBuffer();
                        copy.length = copy.readPosition = 0;
                        copy.RawBytes(scratch, 0, count);
                        Parse(connection, copy);
                        Free(copy);
                    }
                    else if (t == NetworkEvent.Type.Disconnect)
                    {
                        Lost(connection);
                        break;
                    }
                }

                if (!Live)
                    return;
            }

            // somebody who was sent home and does not leave by himself gets disconnected
            for (int i = conns.Count - 1; i >= 0; i--)
            {
                if (conns[i].outAt > 0 && Time.unscaledTime > conns[i].outAt)
                {
                    var connection = conns[i];
                    drivers[connection.driverIndex].Disconnect(connection.link);
                    Lost(connection);
                }
            }

            if (joining && Time.unscaledTime - joinAt > 9)
            {
                Stop();
                status = "No answer";
                if (!OnlineLobby.Gone(false, 0))
                    GameManager.LeftGame(status);
            }
        }

        /// <summary>Nobody needs to send this much. Whoever does wants to break something and has to leave.</summary>
        static bool Flood(Connection connection, int length)
        {
            if (Time.unscaledTime - connection.loadAt > 2)
            {
                connection.loadAt = Time.unscaledTime;
                connection.load = 0;
            }

            connection.load += length;
            if (connection.load < 600000)
                return false;
            drivers[connection.driverIndex].Disconnect(connection.link);
            Lost(connection);
            return true;
        }

        /// <summary>What a guest may say. Everything else is up to the host, so nobody can end or break somebody else's game.</summary>
        static bool Guest(GameEvent gameEvent) =>
            gameEvent is GameEvent.Pose or GameEvent.Info or GameEvent.Hit or GameEvent.Shot or GameEvent.Turn or GameEvent.ShotEnd or GameEvent.RoomEnter or GameEvent.Hold or GameEvent.Drop or GameEvent.Down or GameEvent.Up or GameEvent.Cry or GameEvent.Break or GameEvent.Door or GameEvent.Effect or GameEvent.Orbs or GameEvent.Act or GameEvent.Status or GameEvent.Mail or GameEvent.Own or GameEvent.Staff;
        static void Parse(Connection connection, MessageBuffer messageBuffer)
        {
            while (messageBuffer.length - messageBuffer.readPosition >= 4)
            {
                int len = messageBuffer.Short() & 0xFFFF;
                if (len < 2 || messageBuffer.readPosition + len > messageBuffer.length)
                    break;
                int at = messageBuffer.readPosition;
                messageBuffer.readPosition += len;
                int from = messageBuffer.data[at + 1];
                bool relay = (messageBuffer.data[at] & Pass) != 0;
                var message = pool.Count > 0 ? pool.Pop() : new MessageBuffer();
                message.length = message.readPosition = 0;
                message.RawBytes(messageBuffer.data, at, len);
                message.data[0] &= 127;
                if (role == Role.Host)
                {
                    var gameEvent = (GameEvent)message.data[0];
                    if (gameEvent == GameEvent.Hello)
                    {
                        if (connection.playerId < 0 && connection.outAt <= 0)
                            Welcome(connection, message);
                        Free(message);
                        continue;
                    }

                    if (connection.playerId < 0)
                    {
                        Free(message);
                        continue;
                    }

                    from = connection.playerId;
                    message.data[1] = (byte)from;
                    if (!Guest(gameEvent) || (gameEvent == GameEvent.Info || gameEvent == GameEvent.Down)
                        && (message.length < 3 || message.data[2] != from))
                    {
                        if (GameManager.testing)
                            TestSettings.Log("NOT ALLOWED " + gameEvent + " from " + from);
                        Free(message);
                        continue;
                    }

                    if (gameEvent is GameEvent.Own or GameEvent.Staff)
                    {
                        int targetId = message.length > 2 ? message.data[2] : 0;
                        relay = targetId == 255;
                        if (!relay && targetId != myId)
                        {
                            foreach (var otherConnection in conns)
                            {
                                if (otherConnection != connection && otherConnection.playerId == targetId)
                                    AppendMessage(otherConnection.reliable, message, 0);
                            }

                            Free(message);
                            continue;
                        }
                    }

                    bool sure = gameEvent != GameEvent.Pose;
                    if (relay)
                    {
                        foreach (var otherConnection in conns)
                        {
                            if (otherConnection != connection && otherConnection.playerId >= 0)
                            {
                                if (sure)
                                    AppendMessage(otherConnection.reliable, message, 0);
                                else
                                    Fresh(otherConnection.unreliable, message, 0);
                            }
                        }
                    }
                }

                try
                {
                    Exec(message, from);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }

                Free(message);
                if (!Live || !conns.Contains(connection))
                    return;
            }
        }

        static void Welcome(Connection connection, MessageBuffer message)
        {
            message.readPosition = 2;
            string ver = message.Text();
            int at = message.readPosition;
            message.Text();
            message.Byte();
            message.Byte();
            message.Byte();
            string uid = message.Text();
            message.readPosition = at;
            foreach (var otherConnection in conns.ToArray())
            {
                var player = otherConnection != connection && otherConnection.playerId >= 0 ? Player.Get(otherConnection.playerId) : null;
                if (player != null && uid != "" && player.uid == uid && Time.unscaledTime - player.lastSeen > 2.5f)
                {
                    drivers[otherConnection.driverIndex].Disconnect(otherConnection.link);
                    Lost(otherConnection);
                }
            }

            int id = -1;
            for (int i = 1; i < GameConstants.MaxPlayers && id < 0; i++)
            {
                if (Player.Get(i) == null)
                    id = i;
            }

            string problem = ver != GameConstants.Version ? "Your friend has a different version of the game" : id < 0 ? "That game is full"
                : FriendsManager.MayJoin(message, connection.driverIndex == 1);
            if (problem != null)
            {
                var messageBuffer = Begin(GameEvent.Kick).Text(problem);
                AppendMessage(connection.reliable, messageBuffer, 0);
                Free(messageBuffer);
                connection.outAt = Time.unscaledTime + 2;
                return;
            }

            connection.playerId = id;
            var p = Player.Add(id, false);
            p.ReadLook(message);
            FriendsManager.RememberPlayer(p);
            var w = Begin(GameEvent.Welcome).Byte(id).Float(Clock).Byte(Player.All.Count);
            foreach (var otherPlayer in Player.All)
                otherPlayer.WriteLook(w.Byte(otherPlayer.id));
            w.Text(OnlineLobby.code).Byte((int)OnlineLobby.mode);
            GameManager.WriteState(w);
            AppendMessage(connection.reliable, w, 0);
            Free(w);
            foreach (var otherConnection in conns)
            {
                if (otherConnection != connection && otherConnection.playerId >= 0)
                {
                    var otherMessage = p.WriteLook(Begin(GameEvent.Info).Byte(id));
                    AppendMessage(otherConnection.reliable, otherMessage, 0);
                    Free(otherMessage);
                }
            }

            GameMenus.Toast(p.name + " joined!", "", 4, Color.white);
            SoundPlayer.PlayUi("ooh");
        }

        /// <summary>The host sends a player home.</summary>
        public static void Kick(int id, string why)
        {
            if (role != Role.Host || Moderators.Shield(Player.Get(id)))
                return;
            foreach (var connection in conns)
            {
                if (connection.playerId == id)
                {
                    var messageBuffer = Begin(GameEvent.Kick).Text(why);
                    AppendMessage(connection.reliable, messageBuffer, 0);
                    Free(messageBuffer);
                    connection.outAt = Time.unscaledTime + 1;
                }
            }
        }

        static void Lost(Connection connection)
        {
            conns.Remove(connection);
            if (role == Role.Host)
            {
                if (connection.playerId >= 0)
                {
                    SendToAll(Begin(GameEvent.Bye).Byte(connection.playerId));
                }
            }
            else
            {
                bool was = !joining;
                int id = myId;
                Stop(false);
                status = was ? "The host left the game" : "Could not join";
                if (!OnlineLobby.Gone(was, id))
                    GameManager.LeftGame(status);
            }
        }

        public static void SyncClock(float host)
        {
            float o = host - Time.time;
            if (!offOk || Mathf.Abs(o - offset) > .5f)
            {
                offset = o;
                offOk = true;
            }
            else
            {
                offset = Mathf.Lerp(offset, o, .08f);
            }
        }

        public static void Flush()
        {
            if (!Live)
                return;
            foreach (var connection in conns)
            {
                if (!drivers[connection.driverIndex].IsCreated
                    || drivers[connection.driverIndex].GetConnectionState(connection.link) != NetworkConnection.State.Connected)
                {
                    connection.unreliable.length = 0;
                    continue;
                }

                bool now = connection.driverIndex == 0 || Beat || Time.unscaledTime >= connection.relAt;
                if (now && connection.reliable.length > 0 && connection.reliable.length <= 60 * 1024
                    && Send_(pipe[connection.driverIndex], connection, connection.reliable, 0, connection.reliable.length))
                {
                    connection.reliable.length = 0;
                    connection.relAt = Time.unscaledTime + .045f;
                }

                if (connection.unreliable.length > 0 && (connection.driverIndex == 0 || Beat))
                {
                    Parcels(connection);
                    connection.unreliable.length = 0;
                }
            }

            for (int direction = 0; direction < 2; direction++)
            {
                if (drivers[direction].IsCreated)
                    drivers[direction].ScheduleFlushSend().Complete();
            }
        }

        /// <summary>Quick messages travel in small parcels. Big ones do not fit through the internet in one piece.</summary>
        static void Parcels(Connection connection)
        {
            var message = connection.unreliable;
            int a = 0;
            while (a + 1 < message.length)
            {
                int z = a;
                while (z + 1 < message.length)
                {
                    int l = 2 + (message.data[z] | message.data[z + 1] << 8);
                    if (z > a && z + l - a > 1100)
                        break;
                    z += l;
                }

                if (z > message.length)
                    break;
                if (z - a < 1300)
                    Send_(NetworkPipeline.Null, connection, message, a, z - a);
                a = z;
            }
        }

        static bool Send_(NetworkPipeline networkPipeline, Connection connection, MessageBuffer message, int from, int k)
        {
            if (drivers[connection.driverIndex].BeginSend(networkPipeline, connection.link, out var writer, k) != 0)
                return false;
            var bytes = new NativeArray<byte>(k, Allocator.Temp);
            NativeArray<byte>.Copy(message.data, from, bytes, 0, k);
            writer.WriteBytes(bytes);
            bytes.Dispose();
            int endSend = drivers[connection.driverIndex].EndSend(writer);
            if (endSend > 0)
            {
                bytesOut += endSend;
                packsOut++;
            }

            return endSend > 0;
        }
    }
}
