using System; using System.Collections.Generic; using System.IO; using System.Numerics; using V3 = System.Numerics.Vector3; using V2 = System.Numerics.Vector2;
/// <summary>One simple form of a sculpture, with its colour and what it is made of.</summary>
sealed class Part
{
    public int t, op, seed; public float[] a; public bool mx, flows; public float k, fur, em, gl, tint; public V3 col, flow, bc, c, ex, ey, ez; public float br; public string mt;
    V3 pa, pb, pc, ba, cb, ac, nn, X, Y, Z; float L2, hx, hy, hz; public float hl, hr, th; public bool round;
    static V3 v(float[] f, int i) => new V3(f[i], f[i + 1], f[i + 2]);
    void Fr(int i) { ex = new V3(a[i], a[i + 3], a[i + 6]); ey = new V3(a[i + 1], a[i + 4], a[i + 7]); ez = new V3(a[i + 2], a[i + 5], a[i + 8]); }
    static V3 Any(V3 x) { var u = MathF.Abs(x.Z) < .8f ? V3.UnitZ : V3.UnitX; return V3.Normalize(V3.Cross(u, x)); }
    void Sort(float x, float y, float z) { var e = new (float, V3)[] { (x, ex), (y, ey), (z, ez) }; Array.Sort(e, (p, q) => q.Item1.CompareTo(p.Item1)); X = e[0].Item2; Y = e[1].Item2; Z = e[2].Item2; hx = e[0].Item1; hy = e[1].Item1; hz = e[2].Item1; hl = hx; hr = hy; th = hz; }
    public void Init()
    {
        ex = V3.UnitX; ey = V3.UnitY; ez = V3.UnitZ; switch (t)
        {
            case 0: c = v(a, 0); Fr(6); Sort(a[3], a[4], a[5]); round = true; break;
            case 1: pa = v(a, 0); pb = v(a, 4); ba = pb - pa; L2 = MathF.Max(ba.LengthSquared(), 1e-9f); c = (pa + pb) / 2; X = V3.Normalize(ba); if (float.IsNaN(X.X)) X = V3.UnitX; Y = Any(X); Z = V3.Cross(X, Y); hr = th = (a[3] + a[7]) / 2; hl = MathF.Sqrt(L2) / 2 + hr; round = true; break;
            case 2: c = v(a, 0); Fr(8); Sort(a[3], a[4], a[5]); break;
            case 3: c = v(a, 0); Fr(7); if (a[4] > a[3] * .8f) { X = ez; Y = ex; Z = ey; hl = a[4]; hr = th = (a[3] + a[6]) / 2; round = true; } else { X = ex; Y = ey; Z = ez; hl = hr = a[3]; th = a[4]; } break;
            case 4: c = v(a, 0); Fr(9); X = ex; Y = ey; Z = ez; hl = a[3] * 3.1416f; float m = 0; for (int i = 19; i < a.Length; i++) m = MathF.Max(m, a[i]); hr = th = m; round = true; break;
            case 5: pa = v(a, 0); pb = v(a, 3); pc = v(a, 6); ba = pb - pa; cb = pc - pb; ac = pa - pc; nn = V3.Cross(ba, ac); c = (pa + pb + pc) / 3; X = V3.Normalize(pc - (pa + pb) / 2); Z = V3.Normalize(nn); Y = V3.Cross(Z, X); hl = (pc - (pa + pb) / 2).Length() / 2; hr = ba.Length() / 2; th = a[9]; break;
            case 6: c = new V3(a[0], a[1], a[2] / 2); X = V3.UnitZ; Y = V3.UnitX; Z = V3.UnitY; hl = a[2] / 2; hr = th = a[3]; break;
        }
    }
    public float D(V3 p)
    {
        if (mx) p.X = -p.X; switch (t)
        {
            case 0: { var d = p - c; float x = V3.Dot(d, ex), y = V3.Dot(d, ey), z = V3.Dot(d, ez), rx = a[3], ry = a[4], rz = a[5]; x /= rx; y /= ry; z /= rz; float k0 = MathF.Sqrt(x * x + y * y + z * z); x /= rx; y /= ry; z /= rz; float k1 = MathF.Sqrt(x * x + y * y + z * z); return k0 * (k0 - 1) / MathF.Max(k1, 1e-6f); }
            case 1: { var q = p - pa; float s = Math.Clamp(V3.Dot(q, ba) / L2, 0, 1); return (q - ba * s).Length() - (a[3] + s * (a[7] - a[3])); }
            case 2:
                {
                    var d = p - c; float x = V3.Dot(d, ex), y = V3.Dot(d, ey), z = V3.Dot(d, ez), rd = a[6], X_ = a[3] - rd, Y_ = a[4] - rd, Z_ = a[5] - rd; if (a[7] != 0) { float s = 1 - a[7] * Math.Clamp((z / a[5] + 1) / 2, 0, 1); X_ *= s; Y_ *= s; }
                    x = MathF.Abs(x) - X_; y = MathF.Abs(y) - Y_; z = MathF.Abs(z) - Z_; float o = MathF.Max(x, MathF.Max(y, z)), u = MathF.Max(x, 0), w = MathF.Max(y, 0), r = MathF.Max(z, 0); return MathF.Sqrt(u * u + w * w + r * r) + MathF.Min(o, 0) - rd;
                }
            case 3: { var d = p - c; float x = V3.Dot(d, ex), y = V3.Dot(d, ey), z = V3.Dot(d, ez), h = a[4], s = Math.Clamp((z / h + 1) / 2, 0, 1), R = a[3] + (a[6] - a[3]) * s, dx = MathF.Sqrt(x * x + y * y) - (R - a[5]), dz = MathF.Abs(z) - (h - a[5]), u = MathF.Max(dx, 0), w = MathF.Max(dz, 0); return MathF.Sqrt(u * u + w * w) + MathF.Min(MathF.Max(dx, dz), 0) - a[5]; }
            case 4: { var d = p - c; float x = V3.Dot(d, ex) / a[4], y = V3.Dot(d, ey) / a[5], z = V3.Dot(d, ez), R = a[3]; if (a[6] > 0) { float m = (a[7] + a[8]) * .5f * MathF.PI / 180, h = (a[8] - a[7]) * .5f * MathF.PI / 180, g = Rem(MathF.Atan2(y, x) - m + MathF.PI) - MathF.PI; g = Math.Clamp(g, -h, h); float rr = Tab(MathF.Abs(g) / h), X_ = x - R * MathF.Cos(g + m), Y_ = y - R * MathF.Sin(g + m); return MathF.Sqrt(X_ * X_ + Y_ * Y_ + z * z) - rr; } float q = MathF.Sqrt(x * x + y * y) - R; return MathF.Sqrt(q * q + z * z) - a[19]; }
            case 5:
                {
                    V3 A = p - pa, B = p - pb, C = p - pc; float s = MathF.Sign(V3.Dot(A, V3.Cross(ba, nn))) + MathF.Sign(V3.Dot(B, V3.Cross(cb, nn))) + MathF.Sign(V3.Dot(C, V3.Cross(ac, nn))); float d; if (s < 2) d = MathF.Min(MathF.Min(E(A, ba), E(B, cb)), E(C, ac)); else { float q = V3.Dot(A, nn); d = q * q / nn.LengthSquared(); } return MathF.Sqrt(d) - a[9];
                }
            default: { float x = p.X - a[0], y = p.Y - a[1], r = a[3]; float q = MathF.Max(MathF.Abs(x), MathF.Max(MathF.Abs(x * .5f + y * .8660254f), MathF.Abs(x * -.5f + y * .8660254f))); return MathF.Max(q - r, p.Z - a[2]); }
        }
    }
    static float E(V3 p, V3 v) { float s = Math.Clamp(V3.Dot(p, v) / v.LengthSquared(), 0, 1); return (p - v * s).LengthSquared(); }
    static float Rem(float x) { const float T = 2 * MathF.PI; x %= T; return x < 0 ? x + T : x; }
    float Tab(float u) { int n = a.Length - 19; if (n < 2) return a[19]; float f = u * (n - 1); int i = Math.Min((int)f, n - 2); return a[19 + i] + (a[20 + i] - a[19 + i]) * (f - i); }
    /// <summary>Position inside the form: x runs along it (the grain), y and z across. s = the two directions on its skin.</summary>
    public void Loc(V3 p, V3 n, out V3 q, out V3 nq, out V2 s, out float rim)
    {
        if (mx) { p.X = -p.X; n.X = -n.X; } var d = p - c;
        if (t == 4) { float x = V3.Dot(d, ex) / a[4], y = V3.Dot(d, ey) / a[5], z = V3.Dot(d, ez), g = MathF.Atan2(y, x), R = a[3]; float v = MathF.Sqrt(x * x + y * y) - R; q = new V3(g * R, v, z); var tn = ex * -MathF.Sin(g) + ey * MathF.Cos(g); var rn = ex * MathF.Cos(g) + ey * MathF.Sin(g); nq = new V3(V3.Dot(n, tn), V3.Dot(n, rn), V3.Dot(n, ez)); s = new V2(q.X, MathF.Atan2(z, v) * hr); rim = 0; return; }
        q = new V3(V3.Dot(d, X), V3.Dot(d, Y), V3.Dot(d, Z)); nq = new V3(V3.Dot(n, X), V3.Dot(n, Y), V3.Dot(n, Z));
        if (t == 2 || t == 5) { float ax = MathF.Abs(nq.X), ay = MathF.Abs(nq.Y), az = MathF.Abs(nq.Z); s = az >= ax && az >= ay ? new V2(q.X, q.Y) : ay >= ax ? new V2(q.X, q.Z) : new V2(q.Y, q.Z); rim = t == 2 ? MathF.Max(MathF.Abs(q.Y) / hr, MathF.Abs(q.X) / hl) : 0; }
        else if (t == 0) { s = new V2(q.X, MathF.Atan2(q.Z * hr / MathF.Max(th, 1e-4f), q.Y) * (hr + th) * .5f); rim = MathF.Sqrt(q.X * q.X / (hl * hl) + q.Y * q.Y / (hr * hr)); }
        else if (t == 3 && !round) { rim = MathF.Sqrt(q.X * q.X + q.Y * q.Y) / hr; s = MathF.Abs(nq.Z) > .6f ? new V2(q.X, q.Y) : new V2(MathF.Atan2(q.Y, q.X) * hr, q.Z); }
        else { s = new V2(q.X, MathF.Atan2(q.Z, q.Y) * hr); rim = MathF.Abs(q.X) / hl; }
    }
    public V3 Axis { get { var x = t == 4 ? ex : X; if (mx) x.X = -x.X; return x; } }
}
struct Tri { public V3 P0, Px, Py, N0, Nx, Ny, T0, Tx, Ty; public float x0, y0, sg, ts; public int shape, chart; public int[] near; }
sealed class Shp
{
    public string name; public Part[] p; public float size; public bool moss; public float mossAmt, mossMin; public int mossSeed; public V3 mossCol, lo, hi; public V3[] P, N, T; public float[] sg; public V2[] uv; public int tris;
    public float F(V3 q, int[] ids)
    {
        float d = 9; foreach (int i in ids) { var s = p[i]; float e = s.D(q), k = s.k; if (s.op > 0) { if (k > 0) { float h = Nz.Sat(.5f + .5f * (e - d) / k); d = e + (d - e) * h - k * h * (1 - h); } else d = MathF.Min(d, e); } else { e = -e; if (k > 0) { float h = Nz.Sat(.5f - .5f * (e - d) / k); d = e + (d - e) * h + k * h * (1 - h); } else d = MathF.Max(d, e); } } return d;
    }
    /// <summary>which form this spot belongs to, and how far the next one is</summary>
    public void Own(V3 q, int[] ids, float wob, out int j, out float d1, out int j2, out float d2)
    {
        Span<float> D = stackalloc float[ids.Length]; for (int n = 0; n < ids.Length; n++) { var s = p[ids[n]]; float e = s.D(q); if (s.op > 0) D[n] = e; else { for (int m = 0; m < n; m++) if (p[ids[m]].op > 0 && (-e > D[m] || D[m] < 0 && MathF.Abs(e) < -D[m])) D[m] = MathF.Abs(e) + .01f; D[n] = MathF.Abs(e); } }
        if (wob > 0) for (int n = 0; n < ids.Length; n++) { var s = p[ids[n]]; if (s.op > 0 && (s.k > .024f || s.fur > .5f)) D[n] += Nz.F(q / wob, 3, s.seed) * MathF.Min(s.k, .06f) * .45f + (s.fur > .5f ? Nz.G(q * 190, s.seed) * .004f : 0); }
        j = j2 = 0; d1 = d2 = 99; for (int n = 0; n < ids.Length; n++) { if (D[n] < d1) { d2 = d1; j2 = j; d1 = D[n]; j = ids[n]; } else if (D[n] < d2) { d2 = D[n]; j2 = ids[n]; } }
    }
}
static class Load
{
    static V3 v(BinaryReader r) => new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); static string s(BinaryReader r) => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    public static List<Shp> Read(string path)
    {
        using var r = new BinaryReader(new BufferedStream(File.OpenRead(path), 1 << 20)); if (r.ReadInt32() != 0x31504242) throw new Exception("bad file"); int n = r.ReadInt32(); var L = new List<Shp>(); int sid = 1;
        for (int i = 0; i < n; i++)
        {
            var q = new Shp { name = s(r), lo = v(r), hi = v(r) }; q.size = MathF.Max(q.hi.X - q.lo.X, MathF.Max(q.hi.Y - q.lo.Y, q.hi.Z - q.lo.Z)); q.moss = r.ReadInt32() != 0; if (q.moss) { q.mossAmt = r.ReadSingle(); q.mossSeed = r.ReadInt32(); q.mossCol = v(r); q.mossMin = r.ReadSingle(); } int np = r.ReadInt32(); q.p = new Part[np];
            for (int k = 0; k < np; k++) { var p = new Part { t = r.ReadInt32() }; int m = r.ReadInt32(); p.a = new float[m]; for (int z = 0; z < m; z++) p.a[z] = r.ReadSingle(); p.mx = r.ReadInt32() != 0; p.op = r.ReadInt32(); p.k = r.ReadSingle(); p.col = v(r); p.fur = r.ReadSingle(); p.em = r.ReadSingle(); p.gl = r.ReadSingle(); p.tint = r.ReadSingle(); p.mt = s(r); p.flows = r.ReadInt32() != 0; p.flow = v(r); p.bc = v(r); p.br = r.ReadSingle(); p.seed = sid++ * 7919 % 100003; p.Init(); q.p[k] = p; }
            int nt = q.tris = r.ReadInt32(); q.P = new V3[nt * 3]; q.N = new V3[nt * 3]; q.T = new V3[nt * 3]; q.sg = new float[nt * 3]; q.uv = new V2[nt * 3]; for (int k = 0; k < nt * 3; k++) { q.P[k] = v(r); q.N[k] = v(r); q.T[k] = v(r); q.sg[k] = r.ReadSingle(); q.uv[k] = new V2(r.ReadSingle(), r.ReadSingle()); } L.Add(q);
        }
        return L;
    }
}
