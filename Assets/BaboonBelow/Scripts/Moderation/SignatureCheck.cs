using System;
using System.Text;

namespace BB
{
    /// <summary>Signatures that only the owner of the game can make and everybody can check (Ed25519 with SHA-512, after the public domain TweetNaCl).</summary>
    public static partial class SignatureCheck
    {
        // ---------- SHA-512
        static readonly ulong[] K =
        {
            0x428a2f98d728ae22UL, 0x7137449123ef65cdUL, 0xb5c0fbcfec4d3b2fUL, 0xe9b5dba58189dbbcUL, 0x3956c25bf348b538UL,
            0x59f111f1b605d019UL, 0x923f82a4af194f9bUL, 0xab1c5ed5da6d8118UL, 0xd807aa98a3030242UL, 0x12835b0145706fbeUL,
            0x243185be4ee4b28cUL, 0x550c7dc3d5ffb4e2UL, 0x72be5d74f27b896fUL, 0x80deb1fe3b1696b1UL, 0x9bdc06a725c71235UL,
            0xc19bf174cf692694UL, 0xe49b69c19ef14ad2UL, 0xefbe4786384f25e3UL, 0x0fc19dc68b8cd5b5UL, 0x240ca1cc77ac9c65UL,
            0x2de92c6f592b0275UL, 0x4a7484aa6ea6e483UL, 0x5cb0a9dcbd41fbd4UL, 0x76f988da831153b5UL, 0x983e5152ee66dfabUL,
            0xa831c66d2db43210UL, 0xb00327c898fb213fUL, 0xbf597fc7beef0ee4UL, 0xc6e00bf33da88fc2UL, 0xd5a79147930aa725UL,
            0x06ca6351e003826fUL, 0x142929670a0e6e70UL, 0x27b70a8546d22ffcUL, 0x2e1b21385c26c926UL, 0x4d2c6dfc5ac42aedUL,
            0x53380d139d95b3dfUL, 0x650a73548baf63deUL, 0x766a0abb3c77b2a8UL, 0x81c2c92e47edaee6UL, 0x92722c851482353bUL,
            0xa2bfe8a14cf10364UL, 0xa81a664bbc423001UL, 0xc24b8b70d0f89791UL, 0xc76c51a30654be30UL, 0xd192e819d6ef5218UL,
            0xd69906245565a910UL, 0xf40e35855771202aUL, 0x106aa07032bbd1b8UL, 0x19a4c116b8d2d0c8UL, 0x1e376c085141ab53UL,
            0x2748774cdf8eeb99UL, 0x34b0bcb5e19b48a8UL, 0x391c0cb3c5c95a63UL, 0x4ed8aa4ae3418acbUL, 0x5b9cca4f7763e373UL,
            0x682e6ff3d6b2b8a3UL, 0x748f82ee5defb2fcUL, 0x78a5636f43172f60UL, 0x84c87814a1f0ab72UL, 0x8cc702081a6439ecUL,
            0x90befffa23631e28UL, 0xa4506cebde82bde9UL, 0xbef9a3f7b2c67915UL, 0xc67178f2e372532bUL, 0xca273eceea26619cUL,
            0xd186b8c721c0c207UL, 0xeada7dd6cde0eb1eUL, 0xf57d4f7fee6ed178UL, 0x06f067aa72176fbaUL, 0x0a637dc5a2c898a6UL,
            0x113f9804bef90daeUL, 0x1b710b35131c471bUL, 0x28db77f523047d84UL, 0x32caab7b40c72493UL, 0x3c9ebe0a15c9bebcUL,
            0x431d67c49c100d4cUL, 0x4cc5d4becb3e42b6UL, 0x597f299cfc657e2aUL, 0x5fcb6fab3ad6faecUL, 0x6c44198c4a475817UL
        };
        static readonly ulong[] IV =
        {
            0x6a09e667f3bcc908UL, 0xbb67ae8584caa73bUL, 0x3c6ef372fe94f82bUL, 0xa54ff53a5f1d36f1UL, 0x510e527fade682d1UL,
            0x9b05688c2b3e6c1fUL, 0x1f83d9abfb41bd6bUL, 0x5be0cd19137e2179UL
        };
        static ulong Ror(ulong v, int row) => v >> row | v << 64 - row;
        public static byte[] Hash(params byte[][] parts)
        {
            int count = 0;
            foreach (var part in parts)
                count += part.Length;
            var bytes = new byte[(count + 17 + 127) / 128 * 128];
            int o = 0;
            foreach (var part in parts)
            {
                Buffer.BlockCopy(part, 0, bytes, o, part.Length);
                o += part.Length;
            }

            bytes[count] = 0x80;
            ulong bits = (ulong)count * 8;
            for (int i = 0; i < 8; i++)
                bytes[bytes.Length - 1 - i] = (byte)(bits >> 8 * i);
            var clone = (ulong[])IV.Clone();
            var w = new ulong[80];
            for (int q = 0; q < bytes.Length; q += 128)
            {
                for (int i = 0; i < 16; i++)
                {
                    ulong v = 0;
                    for (int k = 0; k < 8; k++)
                        v = v << 8 | bytes[q + i * 8 + k];
                    w[i] = v;
                }

                for (int i = 16; i < 80; i++)
                {
                    ulong x = w[i - 2];
                    ulong y = w[i - 15];
                    w[i] = unchecked((Ror(x, 19) ^ Ror(x, 61) ^ x >> 6) + w[i - 7] + (Ror(y, 1) ^ Ror(y, 8) ^ y >> 7) + w[i - 16]);
                }

                ulong a = clone[0];
                ulong c1 = clone[1];
                ulong c = clone[2];
                ulong d = clone[3];
                ulong e = clone[4];
                ulong f = clone[5];
                ulong g = clone[6];
                ulong z = clone[7];
                for (int i = 0; i < 80; i++)
                {
                    unchecked
                    {
                        ulong t1 = z + (Ror(e, 14) ^ Ror(e, 18) ^ Ror(e, 41)) + (e & f ^ ~e & g) + K[i] + w[i];
                        ulong t2 = (Ror(a, 28) ^ Ror(a, 34) ^ Ror(a, 39)) + (a & c1 ^ a & c ^ c1 & c);
                        z = g;
                        g = f;
                        f = e;
                        e = d + t1;
                        d = c;
                        c = c1;
                        c1 = a;
                        a = t1 + t2;
                    }
                }

                unchecked
                {
                    clone[0] += a;
                    clone[1] += c1;
                    clone[2] += c;
                    clone[3] += d;
                    clone[4] += e;
                    clone[5] += f;
                    clone[6] += g;
                    clone[7] += z;
                }
            }

            var r = new byte[64];
            for (int i = 0; i < 64; i++)
                r[i] = (byte)(clone[i / 8] >> 56 - i % 8 * 8);
            return r;
        }

