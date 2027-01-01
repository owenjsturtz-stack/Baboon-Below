using UnityEngine;

namespace BB
{
    /// <summary>Two meters of wall: its foot, the way into the room, the side it looks to, and how many tiles it is away from the middle of that side.</summary>
    public struct WallEdge
    {
        public Vector3 foot, inward;
        public int side, tile;
        public bool door, near;
    }
}
