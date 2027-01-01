using UnityEngine;

namespace BB
{
    /// <summary>One trap in a room.</summary>
    public sealed class Trap
    {
        public char kind;
        public Vector3 position;
        public Transform transform;
        public float timeOffset, axis, next, sndAt;
    }
}
