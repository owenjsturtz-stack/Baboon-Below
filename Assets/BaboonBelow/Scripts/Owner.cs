using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// There is exactly one owner. Whoever knows the secret owner code can sign things, and every game checks the signature with
    /// the open half of the key. So nobody can pretend to be the owner, not even with a changed game: every headset asks for a
    /// fresh signature that is only good for this headset, this game and this moment.
    /// </summary>
    public static class Owner
    {
        public const string Abc = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; public const int Len = 20; const int Everyone = 255;
        /// <summary>This device belongs to the owner.</summary>
        public static bool Is { get; private set; }
        public static bool Trying => trying != null; public static int changes; static bool greeted;
        internal static byte[] Open = Crypt.UnHex(OwnerKey.Open), Seed, Box; internal static string Board = OwnerKey.Board;
        static Task<byte[][]> trying; static string tryCode; static Action<bool> tried; static string Home => System.IO.Path.Combine(Save.Folder, "owner.txt");

        // ---------- the secret code
        public static string Norm(string s) { var o = new StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (Abc.IndexOf(c) >= 0 && o.Length < Len) o.Append(c); return o.ToString(); }
        internal static byte[][] Derive(string c, string salt = "Baboon Below owner 1|") { var k = Encoding.UTF8.GetBytes(c); var h = Crypt.Hash(Encoding.UTF8.GetBytes(salt), k); for (int i = 0; i < 5000; i++) h = Crypt.Hash(h, k); var s = new byte[32]; Buffer.BlockCopy(h, 0, s, 0, 32); return new[] { s, Crypt.Hash(h, Encoding.UTF8.GetBytes("box")), Crypt.Public(s) }; }
        /// <summary>Checks a code in the background. The right one makes this device the owner's.</summary>
        public static void Try(string code, Action<bool> done) { string c = Norm(code); if (c.Length != Len || trying != null) { done?.Invoke(false); return; } tryCode = c; tried = done; trying = Task.Run(() => Derive(c)); changes++; }
        /// <summary>The PC can hand over the code when it starts the game on the headset, so nobody has to type it.</summary>
        static string FromPc() { try { using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var act = up.GetStatic<AndroidJavaObject>("currentActivity")) using (var it = act.Call<AndroidJavaObject>("getIntent")) return it == null ? "" : it.Call<string>("getStringExtra", "owner") ?? ""; } catch (Exception e) { Debug.Log("No start message: " + e.Message); return ""; } }
        public static void Load()
        {
            Is = greeted = false; Seed = Box = null; trying = null; crowd = 0; Off(); OwnerRoom.Reset(); signing.Clear(); checking.Clear(); met.Clear(); home.Clear(); string c = ""; if (Application.platform == RuntimePlatform.Android) c = Norm(FromPc()); if (c.Length != Len) try { if (System.IO.File.Exists(Home)) c = Norm(System.IO.File.ReadAllText(Home)); } catch (Exception e) { Debug.Log("Owner file: " + e.Message); }
            Bans.Load(); if (c.Length == Len) Try(c, null);
        }
        /// <summary>For example before somebody else gets this headset.</summary>
        public static void LogOut() { try { if (System.IO.File.Exists(Home)) System.IO.File.Delete(Home); } catch (Exception e) { Debug.Log("Owner file: " + e.Message); } Mod.Close(); if (Is && Net.Online) Net.Others(Msg(Everyone, Sub.Claim).B(2)); Hammer = false; Off(); Is = false; Seed = Box = null; changes++; UI.Toast("LOGGED OUT", "This device has no owner powers any more", 4, new Color(1, .75f, .5f)); }

        // ---------- powers
        public static bool crown = true, god, strong, fast, fly, steps; static bool hammer;
        public static bool God => Is && god; public static float Strong => Is && strong ? 10 : 1; public static float Fast => Is && fast ? 1.5f : 1; public static bool Fly => Is && fly; public static bool Steps => Is && steps;
        /// <summary>The ban hammer is in the right hand.</summary>
        public static bool Hammer { get => Is && hammer; set { if (value == hammer || !Is && value) return; hammer = value; changes++; BanHammer.Take(value); } }
        static void Off() { god = strong = fast = fly = steps = hammer = false; crown = true; moon = false; frozenTill = rainTill = worksTill = 0; }
        public static void Crown(bool on) { crown = on; changes++; if (Net.Online) Claim(); }

        // ---------- being recognised by the others
        enum Sub : byte { Claim, Ask, Proof, Sure, Stamp, Want, List, Dev, Do }
        static Buf Msg(int to, Sub s) => Net.Begin(Ev.Own).B(to).B((int)s);
        static int crowd; static float claimAt = -1; static readonly List<(Task<byte[]> t, int to, string way)> signing = new List<(Task<byte[]>, int, string)>(); static readonly List<(Task<bool> t, Player p)> checking = new List<(Task<bool>, Player)>();
        static void Claim() => Net.Others(Msg(Everyone, Sub.Claim).B(crown ? 1 : 0));
        /// <summary>What the owner signs: one question of one player in one game. It is useless anywhere else.</summary>
        static byte[] Words(byte[] nonce, string way, string asker, string owner) => Encoding.UTF8.GetBytes("BB owner v1|" + Crypt.Hex(nonce) + "|" + way + "|" + (Player.Get(0)?.uid ?? "") + "|" + asker + "|" + owner);
        internal static bool WayOk(Player p, string way) { if (Net.IsHost) return way == Party.Way(Net.DoorOf(p.id) == 1); if (p.id == 0 || Net.Far && way != "lan") return way == Party.Way(Net.Far); return way == "lan" || way.StartsWith("r:"); }
        /// <summary>We just came into somebody's game: compare ban lists with the host.</summary>
        public static void Joined() => Net.To(0, Msg(0, Sub.Stamp).T(Bans.stamp.ToString()));
        public static void Read(Buf b, int from)
        {
            int to = b.B(); var s = (Sub)b.B(); if (to != Everyone && to != Net.me) return; var p = Player.Get(from); if (p == null) return; float now = Time.unscaledTime;
            switch (s)
            {
                case Sub.Claim: { int f = b.B(); if (p.local) break; if (f == 2) { p.proven = p.sure = p.greeted = false; break; } p.crowned = f == 1; if (p.proven || now < p.askAt) break; p.askAt = now + 2.5f; p.ask = Crypt.Fresh(); var q = Msg(from, Sub.Ask); q.Raw(p.ask, 0, 16); Net.To(from, q); break; }
                case Sub.Ask: { Cheat(from, b); if (!Is || p.local || signing.Count > 8 || b.n - b.r < 16) break; var n = b.Cut(16); string way = Party.Way(Net.IsHost ? Net.DoorOf(from) == 1 : Net.Far); var m = Words(n, way, p.uid, Save.D.uid); var k = Seed; signing.Add((Task.Run(() => Crypt.Sign(k, m)), from, way)); break; }
                case Sub.Proof: { string way = b.T(); if (p.local || p.proven || p.ask == null || b.n - b.r < 64) break; var g = b.Cut(64); Steal(way, g); var m = Words(p.ask, way, Save.D.uid, p.uid); p.ask = null; if (!WayOk(p, way)) { if (Main.testing) Tests.Say("OWNER wrong way from " + from); break; } var k = Open; checking.Add((Task.Run(() => Crypt.Check(k, m, g)), p)); break; }
                case Sub.Sure: { if (from != 0 || Net.IsHost) break; var o = Player.Get(b.B()); if (o != null && !o.local) { o.sure = true; Greet(o); } break; }
                case Sub.Stamp: { if (!long.TryParse(b.T(), out long l) || !Net.IsHost || p.local) break; if (l < Bans.stamp) SendList(from); else if (l > Bans.stamp) Net.To(from, Msg(from, Sub.Want)); break; }
                case Sub.Want: if (from == 0) SendList(0); break;
                case Sub.List: { if (p.local) break; var w = Encoding.UTF8.GetString(b.Cut(b.n - b.r)); if (Bans.Split(w, out var t, out var g)) Bans.Offer(t, g, from); break; }
                case Sub.Dev: { string d = b.T(); if (!Is || p.local) break; p.knows = true; Note(p, d); changes++; if (moon) Do(Cmd.Moon, p.id, 1); if (OwnerRoom.guests) Do(Cmd.Door, p.id, 1); break; }
                case Sub.Do: Obey(b, from); break;
            }
        }
        static void SendList(int to) { if (Bans.stamp == 0) return; var b = Msg(to, Sub.List); var d = Encoding.UTF8.GetBytes(Bans.Whole); b.Raw(d, 0, d.Length); Net.To(to, b); }
        /// <summary>Hands the newest ban list to everybody here, except to the one it came from.</summary>
        internal static void Pass(int not) { if (!Net.Online || Net.joining) return; if (Net.IsHost || Is) { foreach (var p in Player.All) if (!p.local && p.id != not) SendList(p.id); } else if (not < 0) Joined(); }
        static void Greet(Player p)
        {
            if (!p.owner || p.greeted) return; p.greeted = true; changes++; if (Main.testing) Tests.Say("OWNER " + p.id + " is real"); Net.To(p.id, Msg(p.id, Sub.Dev).T(Bans.Device)); if (Net.IsHost) Net.Others(Msg(Everyone, Sub.Sure).B(p.id)); if (!p.crowned) return; UI.Toast("THE OWNER IS HERE!", p.name + " made this game", 4.5f, gold); Snd.Ui("cheer", .6f); Fx.Burst(Fx.T.Star, p.head, 22, 2.2f, .25f, .8f, new Color(1, .85f, .3f));
        }

        // ---------- players the owner has met, so that somebody can still be banned after leaving
        public sealed class Seen { public string uid = "", dev = "", name = ""; public long at; }
        public static readonly List<Seen> met = new List<Seen>(); static string MetFile => System.IO.Path.Combine(Save.Folder, "owner_met.txt");
        static void Note(Player p, string dev) { if (dev.Length > 40 || p.uid == "" || p.uid == Save.D.uid) return; var o = met.Find(m => m.uid == p.uid); if (o == null) met.Insert(0, o = new Seen { uid = p.uid }); else { met.Remove(o); met.Insert(0, o); } if (dev != "") o.dev = dev; o.name = p.name; o.at = Bans.Now; if (met.Count > 60) met.RemoveAt(60); try { var s = new StringBuilder(); foreach (var m in met) s.Append(m.uid).Append('|').Append(m.dev).Append('|').Append(m.name.Replace("|", "")).Append('|').Append(m.at).Append('\n'); System.IO.File.WriteAllText(MetFile, s.ToString()); } catch (Exception e) { Debug.Log("Met file: " + e.Message); } }
        static void LoadMet() { met.Clear(); try { if (System.IO.File.Exists(MetFile)) foreach (var l in System.IO.File.ReadAllLines(MetFile)) { var q = l.Split('|'); if (q.Length == 4 && long.TryParse(q[3], out long t)) met.Add(new Seen { uid = q[0], dev = q[1], name = Social.Clean(q[2]), at = t }); } } catch (Exception e) { Debug.Log("Met file: " + e.Message); } }
        public static string DeviceOf(string uid) => met.Find(m => m.uid == uid)?.dev ?? "";

        // ---------- commands. Every headset only obeys an owner it has checked itself
        public enum Cmd : byte { Kick, Bring, Freeze, Bounce, Gift, Rain, Works, Heal, Moon, Say, Door }
        public static readonly (string a, string b)[] Lines = { ("HELLO EVERYBODY!", "from the owner"), ("FOLLOW ME!", "The owner wants to show you something"), ("PARTY TIME!", "Everybody dance"), ("GOOD GAME!", "You are awesome"), ("PLEASE BE NICE", "Mean players get sent home"), ("COME TO THE OWNER ROOM", "The golden door is open for you") };
        public static void Do(Cmd c, int who = Everyone, float x = 0) { if (!Is) return; Net.All(Msg(Everyone, Sub.Do).B((int)c).B(who).F(x)); }
        static float frozenTill, rainTill, worksTill, giftAt, rainAt, worksAt; static Vector3 worksP; public static bool moon; public static float Grav => moon ? .35f : 1; public static bool Frozen => Time.time < frozenTill;
        static readonly Dictionary<string, float> home = new Dictionary<string, float>();
        /// <summary>The owner sent this player home a moment ago.</summary>
        public static bool SentHome(string uid) => home.TryGetValue(uid, out float t) && Time.unscaledTime < t;
        static readonly Color ice = new Color(.55f, .85f, 1), gold = new Color(1, .82f, .3f);
        static void Obey(Buf b, int from)
        {
            var o = Player.Get(from); if (o == null || !(o.local ? Is : o.owner)) { if (Main.testing) Tests.Say("OWNER command from " + from + " ignored"); return; } var c = (Cmd)b.B(); int who = b.B(); float x = b.F(); var me = Player.Me; if (me == null || Run.phase == Phase.Loading) return; var t = Player.Get(who); bool all = who == Everyone, mine = all || who == Net.me; if (Main.testing) Tests.Say("OWNER says " + c + " " + who + " " + x);
            switch (c)
            {
                case Cmd.Kick: if (Net.role == Net.Role.Host && t != null && !t.local) { home[t.uid] = Time.unscaledTime + 600; Net.Kick(t.id, "The owner sent you home"); } break;
                case Cmd.Bring: { if (t == null || t == o) break; Poof(t.head, gold); var to = Near(o); if (mine) { me.invul = Time.time + 2; Rig.I.Teleport(to, U.YawOf(o.head - to)); HUD.Fade(.25f); UI.Toast("THE OWNER CALLED YOU", "", 2.5f, gold); } Poof(to + Vector3.up * .6f, gold); break; }
                case Cmd.Freeze: { x = Mathf.Clamp(x, 0, 30); foreach (var p in Player.All) if (p == t || all && p != o) { p.iceTill = Time.time + x; Snd.Play(x > 0 ? "ice_cast" : "ice_hit", p.head, .9f); Fx.Ball(p.Chest, .9f, ice, .5f); } if (mine && !o.local) { frozenTill = Time.time + x; if (x > 0) { Rig.I.vel = Vector3.zero; UI.Toast("FROZEN!", "The owner froze you for " + Mathf.RoundToInt(x) + " seconds", 3, ice); } else UI.Toast("YOU ARE FREE", "", 1.5f, ice); } break; }
                case Cmd.Bounce: if (mine && !(all && o.local)) { Rig.I.Launch(Vector3.up * Mathf.Clamp(x, 3, 11)); UI.Toast("BOING!", "", 1.4f, gold); } if (t != null) Snd.Play("bounce", t.head, 1); break;
                case Cmd.Gift: if (mine && Time.unscaledTime > giftAt) { giftAt = Time.unscaledTime + 3; int n = Mathf.Clamp((int)x, 1, 25); Save.D.golden += n; Save.Dirty(); Snd.Ui("golden", .8f); Snd.Ui("cheer", .4f); HUD.Pulse(new Color(1, .75f, .15f), .5f); UI.Toast("+" + n + " GOLDEN BANANAS", o.local ? "For you" : "A present from the owner", 3.5f, gold); Fx.Burst(Fx.T.Star, Rig.I.head + Rig.I.Flat * .8f, 18, 1.6f, .2f, .8f, gold); } break;
                case Cmd.Rain: rainTill = Time.time + 9; UI.Toast("BANANA RAIN!", "", 2.5f, new Color(1, .9f, .35f)); Snd.Ui("cheer", .6f); break;
                case Cmd.Works: worksTill = Time.time + 7; worksP = o.head; UI.Toast("FIREWORKS!", "", 2, new Color(1, .7f, .9f)); break;
                case Cmd.Heal: if (mine) { if (me.down) Net.All(Net.Begin(Ev.Up).B(Net.me).F(1)); me.Heal(9999, false); HUD.Pulse(new Color(.3f, 1, .35f), .6f); Snd.Ui("heal", .7f); UI.Toast("ALL BETTER!", "The owner healed you", 2.2f, new Color(.6f, 1, .5f)); } break;
                case Cmd.Moon: if (!mine) break; moon = x > 0; UI.Toast(moon ? "MOON GRAVITY!" : "NORMAL GRAVITY", moon ? "Push off as hard as you can" : "", 2.5f, new Color(.7f, .85f, 1)); Snd.Ui("rune", .7f); break;
                case Cmd.Door: if (mine) OwnerRoom.Guests(x > 0); break;
                case Cmd.Say: { var l = Lines[Mathf.Clamp((int)x, 0, Lines.Length - 1)]; UI.Toast(l.a, l.b, 5, gold); Snd.Ui("friend", .7f); break; }
            }
        }
        /// <summary>A free spot right in front of a player.</summary>
        static Vector3 Near(Player o)
        {
            var f = (o.headRot * Vector3.forward).Flat(); f = f.sqrMagnitude < .02f ? Vector3.forward : f.normalized; for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, (i + 1) / 2 * (i % 2 == 0 ? 45 : -45), 0) * f; var p = o.head + d * 1.15f; if (Physics.Linecast(o.head, p, K.Solid, QueryTriggerInteraction.Ignore) || !Physics.Raycast(p, Vector3.down, out var h, 2.5f, K.Solid, QueryTriggerInteraction.Ignore) || h.normal.y < .8f || World.Lost(h.point + Vector3.up * .6f) || World.NearPit(h.point, .4f)) continue; if (!Physics.CheckCapsule(h.point + Vector3.up * .25f, h.point + Vector3.up * .55f, .18f, K.Solid, QueryTriggerInteraction.Ignore)) return h.point; } return o.Feet;
        }
        /// <summary>The owner hops over to somebody.</summary>
        public static void GoTo(Player p) { if (!Is || p == null || p.local || Run.phase == Phase.Loading) return; Poof(Rig.I.head, gold); var to = Near(p); Rig.I.Teleport(to, U.YawOf(p.head - to)); HUD.Fade(.2f); Poof(to + Vector3.up * .6f, gold); }
        public static void Poof(Vector3 p, Color c) { Fx.Burst(Fx.T.Smoke, p, 9, 1.3f, .5f, .7f, c.Mul(.6f).A(.6f)); Fx.Burst(Fx.T.Star, p, 9, 2, .18f, .6f, c); Snd.Play("poof", p, .9f); }
        /// <summary>The owner beats every enemy in the room.</summary>
        public static int Clear_() { if (!Is) return 0; int n = 0; foreach (var e in Enemy.All.ToArray()) { if (e.dead || !e.Hittable || e.kind == EK.Dummy) continue; n++; Poof(e.Center, new Color(1, .4f, .3f)); e.SendHit(new HitInfo { dmg = 1e5f, dir = Vector3.up, knock = 3 }); } Snd.Play("thunder", Rig.I.head, .8f); return n; }

        // ---------- only in test builds: a cheater who wants to look like the owner
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")] static void Cheat(int from, Buf b) { if (!faking || Is) return; Tests.Say("FAKE answers " + from); int r = b.r; b.r = r; var q = Msg(from, Sub.Proof).T(stolenWay ?? Party.Way(Net.IsHost ? Net.DoorOf(from) == 1 : Net.Far)); q.Raw(stolen ?? Crypt.Hash(Crypt.Fresh()), 0, 64); Net.To(from, q); }
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")] static void Steal(string way, byte[] g) { if (!faking) return; stolen = g; stolenWay = way; Tests.Say("FAKE has stolen a signature"); }
        static bool faking; static byte[] stolen; static string stolenWay;
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void Fake(string what)
        {
            faking = true; if (what == "on") return; if (what == "claim") Claim(); else if (what == "sure") Net.Others(Msg(Everyone, Sub.Sure).B(Net.me)); else if (what == "list") { string t = "BB1|" + (Bans.Now + 99999) + "|"; foreach (var p in Player.All) if (!p.local) t += Bans.Mark(p.uid) + ",,0," + Bans.Now + ",0,1,x;"; var d = Encoding.UTF8.GetBytes(t + "\n" + Convert.ToBase64String(Crypt.Hash(Crypt.Fresh()))); foreach (var p in Player.All) if (!p.local) { var b = Msg(p.id, Sub.List); b.Raw(d, 0, d.Length); Net.To(p.id, b); } } else if (Enum.TryParse(what, true, out Cmd c)) Net.All(Msg(Everyone, Sub.Do).B((int)c).B(Everyone).F(5));
        }

        // ---------- each frame
        public static void Tick(float dt)
        {
            float now = Time.unscaledTime; if (trying != null && trying.IsCompleted) { var r = trying.IsFaulted ? null : trying.Result; trying = null; bool ok = r != null && Crypt.Hex(r[2]) == Crypt.Hex(Open); if (ok) { Seed = r[0]; Box = r[1]; Is = true; LoadMet(); crowd = 0; try { System.IO.Directory.CreateDirectory(Save.Folder); System.IO.File.WriteAllText(Home, tryCode); } catch (Exception e) { Debug.Log("Owner file: " + e.Message); } } if (Main.testing) Tests.Say("OWNER code " + (ok ? "right" : "wrong")); tryCode = null; changes++; var d = tried; tried = null; d?.Invoke(ok); }
            Bans.Tick(); if (Is && !greeted && Run.phase == Phase.Camp && !Loading.On) { greeted = true; UI.Toast("WELCOME, OWNER!", Inp.mode == Inp.Mode.Desktop ? "Press Q for your menu" : "Press X on the left controller for your menu", 6, gold); Snd.Ui("levelup", .6f); }
            // somebody came or went: the owner says hello again, and the host tells everybody whom he has checked
            int c = 0; if (Net.Online && !Net.joining) foreach (var p in Player.All) c = c * 31 + p.GetHashCode(); if (c != crowd) { crowd = c; claimAt = Player.All.Count > 1 && c != 0 ? now + .4f : -1; }
            if (claimAt > 0 && now > claimAt) { claimAt = Is ? now + 8 : -1; if (Is) { bool all = true; foreach (var p in Player.All) all &= p.local || p.knows; if (all) claimAt = -1; Claim(); } if (Net.IsHost) foreach (var p in Player.All) if (p.owner) Net.Others(Msg(Everyone, Sub.Sure).B(p.id)); }
            for (int i = signing.Count - 1; i >= 0; i--) { var q = signing[i]; if (!q.t.IsCompleted) continue; signing.RemoveAt(i); if (q.t.IsFaulted || !Net.Online) continue; var b = Msg(q.to, Sub.Proof).T(q.way); b.Raw(q.t.Result, 0, 64); Net.To(q.to, b); }
            for (int i = checking.Count - 1; i >= 0; i--) { var q = checking[i]; if (!q.t.IsCompleted) continue; checking.RemoveAt(i); bool ok = !q.t.IsFaulted && q.t.Result; if (Main.testing) Tests.Say("OWNER proof of " + q.p.id + " " + (ok ? "good" : "BAD")); if (!ok || Player.Get(q.p.id) != q.p) continue; q.p.proven = true; Greet(q.p); }
            if (moon && !Is) { bool any = false; foreach (var p in Player.All) any |= p.owner; if (!any) moon = false; }
            foreach (var p in Player.All) if (p.iceTill > Time.time) { if (U.P(dt * 26)) Fx.Emit(Fx.T.Glow, p.Chest + UnityEngine.Random.insideUnitSphere * .5f, Vector3.up * .15f, .13f, .7f, ice); if (U.P(dt * 1.3f)) Fx.Ball(p.Chest, .8f, ice.Mul(.8f), .8f); }
            if (Time.time < rainTill && Time.time > rainAt) { rainAt = Time.time + .13f; var p = Rig.I.head + U.OnCircle(U.R(0, 6.3f), U.R(.4f, 4)); if (Run.phase == Phase.Dungeon) { Loot.Bananas(p.WithY(Mathf.Min(3.4f, Rig.I.head.y + 1.6f)), 1); } else if (Run.phase == Phase.Camp) { Fx.Chunks("i_banana", Res.Char("Items"), p + Vector3.up * 3.2f, 2, .4f, 1.15f); if (U.P(.3f)) Snd.Play("banana", p, .25f); } }
            if (Time.time < worksTill && Time.time > worksAt) { worksAt = Time.time + U.R(.22f, .5f); float top = Run.phase == Phase.Dungeon ? 2.4f : 4.2f; var p = worksP + U.OnCircle(U.R(0, 6.3f), U.R(1, 4.5f)) + Vector3.up * U.R(1, top); var k = Color.HSVToRGB(U.Rand, .65f, 1); Fx.Burst(Fx.T.Star, p, 16, 4.2f, .28f, 1, k); Fx.Burst(Fx.T.Spark, p, 22, 5.5f, .07f, .9f, k); Look.AddFlash(p, k * 2, 7, .3f); Snd.Play("explode", p, .5f, U.R(1.2f, 1.6f)); }
            Mod.Tick(dt); BanHammer.Tick(dt); AirSteps.Tick();
        }
    }
}