        public static byte[] Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));
        // ---------- numbers modulo 2^255 - 19, kept as 16 pieces of 16 bits
        static readonly long[] D =
        {
            0x78a3, 0x1359, 0x4dca, 0x75eb, 0xd8ab, 0x4141, 0x0a4d, 0x0070, 0xe898, 0x7779, 0x4079, 0x8cc7, 0xfe73, 0x2b6f, 0x6cee, 0x5203
        };
        static readonly long[] D2 =
        {
            0xf159, 0x26b2, 0x9b94, 0xebd6, 0xb156, 0x8283, 0x149a, 0x00e0, 0xd130, 0xeef3, 0x80f2, 0x198e, 0xfce7, 0x56df, 0xd9dc, 0x2406
        };
        static readonly long[] X =
        {
            0xd51a, 0x8f25, 0x2d60, 0xc956, 0xa7b2, 0x9525, 0xc760, 0x692c, 0xdc5c, 0xfdd6, 0xe231, 0xc0a4, 0x53fe, 0xcd6e, 0x36d3, 0x2169
        };
        static readonly long[] Y =
        {
            0x6658, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666, 0x6666
        };
        static readonly long[] I =
        {
            0xa0b0, 0x4a0e, 0x1b27, 0xc4ee, 0xe478, 0xad2f, 0x1806, 0x2f43, 0xd7a7, 0x3dfb, 0x0099, 0x2b4d, 0xdf0b, 0x4fc1, 0x2480, 0x2b83
        };
        static readonly long[] One = { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        static readonly long[] Zero = new long[16];
        static readonly long[] L =
        {
            237, 211, 245, 92, 26, 99, 18, 88, 214, 156, 247, 162, 222, 249, 222, 20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 16
        };
        static byte[] Scalar(byte[] seed)
        {
            var data = Hash(seed);
            data[0] &= 248;
            data[31] &= 127;
            data[31] |= 64;
            return data;
        }

        static byte[] Part(byte[] bytes, int at, int count)
        {
            var r = new byte[count];
            Buffer.BlockCopy(bytes, at, r, 0, count);
            return r;
        }

        // ---------- what the game uses
        /// <summary>The key everybody may know that belongs to a secret of 32 bytes.</summary>
        public static byte[] Public(byte[] seed)
        {
            var p = P4();
            Base(p, Scalar(seed), 0);
            var bytes = new byte[32];
            Pack(bytes, 0, p);
            return bytes;
        }

        public static byte[] Sign(byte[] seed, byte[] bytes)
        {
            var data = Scalar(seed);
            var pk = Public(seed);
            var reduce = Reduce(Hash(Part(data, 32, 32), bytes));
            var p = P4();
            Base(p, reduce, 0);
            var source = new byte[64];
            Pack(source, 0, p);
            var h = Reduce(Hash(Part(source, 0, 32), pk, bytes));
            var x = new long[64];
            for (int i = 0; i < 32; i++)
                x[i] = reduce[i];
            for (int i = 0; i < 32; i++)
            {
                for (int j = 0; j < 32; j++)
                    x[i + j] += (long)h[i] * data[j];
            }

            ModL(source, 32, x);
            return source;
        }

        public static bool Check(byte[] bytes, byte[] msg, byte[] sig)
        {
            if (bytes == null || sig == null || bytes.Length != 32 || sig.Length != 64)
                return false;
            for (int i = 31;; i--)
            {
                if (sig[32 + i] < L[i])
                    break;
                if (sig[32 + i] > L[i] || i == 0)
                    return false;
            }

            var q = P4();
            if (!Point(q, bytes))
                return false;
            var reduce = Reduce(Hash(Part(sig, 0, 32), bytes, msg));
            var p = P4();
            Times(p, q, reduce, 0);
            Base(q, sig, 32);
            Plus(p, q);
            var t = new byte[32];
            Pack(t, 0, p);
            return Same(sig, 0, t, 0, 32);
        }

        /// <summary>Scrambles or unscrambles bytes with a secret. The name must be different for everything that is scrambled.</summary>
        public static byte[] Scramble(byte[] key, string name, byte[] data)
        {
            var clone = (byte[])data.Clone();
            for (int o = 0; o < clone.Length; o += 64)
            {
                var hash = Hash(key, Encoding.UTF8.GetBytes(name + "|" + o));
                for (int i = 0; i < 64 && o + i < clone.Length; i++)
                    clone[o + i] ^= hash[i];
            }

            return clone;
        }

        /// <summary>Scrambled text that shows whether the right secret was used to open it.</summary>
        public static string Lock(byte[] key, string name, string text)
        {
            var data = Encoding.UTF8.GetBytes(text);
            return Convert.ToBase64String(Scramble(key, name, data)) + "." + ToHex(Hash(key, Encoding.UTF8.GetBytes(name + "!"), data), 12);
        }

        public static string Unlock(byte[] key, string name, string text)
        {
            try
            {
                int indexOf = text.IndexOf('.');
                if (indexOf < 0)
                    return null;
                var data = Scramble(key, name, Convert.FromBase64String(text.Substring(0, indexOf)));
                return ToHex(Hash(key, Encoding.UTF8.GetBytes(name + "!"), data), 12) == text.Substring(indexOf + 1)
                    ? Encoding.UTF8.GetString(data) : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public static string ToHex(byte[] bytes, int count = 99)
        {
            var output = new StringBuilder();
            for (int i = 0; i < bytes.Length && i < count; i++)
                output.Append(bytes[i].ToString("x2"));
            return output.ToString();
        }

        public static byte[] UnHex(string text)
        {
            if (text == null || text.Length % 2 != 0)
                return null;
            var bytes = new byte[text.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                if (!byte.TryParse(text.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out bytes[i]))
                    return null;
            }

            return bytes;
        }

        /// <summary>Sixteen bytes nobody can guess.</summary>
        public static byte[] Fresh() =>
            Part(Hash(Guid.NewGuid().ToByteArray(), Guid.NewGuid().ToByteArray(), BitConverter.GetBytes(DateTime.UtcNow.Ticks)), 0, 16);
    }
}
