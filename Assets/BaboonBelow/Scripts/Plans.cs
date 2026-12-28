using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The bones of the dungeon: how floors are laid out, which shape rooms have, and their walls, tiles and corridors.</summary>
    public static partial class World
    {
        /// <summary>Finds every piece of wall around the open floor of a room. Decorations, torches and corners go by this list.</summary>
        static void Edges(Room q)
        {
            q.edges.Clear(); for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++)
            {
                if (q.map[x, z] == 'W') continue; for (int d = 0; d < 4; d++) { int a = x + dx[d], b = z - dz[d]; bool rim = a < 0 || b < 0 || a >= q.w || b >= q.h; if (!rim && q.map[a, b] != 'W') continue; var o = new Vector3(dx[d], 0, dz[d]); int i = d % 2 == 0 ? x - q.w / 2 : z - q.h / 2; bool open = rim && q.link[d] >= 0; q.edges.Add(new Edge { p = q.TilePos(x, z) + o, inn = -o, d = d, i = i, door = open && i == 0, near = open && Mathf.Abs(i) == 1 }); }
            }
        }
        /// <summary>Floor, pillars, blocks, pits and traps from the plan of the room.</summary>
        static void Tiles(Room q, Rng r)
        {
            var c = q.c; var L = q.lights; int bi = System.Array.IndexOf(Biome.All, bm); for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++)
            {
                var p = q.TilePos(x, z); char k = q.map[x, z]; if (k == 'X') Shaft(q, p); if (k != '~' && k != 'X') Slab(mf, p + new Vector3(-1, 0, -1), 2, 2, 2, 2, true, v => Ao(q, v), 1, (a, b) => (N(a * 3, b * 3) - .5f) * .03f); switch (k)
                {
                    case 'C': TowerBlock(q, p); break; case '#': if (bi == 4) mh.Add("column", p, Quaternion.identity, new Vector3(.82f, .90f, .82f)); else mp.Add("pillar", p, Quaternion.Euler(0, r.I(4) * 90, 0), new Vector3(1, 1.12f, 1)); U.Box(q.root, p - c + Vector3.up * 2.2f, new Vector3(.82f, 4.4f, .82f), K.World, "pillar"); break;
                    case 'B': Block(p); U.Box(q.root, p - c + Vector3.up * .6f, new Vector3(1.98f, 1.2f, 1.98f), K.World, "block"); break;
                    case 'L': mp.Add("brazier", p, Quaternion.Euler(0, r.R(0, 360), 0), 1.15f); U.Box(q.root, p - c + Vector3.up * .5f, new Vector3(.6f, 1f, .6f), K.World, "brazier"); flames.Add((p + Vector3.up * .98f, .30f, 0, bm.torch)); L.Add(new LightSrc(p + Vector3.up * 1.5f, bm.torch * 1.1f, 9)); break;
                    case '~': Pit(q, p, x, z); break;
                    case '^': mp.Add("spikeplate", p, Quaternion.identity, 1); { var t = U.Go("spikes", q.root, Res.Mesh("spikes"), Res.Char("Props")).transform; t.position = p + Vector3.down * .9f; t.localScale = new Vector3(1.55f, 1.1f, 1.55f); q.traps.Add(new Trap { k = '^', p = p, t = t, off = (x + z) % 2 * 1.6f }); } break;
                    case 'v': mp.Add("vent", p, Quaternion.identity, 1.3f); q.traps.Add(new Trap { k = 'v', p = p, off = ((x * 3 + z * 5) % 4) * 1.0f }); break;
                    case 'A': { var t = U.Go("axe", q.root, Res.Mesh("axetrap"), Res.Char("Props")).transform; t.position = p + Vector3.up * 4.4f; t.localScale = Vector3.one * 1.17f; q.traps.Add(new Trap { k = 'A', p = p, t = t, off = (x + z) * .9f, axis = r.P(.5f) ? 0 : 90 }); break; }
                    case 'o': mp.Add("shroom_big", p, Quaternion.Euler(0, r.R(0, 360), 0), 1.25f); Glow(L, p + Vector3.up * 1.1f, new Color(.55f, .35f, 1f), 4, .2f); q.traps.Add(new Trap { k = 'o', p = p }); U.Box(q.root, p - c + Vector3.up * .25f, new Vector3(.3f, .5f, .3f), K.World, "stem"); break;
                    case 'i': mp.Add("vine", p + Vector3.up * 4.3f, Quaternion.Euler(0, r.R(0, 360), 0), new Vector3(1.2f, 1.12f, 1.2f), 1); { var g = new GameObject("vine") { layer = K.Climb }; g.transform.SetParent(q.root, false); g.transform.position = p + Vector3.up * 2.5f; var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .06f; cc.height = 3.6f; } break;
                }
            }
        }
        /// <summary>Walls with their doorways, the corner pillars and the ceiling.</summary>
        static void Shell(Room q, Rng r)
        {
            float hw = q.HW, hh = q.HH; var c = q.c; int bi = System.Array.IndexOf(Biome.All, bm); var walls = new[] { (Vector3.forward, hh, hw), (Vector3.right, hw, hh), (Vector3.back, hh, hw), (Vector3.left, hw, hh) };
            for (int d = 0; d < 4; d++)
            {
                var (o, dist, half) = walls[d]; var side = Vector3.Cross(Vector3.up, o); var a = c + o * dist - side * half; var b = c + o * dist + side * half; var inn = -o; float th = .6f; if (q.link[d] < 0) { Wall(mw, a, b, inn, 0, K.WallH, 1); Col(q, a, b, o, 0, 5.6f, th); }
                else { var m0 = c + o * dist - side * 1.5f; var m1 = c + o * dist + side * 1.5f; Wall(mw, a, m0, inn, 0, K.WallH, 1); Wall(mw, m1, b, inn, 0, K.WallH, 1); Wall(mw, m0, m1, inn, 3.1f, K.WallH, 1, false); Col(q, a, m0, o, 0, 5.6f, th); Col(q, m1, b, o, 0, 5.6f, th); Col(q, m0, m1, o, 3.1f, 5.6f, th); }
            }
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) if (bi == 4) mh.Add("column", c + new Vector3(sx * (hw - .28f), 0, sz * (hh - .28f)), Quaternion.identity, new Vector3(.86f, .90f, .86f)); else mp.Add("pillar", c + new Vector3(sx * (hw - .28f), 0, sz * (hh - .28f)), Quaternion.Euler(0, r.I(4) * 90, 0), new Vector3(1.05f, 1.12f, 1.05f));
            Slab(mw, c + new Vector3(-hw, K.WallH, -hh), hw * 2, hh * 2, q.w, q.h, false, v => .75f, .4f, (x, z) => { float a = (x - c.x) / hw, b = (z - c.z) / hh; return 1.1f * (1 - a * a) * (1 - b * b) + (N(x * 2, z * 2) - .5f) * .25f; }); U.Box(q.root, Vector3.up * 5.7f, new Vector3(hw * 2 + 1, .4f, hh * 2 + 1), K.World, "ceiling");
        }
    }
}
