using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.IO.Compression; using System.Linq; using System.Numerics; using System.Threading; using System.Threading.Tasks; using V3 = System.Numerics.Vector3; using V2 = System.Numerics.Vector2;
static class Png
{
    static readonly uint[] T = Make(); static uint[] Make() { var t = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; } return t; }
    static void Chunk(Stream f, string t, byte[] d, int n) { Span<byte> b = stackalloc byte[4]; void I(uint v) { f.WriteByte((byte)(v >> 24)); f.WriteByte((byte)(v >> 16)); f.WriteByte((byte)(v >> 8)); f.WriteByte((byte)v); } I((uint)n); var h = System.Text.Encoding.ASCII.GetBytes(t); f.Write(h); f.Write(d, 0, n); uint c = 0xffffffff; foreach (var x in h) c = T[(c ^ x) & 255] ^ (c >> 8); for (int i = 0; i < n; i++) c = T[(c ^ d[i]) & 255] ^ (c >> 8); I(c ^ 0xffffffff); }
    public static void Write(string path, byte[] px, int w, int h, int ch)
    {
        int st = w * ch; var raw = new byte[(st + 1) * h]; Parallel.For(0, h, y => { int o = y * (st + 1); raw[o] = (byte)(y == 0 ? 1 : 2); int s = y * st; if (y == 0) for (int i = 0; i < st; i++) raw[o + 1 + i] = (byte)(px[s + i] - (i >= ch ? px[s + i - ch] : 0)); else for (int i = 0; i < st; i++) raw[o + 1 + i] = (byte)(px[s + i] - px[s + i - st]); });
        var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length); using var f = new BufferedStream(File.Create(path), 1 << 20); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); var hd = new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, (byte)(ch == 4 ? 6 : 2), 0, 0, 0 }; Chunk(f, "IHDR", hd, 13); Chunk(f, "IDAT", ms.GetBuffer(), (int)ms.Length); Chunk(f, "IEND", new byte[0], 0);
    }
    public static byte[] Read(string path, out int w, out int h)
    {
        var d = File.ReadAllBytes(path); int p = 8; w = h = 0; int ct = 6; var id = new MemoryStream(); while (p < d.Length) { int n = d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]; string t = System.Text.Encoding.ASCII.GetString(d, p + 4, 4); if (t == "IHDR") { w = d[p + 8] << 24 | d[p + 9] << 16 | d[p + 10] << 8 | d[p + 11]; h = d[p + 12] << 24 | d[p + 13] << 16 | d[p + 14] << 8 | d[p + 15]; ct = d[p + 17]; } else if (t == "IDAT") id.Write(d, p + 8, n); p += n + 12; }
        int ch = ct == 6 ? 4 : 3, st = w * ch; id.Position = 0; var raw = new byte[(st + 1) * h]; using (var z = new ZLibStream(id, CompressionMode.Decompress)) z.ReadExactly(raw); var o = new byte[w * h * 4]; var cur = new byte[st]; var pr = new byte[st]; for (int y = 0; y < h; y++) { int s = y * (st + 1), f = raw[s]; for (int i = 0; i < st; i++) { int a = i >= ch ? cur[i - ch] : 0, b = pr[i], c = i >= ch ? pr[i - ch] : 0, v = raw[s + 1 + i]; if (f == 1) v += a; else if (f == 2) v += b; else if (f == 3) v += (a + b) >> 1; else if (f == 4) { int q = a + b - c, pa = Math.Abs(q - a), pb = Math.Abs(q - b), pc = Math.Abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; } cur[i] = (byte)v; } for (int x = 0; x < w; x++) { int k = (y * w + x) * 4; o[k] = cur[x * ch]; o[k + 1] = cur[x * ch + 1]; o[k + 2] = cur[x * ch + 2]; o[k + 3] = ch == 4 ? cur[x * ch + 3] : (byte)255; } (cur, pr) = (pr, cur); } return o;
    }
}
/// <summary>Paints every pixel of the pictures that belong to a set of models.</summary>
sealed class Painter
{
    public List<Shp> L; public int W; public Tri[] tr; public int[] map; public V3[] col, nr; public float[] hg; public byte[] gl, em, ti, ao, own; public float medTs; bool[] hairy; static readonly ParallelOptions po = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 3) };
    public Painter(List<Shp> l, int w) { L = l; W = w; }
    public void Setup()
    {
        int n = L.Sum(s => s.tris); tr = new Tri[n]; map = new int[W * W]; Array.Fill(map, -1); int k = 0; var key = new Dictionary<(int, int, int, int), int>(); var par = new int[n]; for (int i = 0; i < n; i++) par[i] = i; int Find(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; }
        for (int si = 0; si < L.Count; si++)
        {
            var s = L[si]; float aoR = Math.Clamp(s.size * .11f, .012f, .22f); for (int t = 0; t < s.tris; t++, k++)
            {
                int o = t * 3; V2 a = P2(s.uv[o]), b = P2(s.uv[o + 1]), c = P2(s.uv[o + 2]); float det = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y); ref var T = ref tr[k]; T.shape = si; T.x0 = a.X; T.y0 = a.Y; T.sg = s.sg[o]; float ax = (c.Y - a.Y) / det, bx = -(b.Y - a.Y) / det, ay = -(c.X - a.X) / det, by = (b.X - a.X) / det; if (MathF.Abs(det) < 1e-5f) ax = ay = bx = by = 0;
                T.P0 = s.P[o]; T.Px = (s.P[o + 1] - s.P[o]) * ax + (s.P[o + 2] - s.P[o]) * bx; T.Py = (s.P[o + 1] - s.P[o]) * ay + (s.P[o + 2] - s.P[o]) * by; T.N0 = s.N[o]; T.Nx = (s.N[o + 1] - s.N[o]) * ax + (s.N[o + 2] - s.N[o]) * bx; T.Ny = (s.N[o + 1] - s.N[o]) * ay + (s.N[o + 2] - s.N[o]) * by; T.T0 = s.T[o]; T.Tx = (s.T[o + 1] - s.T[o]) * ax + (s.T[o + 2] - s.T[o]) * bx; T.Ty = (s.T[o + 1] - s.T[o]) * ay + (s.T[o + 2] - s.T[o]) * by; T.ts = MathF.Sqrt(V3.Cross(T.Px, T.Py).Length());
                var m = (s.P[o] + s.P[o + 1] + s.P[o + 2]) / 3; float r = MathF.Max((s.P[o] - m).Length(), MathF.Max((s.P[o + 1] - m).Length(), (s.P[o + 2] - m).Length())) + aoR + .01f; T.near = Enumerable.Range(0, s.p.Length).Where(i => { var q = s.p[i]; return (q.bc - m).Length() < q.br + q.k + r + (q.op < 0 ? .03f : 0); }).ToArray(); if (T.near.Length == 0) T.near = new[] { 0 };
                for (int e = 0; e < 3; e++) { var q = (si, (int)MathF.Round(s.uv[o + e].X * 32768), (int)MathF.Round(s.uv[o + e].Y * 32768), 0); if (key.TryGetValue(q, out int g)) par[Find(k)] = Find(g); else key[q] = k; }
            }
        }
        for (int i = 0; i < n; i++) tr[i].chart = Find(i);
        for (int pass = 0; pass < 2; pass++) { k = 0; foreach (var s in L) for (int t = 0; t < s.tris; t++, k++) Fill(s, t, k, pass == 1 ? 2.2f : 0); }
        var ts = new List<float>(); for (int i = 0; i < map.Length; i += 97) if (map[i] >= 0) ts.Add(tr[map[i]].ts); ts.Sort(); medTs = ts.Count > 0 ? ts[ts.Count / 2] : .001f;
    }
    V2 P2(V2 uv) => new V2(uv.X * W - .5f, (1 - uv.Y) * W - .5f);
    void Fill(Shp s, int t, int k, float grow)
    {
        V2 a = P2(s.uv[t * 3]), b = P2(s.uv[t * 3 + 1]), c = P2(s.uv[t * 3 + 2]); float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y); if (MathF.Abs(area) < 1e-5f) return; if (area < 0) (b, c) = (c, b); int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)) - grow)), x1 = Math.Min(W - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X)) + grow)), y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) - grow)), y1 = Math.Min(W - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + grow));
        float E(V2 p, V2 q, float x, float y, float l) => ((q.X - p.X) * (y - p.Y) - (q.Y - p.Y) * (x - p.X)) * l; float la = 1 / MathF.Max((b - a).Length(), 1e-6f), lb = 1 / MathF.Max((c - b).Length(), 1e-6f), lc = 1 / MathF.Max((a - c).Length(), 1e-6f), g = -grow - 1e-3f; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int i = y * W + x; if (map[i] >= 0) continue; if (E(a, b, x, y, la) >= g && E(b, c, x, y, lb) >= g && E(c, a, x, y, lc) >= g) map[i] = k; }
    }
    static byte B(float v) => (byte)(Nz.Sat(v) * 255 + .5f);
    public void Base()
    {
        int n = W * W; col = new V3[n]; nr = new V3[n]; hg = new float[n]; gl = new byte[n]; em = new byte[n]; ti = new byte[n]; ao = new byte[n]; own = new byte[n]; Parallel.For(0, W, po, y => { for (int x = 0; x < W; x++) if (map[y * W + x] >= 0) One(x, y); });
    }
    void One(int x, int y)
    {
        int i = y * W + x; ref var T = ref tr[map[i]]; var s = L[T.shape]; float dx = x - T.x0, dy = y - T.y0; var P = T.P0 + T.Px * dx + T.Py * dy; var N = V3.Normalize(T.N0 + T.Nx * dx + T.Ny * dy); if (float.IsNaN(N.X)) N = V3.UnitZ; var ids = T.near; float lim = MathF.Min(.06f, s.size * .03f);
        for (int k = 0; k < 2; k++) P -= N * Math.Clamp(s.F(P, ids), -lim, lim); float ts = MathF.Max(T.ts, 1e-5f), f0 = s.F(P, ids), e = MathF.Max(ts * .7f, .0003f); var n0 = new V3(1, -1, -1) * s.F(P + new V3(e, -e, -e), ids) + new V3(-1, -1, 1) * s.F(P + new V3(-e, -e, e), ids) + new V3(-1, 1, -1) * s.F(P + new V3(-e, e, -e), ids) + new V3(1, 1, 1) * s.F(P + new V3(e, e, e), ids); n0 = V3.Normalize(n0); if (float.IsNaN(n0.X) || V3.Dot(n0, N) < .15f) n0 = N; else n0 = V3.Normalize(n0 + N * .15f);
        s.Own(P, ids, .03f, out int j, out float d1, out int j2, out float d2); var p = s.p[j]; if (p.mt == "banana" || p.op < 0 && p.th < .0035f) n0 = N; var t = new Tx { p = P, n = n0, n0 = n0, ts = ts, part = p, sd = p.seed, hl = p.hl, hr = p.hr, th = p.th, round = p.round, size = s.size, col = p.col, em = p.em, gl = p.gl, tint = p.tint }; p.Loc(P, n0, out t.q, out t.nq, out t.s, out t.rim);
        float R = Math.Clamp(s.size * .10f, .010f, .20f), oc = 0, w = 0, a = 1; for (int k = 1; k <= 4; k++) { float h = R * k * k / 16f + ts; oc += a * Nz.Sat(((h - (s.F(P + n0 * h, ids) - f0)) / h - .15f) * 1.18f); w += a; a *= .75f; } t.ao = 1 - oc / w; float r = Math.Clamp(p.hr * .13f, ts * 1.8f, .035f); r = MathF.Min(r, MathF.Max(p.th * .40f, ts)); t.edge = Nz.Sat(1 + (s.F(P - n0 * r, ids) - f0) / r); t.edge = Nz.Sat((t.edge - .12f) * 1.2f); t.cav = Nz.Sat((1 - (s.F(P + n0 * r, ids) - f0) / r - .08f) * 1.15f); if (j2 != j) { float g = d2 - d1; float gw = MathF.Max(ts * 1.6f, .0012f); bool soft = MathF.Max(p.k, s.p[j2].k) > .012f || p.fur > .7f && s.p[j2].fur > .7f; t.gap = soft ? 0 : Nz.S(gw * 1.5f, gw * .3f, g); }
        Mat.Do(ref t); col[i] = V3.Clamp(t.col, V3.Zero, new V3(1.2f)); hg[i] = t.h; gl[i] = B(t.gl); em[i] = B(t.em); ti[i] = B(t.tint); ao[i] = B(t.ao); own[i] = (byte)j; nr[i] = t.n0;
    }
    // ---------- hair, straw, leaves and moss: thousands of single strokes
    struct Kind { public float len, wid, cover, dark, light, var, curl, rise, spread; public int shape; }
    V3 Flow(Shp s, Part p, V3 P, V3 N, int kind, Random R)
    {
        V3 d; if (kind == 2 || kind == 3) d = new V3((float)R.NextDouble() - .5f, (float)R.NextDouble() - .5f, (float)R.NextDouble() - (kind == 3 ? .8f : .5f)); else if (p.flows) { d = p.flow; if (p.mx) d.X = -d.X; } else if (p.t == 1 || p.t == 3 && p.round) { d = p.Axis; if (p.t == 3) d = -V3.UnitZ; d += new V3(0, 0, -.25f); } else d = new V3(0, .25f, -1); float am = kind == 4 ? .25f : .55f; d += Nz.F3(P * 9, 2, p.seed + 300) * am + new V3((float)R.NextDouble() - .5f, (float)R.NextDouble() - .5f, (float)R.NextDouble() - .5f) * (kind == 4 ? .25f : .34f); d -= N * V3.Dot(d, N); float l = d.Length(); return l < 1e-4f ? V3.Normalize(V3.Cross(N, V3.UnitX)) : d / l;
    }
    public void Strokes()
    {
        var by = new Dictionary<int, List<int>>(); hairy = new bool[W * W]; for (int i = 0; i < map.Length; i++) { if (map[i] < 0) continue; ref var T = ref tr[map[i]]; var s = L[T.shape]; var m = s.p[own[i]].mt; if (m != "fur" && m != "foliage" && m != "straw" && !s.moss) continue; if (m != "fur" && m != "foliage" && m != "straw") { if (m != "stone" && m != "basalt" && m != "paintstone") continue; var P = T.P0 + T.Px * (i % W - T.x0) + T.Py * (i / W - T.y0); if (P.Z < s.mossMin || nr[i].Z * 1.1f + Nz.F(P * 3.4f, 4, s.mossSeed) * .75f + .75f - s.mossAmt < .12f) continue; } if (!by.TryGetValue(T.chart, out var l)) by[T.chart] = l = new List<int>(); l.Add(i); hairy[i] = true; }
        var src = (V3[])col.Clone(); Parallel.ForEach(by, po, kv =>
        {
            var l = kv.Value; var R = new Random(kv.Key * 31 + 7); var T0 = tr[map[l[0]]]; float ts = T0.ts; var S0 = L[T0.shape]; var kinds = new List<(string, Kind)>();
            float hs = Math.Clamp(S0.size, .4f, 1.6f); kinds.Add(("fur", new Kind { len = .046f * hs, wid = MathF.Max(.0085f * hs, ts * 6), cover = 2.4f, dark = .34f, light = .95f, var = .34f, curl = .5f, rise = .25f })); kinds.Add(("fur", new Kind { len = .034f * hs, wid = MathF.Max(.0036f * hs, ts * 3.0f), cover = 3.8f, dark = .40f, light = 1.30f, var = .46f, curl = .6f, rise = .35f })); kinds.Add(("fur", new Kind { len = .040f * hs, wid = MathF.Max(.0019f * hs, ts * 1.9f), cover = 1.7f, dark = .62f, light = 1.95f, var = .55f, curl = .7f, rise = .4f }));
            kinds.Add(("straw", new Kind { len = .16f, wid = MathF.Max(.0075f, ts * 3), cover = 3.5f, dark = .55f, light = 1.15f, var = .55f, curl = .1f, rise = .8f })); kinds.Add(("straw", new Kind { len = .10f, wid = MathF.Max(.0040f, ts * 2), cover = 1.3f, dark = .8f, light = 1.5f, var = .6f, curl = .25f, rise = 1 }));
            kinds.Add(("foliage", new Kind { len = MathF.Max(.24f, ts * 24), wid = MathF.Max(.10f, ts * 10), cover = 3.2f, dark = .45f, light = 1.05f, var = .5f, curl = .2f, rise = .5f, shape = 1 })); kinds.Add(("foliage", new Kind { len = MathF.Max(.17f, ts * 17), wid = MathF.Max(.075f, ts * 7.5f), cover = 1.8f, dark = .75f, light = 1.55f, var = .5f, curl = .2f, rise = 1, shape = 1 }));
            kinds.Add(("moss", new Kind { len = MathF.Max(.030f, ts * 7), wid = MathF.Max(.009f, ts * 2.6f), cover = 3.0f, dark = .40f, light = 1.0f, var = .5f, curl = .5f, rise = .5f })); kinds.Add(("moss", new Kind { len = MathF.Max(.022f, ts * 5), wid = MathF.Max(.006f, ts * 2.0f), cover = 1.6f, dark = .8f, light = 1.6f, var = .5f, curl = .5f, rise = 1 }));
            foreach (var (nm, K) in kinds)
            {
                List<int> sel = l.Where(i => { var m = S0.p[own[i]].mt; return m == nm || nm == "moss" && m != "fur" && m != "foliage" && m != "straw"; }).ToList(); if (sel.Count == 0) continue; int cnt = (int)(sel.Count * K.cover / MathF.Max(4, K.len / ts * K.wid / ts * .55f)) + 1; for (int c = 0; c < cnt; c++)
                {
                    int i = sel[R.Next(sel.Count)]; ref var T = ref tr[map[i]]; var p = S0.p[own[i]]; int x = i % W, y = i / W; var N = nr[i]; var P = T.P0 + T.Px * (x - T.x0) + T.Py * (y - T.y0); V3 bc = nm == "moss" ? S0.mossCol * (.75f + .8f * (float)R.NextDouble()) : src[i]; if (nm == "moss" && nr[i].Z * 1.1f + Nz.F(P * 3.4f, 4, S0.mossSeed) * .75f + .75f - S0.mossAmt < .12f + .5f * (float)R.NextDouble()) continue; var d = Flow(S0, p, P, N, nm == "moss" ? 2 : nm == "foliage" ? 3 : nm == "straw" ? 4 : 1, R); float br = 1 + ((float)R.NextDouble() - .5f) * K.var * 2, hu = (float)R.NextDouble() - .5f; bc *= br; bc *= new V3(1 + .12f * hu, 1, 1 - .16f * hu); float furL = nm == "fur" ? Math.Clamp(p.fur, .35f, 1) : 1, cl = .65f + .35f * MathF.Max(0, Nz.F(P * 26, 2, 9) + .6f); Draw(x, y, ref T, d, N, K.len * furL * (.65f + .7f * (float)R.NextDouble()), K.wid * (.7f + .6f * (float)R.NextDouble()), bc * K.dark * cl, bc * K.light * cl, K.curl * ((float)R.NextDouble() - .5f), K.shape, K.rise, (float)R.NextDouble(), nm == "fur" ? .15f : .28f);
                }
            }
        });
    }
    void Draw(int x, int y, ref Tri T, V3 d, V3 N, float len, float wid, V3 c0, V3 c1, float curl, int shape, float rise, float back, float relief)
    {
        float a = V3.Dot(T.Px, T.Px), b = V3.Dot(T.Px, T.Py), c = V3.Dot(T.Py, T.Py), det = a * c - b * b; if (det < 1e-16f) return; float u = V3.Dot(T.Px, d), v = V3.Dot(T.Py, d), gx = (c * u - b * v) / det, gy = (a * v - b * u) / det, sp = MathF.Sqrt(gx * gx + gy * gy); if (sp < 1e-6f) return; float ux = gx / sp, uy = gy / sp, Lp = len * sp, hw = wid / T.ts * .5f; if (Lp > 400) return; int ch = T.chart; bool mj = MathF.Abs(ux) >= MathF.Abs(uy); float x0 = x - ux * Lp * back, y0 = y - uy * Lp * back; float mL = mj ? ux : uy; int sgn = mL >= 0 ? 1 : -1, steps = (int)(Lp * MathF.Abs(mL)) + 1; float spread = hw / MathF.Max(MathF.Abs(mL), .3f) + 1.5f; float hb = .0008f * rise; 
        for (int s = -1; s <= steps; s++)
        {
            float al = s / MathF.Max(MathF.Abs(mL), 1e-3f), k = Nz.Sat(al / Lp), bend = curl * Lp * k * k; float cx = x0 + ux * al - uy * bend, cy = y0 + uy * al + ux * bend; float w; if (shape == 1) w = hw * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Min(1, k * .92f + .05f))), .8f); else w = hw * MathF.Pow(1 - k, .75f) * Nz.Sat(k * 7 + .35f); int m0 = mj ? (int)MathF.Round(cx) : (int)MathF.Round(cy); float c2 = mj ? cy + (m0 - cx) * (uy / ux) : cx + (m0 - cy) * (ux / uy); int lo = (int)MathF.Floor(c2 - spread), hi = (int)MathF.Ceiling(c2 + spread);
            for (int o = lo; o <= hi; o++)
            {
                int px = mj ? m0 : o, py = mj ? o : m0; if ((uint)px >= (uint)W || (uint)py >= (uint)W) continue; int i = py * W + px; int q = map[i]; if (q < 0 || tr[q].chart != ch || k < .62f && !hairy[i]) continue; float of = (o - c2) * MathF.Abs(mL), cov = Nz.Sat(w + .5f - MathF.Abs(of)); if (cov <= .02f) continue; float vv = Nz.Sat(MathF.Abs(of) / MathF.Max(w, .5f)), sh = 1 - .42f * vv * vv; var cc = Nz.Mix(c0, c1, k) * sh; if (shape == 1) { cc = Nz.Mix(c0, c1, Nz.Sat(.25f + .75f * (1 - vv))); if (MathF.Abs(of) < .9f) cc *= 1.35f; else if (vv > .82f) cc *= .62f; } col[i] = Nz.Mix(col[i], cc, cov); float hh = hb * (.5f + k) + MathF.Sqrt(1 - vv * vv) * wid * relief; hg[i] = Nz.Mix(hg[i], hh, cov);
            }
        }
    }
    // ---------- put it together
    public void Save(string path, int res, float bump = 1)
    {
        int n = W * W; var tn = new V3[n]; Parallel.For(0, W, po, y => { for (int x = 0; x < W; x++) { int i = y * W + x, m = map[i]; if (m < 0) continue; ref var T = ref tr[m]; int tc = T.chart; float H(int X, int Y, float d) { if ((uint)X >= (uint)W || (uint)Y >= (uint)W) return d; int k = Y * W + X, q = map[k]; return q < 0 || tr[q].chart != tc ? d : hg[k]; } float h = hg[i], hx = (H(x + 1, y, h) - H(x - 1, y, h)) * .5f * bump, hy = (H(x, y + 1, h) - H(x, y - 1, h)) * .5f * bump; float dx = x - T.x0, dy = y - T.y0; var N = V3.Normalize(T.N0 + T.Nx * dx + T.Ny * dy); var t0 = T.T0 + T.Tx * dx + T.Ty * dy; var g = nr[i]; var r1 = V3.Cross(T.Py, g); var r2 = V3.Cross(g, T.Px); float det = V3.Dot(T.Px, r1); var gr = (hx * r1 + hy * r2) * (det < 0 ? -1 : 1); float ad = MathF.Abs(det); float gl_ = gr.Length(); if (gl_ > ad * 1.6f) gr *= ad * 1.6f / gl_; g = V3.Normalize(g * ad - gr); if (float.IsNaN(g.X)) g = N; t0 = V3.Normalize(t0 - N * V3.Dot(t0, N)); var b = V3.Cross(N, t0) * T.sg; var o = new V3(V3.Dot(g, t0), V3.Dot(g, b), MathF.Max(.12f, V3.Dot(g, N))); o = V3.Normalize(o); tn[i] = float.IsNaN(o.X) ? V3.UnitZ : o; } });
        int q = W / res; var A = new byte[res * res * 4]; var B_ = new byte[res * res * 4]; var ok = new bool[res * res]; Parallel.For(0, res, po, y => { for (int x = 0; x < res; x++) { V3 c = default, nn = default; float g = 0, e = 0, t = 0; int k = 0; for (int b = 0; b < q; b++) for (int a = 0; a < q; a++) { int i = (y * q + b) * W + x * q + a; if (map[i] < 0) continue; float o = ao[i] / 255f; o = .30f + .74f * MathF.Pow(o, .85f); c += V3.Clamp(col[i], V3.Zero, V3.One * 1.1f) * Nz.Mix(o, 1, em[i] / 255f); nn += tn[i]; g += gl[i]; e += em[i]; t += ti[i]; k++; } if (k == 0) continue; int j = y * res + x; ok[j] = true; c /= k; nn = V3.Normalize(nn); A[j * 4] = Sr(c.X); A[j * 4 + 1] = Sr(c.Y); A[j * 4 + 2] = Sr(c.Z); A[j * 4 + 3] = (byte)(t / k); B_[j * 4] = B(nn.X * .5f + .5f); B_[j * 4 + 1] = B(nn.Y * .5f + .5f); B_[j * 4 + 2] = (byte)(e / k); B_[j * 4 + 3] = (byte)(g / k); } });
        Grow(A, B_, ok, res, 24); Png.Write(path + "_a.png", A, res, res, 4); Png.Write(path + "_n.png", B_, res, res, 4); fa = A; fb = B_; fr = res;
    }
    public byte[] fa, fb; public int fr;
    static byte Sr(float v) { v = Nz.Sat(v); return (byte)((v <= .0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1 / 2.4f) - .055f) * 255 + .5f); }
    static void Grow(byte[] A, byte[] Bb, bool[] ok, int R, int n)
    {
        var fr = new List<int>(); for (int i = 0; i < ok.Length; i++) if (ok[i]) { int x = i % R, y = i / R; if (x > 0 && !ok[i - 1] || x < R - 1 && !ok[i + 1] || y > 0 && !ok[i - R] || y < R - 1 && !ok[i + R]) fr.Add(i); } for (int s = 0; s < n && fr.Count > 0; s++) { var nx = new List<int>(); foreach (int i in fr) { int x = i % R; void Go(int j, bool c) { if (!c || ok[j]) return; ok[j] = true; for (int k = 0; k < 4; k++) { A[j * 4 + k] = A[i * 4 + k]; Bb[j * 4 + k] = Bb[i * 4 + k]; } nx.Add(j); } Go(i - 1, x > 0); Go(i + 1, x < R - 1); Go(i - R, i >= R); Go(i + R, i + R < ok.Length); } fr = nx; }
        long r = 0, g = 0, b = 0; int c = 0; for (int i = 0; i < ok.Length; i += 7) if (ok[i]) { r += A[i * 4]; g += A[i * 4 + 1]; b += A[i * 4 + 2]; c++; } if (c == 0) return; for (int i = 0; i < ok.Length; i++) if (!ok[i]) { A[i * 4] = (byte)(r / c); A[i * 4 + 1] = (byte)(g / c); A[i * 4 + 2] = (byte)(b / c); Bb[i * 4] = Bb[i * 4 + 1] = 128; Bb[i * 4 + 3] = 40; }
    }
}
/// <summary>Quick picture of finished models, lit the same way as in the game.</summary>
static class View
{
    public static void Sheet(List<Shp> L, byte[] A, byte[] Bb, int R, string png, string[] pick, float yaw, float pitch, int cell = 520, int cols = 4, float zoom = 1, V3 focus = default)
    {
        var S = pick.Length == 0 ? L : pick.Select(n => L.First(s => s.name == n)).ToList(); int rows = (S.Count + cols - 1) / cols, w = cell * Math.Min(cols, S.Count), h = cell * rows; var o = new byte[w * h * 3]; var z = new float[w * h]; Array.Fill(z, 1e9f); for (int i = 0; i < w * h; i++) { o[i * 3] = 46; o[i * 3 + 1] = 48; o[i * 3 + 2] = 56; }
        Parallel.For(0, S.Count, k => Draw(S[k], A, Bb, R, o, z, w, k % cols * cell, k / cols * cell, cell, yaw, pitch, zoom, focus)); Png.Write(png, o, w, h, 3);
    }
    static float L1(byte b) => Mat.Lin(b / 255f);
    static void Draw(Shp s, byte[] A, byte[] Bb, int R, byte[] o, float[] zb, int w, int ox, int oy, int cell, float yaw, float pitch, float zoom, V3 focus)
    {
        float cy = MathF.Cos(yaw), sy = MathF.Sin(yaw), cp = MathF.Cos(pitch), sp = MathF.Sin(pitch); var F = new V3(sy * cp, cy * cp, -sp); var X = new V3(cy, -sy, 0); var U = V3.Cross(X, F); var c = zoom > 1 ? focus : (s.lo + s.hi) / 2; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (var p in s.P) { var q = p - (s.lo + s.hi) / 2; float a = V3.Dot(q, X), b = V3.Dot(q, U); x0 = MathF.Min(x0, a); x1 = MathF.Max(x1, a); y0 = MathF.Min(y0, b); y1 = MathF.Max(y1, b); } float sc = cell * .92f / MathF.Max(x1 - x0, y1 - y0) * zoom; if (zoom <= 1) c += X * (x0 + x1) / 2 + U * (y0 + y1) / 2;
        V3 D0 = V3.Normalize(-F * .55f + U * .75f - X * .55f), D1 = V3.Normalize(-F * .1f + U * .25f + X * .9f), am = new V3(.40f, .42f, .50f), ag = new V3(.20f, .17f, .16f), C0 = new V3(1.30f, 1.08f, .82f), C1 = new V3(.30f, .38f, .55f);
        for (int t = 0; t < s.tris; t++)
        {
            int i = t * 3; V3 a = Pj(s.P[i]), b = Pj(s.P[i + 1]), d = Pj(s.P[i + 2]); V3 Pj(V3 p) { p -= c; return new V3(cell * .5f + V3.Dot(p, X) * sc, cell * .5f - V3.Dot(p, U) * sc, V3.Dot(p, F)); } float ar = (b.X - a.X) * (d.Y - a.Y) - (d.X - a.X) * (b.Y - a.Y); if (MathF.Abs(ar) < 1e-6f) continue; int bx0 = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, d.X))), bx1 = Math.Min(cell - 1, (int)MathF.Max(a.X, MathF.Max(b.X, d.X)) + 1), by0 = Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, d.Y))), by1 = Math.Min(cell - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, d.Y)) + 1);
            for (int y = by0; y <= by1; y++) for (int x = bx0; x <= bx1; x++)
            {
                float u = ((x + .5f - a.X) * (d.Y - a.Y) - (d.X - a.X) * (y + .5f - a.Y)) / ar, v = ((b.X - a.X) * (y + .5f - a.Y) - (x + .5f - a.X) * (b.Y - a.Y)) / ar; if (u < 0 || v < 0 || u + v > 1) continue; float zz = a.Z + (b.Z - a.Z) * u + (d.Z - a.Z) * v; int k = (y + oy) * w + x + ox; if (zz >= zb[k]) continue; var gn = V3.Normalize(s.N[i] + (s.N[i + 1] - s.N[i]) * u + (s.N[i + 2] - s.N[i]) * v); if (V3.Dot(gn, F) > .25f) continue; zb[k] = zz; var tg = V3.Normalize(s.T[i] + (s.T[i + 1] - s.T[i]) * u + (s.T[i + 2] - s.T[i]) * v); var bt = V3.Cross(gn, tg) * s.sg[i]; var uv = s.uv[i] + (s.uv[i + 1] - s.uv[i]) * u + (s.uv[i + 2] - s.uv[i]) * v; float fx = uv.X * R - .5f, fy = (1 - uv.Y) * R - .5f; int ix = (int)MathF.Floor(fx), iy = (int)MathF.Floor(fy); fx -= ix; fy -= iy; V3 al = default; Vector4 nm = default; for (int j = 0; j < 4; j++) { int q = (Math.Clamp(iy + (j >> 1), 0, R - 1) * R + Math.Clamp(ix + (j & 1), 0, R - 1)) * 4; float wt = ((j & 1) == 0 ? 1 - fx : fx) * (j < 2 ? 1 - fy : fy); al += new V3(L1(A[q]), L1(A[q + 1]), L1(A[q + 2])) * wt; nm += new Vector4(Bb[q], Bb[q + 1], Bb[q + 2], Bb[q + 3]) * (wt / 255f); }
                float nx = nm.X * 2 - 1, ny = nm.Y * 2 - 1; var n = V3.Normalize(tg * nx + bt * ny + gn * MathF.Sqrt(Nz.Sat(1 - nx * nx - ny * ny) + .05f)); var vw = -F; float d0 = Nz.Sat(V3.Dot(n, D0) * .7f + .3f), d1 = Nz.Sat(V3.Dot(n, D1) * .7f + .3f); var li = V3.Lerp(ag, am, n.Z * .5f + .5f) + C0 * d0 * d0 + C1 * d1 * d1; float g = nm.W, spc = MathF.Pow(Nz.Sat(V3.Dot(n, V3.Normalize(vw + D0))), 6 + 60 * g) * g * 1.1f, nv = Nz.Sat(V3.Dot(n, vw)), rim = MathF.Pow(1 - nv, 3); var r = al * li + C0 * spc + rim * new V3(.35f, .4f, .5f) * (li * .6f + new V3(.25f)) * (.22f + Nz.Sat((al.X + al.Y + al.Z) * .9f) * .78f) + al * nm.Z * (.42f + 1.3f * MathF.Pow(nv, 1.5f)); k *= 3; for (int j = 0; j < 3; j++) { float q = Nz.Sat(r[j]); o[k + j] = (byte)((q <= .0031308f ? q * 12.92f : 1.055f * MathF.Pow(q, 1 / 2.4f) - .055f) * 255); }
            }
        }
    }
}
static class Program
{
    static int Main(string[] a)
    {
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; var sw = Stopwatch.StartNew(); string Opt(string n, string d) { int i = Array.IndexOf(a, n); return i < 0 ? d : a[i + 1]; } if (a[0] == "tiles") { Tiles.Run(a[1], a.Length > 2 ? a[2].Split(',') : null); return 0; }
        var L = Load.Read(a[0]); string outp = a[1]; int res = int.Parse(Opt("-res", "2048")), ss = int.Parse(Opt("-ss", "1")); string view = Opt("-view", ""); var pick = Opt("-pick", ""); float yaw = float.Parse(Opt("-yaw", "0.55")), pit = float.Parse(Opt("-pitch", "0.32")), zoom = float.Parse(Opt("-zoom", "1")); var fo = Opt("-focus", "0,0,0").Split(',').Select(float.Parse).ToArray(); int cell = int.Parse(Opt("-cell", "520")), cols = int.Parse(Opt("-cols", "4")); var names = pick == "" ? new string[0] : pick.Split(',');
        if (a.Contains("-info")) { double ta = 0, tu = 0; var o = new List<(double, string)>(); foreach (var q in L) { double ar = 0, ua = 0; for (int k = 0; k < q.tris; k++) { ar += V3.Cross(q.P[k * 3 + 1] - q.P[k * 3], q.P[k * 3 + 2] - q.P[k * 3]).Length() / 2; var e1 = q.uv[k * 3 + 1] - q.uv[k * 3]; var e2 = q.uv[k * 3 + 2] - q.uv[k * 3]; ua += Math.Abs(e1.X * e2.Y - e1.Y * e2.X) / 2; } ta += ar; tu += ua; o.Add((ua, $"{q.name} {ar:F1}m2 uv {ua * 100:F1}% {Math.Sqrt(ar / Math.Max(1e-12, ua)) / res * 1000:F1}mm {q.tris}t")); } o.Sort((x, y) => y.Item1.CompareTo(x.Item1)); Console.WriteLine($"area {ta:F0} m2, uv used {tu * 100:F0}%"); Console.WriteLine(string.Join("; ", o.ConvertAll(x => x.Item2))); return 0; }
        if (a.Contains("-old")) { var A = Png.Read(outp + "_a.png", out int w, out int h); var B = Png.Read(outp + "_n.png", out w, out h); View.Sheet(L, A, B, w, view, names, yaw, pit, cell, cols, zoom, new V3(fo[0], fo[1], fo[2])); return 0; }
        var P = new Painter(L, res * ss); P.Setup(); Console.WriteLine($"setup {sw.ElapsedMilliseconds} ms, texel {P.medTs * 1000:F2} mm, uv width {P.medTs * P.W:F2} m, tris {L.Sum(s => s.tris)}"); P.Base(); Console.WriteLine($"base {sw.ElapsedMilliseconds}"); P.Strokes(); Console.WriteLine($"strokes {sw.ElapsedMilliseconds}"); P.Save(outp, res); Console.WriteLine($"saved {sw.ElapsedMilliseconds}"); if (view != "") View.Sheet(L, P.fa, P.fb, res, view, names, yaw, pit, cell, cols, zoom, new V3(fo[0], fo[1], fo[2])); Console.WriteLine($"done {sw.ElapsedMilliseconds}"); return 0;
    }
}
