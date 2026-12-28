using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>
    /// The moderators' papers: how they look, how they get from headset to headset, and how a moderator is recognised.
    /// The owner signs the roster, a moderator signs the note of their own room. Both lie online for everybody to read, every headset
    /// keeps a copy, and players hand the newest ones to each other, so it works on one Wi-Fi without internet too.
    /// </summary>
    public static partial class Staff
    {
        /// <summary>One room on the roster. State: 0 no code yet, 1 the code waits for somebody, 2 the owner has seen who took it.</summary>
        sealed class Slot { public int gen, state; public string shelf = "", open = "", vault = "", code = "", pub = "", mark = "", dev = ""; }
        /// <summary>What a moderator says about their own room: the sign above the door and their bans.</summary>
        sealed class Note { public int room, gen; public long stamp; public string sign = "", pub = "", mark = "", dev = "", cert = "", whole = "", open = ""; public List<Bans.Entry> bans = new List<Bans.Entry>(); }
        /// <summary>What we know about somebody who says that they are a moderator.</summary>
        public sealed class Card { internal int room = -1, sure = -1, load; internal byte[] ask; internal float askAt, haveAt, devAt, loadAt; internal string key = ""; internal bool knows, again; }
        const string HeadR = "BB mods v1\n", HeadN = "BB room v1\n"; const int Most = 100, MaxSafe = 40, Big = 24000;
        static Slot[] slot = Blank(); static readonly Note[] note = new Note[Rooms]; static List<string> safe = new List<string>(); static long stamp; static string text = "", sig = ""; static string Whole => text + "\n" + sig;
        static Slot[] Blank() { var l = new Slot[Rooms]; for (int i = 0; i < Rooms; i++) l[i] = new Slot(); return l; }
        static bool Hex(string s, int n) { if (s == null || s.Length != n) return false; foreach (char c in s) if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return false; return true; }

        // ---------- as text.  Roster: BM1|stamp|safe marks|room;room;room;room;room   Note: BR1|room|gen|stamp|sign|key|player|device|certificate|bans
        static long StampOf(string w) { var p = (w ?? "").Split('|'); return p.Length > 3 && long.TryParse(p[0] == "BM1" ? p[1] : p[0] == "BR1" ? p[3] : "", out long s) ? s : 0; }
        static string Compose(Slot[] l, List<string> m, long s) => "BM1|" + s + "|" + string.Join(",", m) + "|" + string.Join(";", Array.ConvertAll(l, x => string.Join(",", x.gen, x.state, x.shelf, x.open, x.vault, x.code, x.pub, x.mark, x.dev)));
        static bool ReadRoster(string t, out long s, out List<string> m, out Slot[] l)
        {
            m = new List<string>(); l = Blank(); s = StampOf(t); var p = t.Split('|'); if (s <= 0 || p.Length != 4 || p[0] != "BM1") return false; foreach (var x in p[2].Split(',')) if (Hex(x, 16) || Hex(x, 20)) m.Add(x); var q = p[3].Split(';'); if (q.Length != Rooms) return false;
            for (int i = 0; i < Rooms; i++) { var f = q[i].Split(','); if (f.Length != 9 || !int.TryParse(f[0], out int g) || !int.TryParse(f[1], out int st)) return false; l[i] = new Slot { gen = g, state = st, shelf = f[2], open = f[3], vault = f[4], code = f[5], pub = f[6], mark = f[7], dev = f[8] }; } return true;
        }
        static Note ReadNote(string t)
        {
            var p = t.Split('|'); if (p.Length != 10 || p[0] != "BR1" || !int.TryParse(p[1], out int n) || n < 1 || n > Rooms || !int.TryParse(p[2], out int g) || !Hex(p[5], 64) || !Hex(p[6], 16) || p[7] != "" && !Hex(p[7], 20) || !Hex(p[8], 128)) return null;
            return new Note { room = n - 1, gen = g, stamp = StampOf(t), sign = p[4] == "" ? "" : Social.Clean(p[4]), pub = p[5], mark = p[6], dev = p[7], cert = p[8], bans = Bans.Entries(p[9], n - 1, Most) };
        }
        /// <summary>Puts my signature under a note.</summary>
        static void Seal(Note q, byte[] seed) { var o = new StringBuilder(string.Join("|", "BR1", q.room + 1, q.gen, q.stamp, q.sign, q.pub, q.mark, q.dev, q.cert)).Append('|'); Bans.Write(o, q.bans); string t = o.ToString(); q.whole = t + "\n" + Convert.ToBase64String(Crypt.Sign(seed, Encoding.UTF8.GetBytes(HeadN + t))); }
        /// <summary>What a code signs when it is used: from now on the room belongs to this key.</summary>
        static byte[] Cert(Note q) => Encoding.UTF8.GetBytes("BB claim v1|" + (q.room + 1) + "|" + q.gen + "|" + q.pub + "|" + q.mark + "|" + q.dev);
        /// <summary>The key of the moderator who has this room today.</summary>
        static string Key(int r) => slot[r].state == 2 ? slot[r].pub : note[r]?.pub ?? "";

        // ---------- whom a moderator's ban can reach
        /// <summary>The owner's own devices and the moderators themselves. No moderator can do anything to them.</summary>
        static bool Guard(string m) { if (string.IsNullOrEmpty(m)) return false; if (safe.Contains(m)) return true; for (int i = 0; i < Rooms; i++) if (slot[i].mark == m || slot[i].dev == m || note[i] != null && (note[i].mark == m || note[i].dev == m)) return true; return false; }
        /// <summary>The owner is out of reach, on every device the owner ever used and wherever we recognise them.</summary>
        internal static bool IsOwner(string uid) { if (string.IsNullOrEmpty(uid)) return false; if (safe.Contains(Bans.Mark(uid))) return true; foreach (var p in Player.All) if (p.uid == uid && (p.local ? Owner.Is : p.owner)) return true; return false; }
        /// <summary>A moderator's word counts until the owner says something newer about the same player.</summary>
        static bool Counts(Bans.Entry e) { if (!e.On || Guard(e.a) || e.at > Math.Max(Bans.Now, stamp) + 172800) return false; foreach (var o in Bans.list) if (o.a == e.a && o.at >= e.at) return false; return true; }
        /// <summary>The longest ban a moderator of today has given to this player or this headset.</summary>
        internal static Bans.Entry Word(string a, string b) { if (Guard(a) || Guard(b)) return null; Bans.Entry best = null; foreach (var q in note) if (q != null) foreach (var e in q.bans) if ((e.a == a || b != "" && e.b == b) && (best == null || best.till != 0 && (e.till == 0 || e.till > best.till)) && Counts(e)) best = e; return best; }
        /// <summary>All bans of the moderators that count, for the owner's list.</summary>
        internal static void Collect(List<Bans.Entry> l) { foreach (var q in note) if (q != null) foreach (var e in q.bans) if (Counts(e) && !l.Exists(x => x.a == e.a)) l.Add(e); }
        /// <summary>The name on a ban. Only the moderator who wrote it and the owner can read it.</summary>
        internal static string Name(Bans.Entry e) { if (e.plain) return e.who; var k = e.by == Mine && my != null ? my.box : Owner.Is ? boxes[e.by] : null; return k == null ? "?" : Social.Clean(Crypt.Unlock(k, "n" + e.a, e.who) ?? "?"); }
        static readonly Dictionary<string, float> home = new Dictionary<string, float>();
        /// <summary>A moderator sent this player home a moment ago.</summary>
        public static bool SentHome(string uid) => home.TryGetValue(uid, out float t) && Time.unscaledTime < t && !IsOwner(uid);

        // ---------- papers from somewhere. They wait here until their signatures are checked, one after the other
        sealed class Paper { public int kind, from; public bool all; public string t, g; public Note q; }
        static readonly List<Paper> inbox = new List<Paper>(); static Paper open; static Task<bool> check; static bool Idle => check == null && inbox.Count == 0;
        static IEnumerator Quiet(float s) { float t = Time.unscaledTime + s; while (!Idle && Time.unscaledTime < t) yield return null; }
        /// <summary>Somebody shows us a roster (0) or the note of a room (1 to 5). From: number of the player, -1 the internet, -2 our own memory.</summary>
        static void Offer(int kind, string w, int from, bool all = false) { if (string.IsNullOrEmpty(w) || w.Length > Big || inbox.Count > 14 || !Bans.Split(w, out var t, out var g) || inbox.Exists(p => p.t == t && p.g == g)) return; inbox.Add(new Paper { kind = kind, from = from, all = all, t = t, g = g }); }
        static void Inbox()
        {
            if (check != null) { if (!check.IsCompleted) return; bool ok = !check.IsFaulted && check.Result; check = null; var p = open; if (Main.testing && !ok) Tests.Say("STAFF false paper " + p.kind + " from " + p.from + " thrown away"); if (ok) { if (p.kind == 0) UseRoster(p.t, p.g, p.from, p.all); else UseNote(p.q, p.from, p.all); if (p.from >= 0) { var o = Player.Get(p.from); if (o != null) o.card.again = true; } } }
            while (check == null && inbox.Count > 0) { open = inbox[0]; inbox.RemoveAt(0); check = Check(open); }
        }
        static Task<bool> Check(Paper p)
        {
            var g = Bans.Sig(p.g); if (g == null) return null; if (p.kind == 0) { if (StampOf(p.t) <= stamp && !(Owner.Is && p.from == -1 && p.t != text)) return null; var w = Encoding.UTF8.GetBytes(HeadR + p.t); var o = Owner.Open; return Task.Run(() => Crypt.Check(o, w, g)); }
            var q = ReadNote(p.t); if (q == null || q.room != p.kind - 1 || !News(q, p.from)) return null; p.q = q; q.whole = p.t + "\n" + p.g; q.open = slot[q.room].open; bool free = slot[q.room].state == 1; byte[] c = Cert(q), m = Encoding.UTF8.GetBytes(HeadN + p.t); return Task.Run(() => (!free || Crypt.Check(Crypt.UnHex(q.open), c, Crypt.UnHex(q.cert))) && Crypt.Check(Crypt.UnHex(q.pub), m, g));
        }
        static bool Fits(Note q) { var s = slot[q.room]; return q.gen == s.gen && (s.state == 2 ? q.pub == s.pub : s.state == 1 && (q.open == "" || q.open == s.open)); }
        /// <summary>From the moderator of today, and newer than what we have? While a code is still fresh, only the shelf itself may name somebody else.</summary>
        static bool News(Note q, int from) { if (!Fits(q) || q.stamp > Math.Max(Bans.Now, stamp) + 172800) return false; var o = note[q.room]; return o == null || (o.pub == q.pub ? q.stamp > o.stamp : from == -1 && slot[q.room].state == 1); }
        static void UseRoster(string t, string g, int from, bool all = false)
        {
            if (!ReadRoster(t, out long s, out var m, out var l)) return;
            // the owner has two headsets: whatever the other one did counts too, whichever of them was later
            if (Owner.Is) { bool old = s <= stamp; var x = old ? l : slot; var y = old ? slot : l; for (int i = 0; i < Rooms; i++) if (Beats(x[i], y[i]) && !Beats(want[i], x[i])) want[i] = x[i]; foreach (var k in old ? m : safe) if (!(old ? safe : m).Contains(k) && !wish.Contains(k)) wish.Add(k); } if (s <= stamp) return;
            stamp = s; text = t; sig = g; safe = m; slot = l; blank = false; for (int i = 0; i < Rooms; i++) if (note[i] != null && !Fits(note[i])) note[i] = null; changes++; Bans.changes++; if (Main.testing) Tests.Say("STAFF roster from " + from + ", " + Array.FindAll(l, x => x.state == 2).Length + " rooms taken, " + m.Count + " safe marks");
            if (Is && (slot[Mine].gen > my.gen || slot[Mine].gen == my.gen && slot[Mine].state == 2 && slot[Mine].pub != my.pub)) Lost(); if (from != -2) { Keep(); if (!all) Pass(0, from); } Rights(); Tidy(); Bans.Enforce();
        }
        static void UseNote(Note q, int from, bool all = false)
        {
            if (!News(q, from)) return; note[q.room] = q; changes++; Bans.changes++; if (Main.testing) Tests.Say("STAFF room " + (q.room + 1) + " says '" + q.sign + "' with " + q.bans.FindAll(e => e.On).Count + " bans, from " + from); if (from != -2) { Keep(); if (!all && from != -4) Pass(q.room + 1, from); }
            if (Mine == q.room && my.pub != q.pub) Lost(); else if (Mine == q.room && from != -3) Fill(); if (Owner.Is && from >= 0 && slot[q.room].state == 1) lookAt = 0; Rights(); Bans.Enforce();
        }
        static void Lost() { Out(); UI.Toast("YOUR ROOM WAS TAKEN BACK", "You are not a moderator any more", 5, new Color(1, .75f, .5f)); Snd.Ui("deny"); }

        // ---------- our own memory, and the shelves online
        static string File_ => System.IO.Path.Combine(Save.Folder, "mods.txt");
        static void Keep() { try { var o = new StringBuilder(Whole); foreach (var q in note) if (q != null) o.Append('\n').Append(q.whole); System.IO.Directory.CreateDirectory(Save.Folder); System.IO.File.WriteAllText(File_, o.ToString()); } catch (Exception e) { Debug.Log("Moderator list: " + e.Message); } }
        public static void Load()
        {
            slot = Blank(); safe = new List<string>(); stamp = 0; text = sig = state = mySign = ""; saved = kept = long.MaxValue; check = null; signing = null; writing = null; opening = null; busy = making = blank = dirty = storing = removing = false; lookAt = tryAt = makeAt = storeAt = tryTill = waitTill = slowAt = heardAt = 0; helloAt = -1; wrong = crowd = 0; wasOwner = false; inbox.Clear(); mine.Clear(); devs.Clear(); home.Clear(); wish.Clear(); trash.Clear(); proofs.Clear(); tests.Clear(); for (int i = 0; i < Rooms; i++) { note[i] = null; want[i] = null; boxes[i] = null; codes[i] = codeOf[i] = null; openAt[i] = 0; onShelf[i] = ""; }
            LoadMe(); changes++; try { if (System.IO.File.Exists(File_)) { var l = System.IO.File.ReadAllText(File_).Split('\n'); if (l.Length > 1) Offer(0, l[0] + "\n" + l[1], -2); for (int i = 2; i + 1 < l.Length; i += 2) { var q = ReadNote(l[i]); if (q != null) Offer(q.room + 1, l[i] + "\n" + l[i + 1], -2); } } } catch (Exception e) { Debug.Log("Moderator list: " + e.Message); }
        }
        static readonly float[] openAt = new float[Rooms]; static readonly string[] onShelf = new string[Rooms];
        /// <summary>The roster just came from the internet. Looks onto the shelves of the rooms too, all at once, and waits until everything is checked.</summary>
        internal static IEnumerator Look(string v)
        {
            if (string.IsNullOrEmpty(v)) { blank = stamp == 0; saved = 0; } else { saved = StampOf(v); Offer(0, v, -1); yield return Quiet(4); } float now = Time.unscaledTime; int left = 0; for (int i = 0; i < Rooms; i++) { if (slot[i].state == 0 || !Claimed(i) && !Owner.Is && now < openAt[i]) continue; openAt[i] = now + 1200; left++; Main.I.StartCoroutine(Shelf(i, () => left--)); }
            while (left > 0 && Time.unscaledTime < now + 6) yield return null; yield return Quiet(4); if (Owner.Is) for (int i = 0; i < Rooms; i++) { var s = slot[i]; var q = note[i]; if (s.state != 1 || q == null || onShelf[i] != q.pub) continue; want[i] = new Slot { gen = s.gen, state = 2, shelf = s.shelf, open = s.open, vault = s.vault, code = s.code, pub = q.pub, mark = q.mark, dev = q.dev }; if (Main.testing) Tests.Say("STAFF room " + (i + 1) + " was claimed, I write it down"); }
        }
        static IEnumerator Shelf(int i, Action done) { var s = slot[i]; string[] v = null; yield return Party.Take(s.shelf, (x, l) => v = x, "room"); if (v != null && slot[i].shelf == s.shelf) { var q = Bans.Split(v[0], out var t, out _) ? ReadNote(t) : null; onShelf[i] = q?.pub ?? ""; if (i == Mine) kept = q != null && q.pub == my.pub ? q.stamp : 0; if (q != null) Offer(i + 1, v[0], -1); } done(); }

        // ---------- handing the newest papers to each other
        enum Sub : byte { Claim, Ask, Proof, Sure, Dev, Have, Want, Paper, Home, Badge }
        static Buf Msg(int to, Sub s) => Net.Begin(Ev.Staff).B(to).B((int)s);
        static Buf Have(int to) { var b = Msg(to, Sub.Have).I((int)stamp); foreach (var q in note) b.I(q == null ? 0 : (int)q.stamp); return b; }
        static void Give(int k, int to) { string w = k == 0 ? stamp > 0 ? Whole : null : note[k - 1]?.whole; if (w == null) return; var b = Msg(to, Sub.Paper).B(k); var d = Encoding.UTF8.GetBytes(w); b.Raw(d, 0, d.Length); if (to == Everyone) Net.Others(b); else Net.To(to, b); }
        /// <summary>Hands something new to everybody here, except to the one it came from.</summary>
        static void Pass(int k, int not) { if (!Net.Online || Net.joining) return; if (Net.IsHost) { foreach (var p in Player.All) if (!p.local && p.id != not) Give(k, p.id); } else if (not < 0) { if (k == 0 ? Owner.Is : k - 1 == Mine) Give(k, Everyone); else Net.To(0, Have(0)); } }
        /// <summary>We just came into somebody's game: compare papers with the host.</summary>
        public static void Joined() => Net.To(0, Have(0));
        /// <summary>Not everything at once: the rest comes when the other side asks again.</summary>
        static void Some(int set, int to) { int n = 0; for (int k = 0; k <= Rooms && n < 20000; k++) if ((set >> k & 1) != 0) { Give(k, to); n += k == 0 ? text.Length : note[k - 1]?.whole.Length ?? 0; } }
        static bool Often(Card c) { float t = Time.unscaledTime; if (t > c.loadAt) { c.loadAt = t + 10; c.load = 0; } return ++c.load > 60; }
        static float heardAt;
        /// <summary>The owner shows the newest roster at the door, so a host who does not know this device of the owner yet lets them in.</summary>
        internal static void Hello(Buf b) { if (!Owner.Is || stamp == 0 || text.Length > 12000) { b.S(0); return; } var d = Encoding.UTF8.GetBytes(Whole); b.S(d.Length); b.Raw(d, 0, d.Length); }
        internal static void Heard(Buf b) { int n = b.S() & 0xFFFF; if (n == 0 || n > 16000 || Time.unscaledTime < heardAt) return; var w = Encoding.UTF8.GetString(b.Cut(n)); if (StampOf(w) <= stamp || !Bans.Split(w, out var t, out var g)) return; heardAt = Time.unscaledTime + 3; var s = Bans.Sig(g); if (s != null && Crypt.Check(Owner.Open, Encoding.UTF8.GetBytes(HeadR + t), s)) UseRoster(t, g, -5); }

        // ---------- being recognised by the others
        static int crowd; static bool wasOwner; static float helloAt = -1, slowAt; static readonly List<(Task<byte[]> t, int to, string way)> proofs = new List<(Task<byte[]>, int, string)>(); static readonly List<(Task<bool> t, Player p, int room, string key)> tests = new List<(Task<bool>, Player, int, string)>();
        /// <summary>What a moderator signs: one question of one player in one game. It is useless anywhere else.</summary>
        static byte[] Words_(byte[] nonce, string way, string asker, string who, int room, int gen) => Encoding.UTF8.GetBytes("BB staff v1|" + Crypt.Hex(nonce) + "|" + way + "|" + (Player.Get(0)?.uid ?? "") + "|" + asker + "|" + who + "|" + (room + 1) + "|" + gen);
        static void AskFor(Player p) { var c = p.card; float now = Time.unscaledTime; if (p.local || p.staff >= 0 || c.room < 0 || now < c.askAt || Key(c.room) == "" || c.key == Key(c.room)) return; c.askAt = now + 2.5f; c.ask = Crypt.Fresh(); var q = Msg(p.id, Sub.Ask); q.Raw(c.ask, 0, 16); Net.To(p.id, q); }
        static void Rights() { foreach (var p in Player.All) { Judge(p); AskFor(p); } }
        /// <summary>Decides for this headset whether somebody is a moderator: the key fits the room of today, and for other guests the host has checked it too.</summary>
        static void Judge(Player p)
        {
            if (p.local) return; var c = p.card; int was = p.staff; p.staff = c.room >= 0 && c.key != "" && c.key == Key(c.room) && (Net.IsHost || p.id == 0 || c.sure == c.room) ? c.room : -1; if (p.staff == was) return; changes++; if (Main.testing) Tests.Say("STAFF " + p.id + (p.staff < 0 ? " is no moderator any more" : " is the moderator of room " + (p.staff + 1))); if (p.staff < 0) return;
            Number(p); if (Net.IsHost) Net.Others(Msg(Everyone, Sub.Sure).B(p.id).B(p.staff + 1)); if (p.badge && !p.owner) { UI.Toast(p.name.ToUpper(), "is a moderator", 2.5f, new Color(.6f, .82f, 1)); Snd.Ui("friend", .4f); }
        }
        /// <summary>A moderator needs the scrambled number of our headset, like the owner does. The owner's own number stays here.</summary>
        static void Number(Player p) { p.card.devAt = Time.unscaledTime + 5; Net.To(p.id, Msg(p.id, Sub.Dev).T(Owner.Is ? "" : Bans.Device)); }
        public static void Read(Buf b, int from)
        {
            int to = b.B(); var s = (Sub)b.B(); if (to != Everyone && to != Net.me) return; var p = Player.Get(from); if (p == null) return; var c = p.card; float now = Time.unscaledTime;
            switch (s)
            {
                case Sub.Claim: { int r = b.B() - 1, g = b.S(); bool on = b.Bool(); if (p.local || r >= Rooms) break; p.badge = on; if (r != c.room) { c.room = r; c.key = ""; } Judge(p); if (r < 0) break; if (p.staff == r) { if (now > c.devAt) Number(p); break; } if (g != slot[r].gen || Key(r) == "") { if (now > c.haveAt) { c.haveAt = now + 2; Net.To(from, Have(from)); } break; } AskFor(p); break; }
                case Sub.Ask: { Cheat(from, p); if (!Is || p.local || proofs.Count > 8 || b.n - b.r < 16) break; var n = b.Cut(16); string way = Party.Way(Net.IsHost ? Net.DoorOf(from) == 1 : Net.Far); var m = Words_(n, way, p.uid, Save.D.uid, Mine, my.gen); var k = my.seed; proofs.Add((Task.Run(() => Crypt.Sign(k, m)), from, way)); break; }
                case Sub.Proof: { string way = b.T(); if (p.local || c.ask == null || c.room < 0 || b.n - b.r < 64) break; var g = b.Cut(64); string key = Key(c.room); if (key == "") break; var m = Words_(c.ask, way, Save.D.uid, p.uid, c.room, slot[c.room].gen); c.ask = null; if (!Owner.WayOk(p, way)) { if (Main.testing) Tests.Say("STAFF wrong way from " + from); break; } tests.Add((Task.Run(() => Crypt.Check(Crypt.UnHex(key), m, g)), p, c.room, key)); break; }
                case Sub.Sure: { if (from != 0 || Net.IsHost) break; var o = Player.Get(b.B()); int r = b.B() - 1; if (o != null && !o.local && r < Rooms) { o.card.sure = r; Judge(o); } break; }
                case Sub.Dev: { string d = b.T(); if (p.local) break; c.knows = true; if (Is && (d == "" || Hex(d, 20)) && p.uid != "") { if (devs.Count > 80) devs.Clear(); devs[p.uid] = d; } break; }
                case Sub.Have: { if (p.local || Often(c)) break; long l = (uint)b.I(); int give = l < stamp ? 1 : 0, ask = l > stamp ? 1 : 0; for (int i = 0; i < Rooms; i++) { long q = (uint)b.I(), h = note[i]?.stamp ?? 0; if (h > q) give |= 2 << i; else if (q > h) ask |= 2 << i; } if (give != 0) Some(give, from); if (ask != 0) Net.To(from, Msg(from, Sub.Want).B(ask)); break; }
                case Sub.Want: if (!p.local && !Often(c)) Some(b.B(), from); break;
                case Sub.Paper: { int k = b.B(); if (!p.local && k <= Rooms && !Often(c)) Offer(k, Encoding.UTF8.GetString(b.Cut(b.n - b.r)), from, to == Everyone); break; }
                case Sub.Badge: if (!p.local) p.badge = b.Bool(); break;
                case Sub.Home:
                {
                    var t = Player.Get(b.B()); if (t == null || !(p.local ? Is : p.staff >= 0) || t.staff >= 0 || t.local && Is || IsOwner(t.uid) || Guard(Bans.Mark(t.uid))) { if (Main.testing) Tests.Say("STAFF 'send home' from " + from + " ignored"); break; }
                    if (Main.testing) Tests.Say("STAFF " + from + " sends " + t.id + " home"); if (t.local && Net.IsHost) break; home[t.uid] = now + 600; if (Net.role == Net.Role.Host) Net.Kick(t.id, "A moderator sent you home"); break;
                }
            }
        }
        /// <summary>In the game of a moderator the owner can not be thrown out.</summary>
        internal static bool Shield(Player p) => Is && p != null && IsOwner(p.uid);

        // ---------- each frame
        public static void Tick(float dt)
        {
            float now = Time.unscaledTime; if (check != null || inbox.Count > 0) Inbox();
            if (signing != null && signing.IsCompleted) { var q = signing; signing = null; if (!q.IsFaulted && Owner.Is) { tryAt = 0; UseRoster(signText, q.Result, -3); } } if (writing != null && writing.IsCompleted) { var q = writing; writing = null; if (!q.IsFaulted && Is && q.Result.room == Mine) { q.Result.open = slot[Mine].open; UseNote(q.Result, -3); storeAt = 0; } } if (opening != null && opening.IsCompleted) { var q = opening; opening = null; if (!q.IsFaulted) { boxes[q.Result.Item1] = q.Result.Item2; Bans.changes++; } }
            for (int i = proofs.Count - 1; i >= 0; i--) { var q = proofs[i]; if (!q.t.IsCompleted) continue; proofs.RemoveAt(i); if (q.t.IsFaulted || !Net.Online) continue; var b = Msg(q.to, Sub.Proof).T(q.way); b.Raw(q.t.Result, 0, 64); Net.To(q.to, b); }
            for (int i = tests.Count - 1; i >= 0; i--) { var q = tests[i]; if (!q.t.IsCompleted) continue; tests.RemoveAt(i); bool ok = !q.t.IsFaulted && q.t.Result; if (Main.testing) Tests.Say("STAFF proof of " + q.p.id + " " + (ok ? "good" : "BAD")); if (!ok || Player.Get(q.p.id) != q.p || q.p.card.room != q.room) continue; q.p.card.key = q.key; Judge(q.p); }
            // somebody came or went: moderators say hello again, and the host tells everybody whom he has checked
            int c = 0; if (Net.Online && !Net.joining) foreach (var p in Player.All) c = c * 31 + p.GetHashCode(); if (c != crowd) { crowd = c; helloAt = c != 0 && Player.All.Count > 1 ? now + .5f : -1; } if (helloAt > 0 && now > helloAt) Greet(now);
            if (Owner.Is != wasOwner) { wasOwner = Owner.Is; lookAt = 0; if (wasOwner) helloAt = now; changes++; } if (now < slowAt) return; slowAt = now + .25f; if (Net.Online && !Net.joining && Idle) foreach (var p in Player.All) if (p.card.again) { p.card.again = false; Net.To(p.id, Have(p.id)); } if (pretend) return;
            if (Owner.Is) Duty(now); if (!Is) return; Work(now); if (!Owner.Is && Party.Allowed && now > lookAt) { lookAt = now + 300; Main.I.StartCoroutine(Bans.Renew()); }
        }
        static void Greet(float now)
        {
            helloAt = -1; if (!Net.Online || Net.joining) return; if (Is) { bool all = true; foreach (var p in Player.All) all &= p.local || p.card.knows; Net.Others(Msg(Everyone, Sub.Claim).B(Mine + 1).S(my.gen).B(Save.D.badge)); if (!all) helloAt = now + 8; } if (Owner.Is) Net.Others(Msg(Everyone, Sub.Badge).B(Save.D.badge)); if (Net.IsHost) foreach (var p in Player.All) if (p.staff >= 0) Net.Others(Msg(Everyone, Sub.Sure).B(p.id).B(p.staff + 1));
        }

        // ---------- only in test builds
        static bool pretend, faking; internal static bool Saved => Owner.Is ? stamp > 0 && saved == stamp && !Wanted && signing == null && !busy && !making : Is && note[Mine] != null && kept == note[Mine].stamp && !dirty && writing == null && !storing; internal static bool Taken(int r) => slot[r].state == 2;
        /// <summary>For pictures of doors, boards and menus: pretends that somebody (or I) has a room. Nothing of it leaves this game.</summary>
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void Pretend(int r, string name, bool me)
        {
            if (!pretend) { pretend = true; slot = Blank(); stamp = 1; for (int i = 0; i < Rooms; i++) { slot[i].gen = slot[i].state = 1; if (Owner.Box != null) slot[i].code = Crypt.Lock(Owner.Box, Label(i, slot[i]), "TEST" + new string((char)('A' + i), 8)); } } if (r < 0) return; note[r] = string.IsNullOrEmpty(name) ? null : new Note { room = r, gen = 1, stamp = 1, sign = Social.Clean(name) }; if (me) { Mine = note[r] == null ? -1 : r; my = note[r] == null ? null : new Keys { room = r, gen = 1, sure = true, box = new byte[32] }; } else if (Mine == r) Mine = -1; state = "Only pretending"; changes++;
        }
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")] static void Cheat(int from, Player p) { if (!faking || Is) return; Tests.Say("FAKE moderator answers " + from); var q = Msg(from, Sub.Proof).T(Party.Way(Net.IsHost ? Net.DoorOf(from) == 1 : Net.Far)); q.Raw(Crypt.Hash(Crypt.Fresh()), 0, 64); Net.To(from, q); }
        /// <summary>A cheater: without any key (claim, sure, home, paper), or a real moderator with a changed game who goes for the owner (homeowner, banowner).</summary>
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void Fake(string what, int r)
        {
            Player o = Player.All.Find(p => !p.local && p.owner) ?? Player.All.Find(p => !p.local); switch (what)
            {
                case "claim": faking = true; Net.Others(Msg(Everyone, Sub.Claim).B(r + 1).S(slot[r].gen).B(true)); break; case "sure": Net.Others(Msg(Everyone, Sub.Sure).B(Net.me).B(r + 1)); break; case "home": case "homeowner": if (o != null) Net.Others(Msg(Everyone, Sub.Home).B(o.id)); break; case "homeall": foreach (var p in Player.All) if (!p.local) Net.Others(Msg(Everyone, Sub.Home).B(p.id)); break;
                case "paper": { var k = Fresh32(); var q = new Note { room = r, gen = slot[r].gen, stamp = Bans.Now + 50, sign = "Faker", pub = Crypt.Hex(Crypt.Public(k)), mark = Bans.Mark(Save.D.uid), cert = new string('a', 128) }; foreach (var p in Player.All) if (!p.local) q.bans.Add(new Bans.Entry { a = Bans.Mark(p.uid), at = Bans.Now, who = "x" }); Seal(q, k); var d = Encoding.UTF8.GetBytes(q.whole); var b = Msg(Everyone, Sub.Paper).B(r + 1); b.Raw(d, 0, d.Length); Net.Others(b); string t = Compose(slot, new List<string>(), Bans.Now + 60); d = Encoding.UTF8.GetBytes(t + "\n" + Convert.ToBase64String(Crypt.Sign(k, Encoding.UTF8.GetBytes(HeadR + t)))); b = Msg(Everyone, Sub.Paper).B(0); b.Raw(d, 0, d.Length); Net.Others(b); break; }
                case "banowner": if (Is) { foreach (var m in safe) mine.Add(new Bans.Entry { a = m.Length == 16 ? m : Bans.Mark("x" + m), b = m.Length == 20 ? m : "", who = "Owner", at = Bans.Now, by = Mine, plain = true }); if (o != null) mine.Add(new Bans.Entry { a = Bans.Mark(o.uid), who = "Owner", at = Bans.Now, by = Mine, plain = true }); Change(); } break;
            }
            Tests.Say("FAKE " + what);
        }
    }

    public static partial class Party
    {
        [Serializable] class Laid { public string key = "", value = "", writeLock = ""; }
        [Serializable] class Rack { public Laid[] results = new Laid[0]; }
        static string On(string shelf) => Cloud + Project + "/players/" + shelf + "/public/items";
        /// <summary>Signs in. The answer is null when that worked, otherwise the reason.</summary>
        internal static IEnumerator Ready(Action<string> why) { var r = new Reply(); yield return SignIn(r); why(r.Ok ? null : r.Why); }
        /// <summary>Reads what lies on somebody's shelf, one text for every key. Null means: no answer. The second thing is the lock of the last key: a change with an old lock is refused.</summary>
        internal static IEnumerator Take(string shelf, Action<string[], string> got, params string[] keys)
        {
            if (string.IsNullOrEmpty(shelf)) { got(null, null); yield break; } var r = new Reply(); yield return Call("GET", On(shelf) + "?keys=" + string.Join("&keys=", keys), null, r); if (!r.Ok && r.code != 404) { got(null, null); yield break; }
            var l = r.Ok ? From<Rack>(r.text).results : null; var v = new string[keys.Length]; string wl = null; for (int i = 0; i < v.Length; i++) { Laid x = null; if (l != null) foreach (var q in l) if (q.key == keys[i]) x = q; v[i] = x?.value ?? ""; wl = x?.writeLock; } got(v, string.IsNullOrEmpty(wl) ? null : wl);
        }
        /// <summary>Signs in as the owner of a shelf, next to our own number.</summary>
        static IEnumerator Visit_(string session, Action<Session, long> got) { var r = new Reply(); yield return Call("POST", Auth + "authentication/session-token", "{\"sessionToken\":\"" + session + "\"}", r, false); var s = r.Ok ? From<Session>(r.text) : null; if (s != null && s.idToken == "") s = null; got(s, r.Ok ? 404 : r.code); }
        /// <summary>Writes something onto a shelf. With a lock it only works while nobody else has changed it (409).</summary>
        internal static IEnumerator Store(string session, string shelf, string key, string value, string wl, Action<long> done)
        {
            Session s = null; long c = 0; yield return Visit_(session, (x, y) => { s = x; c = y; }); if (s == null) { done(c); yield break; } string body = wl == null ? JsonUtility.ToJson(new Item { key = key, value = value }) : JsonUtility.ToJson(new Laid { key = key, value = value, writeLock = wl });
            using (var q = Ask("POST", On(shelf), body, true, 12)) { q.SetRequestHeader("Authorization", "Bearer " + s.idToken); yield return q.SendWebRequest(); done(q.result == UnityWebRequest.Result.ConnectionError ? 0 : q.responseCode); }
        }
        /// <summary>A new empty shelf. Answers with its number and the way back in.</summary>
        internal static IEnumerator NewShelf(Action<string, string> got) { var r = new Reply(); yield return Call("POST", Auth + "authentication/anonymous", "{}", r, false); var s = From<Session>(r.text); if (!r.Ok || s.idToken == "" || s.sessionToken == "") { got(null, null); yield break; } long c = 0; yield return Store(s.sessionToken, s.userId, "room", "BR0", null, x => c = x); got(c >= 200 && c < 300 ? s.userId : null, s.sessionToken); }
        /// <summary>Nobody needs this shelf any more. Everything on it gets deleted.</summary>
        internal static IEnumerator Drop(string session) { Session s = null; yield return Visit_(session, (x, y) => s = x); if (s == null) yield break; using (var q = Ask("DELETE", Auth + "users/" + s.userId, null, true, 8)) { q.SetRequestHeader("ProjectId", Project); q.SetRequestHeader("Authorization", "Bearer " + s.idToken); yield return q.SendWebRequest(); if (Main.testing) Tests.Say("WEB old shelf deleted " + q.responseCode); } }
    }
}
