using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace BB
{
    /// <summary>Everything that can happen in a game and that all headsets must agree on.</summary>
    public enum Ev : byte
    {
        Hello, Welcome, Bye, Pose, Snap, Info, Spawn, State, Hit, Hurt, Die, Shot, Turn, ShotEnd, RunStart, Floor, RoomEnter, RoomStart, RoomClear, RunEnd, Camp, Hold, Drop, Down, Up, Cry, Slam, Break, Door, Zap, Depart, Effect, Orbs, Chest, Boss, Status, Kick, Banana, Toast, Act, Mail, Own, Staff
    }

    /// <summary>A small box of bytes for messages.</summary>
    public sealed class Buf
    {
        public byte[] d = new byte[256]; public int n, r;
        void Room(int k) { if (n + k > d.Length) Array.Resize(ref d, Math.Max(d.Length * 2, n + k)); }
        public Buf B(int v) { Room(1); d[n++] = (byte)v; return this; }
        public Buf B(bool v) => B(v ? 1 : 0);
        public Buf S(int v) { Room(2); d[n++] = (byte)v; d[n++] = (byte)(v >> 8); return this; }
        public Buf I(int v) { Room(4); d[n++] = (byte)v; d[n++] = (byte)(v >> 8); d[n++] = (byte)(v >> 16); d[n++] = (byte)(v >> 24); return this; }
        public Buf F(float v) => I(BitConverter.SingleToInt32Bits(v));
        public Buf V(Vector3 v) { S(Q(v.x)); S(Q(v.y)); return S(Q(v.z)); }
        static int Q(float f) => Mathf.Clamp(Mathf.RoundToInt(f * 128), -32768, 32767);
        static int Ten(float f, float max) => Mathf.Clamp(Mathf.RoundToInt((f / max * .5f + .5f) * 1023), 0, 1023); static float Ten(int v, float max) => ((v & 1023) / 1023f - .5f) * 2 * max;
        /// <summary>Something close by, exact to three millimeters, in four bytes.</summary>
        public Buf Near(Vector3 v) => I(Ten(v.x, 1.6f) | Ten(v.y, 1.6f) << 10 | Ten(v.z, 1.6f) << 20);
        public Vector3 Near() { int k = I(); return new Vector3(Ten(k, 1.6f), Ten(k >> 10, 1.6f), Ten(k >> 20, 1.6f)); }
        /// <summary>A turn in four bytes: the largest of the four numbers follows from the other three.</summary>
        public Buf Turn(Quaternion q) { int m = 0; for (int i = 1; i < 4; i++) if (Mathf.Abs(q[i]) > Mathf.Abs(q[m])) m = i; float s = q[m] < 0 ? -1 : 1; int k = m << 30, o = 0; for (int i = 0; i < 4; i++) if (i != m) { k |= Ten(q[i] * s, .7072f) << o; o += 10; } return I(k); }
        public Quaternion Turn() { int k = I(), m = k >> 30 & 3, o = 0; var q = new Quaternion(0, 0, 0, 0); float a = 0; for (int i = 0; i < 4; i++) if (i != m) { float f = Ten(k >> o, .7072f); q[i] = f; a += f * f; o += 10; } q[m] = Mathf.Sqrt(Mathf.Max(0, 1 - a)); return q.normalized; }
        public Buf Rot(Quaternion q) { if (q.w < 0) { q.x = -q.x; q.y = -q.y; q.z = -q.z; } S(Mathf.RoundToInt(q.x * 32000)); S(Mathf.RoundToInt(q.y * 32000)); return S(Mathf.RoundToInt(q.z * 32000)); }
        public Buf T(string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); int k = Mathf.Min(b.Length, 200); B(k); Room(k); Array.Copy(b, 0, d, n, k); n += k; return this; }
        public int B() => r < n ? d[r++] : 0; public bool Bool() => B() != 0;
        public int S() { int a = B(); return (short)(a | B() << 8); }
        public int I() { int a = B(), b = B(), c = B(); return a | b << 8 | c << 16 | B() << 24; }
        public float F() => BitConverter.Int32BitsToSingle(I());
        public Vector3 V() { float x = S() / 128f, y = S() / 128f; return new Vector3(x, y, S() / 128f); }
        public Quaternion Rot() { float x = S() / 32000f, y = S() / 32000f, z = S() / 32000f; return new Quaternion(x, y, z, Mathf.Sqrt(Mathf.Max(0, 1 - x * x - y * y - z * z))).normalized; }
        public string T() { int k = B(); if (r + k > n) k = Math.Max(0, n - r); var s = Encoding.UTF8.GetString(d, r, k); r += k; return s; }
        public void Raw(byte[] s, int o, int k) { Room(k); Array.Copy(s, o, d, n, k); n += k; }
        public byte[] Cut(int k) { k = Mathf.Clamp(k, 0, n - r); var s = new byte[k]; Array.Copy(d, r, s, 0, k); r += k; return s; }
        public bool End => r >= n;
    }

    /// <summary>
    /// Multiplayer. One headset hosts and decides what enemies and rooms do; the others follow. A game has two doors: one for
    /// this Wi-Fi and one for the internet, where Unity's relay passes the messages on (Party finds the way there).
    /// Playing alone uses exactly the same path, just without sending anything.
    /// </summary>
    public static class Net
    {
        public enum Role { Solo, Host, Client }
        public static Role role = Role.Solo; public static int me; public static bool IsHost => role != Role.Client; public static bool Online => role != Role.Solo;
        public const ushort Port = 47777, FindPort = 47778; const byte Pass = 0x80; public static string status = ""; public static bool joining; public static float ping;
        class Conn { public NetworkConnection c; public int d, load; public float outAt, loadAt, relAt; public int id = -1; public Buf rel = new Buf(), unr = new Buf(); }
        static readonly NetworkDriver[] drv = new NetworkDriver[2]; static readonly NetworkPipeline[] pipe = new NetworkPipeline[2]; static bool Live => drv[0].IsCreated || drv[1].IsCreated; static readonly List<Conn> conns = new List<Conn>(); static readonly Stack<Buf> pool = new Stack<Buf>(); static float offset; static bool offOk; static float joinAt; static byte[] tmp = new byte[8192];
        public static float Clock => role == Role.Client ? Time.time + offset : Time.time;
        public static int bytesOut, bytesIn, packsOut, packsIn, msgs; public static int Peers => conns.Count;
        /// <summary>Somebody in this game plays over the internet. Then the headsets talk 6 to 8 times a second instead of 20 and put everything into one parcel, because the envelope is bigger than what is inside.</summary>
        public static bool Wide { get { foreach (var c in conns) if (c.d == 1) return true; return false; } }
        /// <summary>True in the frames in which everybody tells where they are.</summary>
        public static bool Beat { get; private set; } public static int beats; static float beatAt;
        static void Pulse() { float t = Time.unscaledTime, g = Wide ? 1f / (10 - Mathf.Clamp(Player.All.Count, 2, 4)) : 1 / 20f; Beat = t >= beatAt; if (!Beat) return; beats++; beatAt += g; if (beatAt < t) beatAt = t + g; }

        // ---------- sending
        public static Buf Begin(Ev e) { var b = pool.Count > 0 ? pool.Pop() : new Buf(); b.n = b.r = 0; b.B((int)e).B(me); return b; }
        static void Free(Buf b) { if (pool.Count < 64) pool.Push(b); }
        /// <summary>Does it here and on every other headset.</summary>
        public static void All(Buf b) { Send(b, true); Exec(b, me); Free(b); }
        /// <summary>Only the other headsets.</summary>
        public static void Others(Buf b, bool sure = true) { Send(b, sure); Free(b); }
        /// <summary>Only the headset that hosts.</summary>
        public static void ToHost(Buf b) { if (IsHost) Exec(b, me); else if (conns.Count > 0) Put(conns[0].rel, b, 0); Free(b); }
        public static void ToOne(int id, Buf b) { foreach (var c in conns) if (c.id == id) Put(c.rel, b, 0); Free(b); }
        /// <summary>To one headset, wherever it is. Guests hand it to the host, who passes it on (only messages about the owner can do that).</summary>
        public static void To(int id, Buf b) { if (id == me) { Exec(b, me); Free(b); } else if (role == Role.Host) ToOne(id, b); else { if (conns.Count > 0) Put(conns[0].rel, b, 0); Free(b); } }
        /// <summary>Which door a guest came through: 0 is the Wi-Fi, 1 the internet.</summary>
        public static int DoorOf(int id) { foreach (var c in conns) if (c.id == id) return c.d; return 0; }
        static void Send(Buf b, bool sure) { if (role == Role.Solo) return; if (role == Role.Client) { if (conns.Count > 0) if (sure) Put(conns[0].rel, b, Pass); else Fresh(conns[0].unr, b, Pass); } else foreach (var c in conns) if (c.id >= 0) { if (sure) Put(c.rel, b, 0); else Fresh(c.unr, b, 0); } }
        static void Put(Buf o, Buf b, byte flag) { if (o.n + b.n > 60000) return; o.S(b.n); int at = o.n; o.Raw(b.d, 0, b.n); o.d[at] |= flag; msgs++; }
        /// <summary>Where somebody is matters only once: if an older message of the same kind has not left yet, this one takes its place.</summary>
        static void Fresh(Buf o, Buf b, byte flag) { for (int a = 0, l; a + 3 < o.n; a += l) { l = 2 + (o.d[a] | o.d[a + 1] << 8); if (((o.d[a + 2] ^ b.d[0]) & 127) != 0 || o.d[a + 3] != b.d[1]) continue; Array.Copy(o.d, a + l, o.d, a, Math.Max(0, o.n - a - l)); o.n = Math.Max(a, o.n - l); break; } Put(o, b, flag); }
        static void Exec(Buf b, int from) { b.r = 0; var e = (Ev)(b.B() & 127); b.B(); Main.On(e, from, b); }

        // ---------- starting and stopping
        static NetworkSettings Settings() { var s = new NetworkSettings(); s.WithNetworkConfigParameters(connectTimeoutMS: 600, maxConnectAttempts: 10, disconnectTimeoutMS: 12000, heartbeatTimeoutMS: 500); s.WithFragmentationStageParameters(payloadCapacity: 64 * 1024); s.WithReliableStageParameters(windowSize: 64); return s; }
        static NetworkDriver Door(NetworkSettings s, int d) { var n = NetworkDriver.Create(s); pipe[d] = n.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage)); return n; }
        /// <summary>Starts a game. Players on this Wi-Fi can come straight in if the first door opens (the answer says so).</summary>
        public static bool Host(bool lan = true)
        {
            Stop(false); bool ok = false; if (lan) { var n = Door(Settings(), 0); if (n.Bind(NetworkEndpoint.AnyIpv4.WithPort(Port)) != 0 || n.Listen() != 0) n.Dispose(); else { drv[0] = n; ok = true; } }
            role = Role.Host; me = 0; status = "Hosting"; if (Player.Me != null) Player.Me.id = 0; Time.timeScale = 1; Social.Soon(); return ok;
        }
        /// <summary>Opens the second door: from now on players from everywhere can come in through the relay.</summary>
        public static bool Relay(RelayServerData to)
        {
            if (role != Role.Host) return false; for (int i = conns.Count - 1; i >= 0; i--) if (conns[i].d == 1) Lost(conns[i]); if (drv[1].IsCreated) drv[1].Dispose(); drv[1] = default;
            var s = Settings(); s.WithRelayParameters(ref to); var n = Door(s, 1); if (n.Bind(Any_(to.Endpoint)) != 0 || n.Listen() != 0) { n.Dispose(); return false; } drv[1] = n; return true;
        }
        static NetworkEndpoint Any_(NetworkEndpoint like) => like.Family == NetworkFamily.Ipv6 ? NetworkEndpoint.AnyIpv6 : NetworkEndpoint.AnyIpv4;
        /// <summary>The relay has forgotten us, for example because the headset was asleep.</summary>
        public static bool RelayLost => drv[1].IsCreated && drv[1].GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid;
        /// <summary>The second door is open and the relay knows us.</summary>
        public static bool RelayUp => role == Role.Host && drv[1].IsCreated && drv[1].GetRelayConnectionStatus() == RelayConnectionStatus.Established;
        /// <summary>We reached the host through the internet and not through our own Wi-Fi.</summary>
        public static bool Far => role == Role.Client && conns.Count > 0 && conns[0].d == 1;
        static string joinCode = "";
        /// <summary>Goes straight to a headset on this Wi-Fi.</summary>
        public static void Join(string ip, string code = "") { Stop(false); if (!NetworkEndpoint.TryParse(ip, Port, out var ep)) { status = "Could not join"; return; } drv[0] = Door(Settings(), 0); Knock(0, ep, code); }
        /// <summary>Goes to a host anywhere in the world, through the relay.</summary>
        public static void Join(RelayServerData to, string code) { Stop(false); var s = Settings(); s.WithRelayParameters(ref to); var n = Door(s, 1); if (n.Bind(Any_(to.Endpoint)) != 0) { n.Dispose(); status = "Could not join"; return; } drv[1] = n; Knock(1, to.Endpoint, code); }
        static void Knock(int d, NetworkEndpoint ep, string code) { joinCode = code; role = Role.Client; joining = true; joinAt = Time.unscaledTime; status = "Joining..."; offOk = false; conns.Add(new Conn { d = d, id = 0, c = drv[d].Connect(ep) }); }
        public static void Stop(bool tell = true)
        {
            Social.Soon(); for (int d = 0; d < 2; d++) { if (drv[d].IsCreated) { if (tell) { foreach (var c in conns) if (c.d == d && c.c.IsCreated) drv[d].Disconnect(c.c); drv[d].ScheduleUpdate().Complete(); drv[d].ScheduleFlushSend().Complete(); } drv[d].Dispose(); } drv[d] = default; } conns.Clear(); role = Role.Solo; joining = false; me = 0;
        }

        // ---------- every frame
        public static void Poll()
        {
            Pulse(); Social.Tick(); Party.Tick(); if (!Live) return; for (int d = 0; d < 2; d++) { if (!drv[d].IsCreated) continue; drv[d].ScheduleUpdate().Complete(); if (role != Role.Host) continue; NetworkConnection nc; while ((nc = drv[d].Accept()) != default) conns.Add(new Conn { c = nc, d = d }); }
            for (int i = conns.Count - 1; i >= 0; i--)
            {
                if (i >= conns.Count) continue; var c = conns[i]; NetworkEvent.Type t;
                while (drv[c.d].IsCreated && conns.Contains(c) && (t = drv[c.d].PopEventForConnection(c.c, out var rd)) != NetworkEvent.Type.Empty)
                {
                    if (t == NetworkEvent.Type.Connect) { status = "Connected"; var s = Save.D; var b = Player.WriteLook(Begin(Ev.Hello).T(K.Version), s.name, s.fur, s.hat, s.level, s.uid, s.worn).T(joinCode); Staff.Hello(b); Put(c.rel, b, 0); Free(b); }
                    else if (t == NetworkEvent.Type.Data) { int len = rd.Length; bytesIn += len; packsIn++; if (tmp.Length < len) tmp = new byte[len]; var na = new NativeArray<byte>(len, Allocator.Temp); rd.ReadBytes(na); NativeArray<byte>.Copy(na, tmp, len); na.Dispose(); if (role == Role.Host && Flood(c, len)) break; var copy = pool.Count > 0 ? pool.Pop() : new Buf(); copy.n = copy.r = 0; copy.Raw(tmp, 0, len); Parse(c, copy); Free(copy); }
                    else if (t == NetworkEvent.Type.Disconnect) { Lost(c); break; }
                }
                if (!Live) return;
            }
            // somebody who was sent home and does not leave by himself gets disconnected
            for (int i = conns.Count - 1; i >= 0; i--) if (conns[i].outAt > 0 && Time.unscaledTime > conns[i].outAt) { var c = conns[i]; drv[c.d].Disconnect(c.c); Lost(c); }
            if (joining && Time.unscaledTime - joinAt > 9) { Stop(); status = "No answer"; if (!Party.Gone(false, 0)) Main.LeftGame(status); }
        }
        /// <summary>Nobody needs to send this much. Whoever does wants to break something and has to leave.</summary>
        static bool Flood(Conn c, int len) { if (Time.unscaledTime - c.loadAt > 2) { c.loadAt = Time.unscaledTime; c.load = 0; } c.load += len; if (c.load < 600000) return false; drv[c.d].Disconnect(c.c); Lost(c); return true; }
        /// <summary>What a guest may say. Everything else is up to the host, so nobody can end or break somebody else's game.</summary>
        static bool Guest(Ev e) => e is Ev.Pose or Ev.Info or Ev.Hit or Ev.Shot or Ev.Turn or Ev.ShotEnd or Ev.RoomEnter or Ev.Hold or Ev.Drop or Ev.Down or Ev.Up or Ev.Cry or Ev.Break or Ev.Door or Ev.Effect or Ev.Orbs or Ev.Act or Ev.Status or Ev.Mail or Ev.Own or Ev.Staff;
        static void Parse(Conn c, Buf p)
        {
            while (p.n - p.r >= 4)
            {
                int len = p.S() & 0xFFFF; if (len < 2 || p.r + len > p.n) break; int at = p.r; p.r += len; int from = p.d[at + 1]; bool relay = (p.d[at] & Pass) != 0; var b = pool.Count > 0 ? pool.Pop() : new Buf(); b.n = b.r = 0; b.Raw(p.d, at, len); b.d[0] &= 127;
                if (role == Role.Host)
                {
                    var e = (Ev)b.d[0]; if (e == Ev.Hello) { if (c.id < 0 && c.outAt <= 0) Welcome(c, b); Free(b); continue; } if (c.id < 0) { Free(b); continue; } from = c.id; b.d[1] = (byte)from; if (!Guest(e) || (e == Ev.Info || e == Ev.Down) && (b.n < 3 || b.d[2] != from)) { if (Main.testing) Tests.Say("NOT ALLOWED " + e + " from " + from); Free(b); continue; } if (e is Ev.Own or Ev.Staff) { int to = b.n > 2 ? b.d[2] : 0; relay = to == 255; if (!relay && to != me) { foreach (var o in conns) if (o != c && o.id == to) Put(o.rel, b, 0); Free(b); continue; } } bool sure = e != Ev.Pose; if (relay) foreach (var o in conns) if (o != c && o.id >= 0) { if (sure) Put(o.rel, b, 0); else Fresh(o.unr, b, 0); }
                }
                try { Exec(b, from); } catch (Exception x) { Debug.LogException(x); } Free(b); if (!Live || !conns.Contains(c)) return;
            }
        }
        static void Welcome(Conn c, Buf b)
        {
            b.r = 2; string ver = b.T(); int at = b.r; b.T(); b.B(); b.B(); b.B(); string uid = b.T(); b.r = at; foreach (var o in conns.ToArray()) { var g = o != c && o.id >= 0 ? Player.Get(o.id) : null; if (g != null && uid != "" && g.uid == uid && Time.unscaledTime - g.lastSeen > 2.5f) { drv[o.d].Disconnect(o.c); Lost(o); } } int id = -1; for (int i = 1; i < K.MaxPlayers && id < 0; i++) if (Player.Get(i) == null) id = i;
            string no = ver != K.Version ? "Your friend has a different version of the game" : id < 0 ? "That game is full" : Social.MayJoin(b, c.d == 1); if (no != null) { var k = Begin(Ev.Kick).T(no); Put(c.rel, k, 0); Free(k); c.outAt = Time.unscaledTime + 2; return; }
            c.id = id; var p = Player.Add(id, false); p.ReadLook(b); Social.Met(p); var w = Begin(Ev.Welcome).B(id).F(Clock).B(Player.All.Count); foreach (var q in Player.All) q.WriteLook(w.B(q.id)); w.T(Party.code).B((int)Party.mode); Main.WriteState(w); Put(c.rel, w, 0); Free(w);
            foreach (var o in conns) if (o != c && o.id >= 0) { var q = p.WriteLook(Begin(Ev.Info).B(id)); Put(o.rel, q, 0); Free(q); } UI.Toast(p.name + " joined!", "", 4, Color.white); Snd.Ui("ooh");
        }
        /// <summary>The host sends a player home.</summary>
        public static void Kick(int id, string why) { if (role != Role.Host || Staff.Shield(Player.Get(id))) return; foreach (var c in conns) if (c.id == id) { var k = Begin(Ev.Kick).T(why); Put(c.rel, k, 0); Free(k); c.outAt = Time.unscaledTime + 1; } }
        static void Lost(Conn c)
        {
            conns.Remove(c); if (role == Role.Host) { if (c.id >= 0) { All(Begin(Ev.Bye).B(c.id)); } } else { bool was = !joining; int id = me; Stop(false); status = was ? "The host left the game" : "Could not join"; if (!Party.Gone(was, id)) Main.LeftGame(status); }
        }
        public static void SyncClock(float host) { float o = host - Time.time; if (!offOk || Mathf.Abs(o - offset) > .5f) { offset = o; offOk = true; } else offset = Mathf.Lerp(offset, o, .08f); }
        public static void Flush()
        {
            if (!Live) return;
            foreach (var c in conns)
            {
                if (!drv[c.d].IsCreated || drv[c.d].GetConnectionState(c.c) != NetworkConnection.State.Connected) { c.unr.n = 0; continue; }
                bool now = c.d == 0 || Beat || Time.unscaledTime >= c.relAt; if (now && c.rel.n > 0 && c.rel.n <= 60 * 1024 && Send_(pipe[c.d], c, c.rel, 0, c.rel.n)) { c.rel.n = 0; c.relAt = Time.unscaledTime + .045f; } if (c.unr.n > 0 && (c.d == 0 || Beat)) { Parcels(c); c.unr.n = 0; }
            }
            for (int d = 0; d < 2; d++) if (drv[d].IsCreated) drv[d].ScheduleFlushSend().Complete();
        }
        /// <summary>Quick messages travel in small parcels. Big ones do not fit through the internet in one piece.</summary>
        static void Parcels(Conn c)
        {
            var b = c.unr; int a = 0; while (a + 1 < b.n) { int z = a; while (z + 1 < b.n) { int l = 2 + (b.d[z] | b.d[z + 1] << 8); if (z > a && z + l - a > 1100) break; z += l; } if (z > b.n) break; if (z - a < 1300) Send_(NetworkPipeline.Null, c, b, a, z - a); a = z; }
        }
        static bool Send_(NetworkPipeline p, Conn c, Buf b, int from, int k)
        {
            if (drv[c.d].BeginSend(p, c.c, out var w, k) != 0) return false; var na = new NativeArray<byte>(k, Allocator.Temp); NativeArray<byte>.Copy(b.d, from, na, 0, k); w.WriteBytes(na); na.Dispose(); int r = drv[c.d].EndSend(w); if (r > 0) { bytesOut += r; packsOut++; } return r > 0;
        }
    }
}
