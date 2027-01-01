using UnityEngine;

namespace BB
{
    /// <summary>One light in a room.</summary>
    public struct LightSource
    {
        public Vector3 position;
        public Color color;
        public float range;
        public LightSource(Vector3 point, Color tint, float radius)
        {
            this.position = point;
            this.color = tint;
            range = radius;
        }
    }
}
