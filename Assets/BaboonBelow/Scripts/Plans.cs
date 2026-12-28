using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The bones of the dungeon: walls, roofs, tiles and corridors, built from the plans of the rooms.</summary>
    public static partial class World
    {
        const float Lintel = 3.1f, BarH = 1.95f;
        /// <summary>Finds every piece of wall around the open floor of a room. Decorations, torches and corners go by this list.</summary>
        static void Edges(Room q)
        {
            q.edges.Clear(); for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++)
            {
                if (q.map[x, z] == 'W') continue; for (int d = 0; d < 4; d++) { int a = x + dx[d], b = z - dz[d]; bool rim = a < 0 || b < 0 || a >= q.w || b >= q.h; if (!rim && q.map[a, b] != 'W') continue; var o = new Vector3(dx[d], 0, dz[d]); int i = d % 2 == 0 ? x - q.w / 2 : z - q.h / 2; bool open = rim && q.link[d] >= 0; q.edges.Add(new Edge { p = q.TilePos(x, z) + o, inn = -o, d = d, i = i, door = open && i == 0, near = open && Mathf.Abs(i) == 1 }); }
            }
        }

        // ---------- roofs
        /// <summary>How far every corner of a tile is from the next wall. The roof starts at the walls and rises from there.</summary>
        static void Vault(Room q)
        {
            var f = new float[q.w + 1, q.h + 1]; bool Rim(int x, int z) => q.Stone(x, z) || q.Stone(x - 1, z) || q.Stone(x, z - 1) || q.Stone(x - 1, z - 1); var rim = new List<Vector2Int>(); for (int x = 0; x <= q.w; x++) for (int z = 0; z <= q.h; z++) if (Rim(x, z)) rim.Add(new Vector2Int(x, z)); for (int x = 0; x <= q.w; x++) for (int z = 0; z <= q.h; z++) { int b = 9999; foreach (var o in rim) b = Mathf.Min(b, (o.x - x) * (o.x - x) + (o.y - z) * (o.y - z)); f[x, z] = Mathf.Sqrt(b); } q.far = f;
        }
        static float Rise(Room q, int x, int z) { float f = Mathf.Clamp01(q.far[x, z] / 3); return q.vault * f * (2 - f); }
        /// <summary>How high the roof is over a point. Whatever hangs from the roof starts here.</summary>
        public static float RoofY(Room q, Vector3 p)
        {
            if (q.far == null) Vault(q); float a = Mathf.Clamp((p.x - q.c.x) * .5f + q.w * .5f, 0, q.w - .001f), b = Mathf.Clamp(q.h * .5f - (p.z - q.c.z) * .5f, 0, q.h - .001f); int x = (int)a, z = (int)b; a -= x; b -= z; return q.top + Mathf.Lerp(Mathf.Lerp(Rise(q, x, z), Rise(q, x + 1, z), a), Mathf.Lerp(Rise(q, x, z + 1), Rise(q, x + 1, z + 1), a), b);
        }
        /// <summary>The ceiling: low at the walls, higher in the middle, and only over open floor.</summary>
        static void Roof(Room q)
        {
            if (q.far == null) Vault(q); var at = new int[q.w + 1, q.h + 1]; int V(int x, int z) { if (at[x, z] > 0) return at[x, z] - 1; var p = q.c + new Vector3(x * 2 - q.HW, 0, q.HH - z * 2); p.y = q.top + Rise(q, x, z) + (q.far[x, z] > 0 ? (N(p.x * 2, p.z * 2) - .5f) * .25f : 0); int k = mw.V(p, Vector3.down, Vector3.right, new Vector2(p.x, p.z) / 2.8f, Mathf.Clamp01((N(p.x, p.z) - .40f) * 1.9f) * .4f, .75f); at[x, z] = k + 1; return k; }
            for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++) if (q.map[x, z] != 'W') mw.Quad(V(x, z + 1), V(x + 1, z + 1), V(x + 1, z), V(x, z));
        }

        // ---------- walls
        static readonly List<Vector2> rows = new List<Vector2>();
        /// <summary>The outline of a wall from the floor to the roof: a stone foot, a flat middle and a ledge on top.</summary>
        static void Outline(float y0, float y1, bool trim)
        {
            rows.Clear(); if (!trim || y0 != 0 || y1 < 3.3f) { int k = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 1.1f)); for (int i = 0; i <= k; i++) rows.Add(new Vector2(Mathf.Lerp(y0, y1, i / (float)k), 0)); return; }
            rows.Add(new Vector2(0, .15f)); rows.Add(new Vector2(.40f, .14f)); rows.Add(new Vector2(.52f, 0)); float b = y1 - .98f; int n = Mathf.Max(1, Mathf.RoundToInt((b - .52f) / 1.05f)); for (int i = 1; i < n; i++) rows.Add(new Vector2(Mathf.Lerp(.52f, b, i / (float)n), 0)); rows.Add(new Vector2(b, .015f)); rows.Add(new Vector2(y1 - .78f, .15f)); rows.Add(new Vector2(y1, .2f));
        }
        /// <summary>A strip of wall with a stone foot and a ledge on top. At both ends, -1 fits into a corner of the room, 1 goes around a corner that sticks out, and 0 just stops.</summary>
        static void Wall(MeshB m, Vector3 a, Vector3 b, Vector3 inn, float y0, float y1, float laym, bool trim = true, float e0 = 0, float e1 = 0)
        {
            var dir = (b - a).normalized; float len = (b - a).magnitude, hi = y1 > 3.3f ? y1 - 1.4f : 3; int n = Mathf.Max(1, Mathf.RoundToInt(len)); Outline(y0, y1, trim); int s = m.v.Count, R = rows.Count; var tan = -dir;
            for (int j = 0; j < R; j++) for (int i = 0; i <= n; i++) { var p = a + dir * (len * i / n + (i == 0 ? -e0 : i == n ? e1 : 0) * rows[j].y) + inn * rows[j].y; p.y = rows[j].x; int j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(R - 1, j + 1); var nn = (inn * (rows[j1].x - rows[j0].x) - Vector3.up * (rows[j1].y - rows[j0].y)).normalized; var q = p + (i > 0 && i < n && j > 0 && j < R - 1 ? Wob(p) : Vector3.zero); float wx = Mathf.Abs(dir.x) > .5f ? p.x : p.z; float l = Mathf.Clamp01((N(p.x + p.y * .7f, p.z) - .42f) * 1.7f * laym + (1 - Mathf.Clamp01(p.y / .8f)) * .35f * laym); m.V(q, nn, tan, new Vector2(-wx * Mathf.Sign(Vector3.Dot(tan, Mathf.Abs(dir.x) > .5f ? Vector3.right : Vector3.forward)) / -2.6f, p.y / 2.6f), l, Mathf.Lerp(.52f, 1, Mathf.Clamp01(p.y / 1.0f)) * Mathf.Lerp(1, .62f, Mathf.Clamp01((p.y - hi) / 1.4f))); }
            for (int j = 0; j < R - 1; j++) for (int i = 0; i < n; i++) { int k = s + j * (n + 1) + i; bool f = Vector3.Dot(Vector3.Cross(Vector3.up, dir), inn) > 0; if (f) m.Quad(k, k + n + 1, k + n + 2, k + 1); else m.Quad(k, k + 1, k + n + 2, k + n + 1); }
        }
        /// <summary>One straight wall of a room: side d of the tiles a to b in a row or column. A door leaves a gap.</summary>
        static void Strip(Room q, int d, int line, int a, int b)
        {
            bool ew = d % 2 == 1; int n = ew ? q.h : q.w; Vector3 At(int i) => ew ? q.TilePos(line, i) : q.TilePos(i, line); bool St(int i) => ew ? q.Stone(line, i) : q.Stone(i, line); var o = new Vector3(dx[d], 0, dz[d]); var t = ew ? Vector3.back : Vector3.right; var p0 = At(a) + o - t; var p1 = At(b) + o + t; float e0 = St(a - 1) ? -1 : 1, e1 = St(b + 1) ? -1 : 1, up = q.top + q.vault + .5f; bool rim = line == (d == 1 ? q.w - 1 : d == 2 ? q.h - 1 : 0);
            if (!rim || q.link[d] < 0 || a > n / 2 || b < n / 2) { Wall(mw, p0, p1, -o, 0, q.top, 1, true, e0, e1); if (rim) Col(q, p0, p1, o, 0, up, .6f); return; }
            var m = At(n / 2) + o; var m0 = m - t * 1.5f; var m1 = m + t * 1.5f; Wall(mw, p0, m0, -o, 0, q.top, 1, true, e0, 0); Wall(mw, m1, p1, -o, 0, q.top, 1, true, 0, e1); Wall(mw, m0, m1, -o, Lintel, q.top, 1, false); Col(q, p0, m0, o, 0, up, .6f); Col(q, m1, p1, o, 0, up, .6f); Col(q, m0, m1, o, Lintel, up, .6f);
        }
        /// <summary>Walls with their doorways, stone blocks, corners and the ceiling.</summary>
        static void Shell(Room q, Rng r)
        {
            for (int d = 0; d < 4; d++) { bool ew = d % 2 == 1; int nl = ew ? q.w : q.h, na = ew ? q.h : q.w; for (int l = 0; l < nl; l++) for (int a = 0; a < na; a++) { bool Face(int i) => i < na && !(ew ? q.Stone(l, i) : q.Stone(i, l)) && (ew ? q.Stone(l + dx[d], i) : q.Stone(i, l - dz[d])); if (!Face(a)) continue; int b = a; while (Face(b + 1)) b++; Strip(q, d, l, a, b); a = b; } }
            float up = q.top + q.vault + .15f; Rects(q, k => k == 'W', (m, x, z) => U.Box(q.root, m + Vector3.up * (up * .5f - .5f), new Vector3(x, up + 1, z), K.World, "stone")); Corners(q, r); Roof(q); U.Box(q.root, Vector3.up * (up + .2f), new Vector3(q.HW * 2 + 1, .4f, q.HH * 2 + 1), K.World, "ceiling");
        }
        /// <summary>Pillars or slanted stones in the corners of a room.</summary>
        static void Corners(Room q, Rng r)
        {
            int bi = System.Array.IndexOf(Biome.All, bm), put = 0; bool slant = q.type != RT.Boss && r.P(.3f); for (int x = 0; x <= q.w; x++) for (int z = 0; z <= q.h; z++)
            {
                bool nw = q.Stone(x - 1, z - 1), ne = q.Stone(x, z - 1), sw = q.Stone(x - 1, z), se = q.Stone(x, z); if ((nw ? 1 : 0) + (ne ? 1 : 0) + (sw ? 1 : 0) + (se ? 1 : 0) != 3 || put > 11) continue; var i = new Vector3(!ne || !se ? 1 : -1, 0, !nw || !ne ? 1 : -1); var p = q.c + new Vector3(x * 2 - q.HW, 0, q.HH - z * 2); bool door = false; for (int d = 0; d < 4; d++) if (q.link[d] >= 0 && (q.c + new Vector3(dx[d] * q.HW, 0, dz[d] * q.HH) - p).Flat().sqrMagnitude < 10) door = true; if (door) continue; put++;
                if (slant) { const float L = .92f; var a = p + new Vector3(i.x * L, 0, 0); var b = p + new Vector3(0, 0, i.z * L); var inn = i.normalized; Wall(mw, a - inn * .06f, b - inn * .06f, inn, 0, q.top + .25f, 1); var c = U.Box(q.root, (a + b) * .5f - inn * .41f - q.c + Vector3.up * q.top * .5f, new Vector3(1.5f, q.top, .6f), K.World, "corner"); c.transform.rotation = Quaternion.LookRotation(inn); }
                else Solid(q, bi == 4 ? "column" : "pillar", p + i * .28f, Quaternion.Euler(0, bi == 4 ? 0 : r.I(4) * 90, 0), bi == 4 ? new Vector3(.86f, .90f * q.top / 4.4f, .86f) : new Vector3(1.05f, 1.12f * q.top / 4.4f, 1.05f));
            }
        }
        /// <summary>Puts tiles of the same kind together to as few rectangles as possible. Gives the middle and the size in meters.</summary>
        static void Rects(Room q, System.Func<char, bool> take, System.Action<Vector3, float, float> put)
        {
            var done = new bool[q.w, q.h]; bool Ok(int x, int z) => x < q.w && z < q.h && !done[x, z] && take(q.map[x, z]); for (int z = 0; z < q.h; z++) for (int x = 0; x < q.w; x++) { if (!Ok(x, z)) continue; int x1 = x, z1 = z; while (Ok(x1 + 1, z)) x1++; for (bool ok = true; ok;) { for (int i = x; i <= x1 && ok; i++) ok = Ok(i, z1 + 1); if (ok) z1++; } for (int i = x; i <= x1; i++) for (int j = z; j <= z1; j++) done[i, j] = true; put((q.TilePos(x, z) + q.TilePos(x1, z1)) * .5f - q.c, (x1 - x + 1) * 2, (z1 - z + 1) * 2); }
        }
        /// <summary>The floor you stand on. Pits stay open, and the way down has a lid of its own.</summary>
        static void FloorBoxes(Room q) { Rects(q, k => !Deep(k) && k != 'X', (m, x, z) => U.Box(q.root, m + Vector3.down * .5f, new Vector3(x, 1, z), K.World, "floor")); Rects(q, k => k == 'X', (m, x, z) => q.plugCol = U.Box(q.root, m + Vector3.down * .5f, new Vector3(2, 1, 2), K.World, "lid")); }

        // ---------- corridors
        /// <summary>Floor, walls and roof of a corridor, piece by piece. Pits have a bridge in the middle.</summary>
        static void HallShell(Link l, Vector3 p0, Vector3 o, Vector3 side)
        {
            const float H = Lintel; bool ew = l.dir == 1; float most = 1.5f, len = 0; foreach (var t in l.parts) { most = Mathf.Max(most, Mathf.Max(t.l, t.r)); len = t.b; } for (int i = 0; i < l.parts.Count; i++)
            {
                var t = l.parts[i]; float n = t.b - t.a; var m = p0 + o * ((t.a + t.b) * .5f); var u = m + side * ((t.r - t.l) * .5f); Vector3 At(float s, float w) => p0 + o * s + side * w; Vector3 Size(float a, float y, float w) => ew ? new Vector3(a, y, w) : new Vector3(w, y, a); float wx = ew ? n : t.l + t.r, wz = ew ? t.l + t.r : n; int nx = Mathf.Max(2, Mathf.RoundToInt(wx)), nz = Mathf.Max(2, Mathf.RoundToInt(wz)); float Dark_(Vector3 v) { float w = Vector3.Dot(v - m, side); return Mathf.Lerp(.55f, 1, Mathf.Clamp01(Mathf.Min(w + t.l, t.r - w) / .9f)); }
                Wall(mw, At(t.a, -t.l), At(t.b, -t.l), side, 0, H, 1, false); Wall(mw, At(t.a, t.r), At(t.b, t.r), -side, 0, H, 1, false); for (int k = -1; k <= 1; k += 2) { float w = k < 0 ? t.l : t.r; U.Box(l.root, At((t.a + t.b) * .5f, k * (w + most + .6f) * .5f) + Vector3.up * H * .5f - l.mid, Size(n, H, most + .6f - w), K.World, "wall"); if (i + 1 == l.parts.Count) continue; var next = l.parts[i + 1]; float v = k < 0 ? next.l : next.r; if (Mathf.Abs(v - w) > .01f) Wall(mw, At(t.b, k * w), At(t.b, k * v), v > w ? o : -o, 0, H, 1, false); }
                Slab(mw, u + new Vector3(-wx * .5f, H, -wz * .5f), wx, wz, nx, nz, false, Dark_, .5f); if (!t.pit) { Slab(mf, u - new Vector3(wx * .5f, 0, wz * .5f), wx, wz, nx, nz, true, Dark_, 1, (a, b) => (N(a * 3, b * 3) - .5f) * .03f); U.Box(l.root, u - l.mid + Vector3.down * .5f, new Vector3(wx, 1, wz), K.World, "floor"); continue; }
                // the pit goes down between the walls, and the bridge keeps the way safe
                float bot = lava ? -1.2f : -4; Sink(l.root, At(t.a, -t.l), At(t.b, -t.l), side, bot); Sink(l.root, At(t.a, t.r), At(t.b, t.r), -side, bot); Sink(l.root, At(t.a, -t.l), At(t.a, t.r), o, bot); Sink(l.root, At(t.b, -t.l), At(t.b, t.r), -o, bot); for (float s = t.a + 1; s < t.b; s += 2) Bridge(l.root, At(s, 0), ew); var g = U.Go(lava ? "lava" : "dark", l.root, Shapes.Disc, lava ? lavaM : Dark); g.transform.position = u + Vector3.up * (lava ? -.42f : -3.9f); g.transform.localScale = new Vector3(wx, 1, wz); if (lava) l.lights.Add(new LightSrc(u + Vector3.up * .1f, new Color(1.0f, .36f, .08f), 4.2f));
            }
            U.Box(l.root, p0 + o * len * .5f - l.mid + Vector3.up * (H + .25f), ew ? new Vector3(len, .5f, most * 2 + 1.2f) : new Vector3(most * 2 + 1.2f, .5f, len), K.World, "ceiling");
        }
        /// <summary>A wall that goes down into a pit and gets lost in the dark.</summary>
        static void Sink(Transform t, Vector3 a, Vector3 b, Vector3 inn, float bot)
        {
            var side = (b - a).normalized; int s = mw.v.Count, n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude)); for (int j = 0; j <= 2; j++) for (int i = 0; i <= n; i++) { float y = j == 0 ? 0 : j == 1 ? bot * .35f : bot; var v = Vector3.Lerp(a, b, i / (float)n); v.y = y; mw.V(v, inn, side, new Vector2((Mathf.Abs(side.x) > .5f ? v.x : v.z) / 2.6f, y / 2.6f), y == 0 ? .5f : 0, lava ? 1 : j == 0 ? .75f : j == 1 ? .3f : 0); }
            bool f = Vector3.Dot(Vector3.Cross(Vector3.up, side), inn) > 0; for (int j = 0; j < 2; j++) for (int i = 0; i < n; i++) { int k = s + j * (n + 1) + i; if (f) mw.Quad(k, k + 1, k + n + 2, k + n + 1); else mw.Quad(k, k + n + 1, k + n + 2, k + 1); } U.Box(t, (a + b) * .5f - inn * .14f - t.position + Vector3.up * (bot - 1) * .5f, new Vector3(Mathf.Abs(side.x) > .5f ? (b - a).magnitude : .2f, -bot - .9f, Mathf.Abs(side.x) > .5f ? .2f : (b - a).magnitude), K.World, "pitside");
        }

        // ---------- tiles
        /// <summary>Floor, pillars, blocks, pits, bridges and traps from the plan of the room.</summary>
        static void Tiles(Room q, Rng r)
        {
            var c = q.c; var L = q.lights; int bi = System.Array.IndexOf(Biome.All, bm); for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++)
            {
                var p = q.TilePos(x, z); char k = q.map[x, z]; if (k == 'W') continue; if (k == 'X') Shaft(q, p); if (Deep(k)) Pit(q, p, x, z); else if (k != 'X') Slab(mf, p + new Vector3(-1, 0, -1), 2, 2, 2, 2, true, v => Ao(q, v), 1, (a, b) => (N(a * 3, b * 3) - .5f) * .03f); bool Way(int a, int b) => !q.Stone(a, b) && (NavOf(q.map[a, b]) == 0 || q.map[a, b] == 'H'); switch (k)
                {
                    case 'C': TowerBlock(q, p); break; case '#': { float h = RoofY(q, p); if (bi == 4) mh.Add("column", p, Quaternion.identity, new Vector3(.82f, .90f * h / 4.4f, .82f)); else mp.Add("pillar", p, Quaternion.Euler(0, r.I(4) * 90, 0), new Vector3(1, 1.12f * h / 4.4f, 1)); U.Post(q.root, p - c, bi == 4 ? .28f : .34f, h, "pillar"); break; }
                    case 'B': Block(p); U.Box(q.root, p - c + Vector3.up * .58f, new Vector3(1.88f, 1.16f, 1.88f), K.World, "block"); break;
                    case 'b': Block(p, false, .5f); U.Box(q.root, p - c + Vector3.up * .28f, new Vector3(1.88f, .56f, 1.88f), K.World, "block"); break;
                    case 'L': mp.Add("brazier", p, Quaternion.Euler(0, r.R(0, 360), 0), 1.15f); U.Post(q.root, p - c, .16f, .72f, "brazier"); flames.Add((p + Vector3.up * .98f, .30f, 0, bm.torch)); L.Add(new LightSrc(p + Vector3.up * 1.5f, bm.torch * 1.1f, 9)); break;
                    case '=': Bridge(q.root, p, Way(x - 1, z) && Way(x + 1, z)); break;
                    case 'H': Bars(q, p, Way(x - 1, z) && Way(x + 1, z)); break;
                    case 'y': case 'Y': for (int d = 0; d < 4; d++) if (q.Stone(x + dx[d], z - dz[d])) { var o = new Vector3(dx[d], 0, dz[d]); Ivy(q.root, p + o * .90f, U.YawOf(-o), .95f, (q.top - .35f) / 3); } break;
                    case '^': mp.Add("spikeplate", p, Quaternion.identity, 1); { var t = U.Go("spikes", q.root, Res.Mesh("spikes"), Res.Char("Props")).transform; t.position = p + Vector3.down * .9f; t.localScale = new Vector3(1.55f, 1.1f, 1.55f); q.traps.Add(new Trap { k = '^', p = p, t = t, off = (x + z) % 2 * 1.6f }); } break;
                    case 'v': mp.Add("vent", p, Quaternion.identity, 1.3f); q.traps.Add(new Trap { k = 'v', p = p, off = ((x * 3 + z * 5) % 4) * 1.0f }); break;
                    case 'A': { var t = U.Go("axe", q.root, Res.Mesh("axetrap"), Res.Char("Props")).transform; float h = RoofY(q, p) - 4.4f; t.position = p + Vector3.up * 4.4f; t.localScale = Vector3.one * 1.17f; if (h > .1f) Bar(mw, p + Vector3.up * (4.35f + h * .5f), new Vector3(.09f, h * .5f + .05f, .09f), 2.6f, v => .8f, true, false); q.traps.Add(new Trap { k = 'A', p = p, t = t, off = (x + z) * .9f, axis = r.P(.5f) ? 0 : 90 }); break; }
                    case 'o': mp.Add("shroom_big", p, Quaternion.Euler(0, r.R(0, 360), 0), 1.25f); Glow(L, p + Vector3.up * 1.1f, new Color(.55f, .35f, 1f), 4, .2f); q.traps.Add(new Trap { k = 'o', p = p }); U.Box(q.root, p - c + Vector3.up * .25f, new Vector3(.3f, .5f, .3f), K.World, "stem"); break;
                    case 'i': { float h = RoofY(q, p) - .1f; mp.Add("vine", p + Vector3.up * h, Quaternion.Euler(0, r.R(0, 360), 0), new Vector3(1.2f, 1.12f * h / 4.3f, 1.2f), 1); var g = new GameObject("vine") { layer = K.Climb }; g.transform.SetParent(q.root, false); g.transform.position = p + Vector3.up * (h + .7f) * .5f; var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .06f; cc.height = h - .7f; } break;
                }
            }
            PitFloor(q);
        }
        /// <summary>Two meters of bridge with the top at the height of the floor. A plain stone one as long as there is no model for it.</summary>
        static void Bridge(Transform t, Vector3 p, bool ew)
        {
            if (Res.Has("bridge")) { var s = Res.Mesh("bridge").bounds.size; Batch("bridge").Add("bridge", p, Quaternion.Euler(0, s.x > s.z == ew ? 0 : 90, 0), 1); } else Bar(mw, p + Vector3.down * .13f, new Vector3(ew ? 1 : .95f, .13f, ew ? .95f : 1), 2.6f, v => .9f); U.Box(t, p - t.position + Vector3.down * .15f, new Vector3(ew ? 2 : 1.9f, .3f, ew ? 1.9f : 2), K.World, "bridge");
        }
        /// <summary>Bars over a pit. Hold on to them and swing across.</summary>
        static void Bars(Room q, Vector3 p, bool ew)
        {
            p += Vector3.up * BarH; if (Res.Has("bars")) Batch("bars").Add("bars", p, Quaternion.Euler(0, ew ? 90 : 0, 0), Vector3.one, 1); else for (int i = 0; i < 5; i++) { float a = -.8f + .4f * i; Bar(mw, p + (ew ? new Vector3(a, 0, 0) : new Vector3(0, 0, a)), ew ? new Vector3(.04f, .04f, 1) : new Vector3(1, .04f, .04f), 2.6f, v => 1); } U.Box(q.root, p - q.c, new Vector3(2, .09f, 2), K.Climb, "bars");
        }
        /// <summary>The bottom of all pits of a room in one piece: hot lava, or darkness far below.</summary>
        static void PitFloor(Room q)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var ix = new List<int>(); bool P(int a, int b) => a >= 0 && b >= 0 && a < q.w && b < q.h && Deep(q.map[a, b]); int n = lava ? 4 : 1; float y = lava ? -.42f : -3.9f; for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++)
            {
                if (!Deep(q.map[x, z])) continue; var p = q.TilePos(x, z) - q.c; int s = v.Count; for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) { v.Add(p + new Vector3(-1 + i * 2f / n, y, -1 + j * 2f / n)); bool e = i == 0 && !P(x - 1, z) || i == n && !P(x + 1, z) || j == 0 && !P(x, z + 1) || j == n && !P(x, z - 1); c.Add(!lava ? Color.white : e ? new Color(1, 0, 0, 1) : new Color(0, 0, 0, 1)); if (i < n && j < n) { int k = s + j * (n + 1) + i; ix.Add(k); ix.Add(k + n + 1); ix.Add(k + n + 2); ix.Add(k); ix.Add(k + n + 2); ix.Add(k + 1); } }
                if (!lava && (x + z) % 2 == 0 && q.map[x, z] == '~') mp.Add("spikes", q.c + p + Vector3.down * 3.9f, Quaternion.identity, new Vector3(1.6f, 2, 1.6f), .3f);
            }
            if (v.Count == 0) return; var m = new Mesh { name = "pit" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(ix, 0); m.RecalculateNormals(); m.RecalculateBounds(); U.Go(lava ? "lava" : "dark", q.root, m, lava ? lavaM : Dark);
        }
    }
}
