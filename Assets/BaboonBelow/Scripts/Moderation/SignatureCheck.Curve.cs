using System;

namespace BB
{
    /// <summary>The mathematics behind the signatures.</summary>
    public static partial class SignatureCheck
    {
        static long[] G() => new long[16];
        static long[][] P4() => new[] { G(), G(), G(), G() };
        static void Set(long[] r, long[] a) => Array.Copy(a, r, 16);
        static void Car(long[] o)
        {
            for (int i = 0; i < 16; i++)
            {
                o[i] += 1L << 16;
                long c = o[i] >> 16;
                if (i < 15)
                    o[i + 1] += c - 1;
                else
                    o[0] += 38 * (c - 1);
                o[i] -= c << 16;
            }
        }

        static void Sel(long[] p, long[] q, int b)
        {
            long c = ~((long)b - 1);
            for (int i = 0; i < 16; i++)
            {
                long time = c & (p[i] ^ q[i]);
                p[i] ^= time;
                q[i] ^= time;
            }
        }

        static void Out(byte[] bytes, int at, long[] n)
        {
            var m = G();
            var clone = (long[])n.Clone();
            Car(clone);
            Car(clone);
            Car(clone);
            for (int j = 0; j < 2; j++)
            {
                m[0] = clone[0] - 0xffed;
                for (int i = 1; i < 15; i++)
                {
                    m[i] = clone[i] - 0xffff - (m[i - 1] >> 16 & 1);
                    m[i - 1] &= 0xffff;
                }

                m[15] = clone[15] - 0x7fff - (m[14] >> 16 & 1);
                int b = (int)(m[15] >> 16 & 1);
                m[14] &= 0xffff;
                Sel(clone, m, 1 - b);
            }

            for (int i = 0; i < 16; i++)
            {
                bytes[at + 2 * i] = (byte)clone[i];
                bytes[at + 2 * i + 1] = (byte)(clone[i] >> 8);
            }
        }

        static bool Same(byte[] bytes, int x, byte[] b, int row, int count)
        {
            int direction = 0;
            for (int i = 0; i < count; i++)
                direction |= bytes[x + i] ^ b[row + i];
            return direction == 0;
        }

        static bool Differ(long[] a, long[] b)
        {
            var bytes = new byte[32];
            var data = new byte[32];
            Out(bytes, 0, a);
            Out(data, 0, b);
            return !Same(bytes, 0, data, 0, 32);
        }

        static int Par(long[] a)
        {
            var data = new byte[32];
            Out(data, 0, a);
            return data[0] & 1;
        }

        static void In(long[] o, byte[] bytes)
        {
            for (int i = 0; i < 16; i++)
                o[i] = bytes[2 * i] + ((long)bytes[2 * i + 1] << 8);
            o[15] &= 0x7fff;
        }

        static void Add(long[] o, long[] a, long[] b)
        {
            for (int i = 0; i < 16; i++)
                o[i] = a[i] + b[i];
        }

        static void Sub(long[] o, long[] a, long[] b)
        {
            for (int i = 0; i < 16; i++)
                o[i] = a[i] - b[i];
        }

        static void Mul(long[] o, long[] a, long[] b)
        {
            var t = new long[31];
            for (int i = 0; i < 16; i++)
            {
                long v = a[i];
                for (int j = 0; j < 16; j++)
                    t[i + j] += v * b[j];
            }

            for (int i = 0; i < 15; i++)
                t[i] += 38 * t[i + 16];
            Array.Copy(t, o, 16);
            Car(o);
            Car(o);
        }

        static void Inv(long[] o, long[] i)
        {
            var clone = (long[])i.Clone();
            for (int a = 253; a >= 0; a--)
            {
                Mul(clone, clone, clone);
                if (a != 2 && a != 4)
                    Mul(clone, clone, i);
            }

            Set(o, clone);
        }

        static void Pow(long[] o, long[] i)
        {
            var clone = (long[])i.Clone();
            for (int a = 250; a >= 0; a--)
            {
                Mul(clone, clone, clone);
                if (a != 1)
                    Mul(clone, clone, i);
            }

            Set(o, clone);
        }

