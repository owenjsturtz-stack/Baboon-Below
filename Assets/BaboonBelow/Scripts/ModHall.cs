using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    public static partial class World
    {
        // ---------- the hallway behind the left aisle with five doors and five small rooms
        public const float ModX = -8.5f, ModX1 = -1.6f, Mx0 = -10.2f, Mx1 = -6.8f, Mz1 = 24, Mh = 4.2f, Mr = 3.4f; public static Transform ModRoot { get; private set; } public static readonly Transform[] denRoot = new Transform[5];
        /// <summary>Room r: its corner, its size is 4.4 m. The door stands in the middle of the wall that looks to the hallway.</summary>
        public static Vector3 Den(int r) => r == 4 ? new Vector3(-10.7f, 0, 24.4f) : new Vector3(r % 2 == 0 ? -15 : -6.4f, 0, r < 2 ? 14.8f : 19.6f);
        public static Vector3 DenOut(int r) => r == 4 ? Vector3.back : r % 2 == 0 ? Vector3.right : Vector3.left;
        public static Vector3 DenMid(int r) => Den(r) + new Vector3(2.2f, 0, 2.2f); public static Vector3 DenDoor(int r) => DenMid(r) + DenOut(r) * 2.4f;
        public static readonly Color[] denC = { new Color(1, .36f, .30f), new Color(.36f, .62f, 1), new Color(.42f, .90f, .46f), new Color(.76f, .46f, 1), new Color(1, .66f, .26f) };
        static float AoM(Vector3 p) => Mathf.Lerp(.58f, 1, Mathf.Clamp01(p.y / 1.2f));
        static void ModSolids(Action<Vector3, Vector3, float, string> solid) { float a = ModX - DoorW, b = ModX + DoorW, z = (Z1 + Rz0) * .5f, t = Rz0 - Z1; solid(new Vector3((-13 + a) * .5f, 7, z), new Vector3(a + 13, 16, t), 0, "wall"); solid(new Vector3((b + ModX1) * .5f, 7, z), new Vector3(ModX1 - b, 16, t), 0, "wall"); solid(new Vector3(ModX, (DoorH + 15) * .5f, z), new Vector3(b - a + .1f, 15 - DoorH, t), 0, "wall"); }
        /// <summary>One wall from a to b with door openings, c metres from a.</summary>
        static void Side(MeshB m, Vector3 a, Vector3 b, float h, Vector3 eye, params float[] doors)
        {
            var d = b - a; float l = d.magnitude, x = 0; d /= l; foreach (float c in doors) { Rect(m, a + d * x, d * (c - DoorW - x), Vector3.up * h, eye, 2.6f, AoM); Rect(m, a + d * (c - DoorW) + Vector3.up * DoorH, d * (2 * DoorW), Vector3.up * (h - DoorH), eye, 2.6f, AoM); x = c + DoorW; } Rect(m, a + d * x, d * (l - x), Vector3.up * h, eye, 2.6f, AoM);
        }
        /// <summary>The solid part of a wall, .4 m thick, a to b is its middle line.</summary>
        static void Strip(Transform t, float x0, float z0, float x1, float z1, params float[] doors)
        {
            var a = new Vector3(x0, 0, z0); var d = new Vector3(x1 - x0, 0, z1 - z0); float l = d.magnitude, x = 0; d /= l; void B(float s, float e, float y0) { var c = a + d * ((s + e) * .5f) + Vector3.up * ((y0 + 5.4f) * .5f); U.Box(t, c, new Vector3(Mathf.Abs(d.x) * (e - s) + Mathf.Abs(d.z) * .4f, 5.4f - y0, Mathf.Abs(d.z) * (e - s) + Mathf.Abs(d.x) * .4f), K.World, "wall"); }
            foreach (float c in doors) { B(x, c - DoorW, -.4f); B(c - DoorW, c + DoorW, DoorH); x = c + DoorW; } B(x, l, -.4f);
        }
        static void Ground(Transform o, string n, float x0, float z0, float x1, float z1, float y, Material mat, List<LightSrc> L) { var f = new MeshB(); Rect(f, new Vector3(x0, y, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), Vector3.up * 50, 2.8f, p => .92f, .62f); for (int i = 0; i < f.t.Count; i++) f.t[i] = new Vector4(1, 0, 0, -1); Put(o, n, f, mat, L, noOcc, Vector3.zero); }
        static void Roof(Transform o, float x0, float z0, float x1, float z1, float h, List<LightSrc> L) { var f = new MeshB(); Rect(f, new Vector3(x0, h, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), new Vector3((x0 + x1) * .5f, 0, (z0 + z1) * .5f), 2.4f, p => .9f); Put(o, "ceiling", f, vaultM, L, noOcc, Vector3.zero); }
        static Material Dyed(Color c) { var m = Tile("snow", Color.white); m.SetColor(P.Tint, c); return m; }
        /// <summary>Builds hallway and rooms. Every part has its own lamps, so nothing shines through the walls.</summary>
        static void ModHalls(Transform t, List<LightSrc> all)
        {
            var o = ModRoot = new GameObject("Moderator hallway").transform; o.SetParent(t, false); var stone = Tile("hall_wall", Color.white); stone.SetColor(P.Tint, new Color(.66f, .74f, .92f)); var floor = Tile("hall_floor", Color.white); var L = new List<LightSrc>(); var eye = new Vector3(ModX, 1.8f, 19.2f);
            foreach (float z in new[] { 16.2f, 19.4f, 22.6f }) L.Add(new LightSrc(new Vector3(ModX, 3.1f, z), new Color(1.15f, 1.0f, .82f), 6)); for (int r = 0; r < 5; r++) L.Add(new LightSrc(DenDoor(r) + DenOut(r) * .75f + Vector3.up * 2.5f, denC[r] * .8f, 2.6f));
            var w = new MeshB(); Side(w, new Vector3(Mx0, 0, Rz0), new Vector3(Mx0, 0, Mz1), Mh, eye, 2.6f, 7.4f); Side(w, new Vector3(Mx1, 0, Rz0), new Vector3(Mx1, 0, Mz1), Mh, eye, 2.6f, 7.4f); Side(w, new Vector3(Mx0, 0, Mz1), new Vector3(Mx1, 0, Mz1), Mh, eye, 1.7f); Side(w, new Vector3(Mx0, 0, Rz0), new Vector3(Mx1, 0, Rz0), Mh, eye, 1.7f);
            for (int r = 0; r < 5; r++) { var u = DenOut(r); var q = Vector3.Cross(Vector3.up, -u); var d = DenDoor(r) + u * .2f; foreach (int s in new[] { -1, 1 }) Rect(w, d + q * (s * DoorW), u * -.4f, Vector3.up * DoorH, DenDoor(r) + Vector3.up, 1.3f, AoM); Rect(w, d - q * DoorW + Vector3.up * DoorH, q * (2 * DoorW), u * -.4f, DenDoor(r), 1.3f, p => .8f); }
            Put(o, "stone", w, stone, L, noOcc, Vector3.zero); Ground(o, "floor", Mx0 - .4f, Z1, Mx1 + .4f, Mz1 + .4f, 0, floor, L); Ground(o, "runner", ModX - .75f, Z1 + .02f, ModX + .75f, Mz1 + .3f, .014f, Dyed(new Color(.16f, .24f, .52f)), L); Roof(o, Mx0, Rz0, Mx1, Mz1, Mh, L); all.AddRange(L);
            for (int r = 0; r < 5; r++)
            {
                var c = Den(r); var m = DenMid(r); var u = DenOut(r); var k = denRoot[r] = new GameObject("Room " + (r + 1)).transform; k.SetParent(t, false); var l = new List<LightSrc> { new LightSrc(m + Vector3.up * 2.3f, Color.Lerp(new Color(1.3f, 1.1f, .85f), denC[r] * 1.3f, .35f), 5) }; var e = m + Vector3.up * 1.6f; Vector3 c0 = c, c1 = c + Vector3.right * 4.4f, c2 = c + Vector3.forward * 4.4f, c3 = c + new Vector3(4.4f, 0, 4.4f); var no = new float[0]; var yes = new[] { 2.2f };
                var v = new MeshB(); Side(v, c0, c2, Mr, e, u.x < 0 ? yes : no); Side(v, c1, c3, Mr, e, u.x > 0 ? yes : no); Side(v, c0, c1, Mr, e, u.z < 0 ? yes : no); Side(v, c2, c3, Mr, e, no); Put(k, "stone", v, stone, l, noOcc, Vector3.zero); Ground(k, "floor", c.x, c.z, c3.x, c3.z, 0, floor, l); Ground(k, "carpet", m.x - 1.45f, m.z - 1.45f, m.x + 1.45f, m.z + 1.45f, .014f, Dyed(denC[r] * .55f), l); Roof(k, c.x, c.z, c3.x, c3.z, Mr, l); all.AddRange(l); k.gameObject.SetActive(false);
            }
            o.gameObject.SetActive(false); Strip(t, -10.4f, 14.4f, -10.4f, 24.4f, 2.6f, 7.4f); Strip(t, -6.6f, 14.4f, -6.6f, 24.4f, 2.6f, 7.4f); Strip(t, -15.4f, 24.2f, -1.6f, 24.2f, 6.9f); foreach (float x in new[] { -15.2f, -1.8f }) Strip(t, x, 14.4f, x, 24.4f); foreach (float z in new[] { 14.6f, 19.4f }) { Strip(t, -15, z, -10.6f, z); Strip(t, -6.4f, z, -2, z); } Strip(t, -10.9f, 24.4f, -10.9f, 29.2f); Strip(t, -6.1f, 24.4f, -6.1f, 29.2f); Strip(t, -11.1f, 29, -5.9f, 29);
            foreach (var (x, z, sx, sz, h) in new[] { (ModX, 19.2f, 4f, 10.4f, Mh), (-12.8f, 19.4f, 5f, 10.4f, Mr), (-4.2f, 19.4f, 5f, 10.4f, Mr), (ModX, 26.6f, 5.2f, 5f, Mr) }) U.Box(t, new Vector3(x, h + .5f, z), new Vector3(sx, 1, sz), K.World, "roof"); U.Box(t, new Vector3(ModX, -.5f, 21.5f), new Vector3(14.4f, 1, 15.4f), K.World, "floor");
        }
    }

    /// <summary>An invisible wall in a doorway. It only exists on the headset of somebody who may not go in, and it glows when a hand or the head comes close.</summary>
    public sealed class Veil
    {
        readonly GameObject box, glow; readonly Material m; readonly Vector3 at; readonly Quaternion q; readonly Color c; readonly Func<string> who; static float sayAt; float a;
        public Veil(Transform parent, Vector3 at, Vector3 o, Color c, Func<string> who)
        {
            this.at = at; this.c = c; this.who = who; q = Quaternion.LookRotation(-o); box = U.Box(parent, at + Vector3.up * 1.35f, new Vector3(2, 2.7f, .38f), K.Barrier, "invisible wall").gameObject; box.transform.localRotation = q; m = new Material(Res.Make("Barrier")); m.SetColor(P.Color, c); m.SetFloat(P.Amt, 0);
            glow = U.Go("glow", parent, Shapes.Quad, m); glow.transform.localPosition = at + o * .21f + Vector3.up * 1.3f; glow.transform.localRotation = q; glow.transform.localScale = new Vector3(1.9f, 2.6f, 1); glow.SetActive(false);
        }
        float Dist(Vector3 p) { p = Quaternion.Inverse(q) * (p - at); float x = Mathf.Max(0, Mathf.Abs(p.x) - .95f), y = Mathf.Max(0, Mathf.Abs(p.y - 1.3f) - 1.3f), z = Mathf.Max(0, Mathf.Abs(p.z) - .19f); return Mathf.Sqrt(x * x + y * y + z * z); }
        public void Tick(bool on, float lift, float dt)
        {
            if (box.activeSelf != on) { box.SetActive(on); Physics.SyncTransforms(); } float to = 0;
            if (on && lift > .15f) { float d = Dist(Rig.I.head) - .12f; int hand = -1; for (int i = 0; i < 2; i++) { float e = Dist(Rig.I.hands[i].pos); if (e < d) { d = e; hand = i; } } to = Mathf.Clamp01(1 - (d - .1f) / .5f) * lift; if (d < .11f && Time.time > sayAt) { sayAt = Time.time + 4; Snd.Ui("deny", .5f); UI.Toast("INVISIBLE WALL", "Only " + who() + " can go in", 2.5f, c); if (hand >= 0) Inp.Buzz(hand, .5f, .08f); } }
            a = Mathf.MoveTowards(a, to, dt * 4); bool see = a > .01f; if (glow.activeSelf != see) glow.SetActive(see); if (see) m.SetFloat(P.Amt, a);
        }
    }

    /// <summary>The hallway with the five moderator rooms. A door opens for its moderator and for the owner. For everybody else an invisible wall stays in it.</summary>
    public static class ModHall
    {
        sealed class Gate { public int r; public Transform door; public Vector3 at, o, side; public float lift; public bool open, was; public TextMeshPro sign; public Veil veil; }
        static readonly List<Gate> gates = new List<Gate>(); static Transform root; static int seen = -1; static float outT; static readonly Color ice = new Color(.72f, .88f, 1);
        static bool Way(Vector3 p, Vector3 at, Vector3 o, Vector3 side) { var d = p - at; return Mathf.Abs(Vector3.Dot(d, side)) < 1.05f && Mathf.Abs(Vector3.Dot(d, o)) < .5f; }
        /// <summary>The room somebody stands in, or -1.</summary>
        public static int Room(Vector3 p) { if (p.y > -1.5f && p.y < World.Mr + .4f) for (int r = 0; r < 5; r++) { var d = p - World.DenMid(r); if (Mathf.Abs(d.x) < 2.25f && Mathf.Abs(d.z) < 2.25f) return r; } return -1; }
        static bool Hall(Vector3 p) => p.y > -1.5f && p.y < World.Mh + .4f && p.x > World.Mx0 - .1f && p.x < World.Mx1 + .1f && p.z > World.Rz0 - .1f && p.z < World.Mz1 + .1f;
        public static bool In(Vector3 p) { if (Hall(p) || Room(p) >= 0) return true; if (p.y < -1.5f || p.y > 3) return false; foreach (var g in gates) if (Way(p, g.at, g.o, g.side)) return true; return false; }
        public static void Gone() { gates.Clear(); root = null; seen = -1; outT = 0; }
        static void Wake(Transform t, bool on) { if (t && t.gameObject.activeSelf != on) { t.gameObject.SetActive(on); Physics.SyncTransforms(); } }
        /// <summary>Hops into a room, for its moderator and the owner.</summary>
        public static void Go(int room) { if (room < 0 || room >= 5 || !Staff.May(room) || Run.phase != Phase.Camp || !World.ModRoot) return; Wake(World.ModRoot, true); Wake(World.denRoot[room], true); Owner.Poof(Rig.I.head, ice); Rig.I.Teleport(World.DenMid(room) + World.DenOut(room) * 1.1f, U.YawOf(-World.DenOut(room))); HUD.Fade(.25f); Owner.Poof(Rig.I.head, ice); }

        public static void Furnish(Transform t)
        {
            Gone(); var hall = World.ModRoot; if (!hall) return; root = t; bool art = Res.Has("mod_door"); string N(string s) => (art ? "mod_" : "owner_") + s; string kit = art ? "Staff" : "Owner"; var gm = World.Tile(kit, new Color(1.4f, 1.4f, 1.5f)); var frames = new List<(string, Vector3, Quaternion, Vector3)>();
            for (int r = -1; r < 5; r++)
            {
                int k = r; var o = r < 0 ? Vector3.back : World.DenOut(r); var at = r < 0 ? new Vector3(World.ModX, 0, World.Z1 + .2f) : World.DenDoor(r); var side = Vector3.Cross(Vector3.up, -o); var q = Quaternion.LookRotation(o); var c = r < 0 ? ice : Color.Lerp(World.denC[r], Color.white, .35f); var g = new Gate { r = r, at = at, o = o, side = side }; var home = r < 0 ? t : hall; gates.Add(g);
                foreach (int s in new[] { -1, 1 }) { var b = U.Box(t, at + o * .27f + side * (s * 1.11f) + Vector3.up * 1.35f, new Vector3(.3f, 2.7f, .14f), K.World, "post"); b.transform.localRotation = q; } var f = (N("frame"), at + o * .22f, q, Vector3.one); if (r < 0) World.Show(t, "hallway frame", gm, new List<(string, Vector3, Quaternion, Vector3)> { f }); else frames.Add(f);
                g.door = new GameObject("moderator door").transform; g.door.SetParent(t, false); g.door.localPosition = at; g.door.localRotation = q; for (int i = 0; i < 2; i++) { var leaf = U.Go("side", g.door, Res.Mesh(N("door")), Res.Char(kit)).transform; leaf.localPosition = new Vector3(0, 0, i == 0 ? .025f : -.025f); if (i == 1) leaf.localRotation = Quaternion.Euler(0, 180, 0); } U.Box(g.door, new Vector3(0, 1.3f, 0), new Vector3(1.94f, 2.6f, .16f), K.World, "door");
                var plate = UI.Slab(home, at + o * .44f + Vector3.up * 2.92f, 2.1f, .42f, new Color(.10f, .13f, .20f), .05f); plate.localRotation = Quaternion.LookRotation(-o + Vector3.up * .34f); g.sign = UI.Text(home, r < 0 ? "MODERATORS" : "", 2.3f, c); g.sign.transform.localPosition = at + o * .475f + Vector3.up * 2.91f; g.sign.transform.localRotation = plate.localRotation; if (r < 0) continue;
                float right = r == 4 ? 1.48f : 1.62f; frames.Add((N("pad"), at + o * .235f + side * right + Vector3.up * 1.12f, q, Vector3.one)); var pad = new GameObject("keypad " + (r + 1)).transform; pad.SetParent(hall, false); pad.localPosition = at + o * .29f + side * right + Vector3.up * 1.12f; g.veil = new Veil(t, at, o, World.denC[r], () => Staff.Claimed(k) ? Staff.Sign(k) + " and the owner" : "its moderator and the owner");
                UI.Add(new Thing { t = pad, r = .24f, col = c, title = () => "Keypad of Room " + (k + 1), info = () => Staff.Claimed(k) ? "This room belongs to " + Staff.Sign(k) : "Type your moderator code.\nYou get it from the owner of the game", can = () => hall.gameObject.activeSelf && !Owner.Is && !Staff.Is && !Staff.Claimed(k), use = h => StaffUi.Keypad(k) });
                var den = World.denRoot[r]; var m = World.DenMid(r); StaffUi.RoomBoard(den, r, m - o * 1.95f + Vector3.up * 1.12f, U.YawOf(o)); var things = new List<(string, Vector3, Quaternion, Vector3)>(); void Put(string n, Vector3 p, Vector3 look, Vector3 size, float s = 1) { if (!Res.Has(n)) return; things.Add((n, p, Quaternion.LookRotation(look), Vector3.one * s)); if (size.y > 0) { var b = U.Box(den, p + Vector3.up * (size.y * .5f), size, K.World, n); b.transform.localRotation = Quaternion.LookRotation(look); } }
                Put("table_long", m + side * 1.72f, -side, new Vector3(1.9f, .78f, .8f)); Put("shelf", m - side * 1.96f, side, new Vector3(1.6f, 2.2f, .4f)); Put("lamp_hang", m + Vector3.up * World.Mr, o, Vector3.zero); if (things.Count > 0) World.Show(den, "furniture", World.Tile("Decor", new Color(1.5f, 1.4f, 1.3f)), things);
            }
            World.Show(hall, "frames", gm, frames); if (Res.Has("lamp_hang")) { var lamps = new List<(string, Vector3, Quaternion, Vector3)>(); foreach (float z in new[] { 16.2f, 19.4f, 22.6f }) lamps.Add(("lamp_hang", new Vector3(World.ModX, World.Mh, z), Quaternion.identity, Vector3.one)); World.Show(hall, "lamps", World.Tile("Decor", new Color(1.5f, 1.4f, 1.3f)), lamps); }
        }

        // ---------- each frame in the castle
        public static void Tick(float dt)
        {
            if (!root || !World.ModRoot) return; var me = Rig.I.head; int den = Room(me); bool wake = den >= 0 || Hall(me); if (seen != Staff.changes) { seen = Staff.changes; foreach (var g in gates) if (g.r >= 0) { g.sign.text = Staff.Sign(g.r).ToUpper(); g.sign.fontSize = 2.3f; PartyUi.Fit(g.sign, 1.95f); } }
            foreach (var g in gates)
            {
                bool near = false, way = false; foreach (var p in Player.All) { if (!near && (p.head - g.at).Flat().magnitude < 2.3f && (g.r < 0 || Staff.May(p, g.r))) near = true; if (Way(p.head, g.at, g.o, g.side)) way = true; } g.open = near || way && g.lift > .3f; float to = g.open ? 1 : 0;
                if (g.lift != to) { if (g.open != g.was) { g.was = g.open; Snd.Play(g.open ? "door_open" : "door_lock", g.at + Vector3.up, .8f); } g.lift = Mathf.MoveTowards(g.lift, to, dt * 1.25f); g.door.localPosition = g.at + Vector3.up * (2.56f * U.Smooth(0, 1, g.lift)); Physics.SyncTransforms(); }
                if (g.r < 0) { wake |= g.lift > 0; continue; } Wake(World.denRoot[g.r], g.lift > 0 || den == g.r); g.veil.Tick(den != g.r && !Staff.May(g.r), g.lift, dt);
            }
            Wake(World.ModRoot, wake); if (den >= 0 && !Staff.May(den)) { outT += dt; if (outT > 2.5f) { outT = 0; Owner.Poof(me, ice); Rig.I.Teleport(World.DenDoor(den) + World.DenOut(den) * 1.3f, U.YawOf(World.DenOut(den))); HUD.Fade(.25f); UI.Toast("BACK TO THE HALLWAY", "This room is not yours", 3, ice); } } else outT = 0;
        }
    }
}
