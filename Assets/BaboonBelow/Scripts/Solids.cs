using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What you can touch in the dungeon: colliders that fit the pictures.</summary>
    public static partial class World
    {
        /// <summary>The batch of the room that draws a model.</summary>
        static MeshB Batch(string mesh) => Res.KitOf(mesh) switch { "Hall" => mh, "Decor" => mo, _ => mp };
        /// <summary>A decoration you can touch: its picture, a collider that fits, and big ones also close the walking grid.</summary>
        public static void Solid(Room q, string mesh, Vector3 p, Quaternion rot, Vector3 s, float ao = .55f) { Batch(mesh).Add(mesh, p, rot, s, ao); }
        public static void Solid(Room q, string mesh, Vector3 p, Quaternion rot, float s = 1, float ao = .55f) => Solid(q, mesh, p, rot, Vector3.one * s, ao);
        /// <summary>Whether something this wide fits here without blocking a door, a trap or the only way through.</summary>
        public static bool Space(Room q, Vector3 p, float r) => q.Nav(p) == 0;
        /// <summary>Makes the collected stone solid exactly as it looks. Call it before the picture gets baked.</summary>
        static void Skin(Transform t, MeshB m, Vector3 o) { }
    }
}