        // ---------- points on the curve
        static void Plus(long[][] p, long[][] q)
        {
            long[] a = G();
            long[] b = G();
            long[] c = G();
            long[] d = G();
            long[] t = G();
            long[] e = G();
            long[] f = G();
            long[] g = G();
            long[] h = G();
            Sub(a, p[1], p[0]);
            Sub(t, q[1], q[0]);
            Mul(a, a, t);
            Add(b, p[0], p[1]);
            Add(t, q[0], q[1]);
            Mul(b, b, t);
            Mul(c, p[3], q[3]);
            Mul(c, c, D2);
            Mul(d, p[2], q[2]);
            Add(d, d, d);
            Sub(e, b, a);
            Sub(f, d, c);
            Add(g, d, c);
            Add(h, b, a);
            Mul(p[0], e, f);
            Mul(p[1], h, g);
            Mul(p[2], g, f);
            Mul(p[3], e, h);
        }

        static void Swap(long[][] p, long[][] q, int b)
        {
            for (int i = 0; i < 4; i++)
                Sel(p[i], q[i], b);
        }

        static void Pack(byte[] bytes, int at, long[][] p)
        {
            long[] x = G();
            long[] y = G();
            long[] z = G();
            Inv(z, p[2]);
            Mul(x, p[0], z);
            Mul(y, p[1], z);
            Out(bytes, at, y);
            bytes[at + 31] ^= (byte)(Par(x) << 7);
        }

        static void Times(long[][] p, long[][] q, byte[] source, int at)
        {
            Set(p[0], Zero);
            Set(p[1], One);
            Set(p[2], One);
            Set(p[3], Zero);
            for (int i = 255; i >= 0; i--)
            {
                int b = source[at + i / 8] >> (i & 7) & 1;
                Swap(p, q, b);
                Plus(q, p);
                Plus(p, p);
                Swap(p, q, b);
            }
        }

        static void Base(long[][] p, byte[] source, int at)
        {
            var q = P4();
            Set(q[0], X);
            Set(q[1], Y);
            Set(q[2], One);
            Mul(q[3], X, Y);
            Times(p, q, source, at);
        }

        static bool Point(long[][] r, byte[] bytes)
        {
            long[] t = G();
            long[] k = G();
            long[] num = G();
            long[] den = G();
            long[] d2 = G();
            long[] d4 = G();
            long[] d6 = G();
            Set(r[2], One);
            In(r[1], bytes);
            Mul(num, r[1], r[1]);
            Mul(den, num, D);
            Sub(num, num, r[2]);
            Add(den, r[2], den);
            Mul(d2, den, den);
            Mul(d4, d2, d2);
            Mul(d6, d4, d2);
            Mul(t, d6, num);
            Mul(t, t, den);
            Pow(t, t);
            Mul(t, t, num);
            Mul(t, t, den);
            Mul(t, t, den);
            Mul(r[0], t, den);
            Mul(k, r[0], r[0]);
            Mul(k, k, den);
            if (Differ(k, num))
                Mul(r[0], r[0], I);
            Mul(k, r[0], r[0]);
            Mul(k, k, den);
            if (Differ(k, num))
                return false;
            if (Par(r[0]) == bytes[31] >> 7)
                Sub(r[0], Zero, r[0]);
            Mul(r[3], r[0], r[1]);
            return true;
        }

        static void ModL(byte[] bytes, int at, long[] x)
        {
            long c;
            int j;
            for (int i = 63; i >= 32; i--)
            {
                c = 0;
                for (j = i - 32; j < i - 12; j++)
                {
                    x[j] += c - 16 * x[i] * L[j - (i - 32)];
                    c = x[j] + 128 >> 8;
                    x[j] -= c << 8;
                }

                x[j] += c;
                x[i] = 0;
            }

            c = 0;
            for (j = 0; j < 32; j++)
            {
                x[j] += c - (x[31] >> 4) * L[j];
                c = x[j] >> 8;
                x[j] &= 255;
            }

            for (j = 0; j < 32; j++)
                x[j] -= c * L[j];
            for (int i = 0; i < 32; i++)
            {
                x[i + 1] += x[i] >> 8;
                bytes[at + i] = (byte)(x[i] & 255);
            }
        }

        static byte[] Reduce(byte[] bytes)
        {
            var x = new long[64];
            for (int i = 0; i < 64; i++)
                x[i] = bytes[i];
            var r = new byte[32];
            ModL(r, 0, x);
            return r;
        }

    }
}
