using System;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace BB
{
    /// <summary>Opening, joining and leaving a game.</summary>
    public static partial class MultiplayerManager
    {
        /// <summary>Where somebody is matters only once: if an older message of the same kind has not left yet, this one takes its place.</summary>
        static void Fresh(MessageBuffer messageBuffer, MessageBuffer message, byte flag)
        {
            for (int a = 0, l; a + 3 < messageBuffer.length; a += l)
            {
                l = 2 + (messageBuffer.data[a] | messageBuffer.data[a + 1] << 8);
                if (((messageBuffer.data[a + 2] ^ message.data[0]) & 127) != 0 || messageBuffer.data[a + 3] != message.data[1])
                    continue;
                Array.Copy(messageBuffer.data, a + l, messageBuffer.data, a, Math.Max(0, messageBuffer.length - a - l));
                messageBuffer.length = Math.Max(a, messageBuffer.length - l);
                break;
            }

            AppendMessage(messageBuffer, message, flag);
        }

        static void Exec(MessageBuffer message, int from)
        {
            message.readPosition = 0;
            var gameEvent = (GameEvent)(message.Byte() & 127);
            message.Byte();
            GameManager.OnGameEvent(gameEvent, from, message);
        }

        // ---------- starting and stopping
        static NetworkSettings Settings()
        {
            var networkSettings = new NetworkSettings();
            networkSettings.WithNetworkConfigParameters(connectTimeoutMS: 600, maxConnectAttempts: 10, disconnectTimeoutMS: 12000,
                heartbeatTimeoutMS: 500);
            networkSettings.WithFragmentationStageParameters(payloadCapacity: 64 * 1024);
            networkSettings.WithReliableStageParameters(windowSize: 64);
            return networkSettings;
        }

        static NetworkDriver Door(NetworkSettings networkSettings, int direction)
        {
            var driver = NetworkDriver.Create(networkSettings);
            pipe[direction] = driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            return driver;
        }

        /// <summary>Starts a game. Players on this Wi-Fi can come straight in if the first door opens (the answer says so).</summary>
        public static bool Host(bool lan = true)
        {
            Stop(false);
            bool ok = false;
            if (lan)
            {
                var driver = Door(Settings(), 0);
                if (driver.Bind(NetworkEndpoint.AnyIpv4.WithPort(Port)) != 0 || driver.Listen() != 0)
                {
                    driver.Dispose();
                }
                else
                {
                    drivers[0] = driver;
                    ok = true;
                }
            }

            role = Role.Host;
            myId = 0;
            status = "Hosting";
            if (Player.LocalPlayer != null)
                Player.LocalPlayer.id = 0;
            Time.timeScale = 1;
            FriendsManager.Soon();
            return ok;
        }

        /// <summary>Opens the second door: from now on players from everywhere can come in through the relay.</summary>
        public static bool Relay(RelayServerData relayServerData)
        {
            if (role != Role.Host)
                return false;
            for (int i = conns.Count - 1; i >= 0; i--)
            {
                if (conns[i].driverIndex == 1)
                    Lost(conns[i]);
            }

            if (drivers[1].IsCreated)
                drivers[1].Dispose();
            drivers[1] = default;
            var settings = Settings();
            settings.WithRelayParameters(ref relayServerData);
            var driver = Door(settings, 1);
            if (driver.Bind(Any_(relayServerData.Endpoint)) != 0 || driver.Listen() != 0)
            {
                driver.Dispose();
                return false;
            }

            drivers[1] = driver;
            return true;
        }

        static NetworkEndpoint Any_(NetworkEndpoint like) => like.Family == NetworkFamily.Ipv6 ? NetworkEndpoint.AnyIpv6
            : NetworkEndpoint.AnyIpv4;
        /// <summary>The relay has forgotten us, for example because the headset was asleep.</summary>
        public static bool RelayLost => drivers[1].IsCreated
            && drivers[1].GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid;
        /// <summary>The second door is open and the relay knows us.</summary>
        public static bool RelayUp => role == Role.Host && drivers[1].IsCreated
            && drivers[1].GetRelayConnectionStatus() == RelayConnectionStatus.Established;
        /// <summary>We reached the host through the internet and not through our own Wi-Fi.</summary>
        public static bool IsThroughRelay => role == Role.Client && conns.Count > 0 && conns[0].driverIndex == 1;

        /// <summary>Goes straight to a headset on this Wi-Fi.</summary>
        public static void Join(string ip, string code = "")
        {
            Stop(false);
            if (!NetworkEndpoint.TryParse(ip, Port, out var address))
            {
                status = "Could not join";
                return;
            }

            drivers[0] = Door(Settings(), 0);
            Knock(0, address, code);
        }

        /// <summary>Goes to a host anywhere in the world, through the relay.</summary>
        public static void Join(RelayServerData relayServerData, string code)
        {
            Stop(false);
            var settings = Settings();
            settings.WithRelayParameters(ref relayServerData);
            var driver = Door(settings, 1);
            if (driver.Bind(Any_(relayServerData.Endpoint)) != 0)
            {
                driver.Dispose();
                status = "Could not join";
                return;
            }

            drivers[1] = driver;
            Knock(1, relayServerData.Endpoint, code);
        }

        static void Knock(int direction, NetworkEndpoint address, string code)
        {
            joinCode = code;
            role = Role.Client;
            joining = true;
            joinAt = Time.unscaledTime;
            status = "Joining...";
            offOk = false;
            conns.Add(new Connection { driverIndex = direction, playerId = 0, link = drivers[direction].Connect(address) });
        }

        public static void Stop(bool tell = true)
        {
            FriendsManager.Soon();
            for (int direction = 0; direction < 2; direction++)
            {
                if (drivers[direction].IsCreated)
                {
                    if (tell)
                    {
                        foreach (var connection in conns)
                        {
                            if (connection.driverIndex == direction && connection.link.IsCreated)
                                drivers[direction].Disconnect(connection.link);
                        }

                        drivers[direction].ScheduleUpdate().Complete();
                        drivers[direction].ScheduleFlushSend().Complete();
                    }

                    drivers[direction].Dispose();
                }

                drivers[direction] = default;
            }

            conns.Clear();
            role = Role.Solo;
            joining = false;
            myId = 0;
        }

    }
}
