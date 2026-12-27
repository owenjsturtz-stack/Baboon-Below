using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace BB
{
    /// <summary>Everything that can happen in a game and that all headsets must agree on.</summary>
    public enum Ev : byte
    {
        Hello, Welcome, Bye, Pose, Snap, Info, Spawn, State, Hit, Hurt, Die, Shot, Turn, ShotEnd, RunStart, Floor, RoomEnter, RoomStart, RoomClear, RunEnd, Camp, Hold, Drop, Down, Up, Cry, Slam, Break, Door, Zap, Depart, Effect, Orbs, Chest, Boss, Status, Kick, Banana, Toast, Act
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
        public bool End => r >= n;
    }

    /// <summary>
    /// Same-Wi-Fi multiplayer. One headset hosts and decides what enemies and rooms do; the others follow.
    /// Playing alone uses exactly the same path, just without sending anything.
    /// </summary>
    public static class Net
    {
        public enum Role { Solo, Host, Client }
        public static Role role = Role.Solo; public static int me; public static bool IsHost => role != Role.Client; public static bool Online => role != Role.Solo;
        public const ushort Port = 47777, FindPort = 47778; const byte Relay = 0x80; public static string status = ""; public static bool joining; public static float ping;
        class Conn { public NetworkConnection c; public int id = -1; public Buf rel = new Buf(), unr = new Buf(); }
        static NetworkDriver drv; static NetworkPipeline pipe; static readonly List<Conn> conns = new List<Conn>(); static readonly Stack<Buf> pool = new Stack<Buf>(); static float offset; static bool offOk; static float joinAt; static byte[] tmp = new byte[8192];
        public static float Clock => role == Role.Client ? Time.time + offset : Time.time;
        public static int bytesOut, msgs; public static int Peers => conns.Count;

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
        static void Send(Buf b, bool sure) { if (role == Role.Solo) return; if (role == Role.Client) { if (conns.Count > 0) Put(sure ? conns[0].rel : conns[0].unr, b, Relay); } else foreach (var c in conns) if (c.id >= 0) Put(sure ? c.rel : c.unr, b, 0); }
        static void Put(Buf o, Buf b, byte flag) { if (o.n + b.n > 60000) return; o.S(b.n); int at = o.n; o.Raw(b.d, 0, b.n); o.d[at] |= flag; msgs++; }
        static void Exec(Buf b, int from) { b.r = 0; var e = (Ev)(b.B() & 127); b.B(); Main.On(e, from, b); }

        // ---------- starting and stopping
        static NetworkSettings Settings() { var s = new NetworkSettings(); s.WithNetworkConfigParameters(connectTimeoutMS: 600, maxConnectAttempts: 10, disconnectTimeoutMS: 12000, heartbeatTimeoutMS: 500); s.WithFragmentationStageParameters(payloadCapacity: 64 * 1024); s.WithReliableStageParameters(windowSize: 64); return s; }
        public static bool Host()
        {
            Stop(false); drv = NetworkDriver.Create(Settings()); pipe = drv.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            if (drv.Bind(NetworkEndpoint.AnyIpv4.WithPort(Port)) != 0 || drv.Listen() != 0) { status = "Could not open a game on this Wi-Fi"; drv.Dispose(); drv = default; return false; }
            role = Role.Host; me = 0; status = "Hosting"; if (Player.Me != null) Player.Me.id = 0; Time.timeScale = 1; Social.Soon(); return true;
        }
        static string joinCode = "";
        public static void Join(string ip, string code = "")
        {
            Stop(false); joinCode = code; if (!NetworkEndpoint.TryParse(ip, Port, out var ep)) { status = "That code does not look right"; return; }
            drv = NetworkDriver.Create(Settings()); pipe = drv.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage)); role = Role.Client; joining = true; joinAt = Time.unscaledTime; status = "Joining..."; offOk = false; conns.Add(new Conn { c = drv.Connect(ep), id = 0 });
        }
        public static void Stop(bool tell = true)
        {
            Social.Soon(); if (drv.IsCreated) { if (tell) { foreach (var c in conns) if (c.c.IsCreated) drv.Disconnect(c.c); drv.ScheduleFlushSend().Complete(); } drv.Dispose(); } drv = default; conns.Clear(); role = Role.Solo; joining = false; me = 0;
        }

        // ---------- every frame
        public static void Poll()
        {
            Social.Tick(); if (!drv.IsCreated) return; drv.ScheduleUpdate().Complete(); if (role == Role.Host) { NetworkConnection nc; while ((nc = drv.Accept()) != default) { conns.Add(new Conn { c = nc }); } }
            for (int i = conns.Count - 1; i >= 0; i--)
            {
                if (i >= conns.Count) continue; var c = conns[i]; NetworkEvent.Type t;
                while (drv.IsCreated && (t = drv.PopEventForConnection(c.c, out var rd)) != NetworkEvent.Type.Empty)
                {
                    if (t == NetworkEvent.Type.Connect) { status = "Connected"; var s = Save.D; var b = Player.WriteLook(Begin(Ev.Hello).T(K.Version), s.name, s.fur, s.hat, s.level, s.uid, s.worn).T(joinCode); Put(c.rel, b, 0); Free(b); }
                    else if (t == NetworkEvent.Type.Data) { int len = rd.Length; if (tmp.Length < len) tmp = new byte[len]; var na = new NativeArray<byte>(len, Allocator.Temp); rd.ReadBytes(na); NativeArray<byte>.Copy(na, tmp, len); na.Dispose(); var copy = pool.Count > 0 ? pool.Pop() : new Buf(); copy.n = copy.r = 0; copy.Raw(tmp, 0, len); Parse(c, copy); Free(copy); }
                    else if (t == NetworkEvent.Type.Disconnect) { Lost(c); break; }
                }
                if (!drv.IsCreated) return;
            }
            if (joining && Time.unscaledTime - joinAt > 9) { status = "No answer. Is your friend hosting on the same Wi-Fi?"; Stop(); Main.LeftGame(status); }
        }
        static void Parse(Conn c, Buf p)
        {
            while (p.n - p.r >= 4)
            {
                int len = p.S() & 0xFFFF; if (len < 2 || p.r + len > p.n) break; int at = p.r; p.r += len; int from = p.d[at + 1]; bool relay = (p.d[at] & Relay) != 0; var b = pool.Count > 0 ? pool.Pop() : new Buf(); b.n = b.r = 0; b.Raw(p.d, at, len); b.d[0] &= 127;
                if (role == Role.Host)
                {
                    if ((Ev)b.d[0] == Ev.Hello) { Welcome(c, b); Free(b); continue; } if (c.id < 0) { Free(b); continue; } from = c.id; b.d[1] = (byte)from; bool sure = (Ev)b.d[0] != Ev.Pose; if (relay) foreach (var o in conns) if (o != c && o.id >= 0) Put(sure ? o.rel : o.unr, b, 0);
                }
                try { Exec(b, from); } catch (Exception e) { Debug.LogException(e); } Free(b); if (!drv.IsCreated) return;
            }
        }
        static void Welcome(Conn c, Buf b)
        {
            b.r = 2; string ver = b.T(); int id = -1; for (int i = 1; i < K.MaxPlayers && id < 0; i++) if (Player.Get(i) == null) id = i;
            string no = ver != K.Version ? "Your friend has a different version of the game" : id < 0 ? "That game is full" : Social.MayJoin(b); if (no != null) { var k = Begin(Ev.Kick).T(no); Put(c.rel, k, 0); Free(k); return; }
            c.id = id; var p = Player.Add(id, false); p.ReadLook(b); Social.Met(p); var w = Begin(Ev.Welcome).B(id).F(Clock).B(Player.All.Count); foreach (var q in Player.All) q.WriteLook(w.B(q.id)); Main.WriteState(w); Put(c.rel, w, 0); Free(w);
            foreach (var o in conns) if (o != c && o.id >= 0) { var q = p.WriteLook(Begin(Ev.Info).B(id)); Put(o.rel, q, 0); Free(q); } UI.Toast(p.name + " joined!", "", 4, Color.white); Snd.Ui("ooh");
        }
        static void Lost(Conn c)
        {
            conns.Remove(c); if (role == Role.Host) { if (c.id >= 0) { All(Begin(Ev.Bye).B(c.id)); } } else { bool was = !joining; Stop(false); status = was ? "The host left the game" : "Could not join"; Main.LeftGame(status); }
        }
        public static void SyncClock(float host) { float o = host - Time.time; if (!offOk || Mathf.Abs(o - offset) > .5f) { offset = o; offOk = true; } else offset = Mathf.Lerp(offset, o, .08f); }
        public static void Flush()
        {
            if (!drv.IsCreated) return;
            foreach (var c in conns)
            {
                if (drv.GetConnectionState(c.c) != NetworkConnection.State.Connected) { c.unr.n = 0; continue; }
                if (c.rel.n > 0) { int cap = 60 * 1024; if (c.rel.n <= cap && Out(pipe, c.c, c.rel)) c.rel.n = 0; } if (c.unr.n > 0) { if (c.unr.n < 1300) Out(NetworkPipeline.Null, c.c, c.unr); c.unr.n = 0; }
            }
            drv.ScheduleFlushSend().Complete();
        }
        static bool Out(NetworkPipeline p, NetworkConnection c, Buf b)
        {
            if (drv.BeginSend(p, c, out var w, b.n) != 0) return false; var na = new NativeArray<byte>(b.n, Allocator.Temp); NativeArray<byte>.Copy(b.d, na, b.n); w.WriteBytes(na); na.Dispose(); int r = drv.EndSend(w); if (r > 0) bytesOut += r; return r > 0;
        }

        // ---------- room codes: the last two numbers of the host's Wi-Fi address
        public static string MyIp()
        {
            try { using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0)) { s.Connect("10.255.255.255", 65530); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } } catch { }
            try { foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList) if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) return a.ToString(); } catch { }
            return "127.0.0.1";
        }
        public static string Code() { var p = MyIp().Split('.'); return p.Length == 4 ? (int.Parse(p[2]) * 256 + int.Parse(p[3])).ToString("X4") : "----"; }
        public static string FromCode(string c) { var p = MyIp().Split('.'); int v = Convert.ToInt32(c, 16); return p[0] + "." + p[1] + "." + (v >> 8) + "." + (v & 255); }
    }
}
