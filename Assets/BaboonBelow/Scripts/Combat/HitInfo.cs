using UnityEngine;

namespace BB
{
    /// <summary>Everything one hit does. Sent to the host, which owns enemy health.</summary>
    public struct HitInfo
    {
        public float damage, knock, burn, chill, stun;
        public Vector3 direction;
        public bool crit, thrown, slam, back, heavy;
        public int attackerId;
        public void Write(MessageBuffer message)
        {
            message.Float(damage).Short((int)(knock * 100)).Short((int)(burn * 100)).Short((int)(chill * 100)).Short((int)(stun * 100))
                .Vector(direction).Byte((crit ? 1 : 0) | (thrown ? 2 : 0) | (slam ? 4 : 0) | (back ? 8 : 0) | (heavy ? 16 : 0));
        }

        public static HitInfo Read(MessageBuffer message)
        {
            float distance = message.Float();
            var hit = new HitInfo
            {
                damage = distance >= 0 && distance < 1e6f ? distance : 0,
                knock = message.Short() / 100f,
                burn = message.Short() / 100f,
                chill = message.Short() / 100f,
                stun = message.Short() / 100f,
                direction = message.Vector()
            };
            int f = message.Byte();
            hit.crit = (f & 1) != 0;
            hit.thrown = (f & 2) != 0;
            hit.slam = (f & 4) != 0;
            hit.back = (f & 8) != 0;
            hit.heavy = (f & 16) != 0;
            return hit;
        }
    }
}
