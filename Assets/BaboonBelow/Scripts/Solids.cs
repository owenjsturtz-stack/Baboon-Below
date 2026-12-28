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
        /// <summary>Things made of something hard. Hands feel their real shape, bodies and monsters go around them as before.</summary>
        static readonly HashSet<string> hard = new HashSet<string> { "pillar", "column", "brazier", "arch", "anvil", "basalt", "rock_a", "rock_b", "crystal_big", "crystal_small", "skulls", "beam", "gear", "stalactite", "statue", "snowpile", "icespikes", "crossed", "bridge", "block", "firebowl", "bookcase", "bench", "table", "table_long", "barrel", "crate", "furnace", "gate", "portal", "dais", "throne", "shelf", "stall", "pedestal", "goldpile", "chest_base", "rack", "armorstand", "cage" };
        static readonly List<Vector3> cv = new List<Vector3>(); static readonly List<int> ci = new List<int>(); static readonly List<Bounds> cb = new List<Bounds>(); static int[] keep = new int[4096];
        /// <summary>For tests: spots on the picture with their direction, to measure how far a hand stops from it.</summary>
        public static readonly List<(Vector3 p, Vector3 n, bool thing, string name)> feel = new List<(Vector3, Vector3, bool, string)>(); public static int skinIn, skinOut; public static float skinMs;
        /// <summary>Makes the collected stone and the hard things feel exactly as they look. Call it before the picture gets baked.</summary>
        static void Skin(Transform t, MeshB m, Vector3 o, float top = 99)
        {
            float t0 = Time.realtimeSinceStartup; if (Main.testing && Tests.extra.ContainsKey("-bb-touch")) { Feel(m, false); Feel(mp, true); Feel(mh, true); if (Tests.extra["-bb-touch"] == "0") return; }
            Firm(t, mp, top); Firm(t, mh, top); Firm(t, mo, top);
            // the walls are flat boxes, the picture has a foot, a ledge and corners in front of them: only what sticks out needs its own collider. Doors and crates ("col") can go away, they hide nothing
            cb.Clear(); foreach (var b in t.GetComponentsInChildren<BoxCollider>()) if (b.gameObject.layer == K.World && b.name != "col" && Mathf.Abs(Mathf.Sin(b.transform.eulerAngles.y * 2 * Mathf.Deg2Rad)) < .01f) { var w = b.bounds; w.Expand(.02f); cb.Add(w); }
            if (keep.Length < m.v.Count) keep = new int[m.v.Count + 1024]; for (int i = 0; i < m.v.Count; i++) keep[i] = -1; cv.Clear(); ci.Clear();
            for (int i = 0; i < m.ix.Count; i += 3)
            {
                Vector3 a = m.v[m.ix[i]], b = m.v[m.ix[i + 1]], c = m.v[m.ix[i + 2]]; if (a.y > top && b.y > top && c.y > top) continue; bool hid = false; foreach (var w in cb) if (w.Contains(a) && w.Contains(b) && w.Contains(c)) { hid = true; break; } if (hid) continue;
                for (int k = 0; k < 3; k++) { int v = m.ix[i + k]; if (keep[v] < 0) { keep[v] = cv.Count; cv.Add(m.v[v] - o); } ci.Add(keep[v]); }
            }
            skinIn += m.ix.Count / 3; skinOut += ci.Count / 3; if (ci.Count > 0) { var mesh = new Mesh { name = "skin", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(cv); mesh.SetTriangles(ci, 0); var g = new GameObject("skin") { layer = K.Small }; g.transform.SetParent(t, false); g.transform.position = o; var c = g.AddComponent<MeshCollider>(); c.cookingOptions = MeshColliderCookingOptions.UseFastMidphase; c.sharedMesh = mesh; }
            skinMs += (Time.realtimeSinceStartup - t0) * 1000;
        }
        static void Firm(Transform t, MeshB m, float top = 99) { foreach (var q in m.placed) if (q.p.y < top && hard.Contains(q.mesh)) { var g = new GameObject(q.mesh) { layer = K.Small }; g.transform.SetParent(t, false); g.transform.SetPositionAndRotation(q.p, q.r); g.transform.localScale = q.s; g.AddComponent<MeshCollider>().sharedMesh = Res.Mesh(q.mesh); } }
        static void Feel(MeshB m, bool thing) { if (!thing) { Feel(m, false, "stone", 260); return; } var o = new MeshB(); foreach (var q in m.placed) if (hard.Contains(q.mesh)) { o.Clear(); o.Add(q.mesh, q.p, q.r, q.s, 1); Feel(o, true, q.mesh, 40); } }
        static void Feel(MeshB m, bool thing, string name, int n) { for (int k = 0; k < n && m.ix.Count > 0; k++) { int i = UnityEngine.Random.Range(0, m.ix.Count / 3) * 3; Vector3 a = m.v[m.ix[i]], b = m.v[m.ix[i + 1]], c = m.v[m.ix[i + 2]], u = Vector3.Cross(b - a, c - a); if (u.sqrMagnitude > 1e-8f) feel.Add(((a + b + c) / 3, u.normalized, thing, name)); } }
    }
}
