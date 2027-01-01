using System.Collections.Generic;

namespace BB
{
    /// <summary>Repeatable random numbers: the same seed builds the same dungeon on every headset.</summary>
    public sealed class SeededRandom
    {
        uint state;
        public SeededRandom(int seed)
        {
            state = (uint)seed * 2654435761u ^ 0x9E3779B9u;
            if (state == 0)
                state = 1;
            for (int i = 0; i < 4; i++)
                Next();
        }

        public uint Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        public float Float() => (Next() & 0xFFFFFF) / 16777216f;
        public float FloatBetween(float a, float b) => a + (b - a) * Float();
        public int IntBelow(int count) => count <= 0 ? 0 : (int)(Next() % (uint)count);
        public int IntBetween(int a, int b) => a + IntBelow(b - a + 1);
        public bool Chance(float p) => Float() < p;
        public T Pick<T>(IList<T> l) => l[IntBelow(l.Count)];
        public void Shuffle<T>(IList<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int intBelow = IntBelow(i + 1);
                (l[i], l[intBelow]) = (l[intBelow], l[i]);
            }
        }

        public int Weighted(params float[] w)
        {
            float t = 0;
            foreach (var x in w)
                t += x;
            t *= Float();
            for (int i = 0; i < w.Length; i++)
            {
                t -= w[i];
                if (t < 0)
                    return i;
            }

            return w.Length - 1;
        }
    }
}
