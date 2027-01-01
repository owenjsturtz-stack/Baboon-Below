using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Who may not play online, and until when. The owner signs the list, so nobody else can change it. It lies online, every
    /// headset keeps a copy, and players hand the newest one to each other. Playing alone always works.
    /// </summary>
    public static partial class BanList
    {
        /// <summary>One player: scrambled numbers of the player and of the headset, and a name only the owner can read.</summary>
        public sealed class Entry
        {
            public string playerMark = "";
            public string headsetMark = "";
            public string sealedName = "";
            public long until, since;
            public bool lifted;
            public int reason;
            public bool IsActive => !lifted && (until == 0 || until > CurrentTime);

            /// <summary>The room of the moderator who wrote it, or -1 for the owner. Plain: the name is not scrambled.</summary>
            public int byRoom = -1;
            public bool plain;
        }

        public static readonly List<Entry> list = new List<Entry>();
        public static long stamp;
        public static int changes;
        static string text = "";
        static string sign = "";
        public static readonly string[] Reasons = { "breaking the rules", "being mean", "bad words", "cheating", "annoying others" };
        const string Head = "BB bans v1\n";
        const int Most = 400;
        const int MaxTextLength = 40000;
        static long skew;
        public static long CurrentTime => DateTimeOffset.UtcNow.ToUnixTimeSeconds() + skew;

        /// <summary>The online service tells the right time, so changing the clock of the headset does not help.</summary>
        internal static void Clock(string date)
        {
            if (date != null
                && DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var d))
                skew = new DateTimeOffset(d).ToUnixTimeSeconds() - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        // ---------- whom an entry is about
        static readonly Dictionary<string, string> marks = new Dictionary<string, string>();
        static string device;
        public static string Mark(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return "";
            if (!marks.TryGetValue(uid, out var message))
                marks[uid] = message = SignatureCheck.ToHex(SignatureCheck.Hash("BB player|" + uid), 8);
            return message;
        }

        /// <summary>A scrambled number of this headset. Only the owner of the game ever gets it, and it cannot be turned back into anything.</summary>
        public static string Device
        {
            get
            {
                if (device == null)
                {
                    string d = TestSettings.device ?? SystemInfo.deviceUniqueIdentifier;
                    device = string.IsNullOrEmpty(d) || d == SystemInfo.unsupportedIdentifier ? ""
                        : SignatureCheck.ToHex(SignatureCheck.Hash("BB device|" + d), 10);
                }

                return device;
            }
        }

        public static Entry FindBan(string uid)
        {
            string message = Mark(uid);
            return message == "" ? null : list.Find(entry => entry.playerMark == message && entry.IsActive) ?? (Moderators.IsOwner(uid)
                ? null : Moderators.Word(message, ""));
        }

        /// <summary>The ban of the person who holds this headset, if there is one.</summary>
        public static Entry Mine
        {
            get
            {
                if (GameOwner.IsThisDevice)
                    return null;
                string message = Mark(SaveSystem.Data.uid);
                string device = Device;
                return list.Find(entry => entry.IsActive && (entry.playerMark == message || device != "" && entry.headsetMark == device))
                    ?? Moderators.Word(message, device);
            }
        }

        /// <summary>All bans that count right now, the owner's and the moderators', for the owner's menu.</summary>
        public static List<Entry> Shown()
        {
            var entries = list.FindAll(entry => entry.IsActive);
            Moderators.Collect(entries);
            return entries;
        }

        public static string Until(Entry entry)
        {
            if (entry.until == 0)
                return "forever";
            long seconds = entry.until - CurrentTime;
            string N(long n, string word) => "for " + n + " more " + word + (n == 1 ? "" : "s");
            if (seconds < 3570)
                return N(Math.Max(1, (seconds + 30) / 60), "minute");
            if (seconds < 86400 * 2)
                return N(Math.Max(1, (seconds + 1800) / 3600), "hour");
            return "until " + DateTimeOffset.FromUnixTimeSeconds(entry.until).LocalDateTime.ToString("MMMM d",
                CultureInfo.InvariantCulture);
        }

        public static string Short(Entry entry) => "You are banned " + Until(entry);
        // ---------- the list as text:  BB1|stamp|a,b,till,at,off,why,who;...
        static long StampOf(string text)
        {
            if (text == null || !text.StartsWith("BB1|"))
                return 0;
            int indexOf = text.IndexOf('|', 4);
            return indexOf > 0 && long.TryParse(text.Substring(4, indexOf - 4), out long seconds) ? seconds : 0;
        }

        static List<Entry> Parse(string text)
        {
            int indexOf = text.IndexOf('|', 4);
            return indexOf < 0 ? new List<Entry>() : Entries(text.Substring(indexOf + 1));
        }

        internal static List<Entry> Entries(string text, int by = -1, int most = int.MaxValue)
        {
            var entries = new List<Entry>();
            foreach (var part in text.Split(';'))
            {
                var parts = part.Split(',');
                if (entries.Count < most && parts.Length >= 7 && parts[0].Length == 16 && long.TryParse(parts[2], out long till)
                    && long.TryParse(parts[3], out long at) && int.TryParse(parts[5], out int why))
                    entries.Add(new Entry { playerMark = parts[0], headsetMark = parts[1], until = till, since = at,
                        lifted = parts[4] == "1", reason = why, sealedName = parts[6], byRoom = by });
            }

            return entries;
        }

        internal static void Write(StringBuilder output, List<Entry> entries)
        {
            foreach (var entry in entries)
                output.Append(entry.playerMark).Append(',').Append(entry.headsetMark).Append(',').Append(entry.until).Append(',')
                    .Append(entry.since).Append(',').Append(entry.lifted ? 1 : 0).Append(',').Append(entry.reason).Append(',')
                    .Append(entry.sealedName).Append(';');
        }

        static string Compose(List<Entry> entries, long seconds)
        {
            var output = new StringBuilder("BB1|").Append(seconds).Append('|');
            Write(output, entries);
            return output.ToString();
        }

        /// <summary>The newest word about each player counts. What has been over for three months gets thrown away.</summary>
        static List<Entry> Merge(List<Entry> entries, List<Entry> y)
        {
            var d = new Dictionary<string, Entry>();
            foreach (var l in new[] { entries, y })
            {
                foreach (var entry in l)
                {
                    if (!d.TryGetValue(entry.playerMark, out var otherEntry) || entry.since > otherEntry.since)
                        d[entry.playerMark] = entry;
                }
            }

            var r = new List<Entry>(d.Values);
            r.RemoveAll(entry => !entry.IsActive && CurrentTime - Math.Max(entry.since, entry.until) > 86400 * 90);
            r.Sort((p, q) => p.IsActive != q.IsActive ? p.IsActive ? -1 : 1 : q.since.CompareTo(p.since));
            if (r.Count > Most)
                r.RemoveRange(Most, r.Count - Most);
            return r;
        }

        internal static string Whole => text + "\n" + sign;

        internal static bool Split(string word, out string text, out string signature)
        {
            text = signature = "";
            int i = word == null ? -1 : word.IndexOf('\n');
            if (i < 1)
                return false;
            text = word.Substring(0, i);
            signature = word.Substring(i + 1).Trim();
            return true;
        }

        // ---------- getting a list from somewhere. It only counts with the owner's signature
        static Task<bool> check;
        static (string t, string g, int from) offer, next;
        static bool more;
        static string File_ => System.IO.Path.Combine(SaveSystem.Folder, "bans.txt");

        internal static byte[] DecodeSignature(string signature)
        {
            try
            {
                return Convert.FromBase64String(signature);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        internal static void Load()
        {
            list.Clear();
            stamp = 0;
            text = sign = state = "";
            check = null;
            signing = null;
            pending.Clear();
            more = todo = busy = resign = tell = false;
            above = 0;
            leaveAt = -1;
            lookedAt = -9999;
            shown = 0;
            skew = 0;
            session = null;
            marks.Clear();
            device = null;
            changes++;
            try
            {
                if (System.IO.File.Exists(File_))
                {
                    var parts = System.IO.File.ReadAllText(File_).Split('\n');
                    if (parts.Length >= 2)
                    {
                        Offer(parts[0], parts[1], -2);
                        todo = parts.Length > 2 && parts[2] == "todo";
                    }
                }
            }
            catch (Exception error)
            {
                Debug.Log("Ban list: " + error.Message);
            }
        }

        static void Keep()
        {
            try
            {
                System.IO.Directory.CreateDirectory(SaveSystem.Folder);
                System.IO.File.WriteAllText(File_, text + "\n" + sign + "\n" + (todo ? "todo" : ""));
            }
            catch (Exception error)
            {
                Debug.Log("Ban list: " + error.Message);
            }
        }

        /// <summary>Somebody shows us a list. From: number of the player, -1 from the internet, -2 from our own memory.</summary>
        internal static void Offer(string text, string signature, int from)
        {
            if (text.Length > 44000 || StampOf(text) <= stamp)
                return;
            if (check != null)
            {
                if (StampOf(text) > StampOf(offer.t))
                {
                    next = (text, signature, from);
                    more = true;
                }

                return;
            }

            var source = DecodeSignature(signature);
            if (source == null)
                return;
            offer = (text, signature, from);
            var bytes = Encoding.UTF8.GetBytes(Head + text);
            var key = GameOwner.Open;
            check = Task.Run(() => SignatureCheck.Check(key, bytes, source));
        }

        static void UseList(string t, string signature, int from)
        {
            stamp = StampOf(t);
            text = t;
            sign = signature;
            list.Clear();
            list.AddRange(Parse(t));
            changes++;
            if (GameManager.testing)
                TestSettings.Log("BANS list " + list.FindAll(entry => entry.IsActive).Count + " active, from " + from);
            if (from != -2)
            {
                Keep();
                GameOwner.Pass(from);
            }

            Moderators.Tidy();
            Enforce();
        }

        // ---------- what a ban does
        static long shown;
        static bool tell;
        static float leaveAt = -1;
        // ---------- the online copy
        static float lookedAt = -9999;
        // ---------- only for the owner: changing the list
        public static bool todo;
        public static string state = "";
        static bool busy;
        static float tryAt;
        internal static string session;
        static readonly List<Entry> pending = new List<Entry>();
        static Task<string> signing;
        static string signText;
        static bool resign;
        static long above;
    }
}
