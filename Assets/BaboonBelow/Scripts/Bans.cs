using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>
    /// Who may not play online, and until when. The owner signs the list, so nobody else can change it. It lies online, every
    /// headset keeps a copy, and players hand the newest one to each other. Playing alone always works.
    /// </summary>
    public static class Bans
    {
        /// <summary>One player: scrambled numbers of the player and of the headset, and a name only the owner can read.</summary>
        public sealed class Entry { public string a = "", b = "", who = ""; public long till, at; public bool off; public int why; public bool On => !off && (till == 0 || till > Now); /// <summary>The room of the moderator who wrote it, or -1 for the owner. Plain: the name is not scrambled.</summary>
            public int by = -1; public bool plain; }
        public static readonly List<Entry> list = new List<Entry>(); public static long stamp; public static int changes; static string text = "", sign = "";
        public static readonly string[] Why = { "breaking the rules", "being mean", "bad words", "cheating", "annoying others" }; const string Head = "BB bans v1\n"; const int Most = 400, Big = 40000;
        static long skew; public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds() + skew;
        /// <summary>The online service tells the right time, so changing the clock of the headset does not help.</summary>
        internal static void Clock(string date) { if (date != null && DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)) skew = new DateTimeOffset(d).ToUnixTimeSeconds() - DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }

        // ---------- whom an entry is about
        static readonly Dictionary<string, string> marks = new Dictionary<string, string>(); static string device;
        public static string Mark(string uid) { if (string.IsNullOrEmpty(uid)) return ""; if (!marks.TryGetValue(uid, out var m)) marks[uid] = m = Crypt.Hex(Crypt.Hash("BB player|" + uid), 8); return m; }
        /// <summary>A scrambled number of this headset. Only the owner of the game ever gets it, and it cannot be turned back into anything.</summary>
        public static string Device { get { if (device == null) { string d = Tests.device ?? SystemInfo.deviceUniqueIdentifier; device = string.IsNullOrEmpty(d) || d == SystemInfo.unsupportedIdentifier ? "" : Crypt.Hex(Crypt.Hash("BB device|" + d), 10); } return device; } }
        public static Entry Of(string uid) { string m = Mark(uid); return m == "" ? null : list.Find(e => e.a == m && e.On) ?? (Staff.IsOwner(uid) ? null : Staff.Word(m, "")); }
        /// <summary>The ban of the person who holds this headset, if there is one.</summary>
        public static Entry Mine { get { if (Owner.Is) return null; string m = Mark(Save.D.uid), d = Device; return list.Find(e => e.On && (e.a == m || d != "" && e.b == d)) ?? Staff.Word(m, d); } }
        /// <summary>All bans that count right now, the owner's and the moderators', for the owner's menu.</summary>
        public static List<Entry> Shown() { var l = list.FindAll(e => e.On); Staff.Collect(l); return l; }
        public static string Until(Entry e) { if (e.till == 0) return "forever"; long s = e.till - Now; string N(long n, string w) => "for " + n + " more " + w + (n == 1 ? "" : "s"); if (s < 3570) return N(Math.Max(1, (s + 30) / 60), "minute"); if (s < 86400 * 2) return N(Math.Max(1, (s + 1800) / 3600), "hour"); return "until " + DateTimeOffset.FromUnixTimeSeconds(e.till).LocalDateTime.ToString("MMMM d", CultureInfo.InvariantCulture); }
        public static string Short(Entry e) => "You are banned " + Until(e);

        // ---------- the list as text:  BB1|stamp|a,b,till,at,off,why,who;...
        static long StampOf(string t) { if (t == null || !t.StartsWith("BB1|")) return 0; int i = t.IndexOf('|', 4); return i > 0 && long.TryParse(t.Substring(4, i - 4), out long s) ? s : 0; }
        static List<Entry> Parse(string t)
        {
            int i = t.IndexOf('|', 4); return i < 0 ? new List<Entry>() : Entries(t.Substring(i + 1));
        }
        internal static List<Entry> Entries(string s, int by = -1, int most = int.MaxValue) { var o = new List<Entry>(); foreach (var r in s.Split(';')) { var p = r.Split(','); if (o.Count < most && p.Length >= 7 && p[0].Length == 16 && long.TryParse(p[2], out long till) && long.TryParse(p[3], out long at) && int.TryParse(p[5], out int why)) o.Add(new Entry { a = p[0], b = p[1], till = till, at = at, off = p[4] == "1", why = why, who = p[6], by = by }); } return o; }
        internal static void Write(StringBuilder o, List<Entry> l) { foreach (var e in l) o.Append(e.a).Append(',').Append(e.b).Append(',').Append(e.till).Append(',').Append(e.at).Append(',').Append(e.off ? 1 : 0).Append(',').Append(e.why).Append(',').Append(e.who).Append(';'); }
        static string Compose(List<Entry> l, long s) { var o = new StringBuilder("BB1|").Append(s).Append('|'); Write(o, l); return o.ToString(); }
        /// <summary>The newest word about each player counts. What has been over for three months gets thrown away.</summary>
        static List<Entry> Merge(List<Entry> x, List<Entry> y)
        {
            var d = new Dictionary<string, Entry>(); foreach (var l in new[] { x, y }) foreach (var e in l) if (!d.TryGetValue(e.a, out var o) || e.at > o.at) d[e.a] = e; var r = new List<Entry>(d.Values); r.RemoveAll(e => !e.On && Now - Math.Max(e.at, e.till) > 86400 * 90); r.Sort((p, q) => p.On != q.On ? p.On ? -1 : 1 : q.at.CompareTo(p.at)); if (r.Count > Most) r.RemoveRange(Most, r.Count - Most); return r;
        }
        internal static string Whole => text + "\n" + sign;
        internal static bool Split(string w, out string t, out string g) { t = g = ""; int i = w == null ? -1 : w.IndexOf('\n'); if (i < 1) return false; t = w.Substring(0, i); g = w.Substring(i + 1).Trim(); return true; }

        // ---------- getting a list from somewhere. It only counts with the owner's signature
        static Task<bool> check; static (string t, string g, int from) offer, next; static bool more;
        static string File_ => System.IO.Path.Combine(Save.Folder, "bans.txt");
        internal static byte[] Sig(string g) { try { return Convert.FromBase64String(g); } catch (FormatException) { return null; } }
        internal static void Load()
        {
            list.Clear(); stamp = 0; text = sign = state = ""; check = null; signing = null; pending.Clear(); more = todo = busy = resign = tell = false; above = 0; leaveAt = -1; lookedAt = -9999; shown = 0; skew = 0; session = null; marks.Clear(); device = null; changes++; try { if (System.IO.File.Exists(File_)) { var l = System.IO.File.ReadAllText(File_).Split('\n'); if (l.Length >= 2) { Offer(l[0], l[1], -2); todo = l.Length > 2 && l[2] == "todo"; } } } catch (Exception e) { Debug.Log("Ban list: " + e.Message); }
        }
        static void Keep() { try { System.IO.Directory.CreateDirectory(Save.Folder); System.IO.File.WriteAllText(File_, text + "\n" + sign + "\n" + (todo ? "todo" : "")); } catch (Exception e) { Debug.Log("Ban list: " + e.Message); } }
        /// <summary>Somebody shows us a list. From: number of the player, -1 from the internet, -2 from our own memory.</summary>
        internal static void Offer(string t, string g, int from)
        {
            if (t.Length > 44000 || StampOf(t) <= stamp) return; if (check != null) { if (StampOf(t) > StampOf(offer.t)) { next = (t, g, from); more = true; } return; } var s = Sig(g); if (s == null) return; offer = (t, g, from); var m = Encoding.UTF8.GetBytes(Head + t); var k = Owner.Open; check = Task.Run(() => Crypt.Check(k, m, s));
        }
        static void Use(string t, string g, int from) { stamp = StampOf(t); text = t; sign = g; list.Clear(); list.AddRange(Parse(t)); changes++; if (Main.testing) Tests.Say("BANS list " + list.FindAll(e => e.On).Count + " active, from " + from); if (from != -2) { Keep(); Owner.Pass(from); } Staff.Tidy(); Enforce(); }

        // ---------- what a ban does
        static long shown; static bool tell; static float leaveAt = -1; static bool HostBanned { get { if (Net.role != Net.Role.Client || Net.joining || Owner.Is) return false; var h = Player.Get(0); return h != null && !h.local && Of(h.uid) != null; } }
        public static void Enforce()
        {
            var e = Mine; if (e != null) { if (Net.Online || Party.busy || Party.mode != Party.Mode.Alone) Party.Alone("You are banned from online games"); Party.Say(Short(e)); if (shown != e.at) { shown = e.at; tell = true; } return; }
            if (Net.role == Net.Role.Host) { foreach (var p in Player.All.ToArray()) if (!p.local) { var x = Of(p.uid); if (x != null) Net.Kick(p.id, Short(x)); } } else if (HostBanned && leaveAt < 0) leaveAt = Time.unscaledTime + 6;
        }
        /// <summary>True when this player is banned. Says so, and looks whether the owner has changed their mind.</summary>
        public static bool Stop() { var e = Mine; if (e == null) return false; Party.Say(Short(e)); Tell(e); if (Main.I && Party.Allowed) Main.I.StartCoroutine(Again()); return true; }
        static IEnumerator Again() { var was = Mine; lookedAt = -9999; yield return Party.Refresh(); if (was != null && Mine == null) { UI.Close(); Party.Say(""); UI.Toast("YOU ARE NOT BANNED ANY MORE", "Have fun and be nice!", 5, new Color(.6f, 1, .7f)); Snd.Ui("cheer", .6f); } }
        static void Tell(Entry e)
        {
            if (!Rig.I.camT) return; var p = UI.Open("YOU ARE BANNED", .78f, .46f, null, .66f); Snd.Ui("deny"); var t = UI.Label(p, (e.by < 0 ? "The owner of the game" : "A moderator") + " banned you from online games\n<color=#FFD36B>" + Until(e) + "</color>\nReason: <color=#FFD36B>" + Why[Mathf.Clamp(e.why, 0, Why.Length - 1)] + "</color>\n\n<size=85%>You can still play alone.</size>", .34f, new Vector2(0, .03f), UI.Cream, .72f); t.lineSpacing = 6; new Btn(p, new Vector3(0, -.165f, -.012f), .24f, .08f, "OKAY", UI.Wood, UI.Close, .34f);
        }

        // ---------- the online copy
        static float lookedAt = -9999; internal static bool Fresh => Time.unscaledTime - lookedAt < 180;
        /// <summary>Gets the list from the internet. Only Party calls this, when it has a way to talk.</summary>
        internal static IEnumerator Look() { lookedAt = Time.unscaledTime; string[] v = null; yield return Party.Take(Owner.Board, (x, l) => v = x, "bans", "mods"); if (v == null) { lookedAt = Time.unscaledTime - 120; yield break; } if (Split(v[0], out var t, out var g)) { Offer(t, g, -1); float till = Time.unscaledTime + 3; while (check != null && Time.unscaledTime < till) yield return null; } yield return Staff.Look(v[1]); }
        /// <summary>Looks online now, even if that was only a moment ago.</summary>
        internal static IEnumerator Renew() { lookedAt = -9999; yield return Party.Refresh(); }
        /// <summary>Somebody joined: make sure we know about the newest bans.</summary>
        internal static void Soon() { if (!Fresh && Party.Allowed && Main.I) Main.I.StartCoroutine(Party.Refresh()); }

        // ---------- only for the owner: changing the list
        public static bool todo; public static string state = ""; static bool busy; static float tryAt; internal static string session; static readonly List<Entry> pending = new List<Entry>(); static Task<string> signing; static string signText; static bool resign; static long above;
        public static string Name(Entry e) => e.by >= 0 || e.plain ? Staff.Name(e) : Owner.Box == null ? "?" : Crypt.Unlock(Owner.Box, "n" + e.a, e.who) ?? "?";
        /// <summary>Bans somebody for some seconds, or forever with 0.</summary>
        public static void Ban(string uid, string name, long secs, int why) { if (!Owner.Is || string.IsNullOrEmpty(uid) || uid == Save.D.uid) return; string a = Mark(uid); Put(new Entry { a = a, b = Owner.DeviceOf(uid), who = Crypt.Lock(Owner.Box, "n" + a, Social.Clean(name)), till = secs <= 0 ? 0 : Now + secs, at = Now, why = why }); }
        public static void Lift(Entry e) { if (Owner.Is) Put(new Entry { a = e.a, b = e.b, who = Own(e), till = e.till, at = Math.Max(Now, e.at + 1), why = e.why, off = true }); }
        static string Own(Entry e) => e.by < 0 ? e.who : Crypt.Lock(Owner.Box, "n" + e.a, Name(e));
        /// <summary>A moderator has to go, but this ban of theirs stays: the owner takes it over.</summary>
        internal static void Adopt(Entry e) { if (Owner.Is) Put(new Entry { a = e.a, b = e.b, who = Own(e), till = e.till, at = e.at, why = e.why }); }
        /// <summary>Opens the owner's way onto the shelf, once per start.</summary>
        internal static IEnumerator Key() { if (session != null) yield break; string v = null; yield return Party.Take("vault", x => v = x); session = string.IsNullOrEmpty(v) ? null : Crypt.Unlock(Owner.Box, "vault", v); }
        static void Put(Entry e) { pending.RemoveAll(x => x.a == e.a); pending.Add(e); tryAt = 0; changes++; }
        internal static void Tick()
        {
            if (check != null && check.IsCompleted) { bool ok = !check.IsFaulted && check.Result; check = null; if (Main.testing && !ok) Tests.Say("BANS false list from " + offer.from + " thrown away"); if (ok && StampOf(offer.t) > stamp) Use(offer.t, offer.g, offer.from); if (more) { more = false; Offer(next.t, next.g, next.from); } }
            if (tell && Run.phase == Phase.Camp && !Loading.On && !UI.PanelOpen) { tell = false; var e = Mine; if (e != null) Tell(e); }
            // a banned host goes home by themself, and the others stay together with the same code. Only if they stay, we go
            float now = Time.unscaledTime; if (leaveAt > 0 && now > leaveAt) { leaveAt = -1; if (HostBanned) Party.Alone("The host of this game is banned"); }
            if (Owner.Is)
            {
                if (signing == null && (pending.Count > 0 || resign)) { var l = Merge(list, pending); long s = Math.Max(Now, Math.Max(stamp, above) + 1); signText = Compose(l, s); while (signText.Length > Big && l.Count > 1) { l.RemoveRange(l.Count - 1 - l.Count / 20, 1 + l.Count / 20); signText = Compose(l, s); } pending.Clear(); resign = false; var m = Encoding.UTF8.GetBytes(Head + signText); var k = Owner.Seed; signing = Task.Run(() => Convert.ToBase64String(Crypt.Sign(k, m))); }
                if (signing != null && signing.IsCompleted) { var q = signing; signing = null; if (!q.IsFaulted) { todo = true; tryAt = 0; state = Party.Allowed ? "Saving online..." : "Only on this headset. Turn on online play first"; Use(signText, q.Result, -1); } }
                if (todo && !busy && signing == null && pending.Count == 0 && check == null && Party.Allowed && now > tryAt) { tryAt = now + 25; Main.I.StartCoroutine(Sync()); }
            }
            if (now - lookedAt > 600 && Party.Allowed && Net.Online && !Net.joining && !busy) { lookedAt = now; Main.I.StartCoroutine(Party.Refresh()); }
        }
        /// <summary>Puts the list online. If my other headset changed it in the meantime, both changes count.</summary>
        static IEnumerator Sync()
        {
            busy = true; try
            {
                state = "Saving online..."; changes++; string v = null; yield return Party.Take("bans", x => v = x); if (v == null) { state = "No internet. I will try again"; changes++; yield break; }
                if (Split(v, out var t, out var g) && StampOf(t) != stamp)
                {
                    var s = Sig(g); var m = Encoding.UTF8.GetBytes(Head + t); var k = Owner.Open; var q = Task.Run(() => s != null && Crypt.Check(k, m, s)); while (!q.IsCompleted) yield return null;
                    if (!q.IsFaulted && q.Result) { bool add = false; foreach (var e in Parse(t)) { var o = list.Find(x => x.a == e.a); if (o == null && (e.On || Now - Math.Max(e.at, e.till) < 86400 * 80) || o != null && e.at > o.at) { pending.Add(e); add = true; } } if (add || StampOf(t) >= stamp) { above = StampOf(t); resign = true; tryAt = 0; yield break; } }
                }
                yield return Key(); if (session == null) { state = "The online list does not open. I will try again"; changes++; yield break; }
                string sent = Whole; long c = 0; yield return Party.Store(session, "bans", sent, x => c = x); if (c is >= 200 and < 300) { if (sent == Whole) { todo = false; Keep(); state = "Saved online. Every game knows it"; } } else { state = c == 0 ? "No internet. I will try again" : "Online saving did not work (" + c + "). I will try again"; if (c == 401 || c == 403) session = null; } changes++; if (Main.testing) Tests.Say("BANS online " + c);
            }
            finally { busy = false; }
        }
    }

    public static partial class Party
    {
        const string Cloud = "https://cloud-save.services.api.unity.com/v1/data/projects/"; static string into = "";
        [Serializable] class Item { public string key = "", value = ""; }
        [Serializable] class Items { public Item[] results = new Item[0]; }
        static string Shelf => Cloud + Project + "/players/" + Owner.Board + "/public/items";
        /// <summary>How we are connected with the host. The owner signs it too, so a signature is useless in any other game.</summary>
        internal static string Way(bool far) => far ? "r:" + (Net.IsHost ? relay : into) : "lan";
        internal static void Say(string s) { say = s; Ping(); }
        /// <summary>Reads something that the owner put online for everybody. Null means: no answer.</summary>
        internal static IEnumerator Take(string key, Action<string> got) { var r = new Reply(); yield return Call("GET", Shelf + "?keys=" + key, null, r); if (!r.Ok) { got(r.code == 404 ? "" : null); yield break; } var l = From<Items>(r.text).results; got(l != null && l.Length > 0 ? l[0].value : ""); }
        /// <summary>Writes it. Only somebody with the owner's key for the shelf can do that.</summary>
        internal static IEnumerator Store(string session, string key, string value, Action<long> done)
        {
            yield return Store(session, Owner.Board, key, value, null, done);
        }
        /// <summary>Signs in if needed and gets the newest ban list.</summary>
        internal static IEnumerator Refresh() { yield return SignIn(new Reply()); }
    }
}
