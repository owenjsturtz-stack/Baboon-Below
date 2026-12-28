using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What rooms look like: their theme, what hangs on the walls and from the roof, and what stands and lies around.</summary>
    public static partial class World
    {
        /// <summary>Chooses a look for a room while the floor is planned. The same on every headset.</summary>
        static int Theme(Room q, Rng r) => 0;
        /// <summary>Torches, and everything that hangs on or stands at the walls.</summary>
        static void DressWalls(Room q, Rng r)
        {
            var c = q.c; var L = q.lights; int bi = System.Array.IndexOf(Biome.All, bm); foreach (var e in q.edges)
            {
                var w = e.p; var inn = e.inn; int n = (e.d % 2 == 0 ? q.w : q.h) / 2; if (e.door) { if (!(rooms[q.link[e.d]].type == RT.Secret || q.type == RT.Secret)) mp.Add("arch", w + inn * .05f, Quaternion.LookRotation(inn), new Vector3(1.02f, 1, 1.05f)); continue; } if (e.near) continue; bool torch = e.i % 2 == 0 && (e.d % 2 == 0 || Mathf.Abs(e.i) != n); if (torch && L.Count < 9) { Torch(L, w + inn * .02f + Vector3.up * 1.75f, inn); continue; }
                var rot = Quaternion.LookRotation(inn); float k = r.F();
                    if (bi == 4) PalaceWall(q, L, r, w, inn, rot, k); else if (bi == 0) { if (k < .22f) mp.Add("banner", w + inn * .06f + Vector3.up * 3.35f, rot, 1.05f, 1); else if (k < .36f) mp.Add("root", w + inn * .12f + Vector3.up * 3.6f, rot, 1.25f, 1); else if (k < .46f) mp.Add("chain", w + inn * .25f + Vector3.up * 4.3f, rot, 1, 1); else if (k < .60f) mp.Add("skulls", w + inn * .55f, rot * Quaternion.Euler(0, r.R(-20, 20), 0), 1.05f); else if (k < .74f) { mp.Add("shroom_small", w + inn * .45f, Quaternion.Euler(0, r.R(0, 360), 0), 1.4f); Glow(L, w + inn * .5f + Vector3.up * .35f, new Color(.25f, .75f, .8f), 3.2f, .10f); } else if (k < .84f) mp.Add("fern", w + inn * .5f, Quaternion.Euler(0, r.R(0, 360), 0), 1.1f); else if (k < .92f) mp.Add("rock_b", w + inn * .5f, Quaternion.Euler(0, r.R(0, 360), 0), 1.05f); }
                    else if (bi == 1) { if (k < .20f) mp.Add("gear", w + inn * .08f + Vector3.up * r.R(1.7f, 2.4f), rot * Quaternion.Euler(0, 0, r.R(0, 90)), 1.05f, 1); else if (k < .38f) mp.Add("chain", w + inn * .25f + Vector3.up * 4.3f, rot, 1.1f, 1); else if (k < .56f) mp.Add("basalt", w + inn * .55f, rot * Quaternion.Euler(0, r.R(0, 360), 0), 1.05f); else if (k < .66f) mp.Add("anvil", w + inn * .7f, rot * Quaternion.Euler(0, r.R(-50, 50), 0), 1); else if (k < .78f) mp.Add("bones", w + inn * .6f, Quaternion.Euler(0, r.R(0, 360), 0), 1.2f); else if (k < .88f) mp.Add("banner", w + inn * .06f + Vector3.up * 3.35f, rot, 1.05f, 1); }
                    else { if (k < .26f) { mp.Add("crystal_big", w + inn * .55f, Quaternion.Euler(0, r.R(0, 360), 0), r.R(.85f, 1.2f)); Glow(L, w + inn * .7f + Vector3.up * .9f, new Color(.35f, .85f, 1.05f), 5, .22f); } else if (k < .48f) { mp.Add("crystal_small", w + inn * .45f, Quaternion.Euler(0, r.R(0, 360), 0), 1.4f); Glow(L, w + inn * .5f + Vector3.up * .4f, new Color(.65f, .4f, 1f), 3.2f, .12f); } else if (k < .66f) mp.Add("rock_a", w + inn * .55f, Quaternion.Euler(0, r.R(0, 360), 0), 1.05f); else if (k < .78f) mp.Add("skulls", w + inn * .5f, rot, 1); else if (k < .90f) mp.Add("stalactite", w + inn * .4f + Vector3.up * 4.3f, Quaternion.Euler(0, r.R(0, 360), 0), 1.2f, 1); }
            }
        }
        /// <summary>Light and decoration of a corridor, from p0 to p1. Side points to its right wall.</summary>
        static void DressLink(Link l, Vector3 p0, Vector3 p1, Vector3 side)
        {
            var L = l.lights; var o = (p1 - p0).normalized; float len = (p1 - p0).magnitude; if (!l.secret) { Torch(L, l.mid - o * (len * .28f) + side * (l.Half(len * .22f, 1) - .02f) + Vector3.up * 1.7f, -side, .9f); Torch(L, l.mid + o * (len * .28f) - side * (l.Half(len * .78f, -1) - .02f) + Vector3.up * 1.7f, side, .9f); } else Glow(L, l.mid + Vector3.up * 1.5f, bm.accent * .7f, 6, .1f);
        }
        /// <summary>Beams, chandeliers, icicles and stone teeth under the roof.</summary>
        static void DressRoof(Room q, Rng r)
        {
            float hw = q.HW, hh = q.HH; var c = q.c; var L = q.lights; int bi = System.Array.IndexOf(Biome.All, bm); if (bi == 0 || bi == 1) for (int i = -1; i <= 1; i++) mp.Add("beam", c + new Vector3(0, 4.02f, i * hh * .55f), Quaternion.identity, new Vector3(hw / 2f, 1.15f, 1.2f), 1); if (bi == 2) for (int i = 0; i < 5; i++) mp.Add("stalactite", c + new Vector3(r.R(-hw + 1.5f, hw - 1.5f), 4.9f, r.R(-hh + 1.5f, hh - 1.5f)), Quaternion.Euler(0, r.R(0, 360), 0), r.R(.8f, 1.3f), 1); if (bi == 4) { if (q.w >= 7 && q.h >= 7) { mh.Add("chandelier", c + Vector3.up * 3.95f, Quaternion.Euler(0, r.R(0, 90), 0), .85f, 1); Glow(L, c + Vector3.up * 4.05f, bm.torch * .8f, 8, .22f); } for (int i = 0; i < 6; i++) { float a = r.R(-hw + 1.2f, hw - 1.2f), b = r.R(-hh + 1.2f, hh - 1.2f); if (Mathf.Abs(a) + Mathf.Abs(b) > 2) mh.Add("icicles", c + new Vector3(a, 4.35f + 1.1f * (1 - a * a / hw / hw) * (1 - b * b / hh / hh), b), Quaternion.Euler(0, r.R(0, 360), 0), r.R(.8f, 1.3f), 1); } }
        }
        /// <summary>Pots, crates and barrels.</summary>
        static void Breakables(Room q, Rng r)
        {
            float hw = q.HW, hh = q.HH; var c = q.c; if (q.type != RT.Boss && q.type != RT.Exit && q.type != RT.Challenge && q.type != RT.Climb && q.type != RT.Levers) { int n = q.Fight || q.type == RT.Arena ? r.I(3, 6) : r.I(1, 3); for (int i = 0; i < n * 3 && q.brk.Count < n * 2; i++) { int sx = r.P(.5f) ? 1 : -1, sz = r.P(.5f) ? 1 : -1; var p = c + new Vector3(sx * (hw - r.R(.75f, 2.2f)), 0, sz * (hh - r.R(.75f, 2.2f))); if (q.Nav(p) != 0 || Mathf.Abs(p.x - c.x) < 2 || Mathf.Abs(p.z - c.z) < 2) continue; bool bad = false; foreach (var e in q.brk) if ((e.p - p).sqrMagnitude < .55f) bad = true; foreach (var e in q.traps) if ((e.p - p).sqrMagnitude < 2) bad = true; if (Mathf.Abs(p.x - c.x) > hw - 1 && Mathf.Abs(p.z - c.z) > hh - 1) bad = true; if (bad) continue; Breakable(q, p, r.Weighted(4, 2, 2) switch { 0 => "pot", 1 => "crate", _ => "barrel" }, r.R(0, 360)); } }
        }
        static readonly string[][] bits = { new[] { "rubble", "rock_c", "fern", "bones", "shroom_small", "rock_c" }, new[] { "rubble", "rock_c", "bones", "basalt", "rubble", "rock_c" }, new[] { "crystal_small", "rubble", "rock_c", "crystal_small", "bones", "rock_c" }, new[] { "rubble", "rock_c", "rubble", "rock_c", "rubble", "rock_c" }, new[] { "crystal_small", "rubble", "rock_c", "crystal_small", "rubble", "rock_c" } };
        /// <summary>Small stones, bones, plants and crystals on the floor. Only to look at.</summary>
        static void Clutter(Room q, Rng r)
        {
            int bi = System.Array.IndexOf(Biome.All, bm); int n = q.w * q.h / 4, put = 0; for (int i = 0; i < n * 3 && put < n; i++)
            {
                var p = q.c + new Vector3(r.R(-q.HW + .5f, q.HW - .5f), 0, r.R(-q.HH + .5f, q.HH - .5f)); if (q.Nav(p) != 0 || NearCell(q, p)) continue; float edge = Mathf.Min(q.HW - Mathf.Abs(p.x - q.c.x), q.HH - Mathf.Abs(p.z - q.c.z)); if (edge > 1.6f && r.P(.55f)) continue; if (!q.Fight && (p - q.c).magnitude < 2.6f || (p - q.c).magnitude < 1) continue; if (edge < 1.8f && (Mathf.Abs(p.x - q.c.x) < 1.7f || Mathf.Abs(p.z - q.c.z) < 1.7f)) continue;
                bool bad = false; foreach (var t in q.traps) if ((t.p - p).Flat().sqrMagnitude < 1.9f) bad = true; foreach (var e in q.brk) if ((e.p - p).sqrMagnitude < .3f) bad = true; if (bad) continue; put++; string k = bits[bi][r.I(6)]; float s = k == "basalt" ? r.R(.18f, .30f) : k == "fern" ? r.R(.28f, .55f) : k == "bones" ? r.R(.55f, .9f) : k == "rubble" ? r.R(.35f, .7f) : k == "crystal_small" ? r.R(.25f, .55f) : r.R(.35f, .8f); mp.Add(k, p, Quaternion.Euler(0, r.R(0, 360), 0), s, .7f);
            }
        }
    }
}
