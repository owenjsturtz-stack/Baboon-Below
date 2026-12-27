using System;
using System.Text;

namespace BB
{
    /// <summary>Signatures that only the owner of the game can make and everybody can check (Ed25519 with SHA-512, after the public domain TweetNaCl).</summary>
    public static class Crypt
    {
        // ---------- SHA-512
        static readonly ulong[] K = { 0x428a2f98d728ae22UL, 0x7137449123ef65cdUL, 0xb5c0fbcfec4d3b2fUL, 0xe9b5dba58189dbbcUL, 0x3956c25bf348b538UL, 0x59f111f1b605d019UL, 0x923f82a4af194f9bUL, 0xab1c5ed5da6d8118UL, 0xd807aa98a3030242UL, 0x12835b0145706fbeUL, 0x243185be4ee4b28cUL, 0x550c7dc3d5ffb4e2UL, 0x72be5d74f27b896fUL, 0x80deb1fe3b1696b1UL, 0x9bdc06a725c71235UL, 0xc19bf174cf692694UL, 0xe49b69c19ef14ad2UL, 0xefbe4786384f25e3UL, 0x0fc19dc68b8cd5b5UL, 0x240ca1cc77ac9c65UL, 0x2de92c6f592b0275UL, 0x4a7484aa6ea6e483UL, 0x5cb0a9dcbd41fbd4UL, 0x76f988da831153b5UL, 0x983e5152ee66dfabUL, 0xa831c66d2db43210UL, 0xb00327c898fb213fUL, 0xbf597fc7beef0ee4UL, 0xc6e00bf33da88fc2UL, 0xd5a79147930aa725UL, 0x06ca6351e003826fUL, 0x142929670a0e6e70UL, 0x27b70a8546d22ffcUL, 0x2e1b21385c26c926UL, 0x4d2c6dfc5ac42aedUL, 0x53380d139d95b3dfUL, 0x650a73548baf63deUL, 0x766a0abb3c77b2a8UL, 0x81c2c92e47edaee6UL, 0x92722c851482353bUL, 0xa2bfe8a14cf10364UL, 0xa81a664bbc423001UL, 0xc24b8b70d0f89791UL, 0xc76c51a30654be30UL, 0xd192e819d6ef5218UL, 0xd69906245565a910UL, 0xf40e35855771202aUL, 0x106aa07032bbd1b8UL, 0x19a4c116b8d2d0c8UL, 0x1e376c085141ab53UL, 0x2748774cdf8eeb99UL, 0x34b0bcb5e19b48a8UL, 0x391c0cb3c5c95a63UL, 0x4ed8aa4ae3418acbUL, 0x5b9cca4f7763e373UL, 0x682e6ff3d6b2b8a3UL, 0x748f82ee5defb2fcUL, 0x78a5636f43172f60UL, 0x84c87814a1f0ab72UL, 0x8cc702081a6439ecUL, 0x90befffa23631e28UL, 0xa4506cebde82bde9UL, 0xbef9a3f7b2c67915UL, 0xc67178f2e372532bUL, 0xca273eceea26619cUL, 0xd186b8c721c0c207UL, 0xeada7dd6cde0eb1eUL, 0xf57d4f7fee6ed178UL, 0x06f067aa72176fbaUL, 0x0a637dc5a2c898a6UL, 0x113f9804bef90daeUL, 0x1b710b35131c471bUL, 0x28db77f523047d84UL, 0x32caab7b40c72493UL, 0x3c9ebe0a15c9bebcUL, 0x431d67c49c100d4cUL, 0x4cc5d4becb3e42b6UL, 0x597f299cfc657e2aUL, 0x5fcb6fab3ad6faecUL, 0x6c44198c4a475817UL };
        static readonly ulong[] IV = { 0x6a09e667f3bcc908UL, 0xbb67ae8584caa73bUL, 0x3c6ef372fe94f82bUL, 0xa54ff53a5f1d36f1UL, 0x510e527fade682d1UL, 0x9b05688c2b3e6c1fUL, 0x1f83d9abfb41bd6bUL, 0x5be0cd19137e2179UL };
        static ulong Ror(ulong v, int r) => v >> r | v << 64 - r;
        public static byte[] Hash(params byte[][] parts)
        {
            int n = 0; foreach (var p in parts) n += p.Length; var b = new byte[(n + 17 + 127) / 128 * 128]; int o = 0; foreach (var p in parts) { Buffer.BlockCopy(p, 0, b, o, p.Length); o += p.Length; } b[n] = 0x80; ulong bits = (ulong)n * 8; for (int i = 0; i < 8; i++) b[b.Length - 1 - i] = (byte)(bits >> 8 * i);
            var h = (ulong[])IV.Clone(); var w = new ulong[80]; for (int q = 0; q < b.Length; q += 128)
            {
                for (int i = 0; i < 16; i++) { ulong v = 0; for (int k = 0; k < 8; k++) v = v << 8 | b[q + i * 8 + k]; w[i] = v; } for (int i = 16; i < 80; i++) { ulong x = w[i - 2], y = w[i - 15]; w[i] = unchecked((Ror(x, 19) ^ Ror(x, 61) ^ x >> 6) + w[i - 7] + (Ror(y, 1) ^ Ror(y, 8) ^ y >> 7) + w[i - 16]); }
                ulong a = h[0], c1 = h[1], c = h[2], d = h[3], e = h[4], f = h[5], g = h[6], z = h[7]; for (int i = 0; i < 80; i++) unchecked { ulong t1 = z + (Ror(e, 14) ^ Ror(e, 18) ^ Ror(e, 41)) + (e & f ^ ~e & g) + K[i] + w[i], t2 = (Ror(a, 28) ^ Ror(a, 34) ^ Ror(a, 39)) + (a & c1 ^ a & c ^ c1 & c); z = g; g = f; f = e; e = d + t1; d = c; c = c1; c1 = a; a = t1 + t2; }
                unchecked { h[0] += a; h[1] += c1; h[2] += c; h[3] += d; h[4] += e; h[5] += f; h[6] += g; h[7] += z; }
            }
            var r = new byte[64]; for (int i = 0; i < 64; i++) r[i] = (byte)(h[i / 8] >> 56 - i % 8 * 8); return r;
        }
        public static byte[] Hash(string s) => Hash(Encoding.UTF8.GetBytes(s));

