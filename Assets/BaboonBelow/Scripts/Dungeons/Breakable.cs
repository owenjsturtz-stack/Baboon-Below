using UnityEngine;

namespace BB
{
    /// <summary>Something breakable: pot, crate, barrel or cracked wall.</summary>
    public sealed class Breakable
    {
        public Transform transform;
        public Vector3 position;
        public float radius, height;
        public string kind;
        public bool gone;
        public int health = 1;
        public Collider collider;
        public Corridor link;
    }
}
