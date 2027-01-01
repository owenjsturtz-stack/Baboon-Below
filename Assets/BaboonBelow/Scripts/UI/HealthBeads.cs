using UnityEngine;

namespace BB
{
    /// <summary>My life as beads: one bead for every ten points. A dark bead is lost life.</summary>
    public static class HealthBeads
    {
        public const int Most = 20;
        const float PointsPerBead = 10;
        static readonly Color full = new Color(.38f, .78f, .16f);
        static readonly Color nearlyEmpty = new Color(.95f, .50f, .16f);
        static readonly Color lost = new Color(.085f, .070f, .062f);
        static readonly float[] shown = new float[Most];

        /// <summary>How many beads I have. More health means more beads.</summary>
        public static int Count { get; private set; } = 10;

        /// <summary>The color of every bead right now.</summary>
        public static readonly Color[] Colors = new Color[Most];

        /// <summary>Goes up by one whenever a color has changed.</summary>
        public static int Version { get; private set; }

        public static void Tick(Player player, float deltaTime)
        {
            Count = Mathf.Clamp(Mathf.RoundToInt(player.maxHp / PointsPerBead), 5, Most);
            float life = player.health / Mathf.Max(1, player.maxHp) * Count;
            bool low = life < Count * .3f;
            bool changed = low;
            for (int i = 0; i < Count; i++)
            {
                float want = Mathf.Clamp01(life - i);
                if (shown[i] == want)
                    continue;
                shown[i] = Mathf.MoveTowards(shown[i], want, deltaTime * 4);
                changed = true;
            }

            if (!changed && Version > 0)
                return;
            float beat = low ? Mathf.PingPong(Time.time * 2.4f, 1) : 0;
            for (int i = 0; i < Count; i++)
                Colors[i] = Color.Lerp(lost, Color.Lerp(full, nearlyEmpty, beat), shown[i]);
            Version++;
        }

        /// <summary>New beads for a new player. All of them are full.</summary>
        public static void Reset()
        {
            for (int i = 0; i < Most; i++)
                shown[i] = 1;
            Version = 0;
        }
    }
}
