using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The map of a floor: which rooms there are, how they hang together and where they stand. Everything here comes from the seed and uses whole numbers, so every headset gets the same floor.</summary>
    public static partial class World
    {
        const int Branches = 0, Snake = 1, Ring = 2, Hub = 3, Maze = 4, Wings = 5, Spine = 6, Eight = 7;
        public static readonly string[] StyleName = { "branches", "snake", "ring", "hub", "maze", "two wings", "spine", "figure eight" };
        /// <summary>The kind of floor we are on, and which rooms it likes: 0 all sizes, 1 few big ones, 2 many small ones, 3 all sizes with long ways.</summary>
        public static int style, sizes;
        static readonly Dictionary<Vector2Int, Room> used = new Dictionary<Vector2Int, Room>(); static Room tip; static Vector2Int cellLo, cellHi;
        /// <summary>Deals the kinds of floors like cards: every kind comes once before one comes again, and never twice in a row.</summary>
        static int Deal(int seed, int floor, int n, int salt)
        {
            int[] Hand(int k) { var l = new int[n]; for (int i = 0; i < n; i++) l[i] = i; new Rng(seed * 13 + k * 7877 + salt).Shuffle(l); return l; } int b = floor / n; var h = Hand(b); if (b > 0 && h[0] == Hand(b - 1)[n - 1]) (h[0], h[1]) = (h[1], h[0]); return h[floor % n];
        }
        /// <summary>Nobody starts in a maze: then the first two floors change places.</summary>
        static int StyleOf(int seed, int floor) => Deal(seed, floor < 2 && Deal(seed, 0, 8, 3) == Maze ? 1 - floor : floor, 8, 3);
        public static char[] Letters(Room q) { var l = new char[q.w * q.h]; for (int i = 0; i < l.Length; i++) l[i] = q.map[i % q.w, i / q.w]; return l; }

        /// <summary>Draws the map of a floor. Everyone with the same seed gets the same floor.</summary>
        public static void Plan(int seed, int floor)
        {
            var r = new Rng(seed * 31 + floor * 977 + 5); rooms.Clear(); links.Clear(); used.Clear(); shown.Clear(); tip = null; int fi = floor % 6; bool boss = fi % 2 == 1; style = StyleOf(seed, floor); sizes = Deal(seed, floor, 4, 71); if (style == Maze && sizes == 1) sizes = 2; int fights = 4 + (fi >= 2 ? 1 : 0), extra = sizes == 1 ? 5 : sizes == 2 ? 7 : 6; Draw(r, fights + extra + 2); Depths();
            // the last room is far away at a dead end, special rooms like dead ends too
            bool Leaf(Room q) => DoorsOf(q) == 1 && q.id != 0; var leaves = rooms.FindAll(Leaf); leaves.Sort((a, b) => b.depth != a.depth ? b.depth.CompareTo(a.depth) : a.id.CompareTo(b.id)); var end = tip != null && Leaf(tip) && tip.depth >= leaves[0].depth - 1 ? tip : leaves[0]; leaves.Remove(end); foreach (var q in rooms) q.type = RT.Combat; end.type = boss ? RT.Boss : RT.Exit; rooms[0].type = RT.Start; end.size = -1;
            var sp = new List<RT> { RT.Treasure, RT.Shop, RT.Shrine }; var ex = new List<RT> { RT.Rest, RT.Challenge, RT.Cursed, RT.Treasure, RT.Climb, RT.Levers, RT.Well, RT.Smith, RT.Captive }; if (floor > 0) ex.Add(RT.Arena); r.Shuffle(ex); for (int i = 3; i < extra; i++) sp.Add(ex[i - 3]); if (boss && !sp.Contains(RT.Rest)) sp[4] = RT.Rest;
            var free = rooms.FindAll(q => q.type == RT.Combat && q.size < 2); int more = rooms.FindAll(q => q.type == RT.Combat).Count - free.Count; r.Shuffle(leaves); foreach (var q in leaves) { if (sp.Count == 0) break; if (q.size > 1 || q.depth < 2 && free.Count + more > fights + 4) continue; q.type = sp[0]; sp.RemoveAt(0); free.Remove(q); }
            r.Shuffle(free); foreach (var t in sp) { if (free.Count + more <= fights || free.Count == 0) break; int i = free.FindIndex(q => q.depth >= 2); if (i < 0) i = 0; free[i].type = t; free.RemoveAt(i); }
            free = rooms.FindAll(q => q.type == RT.Combat); free.Sort((a, b) => b.depth != a.depth ? b.depth.CompareTo(a.depth) : a.id.CompareTo(b.id)); int el = Mathf.Min(1 + (fi >= 3 ? 1 : 0) + (Curse.Lv >= 3 ? 1 : 0), Mathf.Max(0, free.Count - 2)); for (int i = 0; i < el; i++) { var q = free[r.I(Mathf.Min(3, free.Count))]; q.type = RT.Elite; free.Remove(q); }
            // rewards shown on the doors
            var bag = new List<Reward>(); while (bag.Count < 12) { bag.Add(Reward.Boon); bag.Add(Reward.Bananas); bag.Add(Reward.Weapon); bag.Add(Reward.Boon); bag.Add(Reward.Heal); bag.Add(Reward.Gear); bag.Add(Reward.Bananas); if (fi % 2 == 1) bag.Add(Reward.Golden); bag.Add(Reward.MaxHp); } var head = bag.GetRange(0, 3); bag.RemoveRange(0, 3); r.Shuffle(head); r.Shuffle(bag); bag.InsertRange(0, head); int bi = 0; var order = new List<Room>(rooms); order.Sort((a, b) => a.depth != b.depth ? a.depth.CompareTo(b.depth) : a.id.CompareTo(b.id)); foreach (var q in order) { if (q.type == RT.Combat) q.reward = bag[bi++ % bag.Count]; else if (q.type == RT.Elite) q.reward = r.P(.4f) ? Reward.Boon : r.P(.5f) ? Reward.Weapon : Reward.Gear; else if (q.type == RT.Boss) q.reward = Reward.Boon; }
            // a few extra doors make loops
            float loop = style switch { Branches => .35f, Maze => .45f, Spine => .2f, Snake => .06f, _ => .12f }; foreach (var q in rooms) for (int d = 0; d < 2; d++) if (q.link[d] < 0 && used.TryGetValue(q.cell + new Vector2Int(dx[d], dz[d]), out var o) && o != end && q != end && (style == Maze || (q.Fight || q.id == 0) && o.Fight) && r.P(loop)) Join(q, o);
            // one secret room behind a cracked wall, sometimes two
            var hosts = rooms.FindAll(q => q.type == RT.Combat || q.type == RT.Elite); r.Shuffle(hosts); int hidden = r.P(.35f) ? 2 : 1; for (int t = 0; t < 2 && hidden > 0; t++) foreach (var q in hosts) { int d0 = r.I(4); for (int k = 0; k < 4; k++) { int d = d0 + k & 3; var c = q.cell + new Vector2Int(dx[d], dz[d]); if (q.link[d] >= 0 || used.ContainsKey(c) || t == 0 && Crowd(c) > 1) continue; var s = New(r, c, q); s.type = RT.Secret; s.depth = q.depth + 1; hidden--; break; } if (hidden <= 0) break; }
            foreach (var q in rooms) Shape(q, floor); foreach (var q in rooms) for (int d = 0; d < 2; d++) if (q.link[d] >= 0) { var o = rooms[q.link[d]]; var l = new Link { a = q, b = o, dir = d, secret = q.type == RT.Secret || o.type == RT.Secret, sealedDoor = o == end || q == end }; links.Add(l); q.links.Add(l); o.links.Add(l); }
            Place(new Rng(seed * 7 + floor * 131 + 77)); foreach (var q in rooms) { Grid(q); q.theme = Theme(q, new Rng(q.seed + 909)); } foreach (var l in links) Hallway(l);
        }

        // ---------- the shape of a floor
        static int Way(Vector2Int a, Vector2Int b) { for (int d = 0; d < 4; d++) if (a.x + dx[d] == b.x && a.y + dz[d] == b.y) return d; return -1; }
        static int DoorsOf(Room q) { int n = 0; foreach (int l in q.link) if (l >= 0) n++; return n; }
        static int Crowd(Vector2Int c) { int n = 0; for (int d = 0; d < 4; d++) if (used.ContainsKey(c + new Vector2Int(dx[d], dz[d]))) n++; return n; }
        static void Join(Room a, Room b) { int d = Way(a.cell, b.cell); if (d < 0) return; a.link[d] = b.id; b.link[(d + 2) & 3] = a.id; }
        static Room New(Rng r, Vector2Int c, Room from) { var q = new Room { id = rooms.Count, cell = c, seed = (int)(r.Next() & 0xFFFFFF) }; cellLo = rooms.Count == 0 ? c : Vector2Int.Min(cellLo, c); cellHi = rooms.Count == 0 ? c : Vector2Int.Max(cellHi, c); rooms.Add(q); used[c] = q; if (from != null) Join(from, q); return q; }
        /// <summary>Adds a room next to one that is already there.</summary>
        static void Twig(Rng r)
        {
            for (int t = 0; t < 600; t++)
            {
                var f = rooms[style == Branches && r.P(.55f) ? rooms.Count - 1 - r.I(Mathf.Min(3, rooms.Count)) : r.I(rooms.Count)]; int d = r.I(4); var c = f.cell + new Vector2Int(dx[d], dz[d]); if (f == tip || used.ContainsKey(c)) continue; var lo = Vector2Int.Min(cellLo, c); var hi = Vector2Int.Max(cellHi, c); if (t < 500 && (Mathf.Max(hi.x - lo.x, hi.y - lo.y) > 7 || DoorsOf(f) > (f.id == 0 ? 1 : 2) || Crowd(c) > 1 && r.P(.85f))) continue; New(r, c, f); return;
            }
        }
        static void Depths() { foreach (var q in rooms) q.depth = 99; var l = new List<Room> { rooms[0] }; rooms[0].depth = 0; for (int i = 0; i < l.Count; i++) foreach (int k in l[i].link) if (k >= 0 && rooms[k].depth > l[i].depth + 1) { rooms[k].depth = l[i].depth + 1; l.Add(rooms[k]); } }
        /// <summary>Puts the rooms of a floor on squared paper. Every kind of floor has its own way.</summary>
        static void Draw(Rng r, int total)
        {
            int turn = r.I(8); Vector2Int C(int x, int y) { if ((turn & 1) != 0) x = -x; if ((turn & 2) != 0) y = -y; return (turn & 4) != 0 ? new Vector2Int(y, x) : new Vector2Int(x, y); } Room Go(int x, int y, Room from) => New(r, C(x, y), from); switch (style)
            {
                case Snake: { int n = total - 2 - r.I(2), x = 0, y = 0, way = 1; var p = Go(0, 0, null); while (rooms.Count < n && y < 6) { int run = 1 + r.I(3), up = r.P(.3f) ? 2 : 1; for (; run > 0 && rooms.Count < n; run--) p = Go(x += way, y, p); for (; up > 0 && rooms.Count < n; up--) p = Go(x, ++y, p); way = -way; } tip = p; break; }
                case Ring:
                {
                    var s = total > 11 ? Go(0, -2, null) : null; int[] rx = { 0, 1, 1, 1, 0, -1, -1, -1 }, ry = { -1, -1, 0, 1, 1, 1, 0, -1 }; var ring = new Room[8]; int gap = r.P(.4f) ? 1 + r.I(6) : -1; for (int i = 0; i < 8; i++) ring[i] = Go(rx[i], ry[i], i == 0 ? s : ring[i - 1]); Join(ring[7], ring[0]);
                    int k = r.P(.5f) ? 0 : 2; var m = Go(0, 0, ring[k]); if (r.P(.8f)) Join(m, ring[k + 4]); m.size = 3; if (gap > 0) { var a = ring[gap]; var b = ring[gap + 1]; int d = Way(a.cell, b.cell); a.link[d] = -1; b.link[(d + 2) & 3] = -1; } int e = r.I(3); tip = e == 0 ? Go(0, 2, ring[4]) : e == 1 ? Go(2, 1, ring[3]) : Go(-2, 1, ring[5]); break;
                }
                case Hub:
                {
                    Room h = null; int n = r.P(.35f) ? 0 : 1 + r.I(2); for (int i = n; i >= 0; i--) h = Go(0, -i, h); h.size = n == 0 ? 1 : 2 + r.I(2); var arm = new List<(Room q, int d)>(); for (int d = 0; d < 4; d++) { var c = h.cell + new Vector2Int(dx[d], dz[d]); if (!used.ContainsKey(c)) arm.Add((New(r, c, h), d)); }
                    for (int t = 0; t < 900 && rooms.Count < total; t++) { int i = r.P(.35f) ? 0 : r.I(arm.Count), d = r.P(.55f) ? arm[i].d : r.I(4); var c = arm[i].q.cell + new Vector2Int(dx[d], dz[d]); if (used.ContainsKey(c) || Crowd(c) > 1 || Mathf.Abs(c.x - h.cell.x) > 4 || Mathf.Abs(c.y - h.cell.y) > 4) continue; arm[i] = (New(r, c, arm[i].q), d); } break;
                }
                case Maze: { int w = total > 12 ? 4 : r.P(.4f) ? 5 : 4, h = total > 12 ? 4 : 3; var l = new List<(int x, int y, Room q)> { (0, 0, Go(0, 0, null)) }; while (rooms.Count < total && l.Count > 0) { var (x, y, q) = l[l.Count - 1]; int d0 = r.I(4), k = 0; for (; k < 4; k++) { int d = d0 + k & 3, a = x + dx[d], b = y + dz[d]; if (a < 0 || b < 0 || a >= w || b >= h || used.ContainsKey(C(a, b))) continue; l.Add((a, b, Go(a, b, q))); break; } if (k == 4) l.RemoveAt(l.Count - 1); } break; }
                case Wings: { var s = Go(0, 0, null); int far = r.P(.5f) ? 1 : -1; for (int g = -1; g < 2; g += 2) { var a = Go(g, 0, s); var b = Go(2 * g, 0, a); var c = Go(2 * g, 1, b); if (r.P(.7f)) { var d = Go(g, 1, c); Join(d, a); } if (g == far) tip = r.P(.5f) ? Go(2 * g, 2, c) : Go(3 * g, 1, c); } break; }
                case Spine:
                {
                    int n = total > 12 ? 6 : 5; Room p = null; var l = new List<Room>(); for (int i = 0; i < n; i++) l.Add(p = Go(i, 0, p)); tip = p; var slot = new List<int>(); for (int i = 1; i < n - 1; i++) { slot.Add(i); slot.Add(-i); } r.Shuffle(slot); foreach (int i in slot) { if (rooms.Count >= total) break; int x = Mathf.Abs(i), y = i > 0 ? 1 : -1; var a = Go(x, y, l[x]); if (rooms.Count < total && r.P(.35f)) Go(x, 2 * y, a); } break;
                }
                case Eight: { var a = Go(0, 0, total > 11 ? Go(-1, 0, null) : null); var b = Go(1, 0, a); var m = Go(1, 1, b); Join(Go(0, 1, m), a); m.size = 2; var e = Go(2, 1, m); var f = Go(2, 2, e); Join(Go(1, 2, f), m); tip = r.P(.5f) ? Go(3, 2, f) : Go(2, 3, f); break; }
                default: New(r, Vector2Int.zero, null); break;
            }
            for (int t = 0; t < 40 && rooms.Count < total; t++) Twig(r);
        }

        // ---------- where the rooms stand
        /// <summary>First every row and column gets plenty of space. Then the floor is pulled together, corridor by corridor, until each one has the length it wants or something is in the way. Rooms with a door between them stay in line. All numbers are meters.</summary>
        static void Place(Rng r)
        {
            int n = rooms.Count; var p = new[] { new int[n], new int[n] }; int Half(int ax, Room q) => ax == 0 ? q.w : q.h; int At(int ax, Room q) => ax == 0 ? q.cell.x : q.cell.y; for (int ax = 0; ax < 2; ax++) { int at = 0, before = 0; for (int c = ax == 0 ? cellLo.x : cellLo.y; c <= (ax == 0 ? cellHi.x : cellHi.y); c++) { int big = 0; foreach (var q in rooms) if (At(ax, q) == c) big = Mathf.Max(big, Half(ax, q)); at += before + big + 13; before = big; foreach (var q in rooms) if (At(ax, q) == c) p[ax][q.id] = at; } }
            int Ax(Link l) => l.dir == 1 ? 0 : 1; int Len(Link l) { int ax = Ax(l); return p[ax][l.b.id] - p[ax][l.a.id] - Half(ax, l.a) - Half(ax, l.b); }
            // the ground of a corridor, with space for niches: twice its middle and twice its half size
            void Lane(Link l, out int x, out int z, out int w, out int h) { int ax = Ax(l), len = Len(l), s = 2 * (p[ax][l.a.id] + Half(ax, l.a)) + len, o = 2 * p[1 - ax][l.a.id]; x = ax == 0 ? s : o; z = ax == 0 ? o : s; w = ax == 0 ? len : 6; h = ax == 0 ? 6 : len; }
            bool Hit(Room a, Room b) => Mathf.Abs(p[0][a.id] - p[0][b.id]) < a.w + b.w + 4 && Mathf.Abs(p[1][a.id] - p[1][b.id]) < a.h + b.h + 4; bool Linked(Room a, Room b) { foreach (int k in a.link) if (k == b.id) return true; return false; }
            bool Crossed() { for (int i = 0; i < links.Count; i++) { var l = links[i]; Lane(l, out int x, out int z, out int w, out int h); foreach (var q in rooms) if (q != l.a && q != l.b && Mathf.Abs(x - 2 * p[0][q.id]) < w + 2 * q.w + 3 && Mathf.Abs(z - 2 * p[1][q.id]) < h + 2 * q.h + 3) return true; for (int j = 0; j < i; j++) { Lane(links[j], out int a, out int b, out int c, out int d); if (Mathf.Abs(x - a) < w + c + 2 && Mathf.Abs(z - b) < h + d + 2) return true; } } return false; }
            var go = new bool[n]; var todo = new List<Room>(); bool Pull(Link l)
            {
                int ax = Ax(l), i = 0; System.Array.Clear(go, 0, n); todo.Clear(); go[l.b.id] = true; todo.Add(l.b); while (true)
                {
                    for (; i < todo.Count; i++) { var q = todo[i]; foreach (var k in q.links) { var o = k.Other(q); if (go[o.id] || Ax(k) == ax && k.b == q && Len(k) > 3) continue; if (o == l.a) return false; go[o.id] = true; todo.Add(o); } }
                    foreach (var q in todo) p[ax][q.id]--; Room bad = null; foreach (var q in todo) { foreach (var o in rooms) if (!go[o.id] && Hit(q, o) && !Linked(q, o)) { bad = o; break; } if (bad != null) break; } if (bad == null && !Crossed()) return true; foreach (var q in todo) p[ax][q.id]++; if (bad == null || bad == l.a) return false; go[bad.id] = true; todo.Add(bad);
                }
            }
            foreach (var l in links) l.want = l.secret ? 3 + r.I(2) : r.Weighted(sizes == 3 ? 1 : 3, 4, sizes == 3 ? 6 : 3) switch { 0 => 3 + r.I(2), 1 => 5 + r.I(3), _ => 8 + r.I(5) }; for (int t = 0; t < 3; t++) foreach (var l in links) while (Len(l) > l.want && Pull(l)) { }
            foreach (var q in rooms) q.c = new Vector3(p[0][q.id] - p[0][0], 0, p[1][q.id] - p[1][0]);
        }
        /// <summary>Gives a corridor its shape: straight, with niches, a wide hall, or a bridge over a pit. The ends and the door in the middle always stay narrow.</summary>
        static void Hallway(Link l)
        {
            var r = new Rng(l.a.seed * 3 + l.b.seed * 5 + 11); float len = l.dir == 1 ? l.b.c.x - l.a.c.x - l.a.HW - l.b.HW : l.b.c.z - l.a.c.z - l.a.HH - l.b.HH, m = len * .5f; l.parts.Clear(); l.kind = l.secret || len < 6 ? 0 : len < 8 ? r.Weighted(3, 3, 2) : r.Weighted(2, 3, 2.5f, 3.5f);
            void P(float a, float b, float lf, float rt, bool pit = false) { if (b - a < .05f) return; int k = l.parts.Count - 1; if (k >= 0 && !pit && !l.parts[k].pit && l.parts[k].l == lf && l.parts[k].r == rt) { var t = l.parts[k]; t.b = b; l.parts[k] = t; } else l.parts.Add(new Part { a = a, b = b, l = lf, r = rt, pit = pit }); }
            const float N = 1.5f, E = .8f; if (l.kind == 0) { P(0, len, N, N); return; } int both = r.I(3); float wide = l.kind == 3 && r.P(.4f) ? N : 2.6f; P(0, E, N, N); for (int h = 0; h < 2; h++)
            {
                float a = h == 0 ? E : m + E, b = h == 0 ? m - E : len - E, c = (a + b) * .5f; bool on = both == 2 || both == h; if (!on) P(a, b, N, N); else if (l.kind == 1) { float s = Mathf.Min(1.2f, (b - a) * .5f); bool left = r.P(.5f); P(a, c - s, N, N); P(c - s, c + s, left ? 2.8f : N, left ? N : 2.8f); P(c + s, b, N, N); } else if (l.kind == 2) P(a, b, wide, wide); else { float s = b - a > 5 ? 2 : 1; P(a, c - s, wide, wide); P(c - s, c + s, wide, wide, true); P(c + s, b, wide, wide); } if (h == 0) P(m - E, m + E, N, N);
            }
            P(len - E, len, N, N);
        }
    }
}
