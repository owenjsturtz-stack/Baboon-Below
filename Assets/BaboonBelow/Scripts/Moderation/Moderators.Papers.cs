using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The moderators' papers: how they look, how they get from headset to headset, and how a moderator is recognised.
    /// The owner signs the roster, a moderator signs the note of their own room. Both lie online for everybody to read, every headset
    /// keeps a copy, and players hand the newest ones to each other, so it works on one Wi-Fi without internet too.
    /// </summary>
    public static partial class Moderators
    {
        /// <summary>One room on the roster. State: 0 no code yet, 1 the code waits for somebody, 2 the owner has seen who took it.</summary>
        sealed class RoomSlot
        {
            public int generation, state;
            public string shelf = "";
            public string open = "";
            public string vault = "";
            public string code = "";
            public string publicKey = "";
            public string mark = "";
            public string device = "";
        }

        /// <summary>What a moderator says about their own room: the sign above the door and their bans.</summary>
        sealed class Note
        {
            public int room, generation;
            public long stamp;
            public string sign = "";
            public string publicKey = "";
            public string mark = "";
            public string device = "";
            public string cert = "";
            public string whole = "";
            public string open = "";
            public List<BanList.Entry> bans = new List<BanList.Entry>();
        }

        /// <summary>What we know about somebody who says that they are a moderator.</summary>
        public sealed class Card
        {
            internal int room = -1;
            internal int sure = -1;
            internal int load;
            internal byte[] question;
            internal float askAt, haveAt, devAt, loadAt;
            internal string key = "";
            internal bool knows, again;
        }

        const string HeadR = "BB mods v1\n";
        const string HeadN = "BB room v1\n";
        const int Most = 100;
        const int MaxSafe = 40;
        const int MaxTextLength = 24000;
        static RoomSlot[] slot = Blank();
        static readonly Note[] note = new Note[Rooms];
        static List<string> safe = new List<string>();
        static long stamp;
        static string text = "";
        static string signature = "";
        static string Whole => text + "\n" + signature;

        static RoomSlot[] Blank()
        {
            var slots = new RoomSlot[Rooms];
            for (int i = 0; i < Rooms; i++)
                slots[i] = new RoomSlot();
            return slots;
        }

        static bool IsHex(string text, int count)
        {
            if (text == null || text.Length != count)
                return false;
            foreach (char letter in text)
            {
                if (!(letter >= '0' && letter <= '9' || letter >= 'a' && letter <= 'f'))
                    return false;
            }

            return true;
        }

        // ---------- as text.  Roster: BM1|stamp|safe marks|room;room;room;room;room   Note: BR1|room|gen|stamp|sign|key|player|device|certificate|bans
        static long StampOf(string word)
        {
            var parts = (word ?? "").Split('|');
            return parts.Length > 3 && long.TryParse(parts[0] == "BM1" ? parts[1] : parts[0] == "BR1" ? parts[3] : "", out long seconds)
                ? seconds : 0;
        }

        static string Compose(RoomSlot[] slots, List<string> messages, long seconds) => "BM1|" + seconds + "|" + string.Join(",", messages)
            + "|" + string.Join(";",
            Array.ConvertAll(slots, roomSlot => string.Join(",", roomSlot.generation, roomSlot.state, roomSlot.shelf, roomSlot.open,
            roomSlot.vault, roomSlot.code, roomSlot.publicKey, roomSlot.mark, roomSlot.device)));
        static bool ReadRoster(string text, out long seconds, out List<string> messages, out RoomSlot[] slots)
        {
            messages = new List<string>();
            slots = Blank();
            seconds = StampOf(text);
            var parts = text.Split('|');
            if (seconds <= 0 || parts.Length != 4 || parts[0] != "BM1")
                return false;
            foreach (var other in parts[2].Split(','))
            {
                if (IsHex(other, 16) || IsHex(other, 20))
                    messages.Add(other);
            }

            var q = parts[3].Split(';');
            if (q.Length != Rooms)
                return false;
            for (int i = 0; i < Rooms; i++)
            {
                var f = q[i].Split(',');
                if (f.Length != 9 || !int.TryParse(f[0], out int g) || !int.TryParse(f[1], out int st))
                    return false;
                slots[i] = new RoomSlot
                {
                    generation = g, state = st, shelf = f[2], open = f[3], vault = f[4], code = f[5], publicKey = f[6], mark = f[7],
                    device = f[8]
                };
            }

            return true;
        }

        static Note ReadNote(string text)
        {
            var parts = text.Split('|');
            if (parts.Length != 10 || parts[0] != "BR1" || !int.TryParse(parts[1], out int count) || count < 1 || count > Rooms
                || !int.TryParse(parts[2], out int g) || !IsHex(parts[5], 64) || !IsHex(parts[6], 16) || parts[7] != ""
                && !IsHex(parts[7], 20) || !IsHex(parts[8], 128))
                return null;
            return new Note
            {
                room = count - 1,
                generation = g,
                stamp = StampOf(text),
                sign = parts[4] == "" ? "" : FriendsManager.Clean(parts[4]),
                publicKey = parts[5],
                mark = parts[6],
                device = parts[7],
                cert = parts[8],
                bans = BanList.Entries(parts[9], count - 1, Most)
            };
        }

        /// <summary>Puts my signature under a note.</summary>
        static void Seal(Note note, byte[] seed)
        {
            var output = new StringBuilder(string.Join("|", "BR1", note.room + 1, note.generation, note.stamp, note.sign, note.publicKey,
                note.mark, note.device, note.cert)).Append('|');
            BanList.Write(output, note.bans);
            string text = output.ToString();
            note.whole = text + "\n" + Convert.ToBase64String(SignatureCheck.Sign(seed, Encoding.UTF8.GetBytes(HeadN + text)));
        }

        /// <summary>What a code signs when it is used: from now on the room belongs to this key.</summary>
        static byte[] Cert(Note note) => Encoding.UTF8.GetBytes("BB claim v1|" + (note.room + 1) + "|" + note.generation + "|"
            + note.publicKey + "|" + note.mark + "|" + note.device);
        /// <summary>The key of the moderator who has this room today.</summary>
        static string RoomKey(int row) => slot[row].state == 2 ? slot[row].publicKey : note[row]?.publicKey ?? "";
        // ---------- whom a moderator's ban can reach
        /// <summary>The owner's own devices and the moderators themselves. No moderator can do anything to them.</summary>
        static bool Guard(string message)
        {
            if (string.IsNullOrEmpty(message))
                return false;
            if (safe.Contains(message))
                return true;
            for (int i = 0; i < Rooms; i++)
            {
                if (slot[i].mark == message || slot[i].device == message || note[i] != null
                    && (note[i].mark == message || note[i].device == message))
                    return true;
            }

            return false;
        }

        /// <summary>The owner is out of reach, on every device the owner ever used and wherever we recognise them.</summary>
        internal static bool IsOwner(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return false;
            if (safe.Contains(BanList.Mark(uid)))
                return true;
            foreach (var player in Player.All)
            {
                if (player.uid == uid && (player.local ? GameOwner.IsThisDevice : player.owner))
                    return true;
            }

            return false;
        }

        /// <summary>A moderator's word counts until the owner says something newer about the same player.</summary>
        static bool Counts(BanList.Entry entry)
        {
            if (!entry.IsActive || Guard(entry.playerMark) || entry.since > Math.Max(BanList.CurrentTime, stamp) + 172800)
                return false;
            foreach (var otherEntry in BanList.list)
            {
                if (otherEntry.playerMark == entry.playerMark && otherEntry.since >= entry.since)
                    return false;
            }

            return true;
        }

        /// <summary>The longest ban a moderator of today has given to this player or this headset.</summary>
        internal static BanList.Entry Word(string first, string second)
        {
            if (Guard(first) || Guard(second))
                return null;
            BanList.Entry best = null;
            foreach (var roomNote in note)
            {
                if (roomNote != null)
                {
                    foreach (var entry in roomNote.bans)
                    {
                        if ((entry.playerMark == first || second != "" && entry.headsetMark == second)
                            && (best == null || best.until != 0 && (entry.until == 0 || entry.until > best.until)) && Counts(entry))
                            best = entry;
                    }
                }
            }

            return best;
        }

        /// <summary>All bans of the moderators that count, for the owner's list.</summary>
        internal static void Collect(List<BanList.Entry> entries)
        {
            foreach (var roomNote in note)
            {
                if (roomNote != null)
                {
                    foreach (var entry in roomNote.bans)
                    {
                        if (Counts(entry) && !entries.Exists(otherEntry => otherEntry.playerMark == entry.playerMark))
                            entries.Add(entry);
                    }
                }
            }
        }

        /// <summary>The name on a ban. Only the moderator who wrote it and the owner can read it.</summary>
        internal static string Name(BanList.Entry entry)
        {
            if (entry.plain)
                return entry.sealedName;
            var key = entry.byRoom == Mine && myKeys != null ? myKeys.secretBox : GameOwner.IsThisDevice ? boxes[entry.byRoom] : null;
            return key == null ? "?" : FriendsManager.Clean(SignatureCheck.Unlock(key, "n" + entry.playerMark, entry.sealedName) ?? "?");
        }

        static readonly Dictionary<string, float> home = new Dictionary<string, float>();
        /// <summary>A moderator sent this player home a moment ago.</summary>
        public static bool SentHome(string uid) => home.TryGetValue(uid, out float t) && Time.unscaledTime < t && !IsOwner(uid);
        // ---------- papers from somewhere. They wait here until their signatures are checked, one after the other
        sealed class Paper
        {
            public int kind, from;
            public bool all;
            public string t, g;
            public Note q;
        }

        static readonly List<Paper> inbox = new List<Paper>();
        static Paper open;
        static Task<bool> check;
        static bool Idle => check == null && inbox.Count == 0;

        static IEnumerator Quiet(float s)
        {
            float t = Time.unscaledTime + s;
            while (!Idle && Time.unscaledTime < t)
                yield return null;
        }

        /// <summary>Somebody shows us a roster (0) or the note of a room (1 to 5). From: number of the player, -1 the internet, -2 our own memory.</summary>
        static void Offer(int kind, string word, int from, bool all = false)
        {
            if (string.IsNullOrEmpty(word) || word.Length > MaxTextLength || inbox.Count > 14
                || !BanList.Split(word, out var text, out var signature) || inbox.Exists(paper => paper.t == text && paper.g == signature))
                return;
            inbox.Add(new Paper { kind = kind, from = from, all = all, t = text, g = signature });
        }

        static readonly float[] openAt = new float[Rooms];
        static readonly string[] onShelf = new string[Rooms];
        static float heardAt;
        // ---------- being recognised by the others
        static int crowd;
        static bool wasOwner;
        static float helloAt = -1;
        static float slowAt;
        static readonly List<(Task<byte[]> t, int to, string way)> proofs = new List<(Task<byte[]>, int, string)>();
        static readonly List<(Task<bool> t, Player p, int room, string key)> tests = new List<(Task<bool>, Player, int, string)>();
        // ---------- only in test builds
        static bool pretend, faking;
    }
}
