using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The castle between runs: a great hall with columns, a starry ceiling, coloured windows and glowing portals.</summary>
    public static partial class World
    {
        static readonly MeshB mh = new MeshB(), mc = new MeshB(), mv = new MeshB(), mk = new MeshB(), mg = new MeshB(), mi = new MeshB(), md = new MeshB();
        public static Material hallM, gearM, itemM, darkM, dark2M, vaultM, carpetM, plankM;
        public const float X1 = 5.2f, X2 = 12, Z0 = -10, Z1 = 14, Arc = 5.28f, Top = 10.4f, Vh = 3.4f, Half = .42f; public static readonly float[] cz = { -7, -2.2f, 2.6f, 7.4f, 12.2f }, bay = { -4.6f, .2f, 5.0f, 9.8f };
        public static readonly Color[] Glass = { new Color(1, .30f, .22f), new Color(.25f, .55f, 1), new Color(1, .75f, .22f), new Color(.35f, .95f, .55f), new Color(.80f, .40f, 1), new Color(1, .55f, .20f) };

        public static Material Tile(string a, Color glow, float lay = 0) { var m = new Material(Res.Shader("World")) { name = a }; m.SetTexture(P.Main, Res.Tex(a + "_a")); m.SetTexture(P.Pack, Res.Tex(a + "_n")); m.SetTexture(P.Lay, Res.Tex(bm.lay + "_a")); m.SetFloat(P.LayAmt, lay); m.SetColor(P.Glow, glow); return m; }
        static void HallMats()
        {
            hallM = Tile("Hall", new Color(1.55f, 1.45f, 1.35f)); Res.Detail(hallM); hallM.SetFloat(P.Facet, .6f); itemM = Tile("Items", new Color(1.5f, 1.4f, 1.3f)); itemM.SetFloat(P.Facet, 1); gearM = Tile("Gear", new Color(1.4f, 1.35f, 1.3f)); gearM.SetFloat(P.Facet, .7f); darkM = Tile("Items", Color.black, .30f); darkM.SetFloat(P.Stone, 1); dark2M = Tile("Gear", Color.black, .30f); dark2M.SetFloat(P.Stone, 1); vaultM = Tile("hall_vault", new Color(1.5f, 1.1f, .55f)); carpetM = Tile("carpet", Color.white); plankM = Tile("wood", Color.white); plankM.SetColor(P.Tint, new Color(.80f, .70f, .62f));
        }

        // ---------- building blocks
        /// <summary>A bent sheet given by a function of two numbers from 0 to 1. The second one runs upwards. Eye tells which side is seen.</summary>
        static void Surf(MeshB m, int nu, int nv, Func<float, float, Vector3> f, Vector3 eye, float scale, Func<Vector3, float> ao, bool world = false, float lay = 0)
        {
            int w = nu + 1, s = m.v.Count, jm = nv / 2, im = nu / 2; var q = new Vector3[w * (nv + 1)]; for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) q[j * w + i] = f(i / (float)nu, j / (float)nv); var us = new float[w]; var vs = new float[nv + 1]; for (int i = 1; i <= nu; i++) us[i] = us[i - 1] + (q[jm * w + i] - q[jm * w + i - 1]).magnitude; for (int j = 1; j <= nv; j++) vs[j] = vs[j - 1] + (q[j * w + im] - q[(j - 1) * w + im]).magnitude;
            Vector3 Da(int i, int j) => q[j * w + Mathf.Min(i + 1, nu)] - q[j * w + Mathf.Max(i - 1, 0)]; Vector3 Db(int i, int j) => q[Mathf.Min(j + 1, nv) * w + i] - q[Mathf.Max(j - 1, 0) * w + i]; var cm = Vector3.Cross(Da(im, jm), Db(im, jm)); bool flip = Vector3.Dot(cm, eye - q[jm * w + im]) < 0; var nm = cm.normalized * (flip ? -1 : 1); var tm = Vector3.Cross(Db(im, jm), nm); float sg = Vector3.Dot(tm, Da(im, jm)) >= 0 ? 1 : -1; var ax = Mathf.Abs(nm.x) > Mathf.Abs(nm.z) && Mathf.Abs(nm.x) > Mathf.Abs(nm.y) ? Vector3.forward : Vector3.right; bool lying = Mathf.Abs(nm.y) > .8f; if (world) sg = Vector3.Dot(tm, ax) >= 0 ? 1 : -1;
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { var p = q[j * w + i]; var db = Db(i, j); var n = Vector3.Cross(Da(i, j), db).normalized * (flip ? -1 : 1); if (n == Vector3.zero) n = nm; var t = Vector3.Cross(db.normalized, n).normalized; var uv = world ? new Vector2(sg * Vector3.Dot(p, ax), lying ? p.z : p.y) : new Vector2(sg * us[i], vs[j]); m.V(p, n, t, uv / scale, lay, ao(p)); }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int k = s + j * w + i; if (flip) m.Quad(k, k + w, k + w + 1, k + 1); else m.Quad(k, k + 1, k + w + 1, k + w); }
        }
        static int Seg(float l, float s = .9f) => Mathf.Clamp(Mathf.RoundToInt(l / s), 1, 40);
        static void Rect(MeshB m, Vector3 o, Vector3 u, Vector3 v, Vector3 eye, float scale, Func<Vector3, float> ao, float seg = .9f, float lay = 0) => Surf(m, Seg(u.magnitude, seg), Seg(v.magnitude, seg), (a, b) => o + u * a + v * b, eye, scale, ao, true, lay);
        /// <summary>A straight stone or beam.</summary>
        static void Bar(MeshB m, Vector3 c, Vector3 h, float scale, Func<Vector3, float> ao, bool bottom = true, bool top = true)
        {
            Vector3 X = new Vector3(h.x, 0, 0), Y = new Vector3(0, h.y, 0), Z = new Vector3(0, 0, h.z); for (int s = -1; s <= 1; s += 2) { Rect(m, c + X * s - Z - Y, Z * 2, Y * 2, c + Vector3.right * (s * 99), scale, ao); Rect(m, c + Z * s - X - Y, X * 2, Y * 2, c + Vector3.forward * (s * 99), scale, ao); if (s > 0 ? top : bottom) Rect(m, c + Y * s - X - Z, X * 2, Z * 2, c + Vector3.up * (s * 99), scale, ao); }
        }
        /// <summary>A rib that follows a line on a curved ceiling.</summary>
        static void Rib(MeshB m, int n, Func<float, Vector3> f, Func<Vector3, Vector3> inward, float w, float d, float scale, Func<Vector3, float> ao)
        {
            Vector3 S(float a) { var t = f(Mathf.Min(1, a + .02f)) - f(Mathf.Max(0, a - .02f)); return Vector3.Cross(t, inward(f(a))).normalized; } var mid = f(.5f); var mi_ = inward(mid); var ms = S(.5f); Surf(m, n, 1, (a, b) => { var p = f(a); return p + inward(p) * d + S(a) * (w * (b - .5f)); }, mid + mi_ * 50, scale, ao); for (int s = -1; s <= 1; s += 2) { int k = s; Surf(m, n, 1, (a, b) => { var p = f(a); return p + S(a) * (w * .5f * k) + inward(p) * (d * b); }, mid + ms * (50 * k), scale, ao); }
        }
        static readonly List<Vector4> hallOcc = new List<Vector4>();
        static float AoF(Vector3 p) { float d = Mathf.Min(X2 - Mathf.Abs(p.x), Mathf.Min(p.z - Z0, Z1 - p.z)); float a = Mathf.Lerp(.50f, 1, Mathf.Clamp01(d / 1.5f)); foreach (float z in cz) { float s = new Vector2(Mathf.Abs(p.x) - X1, p.z - z).magnitude; a *= Mathf.Lerp(.55f, 1, Mathf.Clamp01((s - .5f) / .9f)); } return a; }
        static float AoW(Vector3 p) => Mathf.Lerp(.55f, 1, Mathf.Clamp01(p.y / 1.3f)) * Mathf.Lerp(1, .72f, Mathf.Clamp01((p.y - 8) / 6));
        static float AoS(Vector3 p) => Mathf.Lerp(1, .80f, Mathf.Clamp01((p.y - Top - 2) / 3)); static float AoA(Vector3 p) => .78f;
        static void Region(Transform t, string n, List<LightSrc> L)
        {
            Skin(t, mw, Vector3.zero, 4.2f); Put(t, n + " stone", mw, wallM, L, noOcc, Vector3.zero); Put(t, n + " hall", mh, hallM, L, noOcc, Vector3.zero); Put(t, n + " props", mp, propM, L, noOcc, Vector3.zero); Put(t, n + " wood", mk, plankM, L, noOcc, Vector3.zero); Put(t, n + " items", mi, itemM, L, noOcc, Vector3.zero); Put(t, n + " gear", mg, gearM, L, noOcc, Vector3.zero);
        }
        /// <summary>Extra things baked with the light of the place, for example the weapons on the wall.</summary>
        public static GameObject Show(Transform t, string n, Material mat, IEnumerable<(string mesh, Vector3 p, Quaternion r, Vector3 s)> list) { md.Clear(); foreach (var q in list) md.Add(q.mesh, q.p, q.r, q.s, 1); if (md.v.Count == 0) return null; var g = U.Go(n, t, md.Bake(n, bm, Look.lights, noOcc, Vector3.zero), mat); md.Clear(); return g; }

        /// <summary>A small picture of the room, seen from its middle, that shiny floors mirror.</summary>
        public static Cubemap Mirror(Vector3 c, Vector3 h, List<LightSrc> L, int n, List<(Vector3 p, Vector3 half, Color c)> panes = null)
        {
            var cube = new Cubemap(n, TextureFormat.RGBAHalf, true) { name = "mirror", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var px = new Color[n * n]; for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1; var d = f switch { 0 => new Vector3(1, -v, -u), 1 => new Vector3(-1, -v, u), 2 => new Vector3(u, 1, v), 3 => new Vector3(u, -1, -v), 4 => new Vector3(u, -v, 1), _ => new Vector3(-u, -v, -1) }; float kx = h.x / Mathf.Max(1e-4f, Mathf.Abs(d.x)), ky = (d.y > 0 ? 2 * h.y - c.y : c.y) / Mathf.Max(1e-4f, Mathf.Abs(d.y)), kz = h.z / Mathf.Max(1e-4f, Mathf.Abs(d.z)), k = Mathf.Min(kx, Mathf.Min(ky, kz)); var nn = k == kx ? new Vector3(-Mathf.Sign(d.x), 0, 0) : k == ky ? new Vector3(0, -Mathf.Sign(d.y), 0) : new Vector3(0, 0, -Mathf.Sign(d.z)); var p = c + d * k; var e = d.normalized;
                    float up = nn.y * .5f + .5f; var col = Color.Lerp(bm.ground, bm.sky, up); var glow = Color.black; for (int i = 0; i < L.Count; i++) { var l = L[i]; var q = l.p - p; float r2 = q.sqrMagnitude; if (r2 < l.range * l.range) { float r = Mathf.Sqrt(r2) + .001f, a = 1 - r / l.range; a = a * a * 1.75f / (1 + r2 * .07f) * Mathf.Max(0, Vector3.Dot(q, nn) / r * .8f + .2f); col += l.c * a; } var o = l.p - c; float od = o.magnitude + .01f, cs = Vector3.Dot(o / od, e), sz = Mathf.Clamp(.34f / od, .035f, .30f), an = Mathf.Sqrt(Mathf.Max(0, 2 - 2 * cs)) / sz; if (an < 3) glow += l.c * (3.4f * Mathf.Exp(-an * an * 1.3f)); }
                    col *= .42f; if (panes != null) foreach (var w in panes) { var q = p - w.p; if (Mathf.Abs(q.x) < w.half.x && Mathf.Abs(q.y) < w.half.y && Mathf.Abs(q.z) < w.half.z) col += w.c; } px[y * n + x] = new Color(col.r + glow.r, col.g + glow.g, col.b + glow.b, 1);
                }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true, Application.isPlaying); return cube;
        }
        /// <summary>Turns a floor material into a shiny one. Wet = how many puddles.</summary>
        public static Material Shiny(Material m, Vector3 c, Vector3 h, Cubemap cube, float amount, float wet) { m.EnableKeyword("_ENV"); m.SetTexture(P.Env, cube); m.SetTexture(P.Wet, Res.Tex("fx_noise")); m.SetVector(P.EnvC, new Vector4(c.x, c.y, c.z, amount)); m.SetVector(P.EnvH, new Vector4(h.x, h.y, h.z, wet)); return m; }

        // ---------- beams of light through the windows
        static readonly List<Vector3> sv = new List<Vector3>(); static readonly List<Color> sc = new List<Color>(); static readonly List<int> si = new List<int>(); static readonly List<Vector2> su = new List<Vector2>();
        static void Sheet(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, Color c, float alpha)
        {
            const int N = 6, M = 7; int s = sv.Count; for (int j = 0; j <= M; j++) for (int i = 0; i <= N; i++) { float u = i / (float)N, v = j / (float)M; sv.Add(Vector3.Lerp(Vector3.Lerp(a0, a1, u), Vector3.Lerp(b0, b1, u), v)); float w = Mathf.Sin(u * Mathf.PI); c.a = alpha * w * w * Mathf.Lerp(1, .10f, Mathf.Pow(v, .8f)) * Mathf.Clamp01(v * 9 + .15f); sc.Add(c); su.Add(new Vector2(.5f, .5f)); } for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) { int k = s + j * (N + 1) + i; si.AddRange(new[] { k, k + 1, k + N + 2, k, k + N + 2, k + N + 1 }); }
        }
        static readonly List<Vector3> pv = new List<Vector3>(); static readonly List<Color> pc = new List<Color>(); static readonly List<int> pi = new List<int>(); static readonly List<Vector2> pu = new List<Vector2>();
        /// <summary>A sunbeam from a window down to the floor, with the colours of the glass lying on the floor.</summary>
        static void Beam(List<LightSrc> L, Vector3 w, float hw, float hh, Vector3 dir, Color c)
        {
            Vector3 F(Vector3 p) => p + dir * ((p.y - .02f) / -dir.y); Vector3 up = Vector3.up * hh, si_ = Vector3.forward * hw; for (int k = -1; k <= 1; k += 2) { var o = si_ * (.42f * k); Sheet(w + o - up, w + o + up, F(w + o - up), F(w + o + up), c, .085f); } Sheet(w - si_, w + si_, F(w - si_), F(w + si_), c, .10f);
            for (int r = 0; r < 7; r++) for (int q = 0; q < 3; q++) { var a = w + si_ * ((q - 1) * .66f) + up * ((r - 3) / 3.4f); var m = F(a); var dx_ = F(a + up * .16f) - m; var dz_ = Vector3.forward * (hw * .36f); int s = pv.Count; pv.Add(m - dx_ * 1.35f - dz_ * 1.25f); pv.Add(m + dx_ * 1.35f - dz_ * 1.25f); pv.Add(m + dx_ * 1.35f + dz_ * 1.25f); pv.Add(m - dx_ * 1.35f + dz_ * 1.25f); pu.Add(Vector2.zero); pu.Add(Vector2.right); pu.Add(Vector2.one); pu.Add(Vector2.up); var g = Glass[(r * 2 + q * 3 + r / 3) % 6]; g.a = .62f; for (int i = 0; i < 4; i++) pc.Add(g); pi.AddRange(new[] { s, s + 3, s + 2, s, s + 2, s + 1 }); }
            var fl = F(w); L.Add(new LightSrc(fl + Vector3.up * .9f, c * .62f, 4.6f)); beams.Add((w, fl));
        }
        public static readonly List<(Vector3 a, Vector3 b)> beams = new List<(Vector3, Vector3)>();
        static void Sheets(Transform t)
        {
            Mesh M(string n, List<Vector3> v, List<Vector2> u, List<Color> c, List<int> i) { var m = new Mesh { name = n }; m.SetVertices(v); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(i, 0); m.RecalculateBounds(); v.Clear(); u.Clear(); c.Clear(); i.Clear(); return m; } if (sv.Count > 0) U.Go("light beams", t, M("beams", sv, su, sc, si), Res.Fx("", true)); if (pv.Count > 0) U.Go("glass light", t, M("pools", pv, pu, pc, pi), Res.Fx("fx_glow", true));
        }
        public static Transform Swirl(Transform t, Vector3 p, float yaw, float w, float h, Color c, Color core, bool round, float amt = 1) { var m = Res.Make("Portal", "portal" + c + round + amt); m.SetTexture(P.Noise, Res.Tex("fx_noise")); m.SetColor(P.Color, c); m.SetColor(P.Core, core); m.SetFloat(P.Amt, amt); m.SetFloat(P.Round, round ? 1 : 0); var g = U.Go("swirl", t, Shapes.Quad, m).transform; g.localPosition = p; g.localRotation = Quaternion.Euler(0, yaw + 180, 0); g.localScale = new Vector3(w, h, 1); return g; }

        /// <summary>Where each world's portal stands in the hall.</summary>
        public static Vector3 PortalAt(int i) => new Vector3(-10.75f, 0, bay[3 - i]);
        /// <summary>Builds the castle hall in one go.</summary>
        public static Transform BuildCamp() { var e = CampSteps(); while (e.MoveNext()) { } return CampRoot; }
        public static Transform CampRoot { get; private set; }
        /// <summary>Builds the castle hall piece by piece, so the loading sign keeps moving.</summary>
        public static IEnumerator CampSteps()
        {
            var t = CampRoot = NewRoot("Castle"); bm = Biome.Camp; lava = false; Mats(); HallMats(); Look.Set(bm); var L = new List<LightSrc>(); flames.Clear(); foreach (var m in new[] { mw, mf, mp, mh, mc, mv, mk, mg, mi }) m.Clear(); sv.Clear(); sc.Clear(); si.Clear(); su.Clear(); pv.Clear(); pc.Clear(); pi.Clear(); pu.Clear(); beams.Clear(); MeshB.sun = Color.black; var back = Quaternion.Euler(0, 180, 0); var r = new Rng(77);
            void Solid(Vector3 c, Vector3 s, float yaw = 0, string n = "stone") { var b = U.Box(t, c, s, n is "bowl" or "furnace" or "column" or "gate" or "statue" or "portal" or "books" or "brazier" or "bench" or "crate" or "table" or "anvil" or "crystal" or "throne" or "dais" ? K.Bulk : K.World, n); if (yaw != 0) b.transform.localRotation = Quaternion.Euler(0, yaw, 0); }
            void Flame(Vector3 p, float s, float range, float k = 1) { flames.Add((p, s, 0, bm.torch)); if (range > 0) L.Add(new LightSrc(p + Vector3.up * .3f, bm.torch * k, range)); }
            void Halo(Vector3 p, float s, float k = 1) => flames.Add((p, s, 1, bm.torch * k));
            // ----- lights first
            foreach (float z in cz) for (int s = -1; s <= 1; s += 2) Torch(L, new Vector3(s * (X1 - .40f), 2.25f, z), new Vector3(-s, 0, 0), 1.15f);
            foreach (float z in new[] { bay[0], bay[2] - 2.4f, bay[3] }) { var p = new Vector3(0, 6.1f, z); mh.Add("chandelier", p, Quaternion.Euler(0, z * 20, 0), 1.45f, 1); mp.Add("chain", p + Vector3.up * 7.2f, Quaternion.identity, new Vector3(1.2f, 1.9f, 1.2f), 1); L.Add(new LightSrc(p + Vector3.down * .25f, bm.torch * 1.15f, 13)); for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; Halo(p + Quaternion.Euler(0, z * 20, 0) * (U.OnCircle(a, .92f) + Vector3.up * .30f) * 1.45f, .10f, .8f); } }
            for (int s = -1; s <= 1; s += 2) { var p = new Vector3(s * 3.3f, 0, 5.0f); mh.Add("firebowl", p, Quaternion.Euler(0, s * 30, 0), 1.0f); Flame(p + new Vector3(0, .80f, 0), .46f, 11, 1.35f); Flame(p + new Vector3(.26f, .76f, .18f), .28f, 0); Flame(p + new Vector3(-.24f, .76f, -.20f), .30f, 0); Solid(p + Vector3.up * .5f, new Vector3(1.35f, 1.0f, 1.35f), 0, "bowl"); }
            var furn = new[] { (new Vector3(-11.15f, 0, bay[0]), 90f), (new Vector3(11.15f, 0, 2.75f), 270f) }; foreach (var (p, y) in furn) { var q = Quaternion.Euler(0, y, 0); mh.Add("furnace", p, q, 1.15f); Flame(p + q * new Vector3(0, .42f, .25f), .30f, 7.5f, 1.2f); Solid(p + Vector3.up * 1.2f, new Vector3(1.3f, 2.4f, 1.7f), 0, "furnace"); }
            for (int i = 0; i < 3; i++) { var p = PortalAt(i); var c = Biome.All[i].accent; L.Add(new LightSrc(p + new Vector3(1.3f, 2.0f, 0), c * 1.25f, 7.5f)); } L.Add(new LightSrc(new Vector3(0, 1.9f, 11.2f), new Color(1.5f, 1.05f, .45f), 7));
            foreach (var (p, s, y) in new[] { (new Vector3(-2.0f, 0, -9.0f), 1.5f, 1.0f), (new Vector3(2.0f, 0, -9.0f), 1.5f, 1.0f), (new Vector3(8.5f, .69f, -9.0f), .8f, .7f), (new Vector3(-9.2f, .69f, bay[0]), .8f, .6f), (new Vector3(10.95f, 0, 7.0f), 1.2f, .7f), (new Vector3(9.2f, 0, -7.6f), 1.2f, .7f) }) { mh.Add("candles", p, Quaternion.Euler(0, p.x * 50, 0), s, 1); foreach (var o in new[] { new Vector3(0, .34f, 0), new Vector3(.10f, .23f, .04f), new Vector3(-.09f, .27f, .05f) }) flames.Add((p + Quaternion.Euler(0, p.x * 50, 0) * o * s, .035f * s, 0, bm.torch)); Halo(p + Vector3.up * .30f * s, .16f * s, .9f); L.Add(new LightSrc(p + Vector3.up * (.45f * s), bm.torch * y, 4.2f)); }
            // ----- sunbeams from the high windows on the right
            var sun = new[] { new Color(1, .82f, .52f), new Color(1, .66f, .50f), new Color(.70f, .82f, 1), new Color(1, .84f, .50f) }; var dir = new Vector3(-.72f, -1, .10f).normalized; for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) { var p = new Vector3(s * (X1 - Half - .01f), 7.95f, bay[i]); mh.Add("window", p, Quaternion.Euler(0, s * -90, 0), .80f, 1); if (s > 0) Beam(L, p + new Vector3(-.12f, 1.25f, 0), .46f, 1.05f, dir, sun[i]); }
            yield return null; if (!t) yield break; // ----- floor and carpets
            hallOcc.Clear(); foreach (float z in cz) for (int s = -1; s <= 1; s += 2) hallOcc.Add(new Vector4(s * X1, z, .40f, 5)); Rect(mf, new Vector3(-X2, 0, Z0), Vector3.right * (X2 * 2), Vector3.forward * (Z1 - Z0), Vector3.up * 50, 2.8f, AoF, .62f); for (int i = 0; i < mf.t.Count; i++) mf.t[i] = new Vector4(1, 0, 0, -1); void Rug(float x0, float z0, float x1, float z1, float y = .014f) { int s = mc.v.Count; Rect(mc, new Vector3(x0, y, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), Vector3.up * 50, 2.6f, AoF, .65f); for (int i = s; i < mc.t.Count; i++) mc.t[i] = new Vector4(1, 0, 0, -1); foreach (float x in new[] { x0, x1 }) Bar(mk, new Vector3(x, y * .5f, (z0 + z1) * .5f), new Vector3(.035f, y * .5f + .006f, (z1 - z0) * .5f), 1.6f, v => 1.25f, false); foreach (float z in new[] { z0, z1 }) Bar(mk, new Vector3((x0 + x1) * .5f, y * .5f, z), new Vector3((x1 - x0) * .5f, y * .5f + .006f, .035f), 1.6f, v => 1.25f, false); }
            Rug(-1.3f, -7.8f, 1.3f, 11.6f); Rug(-10.0f, 4.1f, -1.3f, 5.9f, .012f); Rug(1.3f, 4.1f, 9.4f, 5.9f, .012f); Rug(-10.4f, -6.2f, -7.4f, -3.0f, .012f); Rug(7.2f, -6.0f, 10.6f, -3.4f, .012f);
            U.Box(t, Vector3.down * .5f, new Vector3(30, 1, 30), K.World, "floor");
            yield return null; if (!t) yield break; // ----- columns, arches and the walls above them
            foreach (float z in cz) for (int s = -1; s <= 1; s += 2) { mh.Add("column", new Vector3(s * X1, 0, z), Quaternion.Euler(0, s > 0 ? 0 : 90, 0), 1); Solid(new Vector3(s * X1, 2.6f, z), new Vector3(.86f, 5.2f, .86f), 0, "column"); mh.Add("longbanner", new Vector3(s * (X1 - Half - .06f), 6.35f, z), Quaternion.Euler(0, s * -90, 0), new Vector3(1.15f, 1.32f, 1.2f), 1); }
            for (int s = -1; s <= 1; s += 2)
            {
                float X = s * X1; for (int k = 0; k < 4; k++)
                {
                    float z0 = cz[k], z1 = cz[k + 1], zc = bay[k], R = 1.80f; var curve = new List<Vector2> { new Vector2(z0, Arc) }; for (int i = 0; i <= 16; i++) { float a = Mathf.PI * (1 - i / 16f); curve.Add(new Vector2(zc + R * Mathf.Cos(a), Arc + R * 1.12f * Mathf.Sin(a))); } curve.Add(new Vector2(z1, Arc)); int nu = curve.Count - 1; for (int e = -1; e <= 1; e += 2) { float x = X + e * Half; Surf(mw, nu, 5, (a, b) => { var c = curve[Mathf.Min(nu, Mathf.RoundToInt(a * nu))]; return new Vector3(x, Mathf.Lerp(c.y, e == -s ? Top + .1f : 7.9f, b), c.x); }, new Vector3(X + e * 50, 7, zc), 2.6f, AoW, true); }
                    Vector3 On(float a, float rr, float x) { float q = Mathf.PI * (1 - a); return new Vector3(x, Arc + rr * 1.12f * Mathf.Sin(q), zc + rr * Mathf.Cos(q)); } Surf(mw, 16, 2, (a, b) => On(a, R, X + (b * 2 - 1) * Half), new Vector3(X, Arc, zc), 1.3f, AoA); float x0 = X - s * Half, x1 = X - s * (Half + .09f); Surf(mw, 18, 1, (a, b) => On(a, R - .03f + b * .44f, x1), new Vector3(0, 6, zc), 1.15f, v => 1.12f); Surf(mw, 18, 1, (a, b) => On(a, R + .41f, Mathf.Lerp(x0, x1, b)), new Vector3(0, 40, zc), 1.15f, v => 1); Surf(mw, 18, 1, (a, b) => On(a, R - .03f, Mathf.Lerp(x0, x1, b)), new Vector3(0, Arc, zc), 1.15f, v => .8f);
                }
                foreach (var (z0, z1) in new[] { (Z0, cz[0]), (cz[4], Z1) }) Bar(mw, new Vector3(X, (Arc + Top) * .5f, (z0 + z1) * .5f), new Vector3(Half, (Top - Arc) * .5f + .05f, (z1 - z0) * .5f), 2.6f, AoW); Bar(mw, new Vector3(s * (X1 - Half - .07f), 7.76f, 2), new Vector3(.07f, .10f, 12), 1.3f, v => 1.1f); Bar(mw, new Vector3(s * (X1 - Half - .10f), Top, 2), new Vector3(.12f, .14f, 12), 1.3f, v => 1.05f); Solid(new Vector3(X, 10.6f, 2), new Vector3(.84f, 6.4f, 24)); Region(t, s < 0 ? "nave left" : "nave right", L); yield return null; if (!t) yield break;
            }
            // ----- the starry ceiling with stone ribs
            float W = X1 - Half; Vector3 Va(float a, float z) { float q = a * Mathf.PI; return new Vector3(-W * Mathf.Cos(q), Top + Vh * Mathf.Pow(Mathf.Max(0, Mathf.Sin(q)), .88f), z); } Vector3 In(Vector3 p) => (new Vector3(0, Top - 1, p.z) - p).normalized; Surf(mv, 22, 26, (a, b) => Va(a, Mathf.Lerp(Z0, Z1, b)), new Vector3(0, 6, 2), 2.8f, AoS); foreach (float z in cz) { float q = z; Rib(mw, 20, a => Va(a, q), In, .52f, .24f, 1.3f, v => 1.1f); } Rib(mw, 24, a => Va(.5f, Mathf.Lerp(Z0, Z1, a)), p => Vector3.down, .26f, .16f, 1.3f, v => 1.1f); for (int k = 0; k < 4; k++) { float z0 = cz[k], z1 = cz[k + 1]; Rib(mw, 18, a => Va(a, Mathf.Lerp(z0, z1, a)), In, .22f, .15f, 1.3f, v => 1.1f); Rib(mw, 18, a => Va(a, Mathf.Lerp(z1, z0, a)), In, .22f, .15f, 1.3f, v => 1.1f); mh.Add("crest", new Vector3(0, Top + Vh - .20f, bay[k]), Quaternion.LookRotation(Vector3.down, Vector3.back), .62f, 1); }
            Put(t, "ceiling", mv, vaultM, L, noOcc, Vector3.zero); Solid(new Vector3(0, Top + Vh + .5f, 2), new Vector3(12, .6f, 26), 0, "ceiling");
            yield return null; if (!t) yield break; // ----- end walls with the great gate and the tall windows
            Rect(mw, new Vector3(-X1, 0, Z1), Vector3.right * (X1 * 2), Vector3.up * (Top + Vh), Vector3.zero, 2.6f, AoW); Rect(mw, new Vector3(-X1, 0, Z0), Vector3.right * (X1 * 2), Vector3.up * (Top + Vh), Vector3.zero, 2.6f, AoW); Bar(mw, new Vector3(0, .24f, Z1 - .08f), new Vector3(X1, .24f, .08f), 1.3f, AoF); Bar(mw, new Vector3(0, .24f, Z0 + .08f), new Vector3(X1, .24f, .08f), 1.3f, AoF);
            mp.Add("gate", new Vector3(0, 0, 13.55f), back, 1.42f); Solid(new Vector3(0, 4.4f, 13.0f), new Vector3(4.6f, 3.0f, 2.2f), 0, "gate"); for (int s = -1; s <= 1; s += 2) { Solid(new Vector3(s * 2.45f, 1.8f, 13.1f), new Vector3(1.55f, 3.6f, 1.9f), 0, "gate"); mh.Add("statue", new Vector3(s * 4.0f, 0, 11.2f), Quaternion.Euler(0, 180 + s * 18, 0), 1.42f); Solid(new Vector3(s * 4.0f, 1.7f, 11.2f), new Vector3(1.55f, 3.4f, 1.35f), s * 18, "statue"); mh.Add("window", new Vector3(s * 2.75f, 7.0f, Z1 - .03f), back, new Vector3(1.10f, 1.18f, 1), 1); }
            mh.Add("window", new Vector3(0, 7.2f, Z1 - .03f), back, new Vector3(1.45f, 1.52f, 1), 1); mh.Add("window", new Vector3(0, 5.0f, Z0 + .03f), Quaternion.identity, new Vector3(1.75f, 1.85f, 1), 1); DoorSolids(Solid); Solid(new Vector3(0, 7, Z0 - .5f), new Vector3(26, 16, 1), 0, "wall"); Swirl(t, new Vector3(0, 1.35f, 13.75f), 180, 3.2f, 2.9f, new Color(1, .66f, .22f), new Color(1, .95f, .7f), false, .95f); Region(t, "ends", L);
            yield return null; if (!t) yield break; // ----- the side aisles: outer walls, wooden ceilings
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * X2; var mid = new Vector3(0, 3, 2); Rect(mw, new Vector3(x, 0, Z0), Vector3.forward * (Z1 - Z0), Vector3.up * 6.0f, mid, 2.6f, AoW, .9f, .35f); foreach (float z in new[] { Z0, Z1 }) { if (z == Z1) { if (s > 0) DoorWall(mid, X1, X2, DoorX); else DoorWall(mid, -X2, -X1, ModX); continue; } Rect(mw, new Vector3(s > 0 ? X1 : -X2, 0, z), Vector3.right * (X2 - X1), Vector3.up * 7.9f, mid, 2.6f, AoW, .9f, .35f); Bar(mw, new Vector3(s * (X1 + X2) * .5f, .24f, z == Z0 ? z + .07f : z - .07f), new Vector3((X2 - X1) * .5f, .24f, .07f), 1.3f, AoF); } Bar(mw, new Vector3(x - s * .07f, .24f, 2), new Vector3(.07f, .24f, 12), 1.3f, AoF); Bar(mw, new Vector3(x - s * .08f, 5.55f, 2), new Vector3(.08f, .12f, 12), 1.3f, AoW);
                foreach (float z in cz) Bar(mw, new Vector3(x - s * .14f, 2.9f, z), new Vector3(.16f, 2.9f, .34f), 1.3f, AoW); Vector3 Rf(float a, float z) => new Vector3(s * Mathf.Lerp(X1 + Half - .05f, X2, a), Mathf.Lerp(7.75f, 5.95f, a), z); Surf(mk, 8, 24, (a, b) => Rf(a, Mathf.Lerp(Z0, Z1, b)), new Vector3(s * 8, 0, 2), 2.0f, AoA); for (int i = 0; i <= 10; i++) { float z = Mathf.Lerp(Z0 + .2f, Z1 - .2f, i / 10f); Rib(mk, 5, a => Rf(a, z), p => Vector3.down, .24f, .26f, 1.6f, v => .95f); } Bar(mk, new Vector3(s * 8.7f, 6.55f, 2), new Vector3(.13f, .15f, 12), 1.6f, v => .95f);
                Solid(new Vector3(s * (X2 + .5f), 5, 2), new Vector3(1, 12, 26), 0, "wall"); var rb = U.Box(t, new Vector3(s * 8.8f, 7.35f, 2), new Vector3(7.4f, .5f, 26), K.World, "roof"); rb.transform.localRotation = Quaternion.Euler(0, 0, -s * 15.5f);
                if (s < 0) PortalSide(t, L, Solid); else ShopSide(t, L, Solid, Flame); Region(t, s < 0 ? "left aisle" : "right aisle", L); yield return null; if (!t) yield break;
            }
            BackSide(t, L, Solid); Region(t, "back", L); Sheets(t); Flames(t, Vector3.zero); yield return null; if (!t) yield break; OwnerHall(t, L); yield return null; if (!t) yield break; ModHalls(t, L); Look.lights.AddRange(L);
            yield return null; if (!t) yield break; // ----- marble that mirrors the hall
            var panes = new List<(Vector3, Vector3, Color)>(); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) panes.Add((new Vector3(s * X2, 9.2f, bay[i]), new Vector3(1, 1.6f, .9f), new Color(1.5f, 1.1f, .9f))); panes.Add((new Vector3(0, 9.4f, Z1), new Vector3(1.5f, 2.6f, 1), new Color(1.6f, 1.2f, .9f))); panes.Add((new Vector3(-2.75f, 8.8f, Z1), new Vector3(.8f, 1.9f, 1), new Color(1.1f, .9f, 1.2f))); panes.Add((new Vector3(2.75f, 8.8f, Z1), new Vector3(.8f, 1.9f, 1), new Color(1.1f, .9f, 1.2f))); panes.Add((new Vector3(0, 1.5f, Z1), new Vector3(1.6f, 1.5f, 1), new Color(2.2f, 1.4f, .5f))); for (int i = 0; i < 3; i++) panes.Add((new Vector3(-X2, 2, bay[3 - i]), new Vector3(1, 1.4f, 1.4f), Biome.All[i].accent * 1.6f));
            Vector3 ec = new Vector3(0, 1.1f, 2), eh = new Vector3(X2, Top * .5f, 12); Shiny(floorM, ec, eh, Mirror(ec, eh, L, 64, panes), .85f, 0); yield return null; if (!t) yield break; Put(t, "floor", mf, floorM, L, hallOcc, Vector3.zero); yield return null; if (!t) yield break; Put(t, "carpet", mc, carpetM, L, hallOcc, Vector3.zero);
        }

        static void PortalSide(Transform t, List<LightSrc> L, Action<Vector3, Vector3, float, string> solid)
        {
            for (int i = 0; i < 3; i++) { var p = PortalAt(i); mh.Add("portal", p, Quaternion.Euler(0, 90, 0), 1.12f); solid(p + new Vector3(0, .17f, 0), new Vector3(1.35f, .34f, 3.7f), 0, "step"); foreach (int s in new[] { -1, 1 }) { solid(p + new Vector3(0, 1.9f, s * 1.62f), new Vector3(.75f, 3.8f, .75f), 0, "portal"); } solid(p + new Vector3(-.75f, 2, 0), new Vector3(.5f, 4.4f, 4), 0, "wall"); solid(p + new Vector3(0, 3.95f, 0), new Vector3(.8f, .9f, 2.6f), 0, "portal"); }
            // the lounge: a warm fire, a table and benches
            var c = new Vector3(-9.2f, 0, bay[0]); mh.Add("table", c, Quaternion.identity, 1); foreach (int s in new[] { -1, 1 }) { mh.Add("bench", c + new Vector3(0, 0, s * .95f), Quaternion.identity, 1); solid(c + new Vector3(0, .17f, s * .95f), new Vector3(1.9f, .36f, .36f), 0, "bench"); } solid(c + Vector3.up * .33f, new Vector3(2.1f, .66f, .92f), 0, "table"); foreach (var (x, z, m, s) in new[] { (-.55f, .12f, "i_banana", 1.2f), (.45f, -.15f, "i_banana", 1.1f), (.75f, .20f, "i_heart", .8f) }) mi.Add(m, c + new Vector3(x, .66f, z), Quaternion.Euler(0, x * 200, 0), s, 1); mg.Add("r_cup", c + new Vector3(.20f, .655f, .24f), Quaternion.identity, .7f, 1); mg.Add("r_cup", c + new Vector3(-.20f, .655f, -.25f), Quaternion.Euler(0, 40, 0), .7f, 1);
            mh.Add("window", new Vector3(-X2 + .02f, 2.75f, bay[0]), Quaternion.Euler(0, 90, 0), .92f, 1); mh.Add("bookcase", new Vector3(-11.75f, 0, -6.45f), Quaternion.Euler(0, 90, 0), 1); mh.Add("bookcase", new Vector3(-11.75f, 0, -2.85f), Quaternion.Euler(0, 90, 0), 1); solid(new Vector3(-11.75f, 1.05f, -6.45f), new Vector3(.5f, 2.2f, 1.4f), 0, "books"); solid(new Vector3(-11.75f, 1.05f, -2.85f), new Vector3(.5f, 2.2f, 1.4f), 0, "books");
            mh.Add("crossed", new Vector3(-X2 + .325f, 4.2f, 2.6f), Quaternion.Euler(0, 90, 0), 1.1f, 1); mh.Add("crossed", new Vector3(-X2 + .325f, 4.2f, 7.4f), Quaternion.Euler(0, 90, 0), 1.1f, 1); foreach (float z in new[] { 2.6f, 7.4f, 12.2f }) { var p = new Vector3(-11.45f, 0, z); mp.Add("brazier", p, Quaternion.Euler(0, z * 40, 0), .95f); flames.Add((p + Vector3.up * .82f, .20f, 0, bm.torch)); solid(p + Vector3.up * .4f, new Vector3(.45f, .8f, .45f), 0, "brazier"); }
            // the climbing corner
            var c0 = new Vector3(-10.75f, 0, -8.75f); foreach (var (q, _) in new[] { (new Vector3(0, 0, 0), 0), (new Vector3(0, 1.2f, 0), 0), (new Vector3(0, 2.4f, 0), 0), (new Vector3(2, 0, 0), 0) }) { Block(c0 + q, true); solid(c0 + q + Vector3.up * .6f, new Vector3(1.98f, 1.2f, 1.98f), 0, "block"); } Ivy(t, c0 + new Vector3(.10f, .85f, .98f), 0, 1.0f, .92f); Ivy(t, c0 + new Vector3(1.0f, 1.25f, 0), 90, 1.0f, .80f); mp.Add("shroom_big", new Vector3(-7.3f, 0, -8.9f), Quaternion.Euler(0, 30, 0), 1.3f); solid(new Vector3(-7.3f, .25f, -8.9f), new Vector3(.3f, .5f, .3f), 0, "stem");
        }
        /// <summary>A net of ivy that can be climbed.</summary>
        public static void Ivy(Transform t, Vector3 p, float yaw, float sx, float sy, MeshB m = null) { var q = Quaternion.Euler(0, yaw, 0); (m ?? mh).Add("ivy", p, q, new Vector3(sx, sy, 1), 1); var g = new GameObject("ivy") { layer = K.Climb }; g.transform.SetParent(t, false); g.transform.position = p + q * new Vector3(0, 1.5f * sy, .07f); g.transform.rotation = q; var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(1.75f * sx, 3.0f * sy, .09f); }

        static void ShopSide(Transform t, List<LightSrc> L, Action<Vector3, Vector3, float, string> solid, Action<Vector3, float, float, float> flame)
        {
            var q = Quaternion.Euler(0, 270, 0); foreach (float z in new[] { 4.35f, 6.35f }) foreach (float y in new[] { .75f }) mh.Add("rack", new Vector3(X2 - .02f, y, z), q, new Vector3(.86f, 1.32f, 1), 1); foreach (float z in bay) mh.Add("window", new Vector3(X2 - .02f, z == bay[2] ? 2.75f : 2.65f, z), q, .92f, 1);
            // stall, anvil and the forge fire
            mp.Add("stall", new Vector3(9.6f, 0, 6.35f), q, 1); solid(new Vector3(9.35f, .4f, 6.35f), new Vector3(.7f, .8f, 2.3f), 0, "stall"); mp.Add("anvil", new Vector3(9.7f, 0, 3.2f), Quaternion.Euler(0, 30, 0), 1.1f); solid(new Vector3(9.7f, .3f, 3.2f), new Vector3(.6f, .6f, .6f), 0, "anvil"); mp.Add("barrel", new Vector3(11.2f, 0, 1.35f), Quaternion.identity, 1.1f); mp.Add("crate", new Vector3(8.6f, 0, 7.75f), Quaternion.Euler(0, 20, 0), 1); mp.Add("goldpile", new Vector3(9.4f, 0, 7.7f), Quaternion.identity, 1.0f); solid(new Vector3(8.6f, .38f, 7.75f), new Vector3(.75f, .76f, .75f), 20, "crate");
            // upgrades: books, potions and a great crystal
            foreach (float z in new[] { -.95f, .35f }) { mh.Add("bookcase", new Vector3(11.75f, 0, z), q, 1); solid(new Vector3(11.75f, 1.05f, z), new Vector3(.5f, 2.2f, 1.3f), 0, "books"); } mh.Add("potions", new Vector3(X2 - .10f, 2.35f, -.30f), q, 1.1f, 1); mp.Add("crystal_big", new Vector3(10.9f, 0, -2.0f), Quaternion.Euler(0, 50, 0), .95f); solid(new Vector3(10.9f, .7f, -2.0f), new Vector3(.9f, 1.4f, .9f), 0, "crystal"); Glow(L, new Vector3(10.5f, 1.1f, -1.9f), new Color(.40f, .85f, 1.1f), 4.5f, .30f); mh.Add("table", new Vector3(10.2f, 0, .4f), Quaternion.Euler(0, 90, 0), .82f); solid(new Vector3(10.2f, .27f, .4f), new Vector3(.76f, .54f, 1.72f), 0, "table"); mh.Add("candles", new Vector3(10.2f, .565f, 1.0f), Quaternion.identity, .7f, 1); flames.Add((new Vector3(10.2f, .565f + .24f, 1.0f), .03f, 0, bm.torch)); mg.Add("r_orb", new Vector3(10.2f, .565f, .30f), Quaternion.identity, 1.2f, 1); mg.Add("r_glass", new Vector3(10.25f, .565f, -.20f), Quaternion.identity, 1.0f, 1);
            // the armoury has its own carpet of light
            mh.Add("crossed", new Vector3(X2 - .325f, 4.35f, 7.4f), q, 1.1f, 1); mh.Add("crossed", new Vector3(X2 - .325f, 4.35f, 2.6f), q, 1.1f, 1); foreach (float z in new[] { 12.2f }) { var p = new Vector3(11.45f, 0, z + .6f); mp.Add("brazier", p, Quaternion.identity, .95f); flame(p + Vector3.up * .82f, .22f, 6.5f, .95f); solid(p + Vector3.up * .4f, new Vector3(.45f, .8f, .45f), 0, "brazier"); }
            // the dressing corner
            mh.Add("dais", new Vector3(9.4f, -.30f, bay[0]), Quaternion.identity, new Vector3(.62f, .62f, .62f)); mh.Add("bookcase", new Vector3(11.75f, 0, -5.9f), q, 1); solid(new Vector3(11.75f, 1.05f, -5.9f), new Vector3(.5f, 2.2f, 1.3f), 0, "books"); mp.Add("chest_base", new Vector3(11.4f, 0, -3.6f), Quaternion.Euler(0, 250, 0), 1.0f); mp.Add("chest_lid", new Vector3(11.4f, .34f, -3.6f) + Quaternion.Euler(0, 250, 0) * new Vector3(0, .10f, -.22f), Quaternion.Euler(0, 250, 0) * Quaternion.Euler(-70, 0, 0), 1.0f); mi.Add("h_crown", new Vector3(11.4f, .44f, -3.6f), Quaternion.Euler(20, 0, 10), 1.1f, 1); mi.Add("h_straw", new Vector3(11.45f, .42f, -3.85f), Quaternion.Euler(-20, 0, 30), 1, 1);
        }

        static void BackSide(Transform t, List<LightSrc> L, Action<Vector3, Vector3, float, string> solid)
        {
            mh.Add("throne", new Vector3(0, 0, -9.2f), Quaternion.identity, 1.18f); solid(new Vector3(0, 1.5f, -9.35f), new Vector3(1.4f, 3.2f, 1.1f), 0, "throne"); mh.Add("dais", new Vector3(0, 0, -6.6f), Quaternion.identity, .72f); solid(new Vector3(0, .17f, -6.6f), new Vector3(1.5f, .34f, 1.5f), 45, "dais"); solid(new Vector3(0, .45f, -6.6f), new Vector3(.45f, .7f, .45f), 0, "stand"); foreach (int s in new[] { -1, 1 }) { mp.Add("goldpile", new Vector3(s * 1.45f, 0, -8.5f), Quaternion.Euler(0, s * 50, 0), 1.25f); mh.Add("longbanner", new Vector3(s * 1.75f, 2.6f, Z0 + .10f), Quaternion.identity, new Vector3(.9f, 1.05f, 1), 1); }
            foreach (float x in new[] { 7.4f, 9.6f }) { mh.Add("table", new Vector3(x, 0, -9.0f), Quaternion.identity, new Vector3(1, 1, .9f)); solid(new Vector3(x, .33f, -9.0f), new Vector3(2.1f, .66f, .85f), 0, "table"); } mh.Add("target", new Vector3(11.2f, 0, -7.7f), Quaternion.Euler(0, 285, 0), 1); mh.Add("lantern", new Vector3(8.7f, 6.4f, -6.5f), Quaternion.identity, 1.8f, 1); mh.Add("lantern", new Vector3(-8.7f, 6.4f, -7.4f), Quaternion.identity, 1.8f, 1); mh.Add("lantern", new Vector3(8.7f, 6.4f, 9.8f), Quaternion.identity, 1.8f, 1); mh.Add("lantern", new Vector3(8.7f, 6.4f, .2f), Quaternion.identity, 1.8f, 1);
        }
    }
}
