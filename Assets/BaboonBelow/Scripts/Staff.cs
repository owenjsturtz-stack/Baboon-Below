using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The owner's five moderators. The owner signs a roster with five rooms, and whoever types the code of a room first looks after
    /// it. A moderator can send players home, ban them and take their own bans back, nothing else. The owner is out of their reach:
    /// every headset checks that for itself, so not even a changed game can ban the owner. (How it travels is in Roster.cs.)
    /// </summary>
    public static partial class Staff
    {
        public const int Rooms = 5, Len = 12; const int Everyone = 255;
        /// <summary>The room I look after, 0 to 4, or -1.</summary>
        public static int Mine = -1; public static bool Is => Mine >= 0;
        /// <summary>Goes up whenever a name, a room or a right changes, so signs and boards know when to look again.</summary>
        public static int changes; static float tryTill;
        /// <summary>A code is being checked right now.</summary>
        public static bool Trying => Time.unscaledTime < tryTill;
        public static bool Claimed(int r) => slot[r].state == 2 || note[r] != null;
        /// <summary>What stands above a door: the name its moderator chose, or ROOM 1 to ROOM 5 while nobody has it.</summary>
        public static string Sign(int r) => note[r] != null && note[r].sign != "" ? note[r].sign : "ROOM " + (r + 1);
        /// <summary>Who may walk into a room: its own moderator and the owner.</summary>
        public static bool May(int r) => Owner.Is || Mine == r; public static bool May(Player p, int r) => p.local ? May(r) : p.owner || p.staff == r;

        // ---------- using a code
        /// <summary>The secrets of a moderator. They never leave this headset.</summary>
        sealed class Keys { public int room, gen; public byte[] seed, box; public string token = "", pub = "", mark = "", dev = "", cert = ""; public bool sure; }
        static Keys my; static int wrong; static float waitTill; static string MyFile => System.IO.Path.Combine(Save.Folder, "mod.txt");
        public static string Norm(string s) { var o = new StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (Owner.Abc.IndexOf(c) >= 0 && o.Length < Len) o.Append(c); return o.ToString(); }
        static byte[][] Derive(string c) => Owner.Derive(c, "Baboon Below room 1|"); static string Vault(int r, int g) => "vault|" + (r + 1) + "|" + g; static string Label(int r, Slot s) => "code|" + (r + 1) + "|" + s.gen + "|" + s.shelf;
        /// <summary>Types a code at a door. The answer is null when it worked, or a short reason for the player.</summary>
        public static void Try(int room, string code, Action<string> done)
        {
            string c = Norm(code); float w = waitTill - Time.unscaledTime; string no = room < 0 || room >= Rooms ? "There is no such room" : Owner.Is ? "You are the owner. Every door opens for you" : Is ? "You already have room " + (Mine + 1) : Trying ? "One moment, I am still checking" : w > 0 ? "Too many wrong codes. Wait " + Mathf.CeilToInt(w) + " seconds" : c.Length != Len ? "A code has " + Len + " letters and numbers" : !Party.Allowed ? "Allow online play at the Code Machine first" : Bans.Mine != null ? Bans.Short(Bans.Mine) : null;
            if (no != null || !Main.I) { done?.Invoke(no ?? "Not now"); return; } tryTill = Time.unscaledTime + 60; changes++; Main.I.StartCoroutine(Try_(room, c, done));
        }
        static IEnumerator Try_(int r, string c, Action<string> done) { string no = "The online service does not answer right now"; yield return Claim_(r, c, x => no = x); tryTill = 0; changes++; if (Main.testing) Tests.Say("STAFF code at door " + (r + 1) + ": " + (no ?? "it is mine")); done?.Invoke(no); }
        /// <summary>A code counts once. The first claim that lies on the room's shelf wins, and the service only lets one of two people write it.</summary>
        static IEnumerator Claim_(int r, string c, Action<string> say)
        {
            var job = Task.Run(() => Derive(c)); string no = null; yield return Party.Ready(x => no = x); if (no != null) { say(no); yield break; }
            string[] v = null; string wl = null; yield return Party.Take(Owner.Board, (x, l) => v = x, "mods"); if (v == null) { say(Party.NoNet); yield break; } Offer(0, v[0], -1); yield return Quiet(8); while (!job.IsCompleted) yield return null; if (job.IsFaulted || stamp == 0) { say("The moderator rooms are not open yet"); yield break; }
            byte[] cs = job.Result[0], cb = job.Result[1]; string open = Crypt.Hex(job.Result[2]); int j = Array.FindIndex(slot, x => x.open == open); if (j < 0) { if (++wrong >= 5) waitTill = Time.unscaledTime + Mathf.Min(300, 30 * (wrong - 4)); say("That code is wrong"); yield break; } if (j != r) { say("That code belongs to room " + (j + 1)); yield break; } wrong = 0;
            // was somebody here before me?
            var s = slot[r]; string tk = Crypt.Unlock(cb, Vault(r, s.gen), s.vault); if (tk == null) { say("This room does not open right now. Ask the owner"); yield break; } v = null; yield return Party.Take(s.shelf, (x, l) => { v = x; wl = l; }, "room"); if (v == null) { say(Party.NoNet); yield break; } if (v[0].StartsWith("BR1|")) { Offer(r + 1, v[0], -1); yield return Quiet(8); } if (slot[r].gen != s.gen) { say("The owner just changed this room. Ask for the new code"); yield break; }
            var k = my != null && !my.sure && my.room == r && my.gen == s.gen ? my : null; if (Claimed(r) && (k == null || k.pub != Key(r))) { say("This code was already used"); yield break; } bool back = Claimed(r);
            if (!back)
            {
                k ??= new Keys { room = r, gen = s.gen, box = cb, token = tk, seed = Fresh32(), mark = Bans.Mark(Save.D.uid), dev = Bans.Device }; var q = new Note { room = r, gen = s.gen, stamp = Math.Max(Bans.Now, 1), sign = Social.Clean(Save.D.name), mark = k.mark, dev = k.dev };
                var sg = Task.Run(() => { k.pub = q.pub = Crypt.Hex(Crypt.Public(k.seed)); k.cert = q.cert = Crypt.Hex(Crypt.Sign(cs, Cert(q))); Seal(q, k.seed); }); while (!sg.IsCompleted) yield return null; if (sg.IsFaulted) { say("That did not work. Please try again"); yield break; }
                // if the answer gets lost on the way, the same code still works on this headset
                my = k; KeepMe(); long a = 0; yield return Party.Store(tk, s.shelf, "room", q.whole, wl, x => a = x); if (a == 409) { my = null; Forget(); say("This code was already used"); yield break; } if (a < 200 || a >= 300) { say(a == 0 ? Party.NoNet : "The online service does not answer right now"); yield break; }
                v = null; yield return Party.Take(s.shelf, (x, l) => v = x, "room"); if (v == null) { say(Party.NoNet); yield break; } if (v[0] != q.whole) { say("This code was already used"); yield break; } UseNote(q, -4);
            }
            my = k; k.sure = true; Mine = r; KeepMe(); if (Save.D.friends.blocked.RemoveAll(b => IsOwner(b.uid)) > 0) Save.Dirty(); Fill(); if (note[r] != null) { kept = note[r].stamp; Pass(r + 1, -3); } helloAt = Time.unscaledTime; state = "Saved online. Every game knows it"; changes++; say(null);
        }
        static byte[] Fresh32() { var r = new byte[32]; Buffer.BlockCopy(Crypt.Fresh(), 0, r, 0, 16); Buffer.BlockCopy(Crypt.Fresh(), 0, r, 16, 16); return r; }
        static void KeepMe() { try { System.IO.Directory.CreateDirectory(Save.Folder); System.IO.File.WriteAllText(MyFile, string.Join("\n", my.room, my.gen, Crypt.Hex(my.seed), Crypt.Hex(my.box), my.token, my.pub, my.mark, my.dev, my.cert, my.sure ? "mine" : "trying")); } catch (Exception e) { Debug.Log("Moderator file: " + e.Message); } }
        static void Forget() { try { if (System.IO.File.Exists(MyFile)) System.IO.File.Delete(MyFile); } catch (Exception e) { Debug.Log("Moderator file: " + e.Message); } }
        static void LoadMe() { my = null; Mine = -1; try { if (!System.IO.File.Exists(MyFile)) return; var l = System.IO.File.ReadAllText(MyFile).Split('\n'); if (l.Length < 10) return; my = new Keys { room = Mathf.Clamp(int.Parse(l[0]), 0, Rooms - 1), gen = int.Parse(l[1]), seed = Crypt.UnHex(l[2]), box = Crypt.UnHex(l[3]), token = l[4], pub = l[5], mark = l[6], dev = l[7], cert = l[8], sure = l[9].Trim() == "mine" }; if (my.seed?.Length != 32 || my.box == null) my = null; else if (my.sure) Mine = my.room; } catch (Exception e) { my = null; Debug.Log("Moderator file: " + e.Message); } }

        // ---------- what a moderator can do
        /// <summary>The bans I made myself. The names in here can be read.</summary>
        public static readonly List<Bans.Entry> mine = new List<Bans.Entry>(); public static string state = ""; static bool dirty; static string mySign = ""; static Task<Note> writing; static long kept; static bool storing; static float storeAt; static readonly Dictionary<string, string> devs = new Dictionary<string, string>();
        /// <summary>Never the owner, never another moderator, never yourself.</summary>
        public static bool MayTouch(Player p) => Is && p != null && !p.local && !p.owner && p.staff < 0 && !Guard(Bans.Mark(p.uid));
        /// <summary>Sends somebody home for ten minutes. The host does it, after checking who asks.</summary>
        public static void Home(Player p) { if (MayTouch(p) && Net.Online) Net.All(Msg(Everyone, Sub.Home).B(p.id)); }
        /// <summary>Bans somebody for some seconds, or forever with 0.</summary>
        public static void Ban(string uid, string name, long secs, int why)
        {
            if (!Is || note[Mine] == null || string.IsNullOrEmpty(uid) || uid == Save.D.uid || Player.All.Exists(p => p.uid == uid && (p.owner || p.staff >= 0))) return; string a = Bans.Mark(uid); if (Guard(a)) return; if (!devs.TryGetValue(uid, out var d) || Guard(d)) d = ""; long at = Bans.Now; var o = Bans.list.Find(e => e.a == a); if (o != null) at = Math.Max(at, o.at + 1);
            mine.RemoveAll(e => e.a == a); mine.Insert(0, new Bans.Entry { a = a, b = d, who = Social.Clean(name), till = secs <= 0 ? 0 : Bans.Now + secs, at = at, why = Mathf.Clamp(why, 0, Bans.Why.Length - 1), by = Mine, plain = true }); if (mine.Count > Most) mine.RemoveRange(Most, mine.Count - Most); Change();
        }
        /// <summary>Takes one of my own bans back.</summary>
        public static void Lift(Bans.Entry e) { if (Is && e != null && note[Mine] != null && mine.RemoveAll(x => x.a == e.a) > 0) Change(); }
        /// <summary>Changes the sign above my own door.</summary>
        public static void Rename(string s, Action<string> done) { string no = !Is ? "This is not your room" : string.IsNullOrWhiteSpace(s) ? "Write a name first" : Words.Bad(s) ? "Please choose a different name" : note[Mine] == null ? "One moment, please try again" : null; if (no == null) { mySign = Social.Clean(s); Change(); } done?.Invoke(no); }
        /// <summary>Gives the room up on this headset. The code is used, so coming back needs a new one from the owner.</summary>
        public static void LogOut() { if (!Is) return; Out(); UI.Toast("LOGGED OUT", "This headset has no moderator powers any more", 4, new Color(1, .75f, .5f)); }
        static void Out() { Mine = -1; my = null; Forget(); mine.Clear(); devs.Clear(); dirty = false; state = ""; changes++; if (Net.Online) Net.Others(Msg(Everyone, Sub.Claim).B(0).S(0).B(Save.D.badge)); }
        static void Change() { dirty = true; storeAt = 0; changes++; Bans.changes++; }
        /// <summary>My own list, out of what I signed myself.</summary>
        static void Fill() { if (!Is || note[Mine] == null || my == null || note[Mine].pub != my.pub) return; var q = note[Mine]; mySign = q.sign; mine.Clear(); foreach (var e in q.bans) mine.Add(new Bans.Entry { a = e.a, b = e.b, who = Social.Clean(Crypt.Unlock(my.box, "n" + e.a, e.who) ?? "Baboon"), till = e.till, at = e.at, why = e.why, by = Mine, plain = true }); Tidy(); }
        /// <summary>What is over, or what the owner has decided differently, leaves my list.</summary>
        internal static void Tidy() { if (mine.Count > 0 && mine.RemoveAll(e => !Counts(e)) > 0) changes++; }
        /// <summary>Signs what changed, shows it to everybody here and puts it on the shelf.</summary>
        static void Work(float now)
        {
            if (dirty && writing == null && note[Mine] != null)
            {
                dirty = false; var k = my; var q = new Note { room = k.room, gen = k.gen, stamp = Math.Max(Bans.Now, note[Mine].stamp + 1), sign = mySign, pub = k.pub, mark = k.mark, dev = k.dev, cert = k.cert }; foreach (var e in mine) if (e.On) q.bans.Add(new Bans.Entry { a = e.a, b = e.b, who = Crypt.Lock(k.box, "n" + e.a, e.who), till = e.till, at = e.at, why = e.why, by = Mine }); writing = Task.Run(() => { Seal(q, k.seed); return q; });
            }
            if (note[Mine] == null || storing || writing != null || dirty) return; if (note[Mine].stamp > kept && now > storeAt) { if (!Party.Allowed) state = "Only on this headset. Turn on online play first"; else { storeAt = now + 25; Main.I.StartCoroutine(Store_()); } }
        }
        static IEnumerator Store_()
        {
            storing = true; Tell("Saving online..."); var q = note[Mine]; long c = 0; yield return Party.Store(my.token, slot[q.room].shelf, "room", q.whole, null, x => c = x); storing = false; if (!Is) yield break;
            if (c >= 200 && c < 300) { kept = q.stamp; Tell("Saved online. Every game knows it"); } else { Tell(c == 0 ? "No internet. I will try again" : "Online saving did not work (" + c + "). I will try again"); if (c == 401 || c == 403 || c == 404) lookAt = 0; } if (Main.testing) Tests.Say("STAFF note online " + c);
        }
        static void Tell(string s) { if (state != s) { state = s; changes++; } }
        /// <summary>Shows or hides my badge and tells the others. For the owner and for moderators.</summary>
        public static void Badge(bool on) { Save.D.badge = on; Save.Dirty(); changes++; if (Net.Online && !Net.joining) Net.Others(Msg(Everyone, Sub.Badge).B(on)); }

        // ---------- only for the owner
        static readonly Slot[] want = new Slot[Rooms]; static readonly List<string> wish = new List<string>(); static Task<string> signing; static string signText; static long saved = long.MaxValue; static bool busy, making, blank; static float lookAt, tryAt, makeAt; static readonly byte[][] boxes = new byte[Rooms][]; static readonly string[] codes = new string[Rooms], codeOf = new string[Rooms]; static readonly List<string> trash = new List<string>();
        static string Secret(int r) { var s = slot[r]; if (codeOf[r] != s.code) { codeOf[r] = s.code; codes[r] = Owner.Box == null || s.code == "" ? null : Crypt.Unlock(Owner.Box, Label(r, s), s.code); boxes[r] = null; } return codes[r]; }
        /// <summary>The code of a room nobody has claimed yet. Empty for everybody but the owner, and for a moment after a room was taken away.</summary>
        public static string Code(int r) { if (!Owner.Is || Claimed(r) || slot[r].state != 1) return ""; var c = Secret(r); return c == null || c.Length != Len ? "" : c.Substring(0, 4) + "-" + c.Substring(4, 4) + "-" + c.Substring(8); }
        /// <summary>Takes a room away from its moderator and makes a new code for it. It counts at once for everybody in this game, for all others as soon as they look online.</summary>
        public static void Remove(int r, bool undoBans, Action<string> done) { string no = !Owner.Is ? "Only the owner can do that" : r < 0 || r >= Rooms ? "There is no such room" : stamp == 0 ? "I have not seen the moderators yet. Turn on online play" : removing ? "One moment, please" : null; if (no != null) { done?.Invoke(no); return; } Main.I.StartCoroutine(Remove_(r, undoBans, done)); }
        static bool removing;
        static IEnumerator Remove_(int r, bool undo, Action<string> done)
        {
            removing = true; Tell("One moment..."); var s = slot[r]; string c = Secret(r), tk = null;
            // the moderator may have banned somebody a moment ago
            if (!undo && Party.Allowed && Claimed(r) && !Player.All.Exists(p => p.staff == r)) { string[] v = null; yield return Party.Take(s.shelf, (x, l) => v = x, "room"); if (v != null && v[0].StartsWith("BR1|")) { Offer(r + 1, v[0], -1); yield return Quiet(5); } }
            if (c != null) { var q = Task.Run(() => Derive(c)); while (!q.IsCompleted) yield return null; if (!q.IsFaulted) { boxes[r] = q.Result[1]; tk = Crypt.Unlock(boxes[r], Vault(r, s.gen), s.vault); } }
            if (!undo && note[r] != null) foreach (var e in note[r].bans) if (Counts(e)) Bans.Adopt(e); want[r] = new Slot { gen = slot[r].gen + 1 }; int g = want[r].gen; float till = Time.unscaledTime + 10; while (Owner.Is && slot[r].gen < g && Time.unscaledTime < till) yield return null;
            removing = false; bool ok = slot[r].gen >= g; if (ok && tk != null) trash.Add(tk); makeAt = tryAt = 0; Tell(ok ? Party.Allowed ? "Making a new code..." : "The new code comes when online play is on" : "That did not work. Please try again"); if (Main.testing) Tests.Say("STAFF room " + (r + 1) + " taken away: " + ok); done?.Invoke(ok ? null : "That did not work. Please try again");
        }
        static bool Beats(Slot a, Slot b) => a != null && (a.gen > b.gen || a.gen == b.gen && a.state > b.state);
        static bool Wanted { get { for (int i = 0; i < Rooms; i++) if (Beats(want[i], slot[i])) return true; foreach (var m in wish) if (!safe.Contains(m)) return true; return false; } }
        /// <summary>What the owner's game takes care of: its own marks, new claims, new codes, and that the newest roster lies online.</summary>
        static void Duty(float now)
        {
            if (Party.Allowed && now > lookAt && !busy) { bool open = stamp == 0; for (int i = 0; i < Rooms; i++) open |= slot[i].state == 1; lookAt = now + (open ? 90 : 300); Main.I.StartCoroutine(Bans.Renew()); } if (stamp == 0 && !blank) return;
            string a = Bans.Mark(Save.D.uid), d = Bans.Device; if (a != "" && !safe.Contains(a) && !wish.Contains(a)) wish.Add(a); if (d != "" && !safe.Contains(d) && !wish.Contains(d)) wish.Add(d);
            // this headset was banned before the owner logged in here
            foreach (var e in Bans.list) if (e.On && (e.a == a || d != "" && e.b == d)) { Bans.Lift(e); break; }
            if (signing == null && Wanted)
            {
                var l = new Slot[Rooms]; for (int i = 0; i < Rooms; i++) { l[i] = Beats(want[i], slot[i]) ? want[i] : slot[i]; want[i] = null; } var m = new List<string>(safe); foreach (var x in wish) if (!m.Contains(x)) m.Add(x); wish.Clear(); if (m.Count > MaxSafe) m.RemoveRange(0, m.Count - MaxSafe); signText = Compose(l, m, Math.Max(Bans.Now, Math.Max(stamp, saved == long.MaxValue ? 0 : saved) + 1)); var w = Encoding.UTF8.GetBytes(HeadR + signText); var k = Owner.Seed; signing = Task.Run(() => Convert.ToBase64String(Crypt.Sign(k, w)));
            }
            for (int i = 0; i < Rooms; i++) if (boxes[i] == null && opening == null && note[i] != null && note[i].bans.Count > 0 && Secret(i) != null) { string c = codes[i]; int n = i; opening = Task.Run(() => (n, Derive(c)[1])); }
            if (!Party.Allowed) { if (stamp > saved || saved == long.MaxValue) state = "Turn on online play, so that every game hears about it"; return; } if (busy || signing != null || Wanted) return;
            if (stamp > saved && now > tryAt) { tryAt = now + 25; Main.I.StartCoroutine(Upload()); return; } if (!making && now > makeAt) for (int i = 0; i < Rooms; i++) if (slot[i].state == 0) { makeAt = now + 30; Main.I.StartCoroutine(NewCode(i)); return; } if (stamp == saved && trash.Count > 0) { string t = trash[0]; trash.RemoveAt(0); Main.I.StartCoroutine(Party.Drop(t)); }
        }
        static Task<(int, byte[])> opening;
        /// <summary>Puts the roster online. If my other headset changed it in the meantime, both changes count.</summary>
        static IEnumerator Upload()
        {
            busy = true; try
            {
                Tell("Saving online..."); string[] v = null; string wl = null; yield return Party.Take(Owner.Board, (x, l) => { v = x; wl = l; }, "mods"); if (v == null) { Tell("No internet. I will try again"); yield break; } saved = StampOf(v[0]);
                if (v[0] != "" && v[0] != Whole) { Offer(0, v[0], -1); yield return Quiet(8); if (Wanted || StampOf(v[0]) >= stamp) { tryAt = 0; yield break; } }
                yield return Bans.Key(); if (Bans.session == null) { Tell("The online list does not open. I will try again"); yield break; } long s = stamp, c = 0; yield return Party.Store(Bans.session, Owner.Board, "mods", Whole, wl, x => c = x);
                if (c >= 200 && c < 300) { saved = s; Tell("Saved online. Every game knows it"); } else if (c == 409) tryAt = Time.unscaledTime + 1; else { Tell(c == 0 ? "No internet. I will try again" : "Online saving did not work (" + c + "). I will try again"); if (c == 401 || c == 403) Bans.session = null; } if (Main.testing) Tests.Say("STAFF roster online " + c);
            }
            finally { busy = false; }
        }
        /// <summary>A free room gets its own place online and a code that only the owner can read.</summary>
        static IEnumerator NewCode(int i)
        {
            making = true; try
            {
                int g = slot[i].gen; string id = null, tk = null; yield return Party.NewShelf((x, y) => { id = x; tk = y; }); if (id == null) { Tell("No internet. The new code comes later"); yield break; } var f = Crypt.Fresh(); var o = new StringBuilder(); for (int k = 0; k < Len; k++) o.Append(Owner.Abc[f[k] & 31]); string c = o.ToString(); var q = Task.Run(() => Derive(c)); while (!q.IsCompleted) yield return null; if (q.IsFaulted || !Owner.Is || slot[i].gen != g || slot[i].state != 0) yield break;
                var n = new Slot { gen = g, state = 1, shelf = id, open = Crypt.Hex(q.Result[2]), vault = Crypt.Lock(q.Result[1], Vault(i, g), tk) }; n.code = Crypt.Lock(Owner.Box, Label(i, n), c); want[i] = n; if (Main.testing) Tests.Say("STAFF room " + (i + 1) + " has a new code");
            }
            finally { making = false; }
        }
    }
}
