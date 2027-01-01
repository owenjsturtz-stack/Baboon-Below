using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>What the owner's game tells the others, and how they check that it is really the owner.</summary>
    public static partial class GameOwner
    {
        // ---------- being recognised by the others
        enum Sub : byte
        {
            Claim,
            Ask,
            Proof,
            Sure,
            Stamp,
            Want,
            List,
            Dev,
            Do
        }

        static MessageBuffer NewMessage(int targetId, Sub sub) => MultiplayerManager.Begin(GameEvent.Own).Byte(targetId).Byte((int)sub);
        static void Claim() => MultiplayerManager.Others(NewMessage(Everyone, Sub.Claim).Byte(crown ? 1 : 0));
        /// <summary>What the owner signs: one question of one player in one game. It is useless anywhere else.</summary>
        static byte[] Words(byte[] nonce, string way, string asker, string owner) =>
            Encoding.UTF8.GetBytes("BB owner v1|" + SignatureCheck.ToHex(nonce) + "|" + way + "|" + (Player.Get(0)?.uid ?? "") + "|" + asker
            + "|" + owner);
        internal static bool WayOk(Player player, string way)
        {
            if (MultiplayerManager.IsHost)
                return way == OnlineLobby.RouteText(MultiplayerManager.DoorOf(player.id) == 1);
            if (player.id == 0 || MultiplayerManager.IsThroughRelay && way != "lan")
                return way == OnlineLobby.RouteText(MultiplayerManager.IsThroughRelay);
            return way == "lan" || way.StartsWith("r:");
        }

        /// <summary>We just came into somebody's game: compare ban lists with the host.</summary>
        public static void Joined() => MultiplayerManager.SendTo(0, NewMessage(0, Sub.Stamp).Text(BanList.stamp.ToString()));
        public static void Read(MessageBuffer message, int from)
        {
            int targetId = message.Byte();
            var sub = (Sub)message.Byte();
            if (targetId != Everyone && targetId != MultiplayerManager.myId)
                return;
            var player = Player.Get(from);
            if (player == null)
                return;
            float now = Time.unscaledTime;
            switch (sub)
            {
                case Sub.Claim:
                {
                    int f = message.Byte();
                    if (player.local)
                        break;
                    if (f == 2)
                    {
                        player.proven = player.sure = player.greeted = false;
                        break;
                    }

                    player.crowned = f == 1;
                    if (player.proven || now < player.askAt)
                        break;
                    player.askAt = now + 2.5f;
                    player.ask = SignatureCheck.Fresh();
                    var otherMessage = NewMessage(from, Sub.Ask);
                    otherMessage.RawBytes(player.ask, 0, 16);
                    MultiplayerManager.SendTo(from, otherMessage);
                    break;
                }

                case Sub.Ask:
                {
                    Cheat(from, message);
                    if (!IsThisDevice || player.local || signing.Count > 8 || message.length - message.readPosition < 16)
                        break;
                    var slice = message.Slice(16);
                    string way = OnlineLobby.RouteText(MultiplayerManager.IsHost ? MultiplayerManager.DoorOf(from) == 1
                        : MultiplayerManager.IsThroughRelay);
                    var words = Words(slice, way, player.uid, SaveSystem.Data.uid);
                    var key = Seed;
                    signing.Add((Task.Run(() => SignatureCheck.Sign(key, words)), from, way));
                    break;
                }

                case Sub.Proof:
                {
                    string way = message.Text();
                    if (player.local || player.proven || player.ask == null || message.length - message.readPosition < 64)
                        break;
                    var bytes = message.Slice(64);
                    Steal(way, bytes);
                    var words = Words(player.ask, way, SaveSystem.Data.uid, player.uid);
                    player.ask = null;
                    if (!WayOk(player, way))
                    {
                        if (GameManager.testing)
                            TestSettings.Log("OWNER wrong way from " + from);
                        break;
                    }

                    var key = Open;
                    checking.Add((Task.Run(() => SignatureCheck.Check(key, words, bytes)), player));
                    break;
                }

                case Sub.Sure:
                {
                    if (from != 0 || MultiplayerManager.IsHost)
                        break;
                    var otherPlayer = Player.Get(message.Byte());
                    if (otherPlayer != null && !otherPlayer.local)
                    {
                        otherPlayer.sure = true;
                        Greet(otherPlayer);
                    }

                    break;
                }

                case Sub.Stamp:
                {
                    if (!long.TryParse(message.Text(), out long l) || !MultiplayerManager.IsHost || player.local)
                        break;
                    if (l < BanList.stamp)
                        SendList(from);
                    else if (l > BanList.stamp)
                        MultiplayerManager.SendTo(from, NewMessage(from, Sub.Want));
                    break;
                }

                case Sub.Want:
                    if (from == 0)
                        SendList(0);
                    break;
                case Sub.List:
                {
                    if (player.local)
                        break;
                    var word = Encoding.UTF8.GetString(message.Slice(message.length - message.readPosition));
                    if (BanList.Split(word, out var text, out var signature))
                        BanList.Offer(text, signature, from);
                    break;
                }

                case Sub.Dev:
                {
                    string d = message.Text();
                    if (!IsThisDevice || player.local)
                        break;
                    player.knows = true;
                    Note(player, d);
                    changes++;
                    if (moon)
                        SendCommand(Command.Moon, player.id, 1);
                    if (OwnerRoom.guests)
                        SendCommand(Command.Door, player.id, 1);
                    break;
                }

                case Sub.Do:
                    Obey(message, from);
                    break;
            }
        }

        static void SendList(int targetId)
        {
            if (BanList.stamp == 0)
                return;
            var message = NewMessage(targetId, Sub.List);
            var data = Encoding.UTF8.GetBytes(BanList.Whole);
            message.RawBytes(data, 0, data.Length);
            MultiplayerManager.SendTo(targetId, message);
        }

        /// <summary>Hands the newest ban list to everybody here, except to the one it came from.</summary>
        internal static void Pass(int not)
        {
            if (!MultiplayerManager.Online || MultiplayerManager.joining)
                return;
            if (MultiplayerManager.IsHost || IsThisDevice)
            {
                foreach (var player in Player.All)
                {
                    if (!player.local && player.id != not)
                        SendList(player.id);
                }
            }
            else if (not < 0)
            {
                Joined();
            }
        }

        static void Greet(Player player)
        {
            if (!player.owner || player.greeted)
                return;
            player.greeted = true;
            changes++;
            if (GameManager.testing)
                TestSettings.Log("OWNER " + player.id + " is real");
            MultiplayerManager.SendTo(player.id, NewMessage(player.id, Sub.Dev).Text(BanList.Device));
            if (MultiplayerManager.IsHost)
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Sure).Byte(player.id));
            if (!player.crowned)
                return;
            GameMenus.Toast("THE OWNER IS HERE!", player.name + " made this game", 4.5f, gold);
            SoundPlayer.PlayUi("cheer", .6f);
            VisualEffects.Burst(VisualEffects.T.Star, player.head, 22, 2.2f, .25f, .8f, new Color(1, .85f, .3f));
        }

        // ---------- players the owner has met, so that somebody can still be banned after leaving
        public sealed class Seen
        {
            public string uid = "";
            public string device = "";
            public string name = "";
            public long time;
        }

        static string MetFile => System.IO.Path.Combine(SaveSystem.Folder, "owner_met.txt");

        static void Note(Player player, string dev)
        {
            if (dev.Length > 40 || player.uid == "" || player.uid == SaveSystem.Data.uid)
                return;
            var find = playersMet.Find(seen => seen.uid == player.uid);
            if (find == null)
            {
                playersMet.Insert(0, find = new Seen { uid = player.uid });
            }
            else
            {
                playersMet.Remove(find);
                playersMet.Insert(0, find);
            }

            if (dev != "")
                find.device = dev;
            find.name = player.name;
            find.time = BanList.CurrentTime;
            if (playersMet.Count > 60)
                playersMet.RemoveAt(60);
            try
            {
                var output = new StringBuilder();
                foreach (var seen in playersMet)
                    output.Append(seen.uid).Append('|').Append(seen.device).Append('|').Append(seen.name.Replace("|", "")).Append('|')
                        .Append(seen.time).Append('\n');
                System.IO.File.WriteAllText(MetFile, output.ToString());
            }
            catch (Exception error)
            {
                Debug.Log("Met file: " + error.Message);
            }
        }

        static void LoadMet()
        {
            playersMet.Clear();
            try
            {
                if (System.IO.File.Exists(MetFile))
                {
                    foreach (var line in System.IO.File.ReadAllLines(MetFile))
                    {
                        var parts = line.Split('|');
                        if (parts.Length == 4 && long.TryParse(parts[3], out long t))
                            playersMet.Add(new Seen { uid = parts[0], device = parts[1], name = FriendsManager.Clean(parts[2]), time = t });
                    }
                }
            }
            catch (Exception error)
            {
                Debug.Log("Met file: " + error.Message);
            }
        }

        public static string DeviceOf(string uid) => playersMet.Find(seen => seen.uid == uid)?.device ?? "";
    }
}