        // ---------- numbers modulo 2^255 - 19, kept as 16 pieces of 16 bits
        static readonly long[] D = { 0x78a3, 0x1359, 0x4dca, 0x75eb, 0xd8ab, 0x4141, 0x0a4d, 0x0070, 0xe898, 0x7779, 0x4079, 0x8cc7, 0xfe73, 0x2b6f, 0x6cee, 0x5203 }, D2 = { 0xf159, 0x26b2, 0x9b94, 0xebd6, 0xb156, 0x8283, 0x149a, 0x00e0, 0xd130, 0xeef3, 0x80f2, 0x198e, 0xfce7, 0x56df, 0xd9dc, 0x2406 }, X = { 0xd51a, 0x8f25, 0x2d60, 0xc956, 0xa7b2, 0x9525, 0xc760, 0x692c, 0xdc5c, 0xfdd6, 0xe231, 0xc0a4, 0x53fe, 0xcd6e, 0x36d3, 0x2169 }, Y = { 0x6658, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666 }, I = { 0xa0b0, 0x4a0e, 0x1b27, 0xc4ee, 0xe478, 0xad2f, 0x1806, 0x2f43, 0xd7a7, 0x3dfb, 0x0099, 0x2b4d, 0xdf0b, 0x4fc1, 0x2480, 0x2b83 }, One = { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, Zero = new long[16];
        static readonly long[] L = { 237, 211, 245, 92, 26, 99, 18, 88, 214, 156, 247, 162, 222, 249, 222, 20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 16 };
        static long[] G() => new long[16]; static long[][] P4() => new[] { G(), G(), G(), G() }; static void Set(long[] r, long[] a) => Array.Copy(a, r, 16);
        static void Car(long[] o) { for (int i = 0; i < 16; i++) { o[i] += 1L << 16; long c = o[i] >> 16; if (i < 15) o[i + 1] += c - 1; else o[0] += 38 * (c - 1); o[i] -= c << 16; } }
        static void Sel(long[] p, long[] q, int b) { long c = ~((long)b - 1); for (int i = 0; i < 16; i++) { long t = c & (p[i] ^ q[i]); p[i] ^= t; q[i] ^= t; } }
        static void Out(byte[] o, int at, long[] n)
        {
            var m = G(); var t = (long[])n.Clone(); Car(t); Car(t); Car(t); for (int j = 0; j < 2; j++) { m[0] = t[0] - 0xffed; for (int i = 1; i < 15; i++) { m[i] = t[i] - 0xffff - (m[i - 1] >> 16 & 1); m[i - 1] &= 0xffff; } m[15] = t[15] - 0x7fff - (m[14] >> 16 & 1); int b = (int)(m[15] >> 16 & 1); m[14] &= 0xffff; Sel(t, m, 1 - b); } for (int i = 0; i < 16; i++) { o[at + 2 * i] = (byte)t[i]; o[at + 2 * i + 1] = (byte)(t[i] >> 8); }
        }
        static bool Same(byte[] a, int x, byte[] b, int y, int n) { int d = 0; for (int i = 0; i < n; i++) d |= a[x + i] ^ b[y + i]; return d == 0; }
        static bool Differ(long[] a, long[] b) { var c = new byte[32]; var d = new byte[32]; Out(c, 0, a); Out(d, 0, b); return !Same(c, 0, d, 0, 32); }
        static int Par(long[] a) { var d = new byte[32]; Out(d, 0, a); return d[0] & 1; }
        static void In(long[] o, byte[] n) { for (int i = 0; i < 16; i++) o[i] = n[2 * i] + ((long)n[2 * i + 1] << 8); o[15] &= 0x7fff; }
        static void Add(long[] o, long[] a, long[] b) { for (int i = 0; i < 16; i++) o[i] = a[i] + b[i]; }
        static void Sub(long[] o, long[] a, long[] b) { for (int i = 0; i < 16; i++) o[i] = a[i] - b[i]; }
        static void Mul(long[] o, long[] a, long[] b) { var t = new long[31]; for (int i = 0; i < 16; i++) { long v = a[i]; for (int j = 0; j < 16; j++) t[i + j] += v * b[j]; } for (int i = 0; i < 15; i++) t[i] += 38 * t[i + 16]; Array.Copy(t, o, 16); Car(o); Car(o); }
        static void Inv(long[] o, long[] i) { var c = (long[])i.Clone(); for (int a = 253; a >= 0; a--) { Mul(c, c, c); if (a != 2 && a != 4) Mul(c, c, i); } Set(o, c); }
        static void Pow(long[] o, long[] i) { var c = (long[])i.Clone(); for (int a = 250; a >= 0; a--) { Mul(c, c, c); if (a != 1) Mul(c, c, i); } Set(o, c); }

        // ---------- points on the curve
        static void Plus(long[][] p, long[][] q)
        {
            long[] a = G(), b = G(), c = G(), d = G(), t = G(), e = G(), f = G(), g = G(), h = G(); Sub(a, p[1], p[0]); Sub(t, q[1], q[0]); Mul(a, a, t); Add(b, p[0], p[1]); Add(t, q[0], q[1]); Mul(b, b, t); Mul(c, p[3], q[3]); Mul(c, c, D2); Mul(d, p[2], q[2]); Add(d, d, d); Sub(e, b, a); Sub(f, d, c); Add(g, d, c); Add(h, b, a); Mul(p[0], e, f); Mul(p[1], h, g); Mul(p[2], g, f); Mul(p[3], e, h);
        }
        static void Swap(long[][] p, long[][] q, int b) { for (int i = 0; i < 4; i++) Sel(p[i], q[i], b); }
        static void Pack(byte[] r, int at, long[][] p) { long[] x = G(), y = G(), z = G(); Inv(z, p[2]); Mul(x, p[0], z); Mul(y, p[1], z); Out(r, at, y); r[at + 31] ^= (byte)(Par(x) << 7); }
        static void Times(long[][] p, long[][] q, byte[] s, int at) { Set(p[0], Zero); Set(p[1], One); Set(p[2], One); Set(p[3], Zero); for (int i = 255; i >= 0; i--) { int b = s[at + i / 8] >> (i & 7) & 1; Swap(p, q, b); Plus(q, p); Plus(p, p); Swap(p, q, b); } }
        static void Base(long[][] p, byte[] s, int at) { var q = P4(); Set(q[0], X); Set(q[1], Y); Set(q[2], One); Mul(q[3], X, Y); Times(p, q, s, at); }
        static bool Point(long[][] r, byte[] p)
        {
            long[] t = G(), k = G(), num = G(), den = G(), d2 = G(), d4 = G(), d6 = G(); Set(r[2], One); In(r[1], p); Mul(num, r[1], r[1]); Mul(den, num, D); Sub(num, num, r[2]); Add(den, r[2], den); Mul(d2, den, den); Mul(d4, d2, d2); Mul(d6, d4, d2); Mul(t, d6, num); Mul(t, t, den); Pow(t, t); Mul(t, t, num); Mul(t, t, den); Mul(t, t, den); Mul(r[0], t, den);
            Mul(k, r[0], r[0]); Mul(k, k, den); if (Differ(k, num)) Mul(r[0], r[0], I); Mul(k, r[0], r[0]); Mul(k, k, den); if (Differ(k, num)) return false; if (Par(r[0]) == p[31] >> 7) Sub(r[0], Zero, r[0]); Mul(r[3], r[0], r[1]); return true;
        }
        static void ModL(byte[] r, int at, long[] x)
        {
            long c; int j; for (int i = 63; i >= 32; i--) { c = 0; for (j = i - 32; j < i - 12; j++) { x[j] += c - 16 * x[i] * L[j - (i - 32)]; c = x[j] + 128 >> 8; x[j] -= c << 8; } x[j] += c; x[i] = 0; } c = 0; for (j = 0; j < 32; j++) { x[j] += c - (x[31] >> 4) * L[j]; c = x[j] >> 8; x[j] &= 255; } for (j = 0; j < 32; j++) x[j] -= c * L[j]; for (int i = 0; i < 32; i++) { x[i + 1] += x[i] >> 8; r[at + i] = (byte)(x[i] & 255); }
        }
        static byte[] Reduce(byte[] h) { var x = new long[64]; for (int i = 0; i < 64; i++) x[i] = h[i]; var r = new byte[32]; ModL(r, 0, x); return r; }
        static byte[] Scalar(byte[] seed) { var d = Hash(seed); d[0] &= 248; d[31] &= 127; d[31] |= 64; return d; }
        static byte[] Part(byte[] a, int at, int n) { var r = new byte[n]; Buffer.BlockCopy(a, at, r, 0, n); return r; }

        // ---------- what the game uses
        /// <summary>The key everybody may know that belongs to a secret of 32 bytes.</summary>
        public static byte[] Public(byte[] seed) { var p = P4(); Base(p, Scalar(seed), 0); var r = new byte[32]; Pack(r, 0, p); return r; }
        public static byte[] Sign(byte[] seed, byte[] msg)
        {
            var d = Scalar(seed); var pk = Public(seed); var r = Reduce(Hash(Part(d, 32, 32), msg)); var p = P4(); Base(p, r, 0); var s = new byte[64]; Pack(s, 0, p); var h = Reduce(Hash(Part(s, 0, 32), pk, msg)); var x = new long[64]; for (int i = 0; i < 32; i++) x[i] = r[i]; for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++) x[i + j] += (long)h[i] * d[j]; ModL(s, 32, x); return s;
        }
        public static bool Check(byte[] pk, byte[] msg, byte[] sig)
        {
            if (pk == null || sig == null || pk.Length != 32 || sig.Length != 64) return false; for (int i = 31; ; i--) { if (sig[32 + i] < L[i]) break; if (sig[32 + i] > L[i] || i == 0) return false; }
            var q = P4(); if (!Point(q, pk)) return false; var h = Reduce(Hash(Part(sig, 0, 32), pk, msg)); var p = P4(); Times(p, q, h, 0); Base(q, sig, 32); Plus(p, q); var t = new byte[32]; Pack(t, 0, p); return Same(sig, 0, t, 0, 32);
        }
        /// <summary>Scrambles or unscrambles bytes with a secret. The name must be different for everything that is scrambled.</summary>
        public static byte[] Mix(byte[] key, string name, byte[] data) { var r = (byte[])data.Clone(); for (int o = 0; o < r.Length; o += 64) { var k = Hash(key, Encoding.UTF8.GetBytes(name + "|" + o)); for (int i = 0; i < 64 && o + i < r.Length; i++) r[o + i] ^= k[i]; } return r; }
        /// <summary>Scrambled text that shows whether the right secret was used to open it.</summary>
        public static string Lock(byte[] key, string name, string text) { var d = Encoding.UTF8.GetBytes(text); return Convert.ToBase64String(Mix(key, name, d)) + "." + Hex(Hash(key, Encoding.UTF8.GetBytes(name + "!"), d), 12); }
        public static string Unlock(byte[] key, string name, string text) { try { int i = text.IndexOf('.'); if (i < 0) return null; var d = Mix(key, name, Convert.FromBase64String(text.Substring(0, i))); return Hex(Hash(key, Encoding.UTF8.GetBytes(name + "!"), d), 12) == text.Substring(i + 1) ? Encoding.UTF8.GetString(d) : null; } catch (FormatException) { return null; } }
        public static string Hex(byte[] b, int n = 99) { var s = new StringBuilder(); for (int i = 0; i < b.Length && i < n; i++) s.Append(b[i].ToString("x2")); return s.ToString(); }
        public static byte[] UnHex(string s) { if (s == null || s.Length % 2 != 0) return null; var r = new byte[s.Length / 2]; for (int i = 0; i < r.Length; i++) if (!byte.TryParse(s.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out r[i])) return null; return r; }
        /// <summary>Sixteen bytes nobody can guess.</summary>
        public static byte[] Fresh() => Part(Hash(Guid.NewGuid().ToByteArray(), Guid.NewGuid().ToByteArray(), BitConverter.GetBytes(DateTime.UtcNow.Ticks)), 0, 16);
    }
}
