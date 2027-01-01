using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>A corridor between two rooms with a wooden door in the middle.</summary>
    public sealed class Corridor
    {
        public Room roomA, roomB;
        public int direction;
        public Transform root, slab;
        public float open;
        public bool opened, secret, sealedDoor;
        public readonly Transform[] gateBars = new Transform[2];
        public readonly BoxCollider[] barCol = new BoxCollider[2];
        public readonly float[] barA = new float[2];
        public BoxCollider slabCol;
        /// <summary>The two halves of the door, and to which side they swing (0 as long as the door is shut).</summary>
        public readonly Transform[] leaves = new Transform[2];
        public int swing;
        public TMPro.TextMeshPro sealText;
        public Vector3 middle;
        public readonly List<LightSource> lights = new List<LightSource>();
        public Room Other(Room room) => room == roomA ? roomB : roomA;
        /// <summary>What the corridor is made of, from room a to room b: straight pieces with a width of their own on each side. Kind: 0 straight, 1 niche, 2 wide hall, 3 bridge over a pit, 4 long.</summary>
        public readonly List<CorridorPart> parts = new List<CorridorPart>();
        public int kind, want;
        /// <summary>How far a point is along the corridor, counted from the wall of room a, and how far to its right side.</summary>
        public float Along(Vector3 point) => direction % 2 == 1 ? point.x - roomA.center.x - roomA.HalfWidth
            : point.z - roomA.center.z - roomA.HalfHeight;
        public float Across(Vector3 point) => direction % 2 == 1 ? roomA.center.z - point.z : point.x - roomA.center.x;
        public bool InPart(Vector3 point, CorridorPart corridorPart, float more)
        {
            float along = Along(point);
            float width = Across(point);
            return along > corridorPart.start - more && along < corridorPart.end + more && width > -corridorPart.leftWidth - more
                && width < corridorPart.rightWidth + more;
        }

        /// <summary>Anywhere in the corridor.</summary>
        public bool Contains(Vector3 point, float more)
        {
            foreach (var corridorPart in parts)
            {
                if (InPart(point, corridorPart, more))
                    return true;
            }

            return false;
        }

        /// <summary>How far away the wall is at a place along the corridor, on the right (1) or left (-1) side.</summary>
        public float Half(float s, int side)
        {
            foreach (var corridorPart in parts)
            {
                if (s >= corridorPart.start && s <= corridorPart.end)
                    return side > 0 ? corridorPart.rightWidth : corridorPart.leftWidth;
            }

            return 1.5f;
        }
    }
}
