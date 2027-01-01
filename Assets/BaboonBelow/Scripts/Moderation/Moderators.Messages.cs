using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>What players tell each other about moderators, and how that is checked.</summary>
    public static partial class Moderators
    {
        static MessageBuffer NewMessage(int targetId, Sub sub) => MultiplayerManager.Begin(GameEvent.Staff).Byte(targetId).Byte((int)sub);
        static MessageBuffer Have(int targetId)
        {
            var message = NewMessage(targetId, Sub.Have).Int((int)stamp);
            foreach (var roomNote in note)
                message.Int(roomNote == null ? 0 : (int)roomNote.stamp);
            return message;
        }

        static void Give(int k, int targetId)
        {
            string word = k == 0 ? stamp > 0 ? Whole : null : note[k - 1]?.whole;
            if (word == null)
                return;
            var message = NewMessage(targetId, Sub.Paper).Byte(k);
            var data = Encoding.UTF8.GetBytes(word);
            message.RawBytes(data, 0, data.Length);
            if (targetId == Everyone)
                MultiplayerManager.Others(message);
            else
                MultiplayerManager.SendTo(targetId, message);
        }

        /// <summary>Hands something new to everybody here, except to the one it came from.</summary>
        static void Pass(int k, int not)
        {
            if (!MultiplayerManager.Online || MultiplayerManager.joining)
                return;
            if (MultiplayerManager.IsHost)
            {
                foreach (var player in Player.All)
                {
                    if (!player.local && player.id != not)
                        Give(k, player.id);
                }
            }
            else if (not < 0)
            {
                if (k == 0 ? GameOwner.IsThisDevice : k - 1 == Mine)
                    Give(k, Everyone);
                else
                    MultiplayerManager.SendTo(0, Have(0));
            }
        }

        /// <summary>We just came into somebody's game: compare papers with the host.</summary>
        public static void Joined() => MultiplayerManager.SendTo(0, Have(0));
        /// <summary>Not everything at once: the rest comes when the other side asks again.</summary>
        static void Some(int set, int targetId)
        {
            int count = 0;
            for (int k = 0; k <= Rooms && count < 20000; k++)
            {
                if ((set >> k & 1) != 0)
                {
                    Give(k, targetId);
                    count += k == 0 ? text.Length : note[k - 1]?.whole.Length ?? 0;
                }
            }
        }

        static bool Often(Card card)
        {
            float now = Time.unscaledTime;
            if (now > card.loadAt)
            {
                card.loadAt = now + 10;
                card.load = 0;
            }

            return ++card.load > 60;
        }

        /// <summary>The owner shows the newest roster at the door, so a host who does not know this device of the owner yet lets them in.</summary>
        internal static void Hello(MessageBuffer message)
        {
            if (!GameOwner.IsThisDevice || stamp == 0 || text.Length > 12000)
            {
                message.Short(0);
                return;
            }

            var data = Encoding.UTF8.GetBytes(Whole);
            message.Short(data.Length);
            message.RawBytes(data, 0, data.Length);
        }

        internal static void Heard(MessageBuffer message)
        {
            int count = message.Short() & 0xFFFF;
            if (count == 0 || count > 16000 || Time.unscaledTime < heardAt)
                return;
            var word = Encoding.UTF8.GetString(message.Slice(count));
            if (StampOf(word) <= stamp || !BanList.Split(word, out var text, out var signature))
                return;
            heardAt = Time.unscaledTime + 3;
            var source = BanList.DecodeSignature(signature);
            if (source != null && SignatureCheck.Check(GameOwner.Open, Encoding.UTF8.GetBytes(HeadR + text), source))
                UseRoster(text, signature, -5);
        }

        /// <summary>What a moderator signs: one question of one player in one game. It is useless anywhere else.</summary>
        static byte[] Words_(byte[] nonce, string way, string asker, string who, int room, int gen) =>
            Encoding.UTF8.GetBytes("BB staff v1|" + SignatureCheck.ToHex(nonce) + "|" + way + "|" + (Player.Get(0)?.uid ?? "") + "|" + asker
            + "|" + who + "|" + (room + 1) + "|" + gen);
        static void AskFor(Player player)
        {
            var c = player.card;
            float now = Time.unscaledTime;
            if (player.local || player.staff >= 0 || c.room < 0 || now < c.askAt || RoomKey(c.room) == "" || c.key == RoomKey(c.room))
                return;
            c.askAt = now + 2.5f;
            c.question = SignatureCheck.Fresh();
            var message = NewMessage(player.id, Sub.Ask);
            message.RawBytes(c.question, 0, 16);
            MultiplayerManager.SendTo(player.id, message);
        }

        static void Rights()
        {
            foreach (var player in Player.All)
            {
                Judge(player);
                AskFor(player);
            }
        }

        /// <summary>Decides for this headset whether somebody is a moderator: the key fits the room of today, and for other guests the host has checked it too.</summary>
        static void Judge(Player player)
        {
            if (player.local)
                return;
            var c = player.card;
            int was = player.staff;
            player.staff = c.room >= 0 && c.key != "" && c.key == RoomKey(c.room)
                && (MultiplayerManager.IsHost || player.id == 0 || c.sure == c.room) ? c.room : -1;
            if (player.staff == was)
                return;
            changes++;
            if (GameManager.testing)
                TestSettings.Log("STAFF " + player.id
                    + (player.staff < 0 ? " is no moderator any more" : " is the moderator of room " + (player.staff + 1)));
            if (player.staff < 0)
                return;
            Number(player);
            if (MultiplayerManager.IsHost)
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Sure).Byte(player.id).Byte(player.staff + 1));
            if (player.badge && !player.owner)
            {
                GameMenus.Toast(player.name.ToUpper(), "is a moderator", 2.5f, new Color(.6f, .82f, 1));
                SoundPlayer.PlayUi("friend", .4f);
            }
        }

        /// <summary>A moderator needs the scrambled number of our headset, like the owner does. The owner's own number stays here.</summary>
        static void Number(Player player)
        {
            player.card.devAt = Time.unscaledTime + 5;
            MultiplayerManager.SendTo(player.id, NewMessage(player.id, Sub.Dev).Text(GameOwner.IsThisDevice ? "" : BanList.Device));
        }

        public static void Read(MessageBuffer message, int from)
        {
            int targetId = message.Byte();
            var sub = (Sub)message.Byte();
            if (targetId != Everyone && targetId != MultiplayerManager.myId)
                return;
            var player = Player.Get(from);
            if (player == null)
                return;
            var c = player.card;
            float now = Time.unscaledTime;
            switch (sub)
            {
                case Sub.Claim:
                {
                    int r = message.Byte() - 1;
                    int g = message.Short();
                    bool on = message.Bool();
                    if (player.local || r >= Rooms)
                        break;
                    player.badge = on;
                    if (r != c.room)
                    {
                        c.room = r;
                        c.key = "";
                    }

                    Judge(player);
                    if (r < 0)
                        break;
                    if (player.staff == r)
                    {
                        if (now > c.devAt)
                            Number(player);
                        break;
                    }

                    if (g != slot[r].generation || RoomKey(r) == "")
                    {
                        if (now > c.haveAt)
                        {
                            c.haveAt = now + 2;
                            MultiplayerManager.SendTo(from, Have(from));
                        }

                        break;
                    }

                    AskFor(player);
                    break;
                }

                case Sub.Ask:
                {
                    Cheat(from, player);
                    if (!IsThisDevice || player.local || proofs.Count > 8 || message.length - message.readPosition < 16)
                        break;
                    var slice = message.Slice(16);
                    string way = OnlineLobby.RouteText(MultiplayerManager.IsHost ? MultiplayerManager.DoorOf(from) == 1
                        : MultiplayerManager.IsThroughRelay);
                    var bytes = Words_(slice, way, player.uid, SaveSystem.Data.uid, Mine, myKeys.generation);
                    var k = myKeys.seed;
                    proofs.Add((Task.Run(() => SignatureCheck.Sign(k, bytes)), from, way));
                    break;
                }

                case Sub.Proof:
                {
                    string way = message.Text();
                    if (player.local || c.question == null || c.room < 0 || message.length - message.readPosition < 64)
                        break;
                    var g = message.Slice(64);
                    string key = RoomKey(c.room);
                    if (key == "")
                        break;
                    var bytes = Words_(c.question, way, SaveSystem.Data.uid, player.uid, c.room, slot[c.room].generation);
                    c.question = null;
                    if (!GameOwner.WayOk(player, way))
                    {
                        if (GameManager.testing)
                            TestSettings.Log("STAFF wrong way from " + from);
                        break;
                    }

                    tests.Add((Task.Run(() => SignatureCheck.Check(SignatureCheck.UnHex(key), bytes, g)), player, c.room, key));
                    break;
                }

                case Sub.Sure:
                {
                    if (from != 0 || MultiplayerManager.IsHost)
                        break;
                    var otherPlayer = Player.Get(message.Byte());
                    int r = message.Byte() - 1;
                    if (otherPlayer != null && !otherPlayer.local && r < Rooms)
                    {
                        otherPlayer.card.sure = r;
                        Judge(otherPlayer);
                    }

                    break;
                }

                case Sub.Dev:
                {
                    string d = message.Text();
                    if (player.local)
                        break;
                    c.knows = true;
                    if (IsThisDevice && (d == "" || IsHex(d, 20)) && player.uid != "")
                    {
                        if (devs.Count > 80)
                            devs.Clear();
                        devs[player.uid] = d;
                    }

                    break;
                }

                case Sub.Have:
                {
                    if (player.local || Often(c))
                        break;
                    long l = (uint)message.Int();
                    int give = l < stamp ? 1 : 0;
                    int ask = l > stamp ? 1 : 0;
                    for (int i = 0; i < Rooms; i++)
                    {
                        long q = (uint)message.Int();
                        long h = note[i]?.stamp ?? 0;
                        if (h > q)
                            give |= 2 << i;
                        else if (q > h)
                            ask |= 2 << i;
                    }

                    if (give != 0)
                        Some(give, from);
                    if (ask != 0)
                        MultiplayerManager.SendTo(from, NewMessage(from, Sub.Want).Byte(ask));
                    break;
                }

                case Sub.Want:
                    if (!player.local && !Often(c))
                        Some(message.Byte(), from);
                    break;
                case Sub.Paper:
                {
                    int k = message.Byte();
                    if (!player.local && k <= Rooms && !Often(c))
                        Offer(k, Encoding.UTF8.GetString(message.Slice(message.length - message.readPosition)), from, targetId == Everyone);
                    break;
                }

                case Sub.Badge:
                    if (!player.local)
                        player.badge = message.Bool();
                    break;
                case Sub.Invite:
                    HearOffer(player, message);
                    break;
                case Sub.Yes:
                case Sub.No:
                    HearAnswer(player, message, sub == Sub.Yes);
                    break;
                case Sub.Room:
                    HearRoom(player, message);
                    break;
                case Sub.Home:
                {
                    var t = Player.Get(message.Byte());
                    if (t == null || !(player.local ? IsThisDevice : player.staff >= 0) || t.staff >= 0 || t.local && IsThisDevice
                        || IsOwner(t.uid) || Guard(BanList.Mark(t.uid)))
                    {
                        if (GameManager.testing)
                            TestSettings.Log("STAFF 'send home' from " + from + " ignored");
                        break;
                    }

                    if (GameManager.testing)
                        TestSettings.Log("STAFF " + from + " sends " + t.id + " home");
                    if (t.local && MultiplayerManager.IsHost)
                        break;
                    home[t.uid] = now + 600;
                    if (MultiplayerManager.role == MultiplayerManager.Role.Host)
                        MultiplayerManager.Kick(t.id, "A moderator sent you home");
                    break;
                }
            }
        }

        /// <summary>In the game of a moderator the owner can not be thrown out.</summary>
        internal static bool Shield(Player player) => IsThisDevice && player != null && IsOwner(player.uid);
    }
}
