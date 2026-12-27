using System; using System.Numerics; using V3 = System.Numerics.Vector3;
/// <summary>Random patterns in space. Every pattern can repeat (wx, wy cells) so it also works for tiling pictures.</summary>
static class Nz
{
    public static uint H(int x, int y, int z, int s) { unchecked { uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2246822519u + (uint)s * 3266489917u; h = (h ^ (h >> 15)) * 2246822519u; h = (h ^ (h >> 13)) * 3266489917u; return h ^ (h >> 16); } }
    public static float U(uint h) => (h >> 8) * (1f / 16777216f);
    public static float R(int s, int k) => U(H(s, k, 77, 5));
    static float Fd(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    static int Fl(float x) { int i = (int)x; return x < i ? i - 1 : i; }
    static int W(int i, int w) { if (w <= 0) return i; i %= w; return i < 0 ? i + w : i; }
    static float Gr(uint h, float x, float y, float z) { h >>= 7; uint q = h & 15; float u = q < 8 ? x : y, v = q < 4 ? y : (q == 12 || q == 14) ? x : z; return ((q & 1) == 0 ? u : -u) + ((q & 2) == 0 ? v : -v); }
    /// <summary>smooth noise, about -1..1</summary>
    public static float G(float x, float y, float z, int s, int wx = 0, int wy = 0)
    {
        int i = Fl(x), j = Fl(y), k = Fl(z); float a = x - i, b = y - j, c = z - k, u = Fd(a), v = Fd(b), w = Fd(c); int i1 = W(i + 1, wx), j1 = W(j + 1, wy), k1 = k + 1; i = W(i, wx); j = W(j, wy);
        float n00 = Gr(H(i, j, k, s), a, b, c), n10 = Gr(H(i1, j, k, s), a - 1, b, c), n01 = Gr(H(i, j1, k, s), a, b - 1, c), n11 = Gr(H(i1, j1, k, s), a - 1, b - 1, c);
        float m00 = Gr(H(i, j, k1, s), a, b, c - 1), m10 = Gr(H(i1, j, k1, s), a - 1, b, c - 1), m01 = Gr(H(i, j1, k1, s), a, b - 1, c - 1), m11 = Gr(H(i1, j1, k1, s), a - 1, b - 1, c - 1);
        float p = n00 + (n10 - n00) * u, q = n01 + (n11 - n01) * u, r = m00 + (m10 - m00) * u, t = m01 + (m11 - m01) * u; p += (q - p) * v; r += (t - r) * v; return p + (r - p) * w;
    }
    public static float G(V3 p, int s) => G(p.X, p.Y, p.Z, s);
    /// <summary>layered noise, mostly -.6...6</summary>
    public static float F(V3 p, int oct, int s, int wx = 0, int wy = 0) { float r = 0, a = 1, t = 0; for (int o = 0; o < oct; o++) { r += a * G(p.X, p.Y, p.Z, s + o * 13, wx, wy); t += a; a *= .5f; p = p * 2 + new V3(0, 0, 5.31f); wx *= 2; wy *= 2; } return r / t * 1.5f; }
    public static V3 F3(V3 p, int oct, int s, int wx = 0, int wy = 0) => new V3(F(p, oct, s, wx, wy), F(p + new V3(0, 0, 31.7f), oct, s + 101, wx, wy), F(p + new V3(0, 0, 77.1f), oct, s + 202, wx, wy));
    public struct Cl { public float a, b, e; public V3 c; public uint id; }
    /// <summary>cells: a = distance to the nearest point, b = to the second one, c = vector to the nearest point, e = distance to the border (when asked)</summary>
    public static Cl C(V3 p, int s, bool border = false, float jit = 1, int wx = 0, int wy = 0)
    {
        int i = Fl(p.X), j = Fl(p.Y), k = Fl(p.Z); var r = new Cl { a = 99, b = 99, e = 99 }; Span<V3> q = stackalloc V3[27]; int n = 0, best = 0;
        for (int dz = -1; dz <= 1; dz++) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
        {
            uint h = H(W(i + dx, wx), W(j + dy, wy), k + dz, s); var c = new V3(i + dx + .5f + ((h & 1023) / 1023f - .5f) * jit, j + dy + .5f + ((h >> 10 & 1023) / 1023f - .5f) * jit, k + dz + .5f + ((h >> 20 & 1023) / 1023f - .5f) * jit) - p; float d = c.LengthSquared(); q[n] = c;
            if (d < r.a) { r.b = r.a; r.a = d; r.c = c; r.id = h; best = n; } else if (d < r.b) r.b = d; n++;
        }
        r.a = MathF.Sqrt(r.a); r.b = MathF.Sqrt(r.b); if (border) for (n = 0; n < 27; n++) { if (n == best) continue; var d = q[n] - r.c; float l = d.Length(); if (l < 1e-4f) continue; float e = V3.Dot((q[n] + r.c) * .5f, d) / l; if (e < r.e) r.e = e; } return r;
    }
    /// <summary>flat cells for tiling pictures</summary>
    public static Cl C2(float x, float y, int s, int wx, int wy, float jit = 1)
    {
        int i = Fl(x), j = Fl(y); var r = new Cl { a = 99, b = 99, e = 99 }; Span<V3> q = stackalloc V3[25]; int n = 0, best = 0;
        for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { uint h = H(W(i + dx, wx), W(j + dy, wy), 3, s); var c = new V3(i + dx + .5f + ((h & 1023) / 1023f - .5f) * jit - x, j + dy + .5f + ((h >> 10 & 1023) / 1023f - .5f) * jit - y, 0); float d = c.LengthSquared(); q[n] = c; if (d < r.a) { r.b = r.a; r.a = d; r.c = c; r.id = h; best = n; } else if (d < r.b) r.b = d; n++; }
        r.a = MathF.Sqrt(r.a); r.b = MathF.Sqrt(r.b); for (n = 0; n < 25; n++) { if (n == best) continue; var d = q[n] - r.c; float l = d.Length(); if (l < 1e-4f) continue; float e = V3.Dot((q[n] + r.c) * .5f, d) / l; if (e < r.e) r.e = e; } return r;
    }
    public static float S(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static float Sat(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
    public static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
    public static float Mix(float a, float b, float t) => a + (b - a) * t;
    public static float Fr(float x) => x - MathF.Floor(x);
    /// <summary>flat chiselled planes: every cell is a little tilted plane. h = height in cell sizes, e = distance to the plane's border, r = random per plane</summary>
    public static (float h, float e, float r) Chis(V3 p, int s)
    {
        p += F3(p * .9f, 2, s + 40) * .22f; var c = C(p, s, true); float r = U(H((int)(c.id & 0xffff), (int)(c.id >> 16), 3, s)); var t = new V3(U(H((int)c.id, 1, 0, s)) - .5f, U(H((int)c.id, 2, 0, s)) - .5f, U(H((int)c.id, 3, 0, s)) - .5f) * 2; return (V3.Dot(-c.c, t) + (r - .5f) * .35f, c.e, r);
    }
    /// <summary>thin jagged cracks, 0..1. w = width in cell sizes, gate = how rare (0 = half of the area)</summary>
    public static float Crack(V3 p, int s, float w, float gate, int wx = 0, int wy = 0)
    {
        float g = S(gate, gate + .14f, G(p.X, p.Y, p.Z + 9.3f, s + 6, wx, wy)); if (g <= 0) return 0; var q = p + F3(p * 2, 4, s + 50, wx * 2, wy * 2) * .30f; var c = C(q, s, true, 1, wx, wy); float v = w * (.30f + 1.3f * Sat(.5f + G(p.X * 5, p.Y * 5, p.Z * 5, s + 4, wx * 5, wy * 5))); return S(v, v * .2f, c.e) * g;
    }
}
