using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    public enum RT { Start, Combat, Elite, Treasure, Shop, Shrine, Cursed, Challenge, Rest, Secret, Boss, Exit, Camp, Climb, Arena, Levers, Well, Smith, Captive }
    public enum RS { Fresh, Fight, Done }

    /// <summary>One room of the dungeon: its plan, walking grid and everything built inside it.</summary>
    public sealed class Room
    {
        public int id, w, h, seed, depth; public Vector2Int cell; public Vector3 c; public RT type; public Reward reward; public RS state; public bool seen, lockable = true, taken; public readonly int[] link = { -1, -1, -1, -1 }; public char[,] map; public Transform root; public readonly List<LightSrc> lights = new List<LightSrc>(); public readonly List<Brk> brk = new List<Brk>(); public readonly List<Trap> traps = new List<Trap>(); public readonly List<Link> links = new List<Link>(); public readonly List<Vector3> spots = new List<Vector3>(), holes = new List<Vector3>(); public byte[] nav; public int nw, nh; public float enterAt, clearAt; public Vector3 altar, exit; public GameObject plug; public Collider plugCol; public readonly List<Vector4> occ = new List<Vector4>(); public readonly List<Edge> edges = new List<Edge>(); /// <summary>What the room looks like (Themes.cs) and how high its walls are.</summary>
        public int theme; public float top = K.WallH, vault = 1.1f; public float[,] far; /// <summary>How big a room has to be (0 small to 3 huge, -1 any), and how many of its tiles are not stone.</summary>
        public int size = -1, open;
        /// <summary>Whether a tile is solid stone. Everything outside of the room is.</summary>
        public bool Stone(int x, int z) => x < 0 || z < 0 || x >= w || z >= h || map[x, z] == 'W';
        /// <summary>The letter of the tile under a point.</summary>
        public char Tile(Vector3 p) { int x = Mathf.FloorToInt((p.x - c.x) * .5f + w * .5f), z = h - 1 - Mathf.FloorToInt((p.z - c.z) * .5f + h * .5f); return Stone(x, z) ? 'W' : map[x, z]; }
        /// <summary>How far a point is from the next stone, up to 2 meters.</summary>
        public float ToWall(Vector3 p) { float a = (p.x - c.x) * .5f + w * .5f, b = h * .5f - (p.z - c.z) * .5f, d = 4; int x = Mathf.FloorToInt(a), z = Mathf.FloorToInt(b); if (Stone(x, z)) return 0; a = (a - x) * 2; b = (b - z) * 2; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (Stone(x + i, z + j)) { float u = i < 0 ? a : i > 0 ? 2 - a : 0, v = j < 0 ? b : j > 0 ? 2 - b : 0; d = Mathf.Min(d, u * u + v * v); } return Mathf.Sqrt(d); }
        public float HW => w * K.Tile * .5f; public float HH => h * K.Tile * .5f; public bool Fight => type == RT.Combat || type == RT.Elite || type == RT.Boss || type == RT.Captive;
        public bool In(Vector3 p, float inset) => Mathf.Abs(p.x - c.x) < HW - inset && Mathf.Abs(p.z - c.z) < HH - inset;
        public Vector3 TilePos(int x, int z) => c + new Vector3((x - (w - 1) * .5f) * K.Tile, 0, ((h - 1) * .5f - z) * K.Tile);
        // walking grid: 0 free, 1 solid, 2 raised block, 3 pit
        public int Cell(Vector3 p) { int x = Mathf.FloorToInt(p.x - c.x + HW), z = Mathf.FloorToInt(p.z - c.z + HH); return x < 0 || z < 0 || x >= nw || z >= nh ? -1 : z * nw + x; }
        public Vector3 CellPos(int i) => c + new Vector3(i % nw + .5f - HW, 0, i / nw + .5f - HH);
        public int Nav(Vector3 p) { int i = Cell(p); return i < 0 ? 1 : nav[i]; }
    }
    /// <summary>Two meters of wall: its foot, the way into the room, the side it looks to, and how many tiles it is away from the middle of that side.</summary>
    public struct Edge { public Vector3 p, inn; public int d, i; public bool door, near; }
    public enum Reward { None, Bananas, Boon, Weapon, Heal, MaxHp, Golden, Upgrade, Gear }
    /// <summary>Something breakable: pot, crate, barrel or cracked wall.</summary>
    public sealed class Brk { public Transform t; public Vector3 p; public float r, h; public string kind; public bool gone; public int hp = 1; public Collider col; public Link link; }
    public sealed class Trap { public char k; public Vector3 p; public Transform t; public float off, axis, next, sndAt; }
    /// <summary>A corridor between two rooms with a stone door in the middle.</summary>
    public sealed class Link
    {
        public Room a, b; public int dir; public Transform root, slab; public float open; public bool opened, secret, sealedDoor; public readonly Transform[] bar = new Transform[2]; public readonly BoxCollider[] barCol = new BoxCollider[2]; public readonly float[] barA = new float[2]; public BoxCollider slabCol; public TMPro.TextMeshPro sealText; public Vector3 mid; public readonly GameObject[] sign = new GameObject[2]; public readonly List<LightSrc> lights = new List<LightSrc>();
        public Room Other(Room r) => r == a ? b : a;
        /// <summary>What the corridor is made of, from room a to room b: straight pieces with a width of their own on each side. Kind: 0 straight, 1 niche, 2 wide hall, 3 bridge over a pit, 4 long.</summary>
        public readonly List<Part> parts = new List<Part>(); public int kind, want;
        /// <summary>How far a point is along the corridor, counted from the wall of room a, and how far to its right side.</summary>
        public float Along(Vector3 p) => dir % 2 == 1 ? p.x - a.c.x - a.HW : p.z - a.c.z - a.HH;
        public float Across(Vector3 p) => dir % 2 == 1 ? a.c.z - p.z : p.x - a.c.x;
        public bool InPart(Vector3 p, Part t, float more) { float s = Along(p), w = Across(p); return s > t.a - more && s < t.b + more && w > -t.l - more && w < t.r + more; }
        /// <summary>Anywhere in the corridor.</summary>
        public bool In(Vector3 p, float more) { foreach (var t in parts) if (InPart(p, t, more)) return true; return false; }
        /// <summary>How far away the wall is at a place along the corridor, on the right (1) or left (-1) side.</summary>
        public float Half(float s, int side) { foreach (var t in parts) if (s >= t.a && s <= t.b) return side > 0 ? t.r : t.l; return 1.5f; }
    }
    /// <summary>A piece of a corridor: from where to where, how far the wall is on the left and right, and whether there is a pit with a bridge.</summary>
    public struct Part { public float a, b, l, r; public bool pit;
    }

    /// <summary>Collects triangles, then paints torch light into every corner.</summary>
    public sealed class MeshB
    {
        sealed class Src { public Vector3[] v, n; public Vector4[] t; public Vector2[] uv; public int[] ix; } static readonly Dictionary<string, Src> src = new Dictionary<string, Src>(); public static void Forget() => src.Clear();
        public readonly List<Vector3> v = new List<Vector3>(4096), n = new List<Vector3>(4096); public readonly List<Vector4> t = new List<Vector4>(4096); public readonly List<Vector2> uv = new List<Vector2>(4096); public readonly List<float> lay = new List<float>(4096), ao = new List<float>(4096); public readonly List<int> ix = new List<int>(8192);
        public int V(Vector3 p, Vector3 nn, Vector3 tan, Vector2 u, float l, float a) { v.Add(p); n.Add(nn); t.Add(new Vector4(tan.x, tan.y, tan.z, 1)); uv.Add(u); lay.Add(l); ao.Add(a); return v.Count - 1; }
        public void Quad(int a, int b, int c, int d) { ix.Add(a); ix.Add(b); ix.Add(c); ix.Add(a); ix.Add(c); ix.Add(d); }
        public void Add(string mesh, Vector3 p, Quaternion r, float s, float aoLow = .55f) => Add(mesh, p, r, Vector3.one * s, aoLow);
        public readonly List<(string mesh, Vector3 p, Quaternion r, Vector3 s)> placed = new List<(string, Vector3, Quaternion, Vector3)>();
        public void Add(string mesh, Vector3 p, Quaternion r, Vector3 s, float aoLow = .55f)
        {
            placed.Add((mesh, p, r, s));
            if (!src.TryGetValue(mesh, out var m)) { var q = Res.Mesh(mesh); src[mesh] = m = new Src { v = q.vertices, n = q.normals, t = q.tangents, uv = q.uv, ix = q.triangles }; if (m.t.Length != m.v.Length) { m.t = new Vector4[m.v.Length]; for (int i = 0; i < m.t.Length; i++) m.t[i] = new Vector4(1, 0, 0, 1); } }
            bool flip = s.x * s.y * s.z < 0; var sg = new Vector3(Mathf.Sign(s.x), Mathf.Sign(s.y), Mathf.Sign(s.z)); int o = v.Count; for (int i = 0; i < m.v.Length; i++) { var q = p + r * Vector3.Scale(m.v[i], s); v.Add(q); n.Add(r * Vector3.Scale(m.n[i], sg)); var tt = r * Vector3.Scale(m.t[i], sg); t.Add(new Vector4(tt.x, tt.y, tt.z, flip ? -m.t[i].w : m.t[i].w)); uv.Add(m.uv[i]); lay.Add(0); ao.Add(Mathf.Lerp(aoLow, 1, Mathf.Clamp01(q.y / .7f))); } if (flip) for (int i = 0; i < m.ix.Length; i += 3) { ix.Add(m.ix[i] + o); ix.Add(m.ix[i + 2] + o); ix.Add(m.ix[i + 1] + o); } else for (int i = 0; i < m.ix.Length; i++) ix.Add(m.ix[i] + o);
        }
        public static Vector3 sunDir; public static Color sun = Color.black;
        static Color Enc(Color c) => new Color(Mathf.Sqrt(Mathf.Clamp01(c.r * .25f)), Mathf.Sqrt(Mathf.Clamp01(c.g * .25f)), Mathf.Sqrt(Mathf.Clamp01(c.b * .25f)));
        /// <summary>Glowing cracks gather in patches with calm stone in between, and stay quiet overhead.</summary>
        static float Vein(Vector3 p, Vector3 n) { float q = Mathf.PerlinNoise(p.x * .27f + p.y * .19f + 131.3f, p.z * .27f - p.y * .13f + 77.7f); q = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .64f, q)); return Mathf.Lerp(.05f, 1.12f, q) * (n.y < -.5f ? .55f : 1); }
        public Mesh Bake(string name, Biome bm, List<LightSrc> L, List<Vector4> occ, Vector3 origin)
        {
            if (Main.testing) { int bad = 0; for (int i = 0; i < ix.Count; i += 3) { var g = Vector3.Cross(v[ix[i + 1]] - v[ix[i]], v[ix[i + 2]] - v[ix[i]]); if (Vector3.Dot(g, n[ix[i]] + n[ix[i + 1]] + n[ix[i + 2]]) < -1e-7f) bad++; } if (bad > ix.Count / 50) Tests.Say("INSIDE OUT " + name + " " + bad + " of " + ix.Count / 3 + " in " + bm.name); }
            bool veins = Application.isPlaying && (name == "walls" || name == "floor"); int N = v.Count; var col = new Color32[N]; var ld = new List<Vector4>(N); int nl = L.Count; for (int i = 0; i < N; i++)
            {
                var p = v[i]; var nn = n[i]; float up = nn.y * .5f + .5f; float r = Mathf.Lerp(bm.ground.r, bm.sky.r, up), g = Mathf.Lerp(bm.ground.g, bm.sky.g, up), b = Mathf.Lerp(bm.ground.b, bm.sky.b, up), dx = 0, dy = 0, dz = 0, tot = r + g + b; if (sun.r > 0) { float sd = Mathf.Max(0, nn.x * sunDir.x + nn.y * sunDir.y + nn.z * sunDir.z); r += sun.r * sd; g += sun.g * sd; b += sun.b * sd; float w = (sun.r + sun.g + sun.b) * sd; dx += sunDir.x * w; dy += sunDir.y * w; dz += sunDir.z * w; tot += w; }
                for (int k = 0; k < nl; k++)
                {
                    var l = L[k]; float ex = l.p.x - p.x, ey = l.p.y - p.y, ez = l.p.z - p.z, q = ex * ex + ey * ey + ez * ez; if (q > l.range * l.range) continue; float d = Mathf.Sqrt(q) + .001f, a = 1 - d / l.range; a = a * a * 1.75f / (1 + q * .07f); float nd = (ex * nn.x + ey * nn.y + ez * nn.z) / d * .8f + .2f; if (nd <= 0) continue; a *= nd; if (d > .9f) for (int o = 0; o < occ.Count; o++) { var c = occ[o]; if (p.y > c.w && l.p.y > c.w) continue; float ux = l.p.x - p.x, uz = l.p.z - p.z, m = ux * ux + uz * uz; if (m < .01f) continue; float t = ((c.x - p.x) * ux + (c.y - p.z) * uz) / m; if (t < .04f || t > .96f) continue; float hh = p.y + (l.p.y - p.y) * t; if (hh > c.w) continue; float sx = p.x + ux * t - c.x, sz = p.z + uz * t - c.y, s = Mathf.Sqrt(sx * sx + sz * sz) / c.z; if (s < 1.25f) a *= s < .75f ? .25f : .25f + .75f * (s - .75f) * 2; }
                    r += l.c.r * a; g += l.c.g * a; b += l.c.b * a; float w = (l.c.r + l.c.g + l.c.b) * a; dx += ex / d * w; dy += ey / d * w; dz += ez / d * w; tot += w;
                }
                float A = ao[i]; var e = Enc(new Color(r * A, g * A, b * A)); e.a = lay[i]; col[i] = e; ld.Add(new Vector4(dx / tot, dy / tot, dz / tot, veins ? Vein(p, nn) : 1)); v[i] = p - origin;
            }
            var me = new Mesh { name = name }; if (N > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; me.SetVertices(v); me.SetNormals(n); me.SetTangents(t); me.SetUVs(0, uv); me.SetUVs(1, ld); me.colors32 = col; me.SetTriangles(ix, 0); me.RecalculateBounds(); me.UploadMeshData(Application.isPlaying); return me;
        }
        public void Clear() { placed.Clear(); v.Clear(); n.Clear(); t.Clear(); uv.Clear(); lay.Clear(); ao.Clear(); ix.Clear(); }
    }

    /// <summary>Builds and runs the dungeon.</summary>
    public static partial class World
    {
        public static readonly List<Room> rooms = new List<Room>(); public static readonly List<Link> links = new List<Link>(); public static Biome bm = Biome.All[0]; public static bool lava, ready; public static Room cur; static Transform root; static Material wallM, floorM, propM, lavaM, flameM, slabM; static Mesh slabMesh;
        static readonly int[] dx = { 0, 1, 0, -1 }, dz = { 1, 0, -1, 0 }; public static readonly int[] IconOf = { 14, 0, 1, 2, 13, 5, 8, 9, 4, 15, 6, 14, 3, 14, 1, 15, 3, 11, 4 };
        public static Color TypeCol(RT t) => t switch { RT.Combat => new Color(1, .95f, .85f), RT.Elite => new Color(1, .35f, .3f), RT.Treasure => new Color(1, .8f, .25f), RT.Shop => new Color(1, .9f, .4f), RT.Shrine => new Color(.6f, .9f, 1), RT.Cursed => new Color(.85f, .4f, 1), RT.Challenge => new Color(1, .6f, .2f), RT.Rest => new Color(.5f, 1, .5f), RT.Boss => new Color(1, .25f, .2f), RT.Exit => new Color(.5f, .85f, 1), RT.Climb => new Color(.6f, 1, .6f), RT.Arena => new Color(1, .45f, .35f), RT.Levers => new Color(.7f, .8f, 1), RT.Well => new Color(.45f, .8f, 1), RT.Smith => new Color(1, .7f, .35f), RT.Captive => new Color(1, .85f, .6f), _ => Color.white };
        public static readonly string[] TypeName = { "Entrance", "Fight", "Elite Fight", "Treasure", "Uncle Bo's Shop", "Boon Shrine", "Cursed Totem", "Orb Rush", "Resting Spot", "Secret Stash", "BOSS", "Way Down", "Castle", "Climbing Tower", "The Arena", "Rune Levers", "Wishing Well", "The Smith", "Prisoner" };

        // ---------- planning
        static readonly bool Tall = false;
        static void Grid(Room q)
        {
            q.nw = q.w * 2; q.nh = q.h * 2; q.nav = new byte[q.nw * q.nh]; q.occ.Clear(); q.holes.Clear(); for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++) { char k = q.map[x, z]; byte v = NavOf(k); var p = q.TilePos(x, z); if (k == '#') q.occ.Add(new Vector4(p.x, p.z, .55f, 9)); else if (TopOf(k) > 0) q.occ.Add(new Vector4(p.x, p.z, 1.05f, TopOf(k))); if (v == 3) q.holes.Add(p); if (v == 0) continue; int cx = x * 2, cz = (q.h - 1 - z) * 2; for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) q.nav[(cz + b) * q.nw + cx + a] = v; }
        }

        // ---------- building
        static void Mats()
        {
            Material M(string a, bool lay) { var m = new Material(Res.Shader("World")); m.SetTexture(P.Main, Res.Tex(a + "_a")); m.SetTexture(P.Pack, Res.Tex(a + "_n")); m.SetTexture(P.Lay, Res.Tex(bm.lay + "_a")); m.SetFloat(P.LayAmt, lay ? bm.lay0 : 0); m.SetColor(P.Glow, bm.glow); m.enableInstancing = false; return m; }
            wallM = M(bm.wall, true); floorM = M(bm.floor, true); propM = M("Props", false); Res.Detail(propM); propM.SetColor(P.Glow, new Color(1.5f, 1.4f, 1.3f)); propM.SetFloat(P.Facet, 1); propM.SetColor(P.Tint, bm.props); if (Res.HasTex("Decor_a")) { decorM = M("Decor", false); Res.Detail(decorM); decorM.SetColor(P.Glow, new Color(1.5f, 1.4f, 1.3f)); decorM.SetFloat(P.Facet, 1); decorM.SetColor(P.Tint, bm.props); } Res.Char("Props").SetColor(P.Mul, bm.props); if (!lavaM) { lavaM = new Material(Res.Shader("Lava")); lavaM.SetTexture(P.Main, Res.Tex("lava_a")); lavaM.SetTexture(P.Noise, Res.Tex("fx_noise")); } if (!flameM) flameM = Res.Make("Flame"); HallMats(); hallM.SetColor(P.Tint, bm.props); if (bm == Biome.All[4]) { wallM.SetColor(P.Tint, new Color(.72f, .82f, 1.05f)); floorM.SetColor(P.Tint, new Color(.70f, .80f, 1.05f)); } slabM = new Material(Res.Char(bm.wall, true)); if (!slabMesh) slabMesh = Shapes.RoundBox(new Vector3(1.42f, 1.55f, .16f), .06f);
        }
        public static void ClearAll() { ready = false; feel.Clear(); if (root) U.Kill(root.gameObject); root = null; rooms.Clear(); links.Clear(); clouds.Clear(); geysers.Clear(); fields.Clear(); cur = null; Look.Clear(); }
        public static Transform NewRoot(string n) { ClearAll(); root = new GameObject(n).transform; root.SetParent(Main.I.transform, false); return root; }
        public static IEnumerator Build(int seed, int floor)
        {
            NewRoot("Dungeon"); int fi = floor % 6; bm = Biome.All[Run.Realm(floor)]; lava = bm.hazard == "lava"; Mats(); Look.Set(bm); Plan(seed, floor); var mine = root; yield return null; if (!mine) yield break; foreach (var q in new List<Room>(rooms)) { BuildRoom(q); yield return null; if (!mine) yield break; } foreach (var l in new List<Link>(links)) { BuildLink(l); yield return null; if (!mine) yield break; } Physics.SyncTransforms(); ready = true; Visible(rooms[0]);
        }
        static float N(float x, float z) => Mathf.PerlinNoise(x * .31f + 40.3f, z * .31f + 17.7f); static Vector3 Wob(Vector3 p) { float a = Mathf.PerlinNoise(p.x * .9f + p.y * .7f, p.z * .9f + 9) - .5f, b = Mathf.PerlinNoise(p.z * .8f + p.y * .6f + 31, p.x * .8f) - .5f; return new Vector3(a, 0, b) * .10f; }
        static float Ao(Room q, Vector3 p) { float a = Mathf.Lerp(.50f, 1, Mathf.Clamp01(q.ToWall(p) / 1.3f)); foreach (var o in q.occ) { float s = new Vector2(p.x - o.x, p.z - o.y).magnitude; if (p.y < o.w - .1f) a *= Mathf.Lerp(.55f, 1, Mathf.Clamp01((s - o.z * .8f) / .8f)); } return a; }
        /// <summary>The way down: a deep square shaft. Boss rooms keep it closed with a piece of floor until the boss is beaten.</summary>
        static void Shaft(Room q, Vector3 p)
        {
            q.exit = p; for (int d = 0; d < 4; d++)
            {
                var o = new Vector3(dx[d], 0, dz[d]); var side = Vector3.Cross(Vector3.up, o); int s = mw.v.Count; for (int j = 0; j <= 6; j++) for (int i = 0; i <= 2; i++) { float k = j / 6f, y = -9 * k * Mathf.Lerp(.5f, 1, k); var v = p + o + side * (i - 1); v.y = y; mw.V(v, -o, side, new Vector2((side.x != 0 ? v.x : v.z) / 2.6f, y / 2.6f), 0, Mathf.Lerp(.8f, .12f, Mathf.Sqrt(k))); }
                for (int j = 0; j < 6; j++) for (int i = 0; i < 2; i++) { int k = s + j * 3 + i; mw.Quad(k, k + 1, k + 4, k + 3); mw.Quad(k, k + 3, k + 4, k + 1); }
            }
            var g = U.Go("dark", q.root, Shapes.Disc, Dark); g.transform.position = p + Vector3.down * 8.8f; g.transform.localScale = new Vector3(3, 1, 3); Glow(q.lights, p + Vector3.down * 4.2f, bm.accent * 1.3f, 4.5f, .9f); if (q.type != RT.Boss) return;
            Slab(mx, p + new Vector3(-1, 0, -1), 2, 2, 2, 2, true, v => Ao(q, v), 1, (a, b) => (N(a * 3, b * 3) - .5f) * .03f); q.plug = U.Go("plug", q.root, mx.Bake("plug", bm, q.lights, q.occ, q.c), floorM); mx.Clear();
        }
        static readonly MeshB mx = new MeshB();
        static bool NearCell(Room q, Vector3 p) { for (int i = 0; i < 4; i++) if (q.Nav(p + new Vector3((i & 1) == 0 ? -.3f : .3f, 0, (i & 2) == 0 ? -.3f : .3f)) != 0) return true; return q.exit != Vector3.zero && (p - q.exit).Flat().magnitude < 2.1f; }
        static readonly Vector2[] bprof = { new Vector2(0, 1.0f), new Vector2(.11f, .995f), new Vector2(.17f, .945f), new Vector2(.60f, .94f), new Vector2(.93f, .945f), new Vector2(.98f, .995f), new Vector2(1.13f, .995f), new Vector2(1.2f, .93f) };
        /// <summary>A big stone block you can climb: stone sides, a ledge and a flat top.</summary>
        static void Block(Vector3 c, bool camp = false, float tall = 1)
        {
            int R = bprof.Length; for (int d = 0; d < 4; d++)
            {
                var o = new Vector3(dx[d], 0, dz[d]); var side = Vector3.Cross(Vector3.up, o); int s = mw.v.Count; for (int j = 0; j < R; j++) for (int i = 0; i <= 4; i++)
                {
                    float w = bprof[j].y, t = i / 2f - 1; var p = c + o * w + side * (w * t); p.y = c.y + bprof[j].x * tall; int a = Mathf.Max(0, j - 1), b = Mathf.Min(R - 1, j + 1); var n = (o * (bprof[b].x - bprof[a].x) - Vector3.up * (bprof[b].y - bprof[a].y)).normalized; if (Mathf.Abs(t) > .9f) n = (n + side * (t * .35f)).normalized; float wx = d % 2 == 0 ? p.x : p.z; mw.V(p, n, side, new Vector2((d == 0 || d == 3 ? 1 : -1) * wx / 2.1f + .13f * d, p.y / 2.1f + .07f), Mathf.Clamp01((N(p.x * 1.7f, p.z * 1.7f + p.y) - .38f) * 1.3f + (j == 0 ? .3f : 0)), Mathf.Lerp(.5f, 1, Mathf.Clamp01(p.y / .7f)) * (j == 3 || j == 4 ? .9f : 1));
                }
                for (int j = 0; j < R - 1; j++) for (int i = 0; i < 4; i++) { int k = s + j * 5 + i; mw.Quad(k, k + 1, k + 6, k + 5); }
            }
            Slab(camp ? mw : mf, c + new Vector3(-.93f, 1.2f * tall, -.93f), 1.86f, 1.86f, 2, 2, true, v => 1, camp ? 1.4f : 1);
        }
        static void Slab(MeshB m, Vector3 o, float w, float h, int nx, int nz, bool up, System.Func<Vector3, float> ao, float laym, System.Func<float, float, float> yf = null)
        {
            int s = m.v.Count; for (int z = 0; z <= nz; z++) for (int x = 0; x <= nx; x++) { var p = o + new Vector3(w * x / nx, 0, h * z / nz); if (yf != null) p.y += yf(p.x, p.z); float l = Mathf.Clamp01((N(p.x, p.z) - .40f) * 1.9f) * laym; float a = ao(p); m.V(p, up ? Vector3.up : Vector3.down, Vector3.right, new Vector2(p.x, p.z) / 2.8f, Mathf.Clamp01(l + (1 - a) * .3f * laym), a); if (up) m.t[m.t.Count - 1] = new Vector4(1, 0, 0, -1); } for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) { int k = s + z * (nx + 1) + x; if (up) m.Quad(k, k + nx + 1, k + nx + 2, k + 1); else m.Quad(k, k + 1, k + nx + 2, k + nx + 1); }
        }
        static readonly MeshB mw = new MeshB(), mf = new MeshB(), mp = new MeshB(), mo = new MeshB(); static Material decorM; static readonly List<(Vector3 p, float s, float kind, Color c)> flames = new List<(Vector3, float, float, Color)>();
        static void Put(Transform t, string n, MeshB m, Material mat, List<LightSrc> L, List<Vector4> occ, Vector3 o) { if (m.v.Count == 0) return; var g = U.Go(n, t, m.Bake(n, bm, L, occ, o), mat); m.Clear(); }
        static void Flames(Transform t, Vector3 o)
        {
            if (flames.Count == 0) return; var v = new List<Vector3>(); var uv = new List<Vector2>(); var k = new List<Vector4>(); var c = new List<Color>(); var ix = new List<int>(); float ph = 0; foreach (var f in flames) { ph += .37f; for (int q = 0; q < 2; q++) { bool halo = q == 1; if (f.kind > .5f && !halo) continue; int s = v.Count; for (int i = 0; i < 4; i++) { v.Add(f.p - o); uv.Add(new Vector2(i == 0 || i == 3 ? -1 : 1, i < 2 ? -1 : 1)); k.Add(new Vector4(halo ? f.s * 5.2f : f.s, halo ? 1 : 0, ph, 0)); c.Add(halo ? f.c.Mul(.55f) : f.c); } ix.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); } } var m = new Mesh { name = "flames" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, k); m.SetColors(c); m.SetTriangles(ix, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(3); m.bounds = b; U.Go("flames", t, m, flameM); flames.Clear();
        }
        static void Torch(List<LightSrc> L, Vector3 p, Vector3 inn, float s = 1) { mp.Add("torch", p, Quaternion.LookRotation(inn), 1.35f * s, 1); var f = p + inn * .32f * s + Vector3.up * .30f * s; flames.Add((f, .17f * s, 0, bm.torch)); L.Add(new LightSrc(f + inn * .25f + Vector3.up * .15f, bm.torch, 9.5f)); }

        static void BuildRoom(Room q)
        {
            var r = new Rng(q.seed + 77); q.root = new GameObject("Room " + q.id + " " + q.type).transform; q.root.SetParent(root, false); q.root.position = q.c; var L = q.lights; L.Clear(); var c = q.c; Edges(q);
            DressWalls(q, r); Tiles(q, r); Shell(q, r); DressRoof(q, r); FloorBoxes(q); if (q.holes.Count > 0 && lava) Glow(L, c + Vector3.up * .3f, new Color(1.0f, .35f, .08f), 7, 0); if (lava) foreach (var hp in q.holes) L.Add(new LightSrc(hp + Vector3.up * .1f, new Color(1.0f, .36f, .08f), 4.2f));
            Breakables(q, r); Clutter(q, new Rng(q.seed + 5511)); q.altar = c; Skin(q.root, mw, c); Put(q.root, "walls", mw, wallM, L, q.occ, c); { var fm = RoomFloor(q); Put(q.root, "floor", mf, fm, L, q.occ, c); if (q.plug) q.plug.GetComponent<MeshRenderer>().sharedMaterial = fm; } Put(q.root, "props", mp, propM, L, noOcc, c); Put(q.root, "hall", mh, hallM, L, noOcc, c); Put(q.root, "decor", mo, decorM, L, noOcc, c); Flames(q.root, c);
            for (int i = 0; i < q.nav.Length; i++) if (q.nav[i] == 0) { var p = q.CellPos(i); if (q.ToWall(p) > 1.4f) q.spots.Add(p); }
        }
        static readonly List<Vector4> noOcc = new List<Vector4>();
        static void Glow(List<LightSrc> L, Vector3 p, Color c, float range, float halo) { L.Add(new LightSrc(p, c, range)); if (halo > 0) flames.Add((p, halo, 1, c.Mul(.6f))); }
        static void Breakable(Room q, Vector3 p, string kind, float yaw) { var g = U.Go(kind, q.root, Res.Mesh(kind), Res.Char("Props")); g.transform.position = p; float s = kind == "pot" ? 1.15f : 1; g.transform.rotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * s; var b = U.Box(g.transform, new Vector3(0, kind == "pot" ? .24f : kind == "crate" ? .31f : .385f, 0), kind == "pot" ? new Vector3(.36f, .48f, .36f) : kind == "crate" ? new Vector3(.61f, .62f, .61f) : new Vector3(.60f, .77f, .60f), K.World); q.brk.Add(new Brk { t = g.transform, p = p, r = kind == "pot" ? .22f : .34f, h = kind == "pot" ? .48f : .75f, kind = kind, col = b }); }
        static void Col(Room q, Vector3 a, Vector3 b, Vector3 o, float y0, float y1, float th) { var m = (a + b) * .5f + o * (th * .5f); float l = (b - a).magnitude; if (l < .05f) return; bool x = Mathf.Abs(o.z) > .5f; U.Box(q.root, new Vector3(m.x, (y0 + y1) * .5f, m.z) - q.root.position, new Vector3(x ? l : th, y1 - y0, x ? th : l), K.World, "wall"); }
        static void Pit(Room q, Vector3 p, int x, int z)
        {
            bool P(int a, int b) => a >= 0 && b >= 0 && a < q.w && b < q.h && Deep(q.map[a, b]); float bot = lava ? -1.2f : -4; void Side(Vector3 o) { var side = Vector3.Cross(Vector3.up, o); var a = p + o - side; var b = p + o + side; int s = mw.v.Count; for (int j = 0; j <= 2; j++) for (int i = 0; i <= 2; i++) { float y = j == 0 ? 0 : j == 1 ? bot * .35f : bot; var v = Vector3.Lerp(a, b, i / 2f); v.y = y; mw.V(v, -o, side, new Vector2((side.x != 0 ? v.x : v.z) / 2.6f, y / 2.6f), y == 0 ? .5f : 0, lava ? 1 : j == 0 ? .75f : j == 1 ? .3f : 0); } for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int k = s + j * 3 + i; mw.Quad(k, k + 1, k + 4, k + 3); mw.Quad(k, k + 3, k + 4, k + 1); } U.Box(q.root, p - q.c + o * 1.02f + Vector3.up * (bot - 1) * .5f, new Vector3(Mathf.Abs(o.x) > .5f ? .04f : 2, -bot - .9f, Mathf.Abs(o.z) > .5f ? .04f : 2), K.World, "pitside"); }
            if (!P(x + 1, z)) Side(Vector3.right); if (!P(x - 1, z)) Side(Vector3.left); if (!P(x, z - 1)) Side(Vector3.forward); if (!P(x, z + 1)) Side(Vector3.back);
        }
        static Material dark; static Material Dark { get { if (!dark) { dark = new Material(Res.Fx("", false)); dark.SetColor(BB.P.Color, new Color(.01f, .015f, .02f, 1)); dark.renderQueue = 2050; } return dark; } }

        static void BuildLink(Link l)
        {
            var o = new Vector3(dx[l.dir], 0, dz[l.dir]); var side = Vector3.Cross(Vector3.up, o); float da = l.dir % 2 == 0 ? l.a.HH : l.a.HW, db = l.dir % 2 == 0 ? l.b.HH : l.b.HW; var p0 = l.a.c + o * da; var p1 = l.b.c - o * db; float len = (p1 - p0).magnitude; l.mid = (p0 + p1) * .5f; l.root = new GameObject("Hall " + l.a.id + "-" + l.b.id).transform; l.root.SetParent(root, false); l.root.position = l.mid; var L = l.lights; Vector3 c = l.mid;
            DressLink(l, p0, p1, side);
            HallShell(l, p0, o, side); bool xl = l.dir % 2 == 1;
            Skin(l.root, mw, c); Put(l.root, "walls", mw, wallM, L, noOcc, c); Put(l.root, "floor", mf, floorM, L, noOcc, c); Put(l.root, "props", mp, propM, L, noOcc, c); Flames(l.root, c); var rot = Quaternion.LookRotation(o);
            if (l.secret)
            {
                var hr = l.a.type == RT.Secret ? l.b : l.a; bool atA = hr == l.a; var wp = atA ? p0 : p1; var inn = atA ? -o : o; var g = U.Go("cracked wall", hr.root, Res.Mesh("crackwall"), Res.Char("Props")); g.transform.position = wp + inn * .02f; g.transform.rotation = Quaternion.LookRotation(inn); g.transform.localScale = new Vector3(1.2f, 1.08f, 1); var bc = U.Box(g.transform, new Vector3(0, 1.45f, 0), new Vector3(2.56f, 2.95f, .5f), K.World); hr.brk.Add(new Brk { t = g.transform, p = wp + inn * .1f, r = 1.2f, h = 3, kind = "crackwall", hp = 6, col = bc, link = l }); l.open = 0; return;
            }
            var sl = U.Go("door", l.root, slabMesh, slabM); l.slab = sl.transform; l.slab.localPosition = Vector3.up * 1.55f; l.slab.localRotation = rot; l.slabCol = U.Box(l.slab, Vector3.zero, new Vector3(3, 3.1f, .4f), K.World); for (int s = 0; s < 2; s++) { var tr = s == 0 ? l.b : l.a; var inn = s == 0 ? -o : o; var ic = Icon(l.slab, Emblem(tr), TypeCol(tr.type), 1.0f); ic.transform.position = l.slab.position + inn * .17f + Vector3.up * .25f; ic.transform.rotation = Quaternion.LookRotation(-inn); var tx = UI.Text(l.slab, tr.type == RT.Combat || tr.type == RT.Elite ? RewardName(tr.reward) : TypeName[(int)tr.type], 1.5f, TypeCol(tr.type)); tx.transform.position = l.slab.position + inn * .175f + Vector3.down * .55f; tx.transform.rotation = Quaternion.LookRotation(-inn); if (l.sealedDoor && tr.type is RT.Boss or RT.Exit) { l.sealText = tx; } var sg = Icon(s == 0 ? l.a.root : l.b.root, Emblem(tr), TypeCol(tr.type), .62f); sg.transform.position = (s == 0 ? p0 : p1) + inn * .42f + Vector3.up * 3.72f; sg.transform.rotation = Quaternion.LookRotation(-inn); l.sign[s] = sg; }
            for (int s = 0; s < 2; s++) { var m = new Material(Res.Make("Barrier")); m.SetColor(P.Color, bm.accent); m.SetFloat(P.Amt, 0); var g = U.Go("barrier", s == 0 ? l.a.root : l.b.root, Shapes.Quad, m); g.transform.position = (s == 0 ? p0 : p1) + Vector3.up * 1.5f; g.transform.rotation = rot; g.transform.localScale = new Vector3(3, 3.1f, 1); g.SetActive(false); l.bar[s] = g.transform; var bc = U.Box(s == 0 ? l.a.root : l.b.root, Vector3.zero, new Vector3(xl ? .3f : 3, 3.1f, xl ? 3 : .3f), K.Barrier, "lock"); bc.transform.position = g.transform.position + (s == 0 ? o : -o) * .12f; bc.enabled = false; l.barCol[s] = bc; }
        }
        public static int Emblem(Room r) => r.type == RT.Combat ? r.reward switch { Reward.Bananas => 3, Reward.Boon => 5, Reward.Weapon => 1, Reward.Heal => 4, Reward.MaxHp => 4, Reward.Golden => 3, Reward.Gear => 10, _ => 0 } : IconOf[(int)r.type];
        public static string RewardName(Reward r) => r switch { Reward.Bananas => "Bananas", Reward.Boon => "Boon", Reward.Weapon => "Weapon", Reward.Heal => "Fruit", Reward.MaxHp => "More Health", Reward.Golden => "Golden Banana", Reward.Upgrade => "Upgrade", Reward.Gear => "Armor", _ => "Fight" };
        static readonly Dictionary<int, Mesh> iconM = new Dictionary<int, Mesh>();
        static readonly Dictionary<Color, Material> iconC = new Dictionary<Color, Material>(); public static void Forget() { iconM.Clear(); iconC.Clear(); MeshB.Forget(); }
        public static GameObject Icon(Transform parent, int i, Color c, float size) { if (!iconM.TryGetValue(i, out var m) || !m) { m = Object.Instantiate(Shapes.Quad); float x = i % 4 * .25f, y = 1 - (i / 4 + 1) * .25f; m.uv = new[] { new Vector2(x, y), new Vector2(x + .25f, y), new Vector2(x + .25f, y + .25f), new Vector2(x, y + .25f) }; iconM[i] = m; } if (!iconC.TryGetValue(c, out var mt) || !mt) { iconC[c] = mt = new Material(Res.Fx("icons", false)); mt.SetColor(P.Color, c); } var g = U.Go("icon", parent, m, mt); g.transform.localScale = Vector3.one * size; return g; }

        // ---------- questions the rest of the game asks
        public static Room At(Vector3 p) { if (cur != null && cur.In(p, -.3f)) return cur; foreach (var q in rooms) if (q.In(p, -.3f)) return q; return cur; }
        /// <summary>Somewhere no player should ever be, for example behind a wall.</summary>
        public static bool Lost(Vector3 p)
        {
            if (Run.phase == Phase.Camp) return !OwnerRoom.In(p) && !ModHall.In(p) && (Mathf.Abs(p.x) > 13.6f || p.z < -11.8f || p.z > 16 || p.y < -1.5f || p.y > 12); if (Run.phase != Phase.Dungeon || !ready || rooms.Count == 0) return false; if (p.y > 9) return true; foreach (var q in rooms) if (q.In(p, -.75f)) { for (int i = 0; i < 4; i++) if (q.Tile(p + new Vector3((i & 1) == 0 ? -.75f : .75f, 0, (i & 2) == 0 ? -.75f : .75f)) != 'W') return false; return true; } foreach (var l in links) if (l.In(p, .75f)) return false; return true;
        }
        static Room Inside(Vector3 p, float inset) { foreach (var q in rooms) if (q.In(p, inset)) return q; return null; }
        public static float GroundY(Vector3 p) { var q = Inside(p, 0); if (q == null || q.nav == null) return 0; char k = q.Tile(p); float t = TopOf(k); if (t > 0) return p.y > t - .3f ? t : 0; return Deep(k) && (k != '=' || p.y < -.3f) ? -4 : 0; }
        public static bool IsPit(Vector3 p) { var q = Inside(p, 0); if (q == null) { if (p.y < -.3f) foreach (var l in links) foreach (var t in l.parts) if (t.pit && l.InPart(p, t, .1f)) return true; return false; } char k = q.Tile(p); return Deep(k) && (k != '=' || p.y < -.3f); }
        public static bool NearPit(Vector3 p, float r) { var q = Inside(p, 0); if (q == null || q.holes.Count == 0) return false; foreach (var h in q.holes) if (Mathf.Abs(h.x - p.x) < 1 + r && Mathf.Abs(h.z - p.z) < 1 + r) return true; return false; }
        public static bool Sees(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, K.Sight, QueryTriggerInteraction.Ignore);
        public static Vector3 Clamp(Vector3 p, float r) { var q = At(p); if (q == null || q.nav == null) return p.WithY(Mathf.Max(0, p.y)); p.x = Mathf.Clamp(p.x, q.c.x - q.HW + r + .15f, q.c.x + q.HW - r - .15f); p.z = Mathf.Clamp(p.z, q.c.z - q.HH + r + .15f, q.c.z + q.HH - r - .15f); if (q.Nav(p) != 0) { float b = 1e9f; var o = p; for (int i = 0; i < q.nav.Length; i++) if (q.nav[i] == 0) { var c = q.CellPos(i); float d = (c - p).Flat().sqrMagnitude; if (d < b) { b = d; o = c; } } p = o; } p.y = 0; return p; }
        /// <summary>Moves a monster and stops it at walls. Returns true when it bumped into something.</summary>
        public static bool MoveFoe(ref Vector3 p, Vector3 d, float r, bool fly, bool knocked)
        {
            var q = At(p); if (q == null || q.nav == null) { p += d; return false; } bool hit = false; r = Mathf.Min(r, .48f); int now = q.Nav(p); bool Bad(Vector3 v) { for (int i = 0; i < 4; i++) { int n = q.Nav(v + new Vector3((i & 1) == 0 ? -r : r, 0, (i & 2) == 0 ? -r : r) * .8f); if (n == 1 || n == 2 && !(fly && v.y > 1.3f) || n == 3 && !fly && !knocked) return true; } return false; } bool stuck = Bad(p); d.y = 0;
            var a = new Vector3(p.x + d.x, p.y, p.z); if (Mathf.Abs(a.x - q.c.x) > q.HW - r - .12f || !stuck && Bad(a)) hit = Mathf.Abs(d.x) > Mathf.Abs(d.z) * .7f; else p = a; a = new Vector3(p.x, p.y, p.z + d.z); if (Mathf.Abs(a.z - q.c.z) > q.HH - r - .12f || !stuck && Bad(a)) hit |= Mathf.Abs(d.z) > Mathf.Abs(d.x) * .7f; else p = a; if (stuck) { var c = Clamp(p, r); p = Vector3.MoveTowards(p, new Vector3(c.x, p.y, c.z), d.magnitude + .02f); } return hit;
        }
        sealed class Field { public Room r; public int cell; public int[] d; public float t; } static readonly List<Field> fields = new List<Field>(); static readonly Queue<int> bq = new Queue<int>();
        static int[] Bfs(Room q, int s) { var d = new int[q.nav.Length]; for (int i = 0; i < d.Length; i++) d[i] = -1; if (s < 0) return d; bq.Clear(); d[s] = 0; bq.Enqueue(s); while (bq.Count > 0) { int i = bq.Dequeue(), x = i % q.nw, z = i / q.nw; for (int k = 0; k < 4; k++) { int a = x + dx[k], b = z + dz[k]; if (a < 0 || b < 0 || a >= q.nw || b >= q.nh) continue; int j = b * q.nw + a; if (d[j] >= 0 || q.nav[j] != 0) continue; d[j] = d[i] + 1; bq.Enqueue(j); } } return d; }
        static bool Line(Room q, Vector3 a, Vector3 b) { var v = (b - a).Flat(); float l = v.magnitude; int n = Mathf.CeilToInt(l / .35f); if (l < .01f) return true; var s = Vector3.Cross(Vector3.up, v / l) * .34f; for (int i = 1; i <= n; i++) { var p = a + v * i / n; if (q.Nav(p + s) != 0 || q.Nav(p - s) != 0) return false; } return true; }
        /// <summary>Which way to walk to get to a spot, around pillars and pits.</summary>
        public static Vector3 Flow(Vector3 p, Vector3 to)
        {
            var q = At(p); if (q == null || q.nav == null) return (to - p).Flat().normalized; to.x = Mathf.Clamp(to.x, q.c.x - q.HW + .5f, q.c.x + q.HW - .5f); to.z = Mathf.Clamp(to.z, q.c.z - q.HH + .5f, q.c.z + q.HH - .5f); if (Line(q, p, to)) return (to - p).Flat().normalized; int tc = q.Cell(to); if (q.nav[tc] != 0) tc = q.Cell(Clamp(to, .3f)); Field f = null; foreach (var g in fields) if (g.r == q && g.cell == tc) { f = g; break; } if (f == null) { if (fields.Count > 7) fields.RemoveAt(0); fields.Add(f = new Field { r = q, cell = tc, d = Bfs(q, tc) }); }
            int i = q.Cell(p); if (i < 0) return (q.c - p).Flat().normalized; int x = i % q.nw, z = i / q.nw, best = f.d[i] < 0 ? 99999 : f.d[i]; var dir = Vector3.zero; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { if (a == 0 && b == 0) continue; int u = x + a, w = z + b; if (u < 0 || w < 0 || u >= q.nw || w >= q.nh) continue; int j = w * q.nw + u; if (f.d[j] < 0 || a != 0 && b != 0 && (q.nav[z * q.nw + u] != 0 || q.nav[w * q.nw + x] != 0)) continue; if (f.d[j] < best) { best = f.d[j]; dir = (q.CellPos(j) - p).Flat(); } } return dir.sqrMagnitude < 1e-4f ? i == tc ? (to - p).Flat().normalized : Vector3.zero : dir.normalized;
        }
        public static Vector3 FlowBig(Vector3 p, Vector3 to, Vector3 straight) => straight;
        /// <summary>A free spot in the room between two distances from a point.</summary>
        public static Vector3 Spot(Vector3 around, float min, float max) { var q = At(around); if (q == null || q.spots.Count == 0) return around; for (int i = 0; i < 40; i++) { var s = q.spots[Random.Range(0, q.spots.Count)]; float d = (s - around).Flat().magnitude; if (d >= min && d <= max) return s; } return q.spots[Random.Range(0, q.spots.Count)]; }
        /// <summary>The closest open floor to a wished place, with some room around it.</summary>
        public static Vector3 Free(Room q, Vector3 p, float clear = .7f)
        {
            // narrow rooms, like the ledge around the climbing tower, have no roomy spot. Then a tighter one will do
            for (int t = 0; t < 3; t++)
            {
                float edge = t == 0 ? 1.2f : t == 1 ? .8f : .4f, ring = t == 0 ? clear + .3f : t == 1 ? .45f : .1f; Vector3 best = q.c; float bd = 1e9f; for (int i = 0; i < q.nav.Length; i++) { if (q.nav[i] != 0) continue; var c = q.CellPos(i); if (Mathf.Abs(c.x - q.c.x) > q.HW - edge || Mathf.Abs(c.z - q.c.z) > q.HH - edge) continue; bool ok = true; for (int k = 0; k < 8 && ok; k++) if (q.Nav(c + U.OnCircle(k * .785f, ring)) != 0) ok = false; if (ok) foreach (var w in q.traps) if ((w.p - c).Flat().magnitude < 1.25f) { ok = false; break; } if (!ok) continue; float d = (c - p).Flat().sqrMagnitude; if (d < bd) { bd = d; best = c; } }
                if (bd < 1e8f) return (p - best).Flat().magnitude < .75f && q.Nav(p) == 0 ? p.WithY(0) : best;
            }
            return q.c;
        }
        /// <summary>Keeps a place inside the room.</summary>
        public static Vector3 Local(Room q, Vector3 p) => new Vector3(Mathf.Clamp(p.x, q.c.x - q.HW + .5f, q.c.x + q.HW - .5f), p.y, Mathf.Clamp(p.z, q.c.z - q.HH + .5f, q.c.z + q.HH - .5f));
        /// <summary>A burning flame at a point.</summary>
        public static void Fire(Transform parent, Vector3 p, float size) { var keep = new List<(Vector3, float, float, Color)>(flames); flames.Clear(); flames.Add((p, size, 0, bm.torch)); Flames(parent, parent.position); flames.AddRange(keep); }
        public static Vector3 Hole(Vector3 near, Vector3 not) { var q = At(near); if (q == null || q.holes.Count == 0) return not; var b = q.holes[0]; float bd = 1e9f; foreach (var h in q.holes) { if ((h - not).sqrMagnitude < 1 && q.holes.Count > 1) continue; float d = (h - near).sqrMagnitude * U.R(.6f, 1.6f); if (d < bd) { bd = d; b = h; } } return b; }

        // ---------- breaking things
        public static bool HitProps(Vector3 a, Vector3 b, float rad, float speed, Vector3 dir) { if (cur == null || speed < 1.5f) return false; bool any = false; for (int i = 0; i < cur.brk.Count; i++) { var k = cur.brk[i]; if (k.gone) continue; var c = k.p + Vector3.up * Mathf.Clamp(b.y, .1f, k.h); if ((U.SegClosest(a, b, c) - c).sqrMagnitude < (k.r + rad) * (k.r + rad)) { if (k.kind == "crackwall") { if (Time.time < crackAt) continue; crackAt = Time.time + .28f; k.hp -= speed > 5 ? 2 : 1; Snd.Play("hit_rock", b, .9f); Fx.Chunks("rock_c", Res.Char("Props"), b, 3, 2, .35f); if (k.hp > 0) { any = true; continue; } } Net.All(Net.Begin(Ev.Break).B(cur.id).B(i).V(dir)); any = true; } } return any; }
        static float crackAt;
        public static void HitPropsRadius(Vector3 p, float r) { if (cur == null) return; for (int i = 0; i < cur.brk.Count; i++) { var k = cur.brk[i]; if (!k.gone && (k.p - p).Flat().magnitude < r + k.r * .6f) Net.All(Net.Begin(Ev.Break).B(cur.id).B(i).V((k.p - p).normalized)); } }
        public static void ReadBreak(Buf b) { int ri = b.B(), i = b.B(); var d = b.V(); if (ri >= rooms.Count || i >= rooms[ri].brk.Count) return; var q = rooms[ri]; var k = q.brk[i]; if (k.gone) return; k.gone = true; k.t.gameObject.SetActive(false); var c = k.p + Vector3.up * k.h * .5f; if (k.kind == "crackwall") { k.link.opened = true; k.link.open = 1; Snd.Play("explode", c, .8f, .8f); Snd.Play("j_clear", c, 0); Fx.Chunks("rock_c", Res.Char("Props"), c, 26, 4, .9f, d * 2); Fx.Chunks("rubble", Res.Char("Props"), c, 6, 3, .5f, d * 2); Fx.Dust(k.p, 14, 2, new Color(.55f, .5f, .45f, .6f)); if (cur == q) UI.Toast("SECRET!", "You found a hidden room", 3, new Color(1, .85f, .4f)); Physics.SyncTransforms(); return; } Snd.Play(k.kind == "pot" ? "break_pot" : "break_wood", c, .85f); Fx.Chunks(k.kind == "pot" ? "pot" : k.kind == "crate" ? "crate" : "barrel", Res.Char("Props"), c, 7, 2.6f, .30f, d * 2); Fx.Dust(k.p, 4, .7f, new Color(.6f, .55f, .5f, .4f)); if (U.P(.55f)) Loot.Bananas(c, U.P(.3f) ? 3 : 1); if (U.P(.055f * Events.Hearts)) Loot.Heart(c); }

        // ---------- dangers on the floor
        struct Cloud { public Vector3 p; public float r, until, dmg, next; public bool fire; } static readonly List<Cloud> clouds = new List<Cloud>(); struct Gey { public Vector3 p; public float r, t, dmg; public bool done; } static readonly List<Gey> geysers = new List<Gey>();
        public static void AddCloud(Vector3 p, float r, float life, float dmg, bool fire = false) { if (GroundY(p) < -1) return; clouds.Add(new Cloud { p = p.WithY(GroundY(p)), r = r, until = Time.time + life, dmg = dmg, fire = fire }); }
        public static void AddGeyser(Vector3 p, float r, float dmg) { geysers.Add(new Gey { p = p, r = r, t = 0, dmg = dmg }); Fx.Warn(p, r, new Color(1, .4f, .1f), .95f); }
        static bool OnMe(Vector3 p, float r, float h) { var me = Player.Me; if (me == null || me.down) return false; var f = Rig.I.Feet; return (f - p).Flat().magnitude < r + .08f && f.y - p.y < h && f.y - p.y > -.5f; }
        static void Dangers(float dt)
        {
            for (int i = clouds.Count - 1; i >= 0; i--) { var c = clouds[i]; if (Time.time > c.until) { clouds.RemoveAt(i); continue; } if (U.P(dt * 26)) { var o = c.p + U.OnCircle(U.R(0, 6.28f), c.r * Mathf.Sqrt(U.Rand)); if (c.fire) Fx.Emit(Fx.T.Glow, o + Vector3.up * .1f, Vector3.up * U.R(.6f, 1.6f), .35f, .45f, new Color(1, .45f, .1f)); else Fx.Emit(Fx.T.Smoke, o + Vector3.up * .2f, Vector3.up * .25f, U.R(.5f, .9f), 1, new Color(.62f, .8f, .22f, .34f)); } if (Time.time > c.next && OnMe(c.p, c.r, .8f)) { c.next = Time.time + .7f; Player.Me.Hurt(c.dmg, c.p, 0, null, true); } clouds[i] = c; }
            for (int i = geysers.Count - 1; i >= 0; i--) { var g = geysers[i]; g.t += dt; if (!g.done && g.t > .95f) { g.done = true; Snd.Play("fire_hit", g.p, .8f); Look.AddFlash(g.p + Vector3.up, new Color(2, .9f, .3f), 5, .4f); if (OnMe(g.p, g.r, 2.6f)) Player.Me.Hurt(g.dmg, g.p, 3, null, true); } if (g.done) for (int k = 0; k < 3; k++) Fx.Emit(Fx.T.Glow, g.p + U.OnCircle(U.R(0, 6.3f), U.R(0, g.r * .7f)), Vector3.up * U.R(5, 9), .5f, .45f, new Color(1, .5f, .12f)); if (g.t > 1.45f) geysers.RemoveAt(i); else geysers[i] = g; }
            if (cur == null) return; float clk = Net.Clock; bool fight = cur.state == RS.Fight || cur.type == RT.Challenge || !cur.Fight; foreach (var t in cur.traps)
                switch (t.k)
                {
                    case '^': { float k = Mathf.Repeat(clk + t.off, 3.2f); float y = k < 2f ? -.95f : k < 2.5f ? -.62f + Mathf.Sin(k * 60) * .02f : k < 2.58f ? Mathf.Lerp(-.62f, 0, (k - 2.5f) / .08f) : k < 3f ? 0 : Mathf.Lerp(0, -.95f, (k - 3f) / .2f); t.t.position = t.p + Vector3.up * y; if (k > 2.5f && k < 2.6f && t.sndAt < Time.time) { t.sndAt = Time.time + 1; Snd.Play("spikes", t.p, .5f); } if (k > 2.5f && k < 3.05f && Time.time > t.next) { t.next = Time.time + .5f; var f = Rig.I.Feet; if (Player.Me != null && !Player.Me.down && Mathf.Abs(f.x - t.p.x) < .92f && Mathf.Abs(f.z - t.p.z) < .92f && f.y < .5f) { if (Player.Me.Hurt(9, t.p - Vector3.up, 0, null, true)) Rig.I.Launch(Vector3.up * 4 + Rig.I.vel.Flat() * .5f); } FoeTrap(t.p, .95f, 14, Vector3.up); } break; }
                    case 'v': { float k = Mathf.Repeat(clk + t.off, 4.4f); var col = lava ? new Color(1, .5f, .12f) : cur != null && (bm == Biome.All[2] || bm == Biome.All[4]) ? new Color(.5f, .85f, 1) : new Color(.6f, 1, .3f); if (k > 2.6f && k < 3.2f && U.P(dt * 22)) Fx.Emit(Fx.T.Smoke, t.p + Vector3.up * .15f, Vector3.up * 1.4f, .28f, .5f, new Color(.8f, .8f, .8f, .35f)); if (k > 3.2f && k < 4.3f) { if (t.sndAt < Time.time) { t.sndAt = Time.time + 2; Snd.Play("flame", t.p, .6f); Look.AddFlash(t.p + Vector3.up, col * 1.5f, 4.5f, 1.1f); } for (int i = 0; i < 2; i++) Fx.Emit(Fx.T.Glow, t.p + Vector3.up * .15f + Random.insideUnitSphere * .14f, Vector3.up * U.R(3.5f, 6) + Random.insideUnitSphere * .5f, .42f, .45f, col); if (Time.time > t.next) { t.next = Time.time + .45f; if (OnMe(t.p, .55f, 2.2f)) { Player.Me.Hurt(10, t.p, 2.4f, null, true); if (bm == Biome.All[2] || bm == Biome.All[4]) { Rig.I.speedMul = .55f; HUD.slowUntil = Time.time + 2; } } FoeTrap(t.p, .6f, 10, Vector3.zero); } } break; }
                    case 'A': { float a = Mathf.Sin(clk * 2.0f + t.off) * 66; t.t.rotation = Quaternion.Euler(0, t.axis, 0) * Quaternion.Euler(0, 0, a); var b = t.t.TransformPoint(new Vector3(0, -3.0f, 0)); if (Mathf.Abs(a) < 12 && t.sndAt < Time.time) { t.sndAt = Time.time + .8f; Snd.Play("axe", b, .5f); } if (Time.time > t.next && Player.Me != null && !Player.Me.down) { var c = U.SegClosest(Rig.I.Feet, Player.Me.head, b); if ((c - b).magnitude < .5f + Rig.BodyR) { t.next = Time.time + .8f; var sw = t.t.right * Mathf.Cos(clk * 2 + t.off); Player.Me.Hurt(14, b - sw, 4.5f, null, true); } FoeTrap(b.WithY(0), .6f, 22, t.t.right * Mathf.Sign(Mathf.Cos(clk * 2 + t.off)), false); } break; }
                    case 'o': if (Time.time > t.next && Player.Me != null) { var f = Rig.I.Feet; float d = (f - t.p).Flat().magnitude; bool hand = false; foreach (var h in Rig.I.hands) if ((h.pos - t.p - Vector3.up * .72f).magnitude < .55f && h.vel.y < -1.2f) hand = true; if (d < .72f && f.y < 1.05f && Rig.I.vel.y <= .5f && (f.y > .35f || d < .45f) || hand) { t.next = Time.time + .35f; var v = Rig.I.vel.Flat() * 1.25f; Rig.I.Launch(Vector3.ClampMagnitude(v, 4) + Vector3.up * 8.1f); Snd.Play("bounce", t.p, .9f); Fx.Burst(Fx.T.Glow, t.p + Vector3.up * .8f, 12, 2, .14f, .5f, new Color(.7f, .5f, 1)); Inp.Buzz(0, .5f, .1f); Inp.Buzz(1, .5f, .1f); } } break;
                }
        }
        static readonly Dictionary<int, float> foeCd = new Dictionary<int, float>();
        static void FoeTrap(Vector3 p, float r, float dmg, Vector3 dir, bool ground = true) { if (!Net.IsHost) return; for (int i = Enemy.All.Count - 1; i >= 0; i--) { var e = Enemy.All[i]; if (e.dead || e.Boss || e.d.fly && ground || e.state == ES.Hide || (e.pos - p).Flat().magnitude > r + e.radius * .6f || foeCd.TryGetValue(e.id, out var t) && Time.time < t) continue; foeCd[e.id] = Time.time + .9f; e.LocalHit(dmg, dir, .3f); Fx.Number(e.Center, Mathf.RoundToInt(dmg).ToString(), new Color(1, .7f, .6f), .8f); e.Apply(new HitInfo { dmg = dmg * (1 + .15f * Run.floor), knock = 2.4f, dir = dir }, Net.me); } if (foeCd.Count > 60) foeCd.Clear(); }

        // ---------- each frame
        public static void Tick(float dt)
        {
            if (!ready || rooms.Count == 0) return; var h = Rig.I.head; var q = Inside(h, 0); if (q != null && q != cur) Visible(q); else if (q == null) VisCheck(); Dangers(dt); Doors(dt); Fall();
            if (q != null && !q.seen && q.In(h, q.Fight ? 1.25f : .4f)) { q.seen = true; Run.Entered(q); }
        }
        static void Doors(float dt)
        {
            bool busy = Run.InFight; foreach (var l in links)
            {
                if (!l.secret)
                {
                    if (!l.opened && !busy) { bool seal = l.sealedDoor && Run.SealsLeft > 0; if (l.sealText && Time.frameCount % 20 == 0) l.sealText.text = seal ? "LOCKED\n<size=70%>Clear " + Run.SealsLeft + " more " + (Run.SealsLeft == 1 ? "room" : "rooms") : (l.a.type is RT.Boss or RT.Exit ? l.a : l.b).type == RT.Boss ? "BOSS" : "Way Down"; if (!seal) foreach (var p in Player.All) if (!p.down && (p.head - l.mid).Flat().sqrMagnitude < 3.1f * 3.1f) { if (p.local) Net.All(Net.Begin(Ev.Door).B(links.IndexOf(l))); break; } }
                    float to = l.opened ? 1 : 0; if (l.open != to) { l.open = Mathf.MoveTowards(l.open, to, dt / .95f); float e = l.open * l.open * (3 - 2 * l.open); l.slab.localPosition = Vector3.up * (1.55f - 3.2f * e) + (l.open < 1 ? Random.insideUnitSphere * .008f : Vector3.zero); if (U.P(dt * 20)) Fx.Dust(l.mid, 1, 1, new Color(.55f, .5f, .45f, .4f)); if (l.open >= 1) { l.slab.gameObject.SetActive(false); } Physics.SyncTransforms(); }
                }
                for (int s = 0; s < 2; s++) { if (!l.bar[s]) continue; var r = s == 0 ? l.a : l.b; bool on = r.state == RS.Fight; l.barA[s] = Mathf.MoveTowards(l.barA[s], on ? 1 : 0, dt * 2.5f); bool act = l.barA[s] > .01f; if (l.bar[s].gameObject.activeSelf != act) l.bar[s].gameObject.SetActive(act); if (act) l.bar[s].GetComponent<MeshRenderer>().sharedMaterial.SetFloat(P.Amt, l.barA[s]); bool col = on && r.In(Rig.I.head, .15f); if (l.barCol[s].enabled != col) l.barCol[s].enabled = col; }
            }
        }
        public static void OpenDoor(int i) { if (i < links.Count && !links[i].opened) { links[i].opened = true; Snd.Play("door_open", links[i].mid, .9f); VisCheck(true); } }
        static float visAt;
        static void VisCheck(bool force = false) { if (Time.time < visAt && !force) return; visAt = Time.time + .1f; Visible(cur); }
        /// <summary>Only the room you are in and what you can see through open doors gets drawn.</summary>
        static void Visible(Room q)
        {
            if (q == null) return; if (q != cur) { cur = q; } Look.lights.Clear(); foreach (var r in rooms) r.root.gameObject.SetActive(false); foreach (var l in links) l.root.gameObject.SetActive(false); void On(Room r) { if (!r.root.gameObject.activeSelf) { r.root.gameObject.SetActive(true); Look.lights.AddRange(r.lights); } } On(q); var h = Rig.I != null ? Rig.I.head : q.c; foreach (var l in q.links) { l.root.gameObject.SetActive(true); Look.lights.AddRange(l.lights); if (l.opened) { var o = l.Other(q); On(o); foreach (var m in o.links) if (m != l && !m.root.gameObject.activeSelf && (m.mid - h).Flat().magnitude < 20) { m.root.gameObject.SetActive(true); } } }
        }
        static void Fall()
        {
            var me = Player.Me; if (me == null) return; var f = Rig.I.Feet; float lim = lava ? -.62f : -2.6f; if (f.y > lim || !IsPit(f) && f.y > -6) return; if (lava) { Fx.Burst(Fx.T.Glow, f, 20, 3, .3f, .6f, new Color(1, .5f, .1f), default, 3); Snd.Play("sizzle", f, 1); } me.invul = 0; me.Hurt(12, f, 0, null, true); Snd.Play("poof", Rig.I.head, .8f); var s = cur != null && cur.In(Rig.I.safe, 0) ? Rig.I.safe : Clamp(f.WithY(0), .4f); Rig.I.Teleport(s, Rig.I.Yaw); me.invul = Time.time + 1.2f; HUD.Fade(.25f);
        }
    }
}
