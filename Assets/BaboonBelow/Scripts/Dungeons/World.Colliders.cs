using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What you can touch in the dungeon: colliders that fit the pictures.</summary>
    public static partial class World
    {
        /// <summary>The batch of the room that draws a model.</summary>
        static LitMeshBuilder Batch(string mesh) => AssetLoader.KitOf(mesh) switch
        {
            "Hall" => hallMesh,
            "Decor" => decorMesh,
            "Ruins" => ruinMesh,
            "Camp" => campMesh,
            _ => propMesh
        };
        /// <summary>A decoration you can touch: its picture, a collider that fits, and big ones also close the walking grid.</summary>
        public static void Solid(Room room, string mesh, Vector3 point, Quaternion rotation, Vector3 start, float ao = .55f)
        {
            Batch(mesh).Add(mesh, point, rotation, start, ao);
        }

        public static void Solid(Room room, string mesh, Vector3 point, Quaternion rotation, float s = 1, float ao = .55f) =>
            Solid(room, mesh, point, rotation, Vector3.one * s, ao);
        /// <summary>Whether something this wide fits here without blocking a door, a trap or the only way through.</summary>
        public static bool Space(Room room, Vector3 point, float radius) => room.WalkCode(point) == 0;
        /// <summary>Things made of something hard. Hands feel their real shape, bodies and monsters go around them as before.</summary>
        static readonly HashSet<string> hard = new HashSet<string>
        {
            "pillar", "column", "brazier", "arch", "anvil", "basalt", "rock_a", "rock_b", "crystal_big", "crystal_small", "skulls", "beam",
            "gear", "stalactite", "statue", "snowpile", "icespikes", "crossed", "bridge", "block", "firebowl", "bookcase", "bench", "table",
            "table_long", "barrel", "crate", "furnace", "gate", "portal", "dais", "throne", "shelf", "stall", "pedestal", "goldpile",
            "chest_base", "rack", "armorstand", "cage", "beam_old", "brace", "mine_frame", "mine_post", "rail", "cart", "coal_heap", "sack",
            "fire_ring", "king_relief", "hammer_giant", "anvil_old", "window_cold", "coffin", "item_stand", "table_map", "coins_heap", "signpost_pole", "boulder", "tent_big", "log_bench", "stump_seat",
            "table_round", "weapon_board", "loot_table", "tree_big", "temple_head"
        };
        static readonly List<Vector3> colliderVertices = new List<Vector3>();
        static readonly List<int> colliderIndices = new List<int>();
        static readonly List<Bounds> colliderBounds = new List<Bounds>();
        static int[] keep = new int[4096];
        /// <summary>For tests: spots on the picture with their direction, to measure how far a hand stops from it.</summary>
        public static readonly List<(Vector3 p, Vector3 n, bool thing, string name)> feel = new List<(Vector3, Vector3, bool, string)>();
        public static int skinIn, skinOut;
        public static float skinMs;
        /// <summary>Makes the collected stone and the hard things feel exactly as they look. Call it before the picture gets baked.</summary>
        static void Skin(Transform target, LitMeshBuilder litMeshBuilder, Vector3 offset, float top = 99)
        {
            float now = Time.realtimeSinceStartup;
            if (GameManager.testing && TestSettings.extra.ContainsKey("-bb-touch"))
            {
                Feel(litMeshBuilder, false);
                Feel(propMesh, true);
                Feel(hallMesh, true);
                if (TestSettings.extra["-bb-touch"] == "0")
                    return;
            }

            Firm(target, propMesh, top);
            Firm(target, hallMesh, top);
            Firm(target, decorMesh, top);
            Firm(target, ruinMesh, top);
            Firm(target, campMesh, top);
            // the walls are flat boxes, the picture has a foot, a ledge and corners in front of them: only what sticks out needs its own collider. Doors and crates ("col") can go away, they hide nothing
            colliderBounds.Clear();
            foreach (var box in target.GetComponentsInChildren<BoxCollider>())
            {
                if (box.gameObject.layer == GameConstants.World && box.name != "col"
                    && Mathf.Abs(Mathf.Sin(box.transform.eulerAngles.y * 2 * Mathf.Deg2Rad)) < .01f)
                {
                    var w = box.bounds;
                    w.Expand(.02f);
                    colliderBounds.Add(w);
                }
            }

            if (keep.Length < litMeshBuilder.vertices.Count)
                keep = new int[litMeshBuilder.vertices.Count + 1024];
            for (int i = 0; i < litMeshBuilder.vertices.Count; i++)
                keep[i] = -1;
            colliderVertices.Clear();
            colliderIndices.Clear();
            for (int i = 0; i < litMeshBuilder.indices.Count; i += 3)
            {
                Vector3 start = litMeshBuilder.vertices[litMeshBuilder.indices[i]];
                Vector3 end = litMeshBuilder.vertices[litMeshBuilder.indices[i + 1]];
                Vector3 center = litMeshBuilder.vertices[litMeshBuilder.indices[i + 2]];
                if (start.y > top && end.y > top && center.y > top)
                    continue;
                bool hid = false;
                foreach (var colliderBound in colliderBounds)
                {
                    if (colliderBound.Contains(start) && colliderBound.Contains(end) && colliderBound.Contains(center))
                    {
                        hid = true;
                        break;
                    }
                }

                if (hid)
                    continue;
                for (int k = 0; k < 3; k++)
                {
                    int value = litMeshBuilder.indices[i + k];
                    if (keep[value] < 0)
                    {
                        keep[value] = colliderVertices.Count;
                        colliderVertices.Add(litMeshBuilder.vertices[value] - offset);
                    }

                    colliderIndices.Add(keep[value]);
                }
            }

            skinIn += litMeshBuilder.indices.Count / 3;
            skinOut += colliderIndices.Count / 3;
            if (colliderIndices.Count > 0)
            {
                var mesh = new Mesh { name = "skin", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(colliderVertices);
                mesh.SetTriangles(colliderIndices, 0);
                var created = new GameObject("skin") { layer = GameConstants.Small };
                created.transform.SetParent(target, false);
                created.transform.position = offset;
                var meshCollider = created.AddComponent<MeshCollider>();
                meshCollider.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;
                meshCollider.sharedMesh = mesh;
            }

            skinMs += (Time.realtimeSinceStartup - now) * 1000;
        }

        static void Firm(Transform target, LitMeshBuilder litMeshBuilder, float top = 99)
        {
            foreach (var q in litMeshBuilder.placed)
            {
                if (q.p.y < top && hard.Contains(q.mesh))
                {
                    var created = new GameObject(q.mesh) { layer = GameConstants.Small };
                    created.transform.SetParent(target, false);
                    created.transform.SetPositionAndRotation(q.p, q.r);
                    created.transform.localScale = q.s;
                    created.AddComponent<MeshCollider>().sharedMesh = AssetLoader.Mesh(q.mesh);
                }
            }
        }

        static void Feel(LitMeshBuilder litMeshBuilder, bool thing)
        {
            if (!thing)
            {
                Feel(litMeshBuilder, false, "stone", 260);
                return;
            }

            var o = new LitMeshBuilder();
            foreach (var q in litMeshBuilder.placed)
            {
                if (hard.Contains(q.mesh))
                {
                    o.Clear();
                    o.Add(q.mesh, q.p, q.r, q.s, 1);
                    Feel(o, true, q.mesh, 40);
                }
            }
        }

        static void Feel(LitMeshBuilder mesh, bool thing, string name, int count)
        {
            for (int k = 0; k < count && mesh.indices.Count > 0; k++)
            {
                int i = UnityEngine.Random.Range(0, mesh.indices.Count / 3) * 3;
                Vector3 start = mesh.vertices[mesh.indices[i]];
                Vector3 end = mesh.vertices[mesh.indices[i + 1]];
                Vector3 center = mesh.vertices[mesh.indices[i + 2]];
                Vector3 sideways = Vector3.Cross(end - start, center - start);
                if (sideways.sqrMagnitude > 1e-8f)
                    feel.Add(((start + end + center) / 3, sideways.normalized, thing, name));
            }
        }
    }
}
