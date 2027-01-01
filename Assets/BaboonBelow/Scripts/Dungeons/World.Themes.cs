using UnityEngine;

namespace BB
{
    /// <summary>What rooms look like: their theme, what hangs on the walls and from the roof, and what stands and lies around.</summary>
    public static partial class World
    {
        /// <summary>Chooses a look for a room while the floor is planned. The same on every headset.</summary>
        static int Theme(Room room, SeededRandom random) => 0;
        /// <summary>Torches, and everything that hangs on or stands at the walls.</summary>
        static void DressWalls(Room room, SeededRandom random)
        {
            var middle = room.center;
            var lightSources = room.lights;
            int best = System.Array.IndexOf(Biome.All, biome);
            foreach (var edge in room.edges)
            {
                var w = edge.foot;
                var inn = edge.inward;
                int count = (edge.side % 2 == 0 ? room.width : room.height) / 2;
                if (edge.door)
                {
                    if (!(rooms[room.link[edge.side]].type == RoomType.Secret || room.type == RoomType.Secret))
                        propMesh.Add("arch", w + inn * .05f, Quaternion.LookRotation(inn), new Vector3(1.02f, 1, 1.05f));
                    continue;
                }

                if (edge.near)
                    continue;
                bool torch = edge.tile % 2 == 0 && (edge.side % 2 == 0 || Mathf.Abs(edge.tile) != count);
                if (torch && lightSources.Count < 9)
                {
                    Torch(lightSources, w + inn * .02f + Vector3.up * 1.75f, inn);
                    continue;
                }

                var rotation = Quaternion.LookRotation(inn);
                float k = random.Float();
                if (best == 4)
                {
                    PalaceWall(room, lightSources, random, w, inn, rotation, k);
                }
                else if (best == 0)
                {
                    if (k < .22f)
                    {
                        propMesh.Add("banner", w + inn * .06f + Vector3.up * 3.35f, rotation, 1.05f, 1);
                    }
                    else if (k < .36f)
                    {
                        propMesh.Add("root", w + inn * .12f + Vector3.up * 3.6f, rotation, 1.25f, 1);
                    }
                    else if (k < .46f)
                    {
                        propMesh.Add("chain", w + inn * .25f + Vector3.up * 4.3f, rotation, 1, 1);
                    }
                    else if (k < .60f)
                    {
                        propMesh.Add("skulls", w + inn * .55f, rotation * Quaternion.Euler(0, random.FloatBetween(-20, 20), 0), 1.05f);
                    }
                    else if (k < .74f)
                    {
                        propMesh.Add("shroom_small", w + inn * .45f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.4f);
                        Glow(lightSources, w + inn * .5f + Vector3.up * .35f, new Color(.25f, .75f, .8f), 3.2f, .10f);
                    }
                    else if (k < .84f)
                    {
                        propMesh.Add("fern", w + inn * .5f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.1f);
                    }
                    else if (k < .92f)
                    {
                        propMesh.Add("rock_b", w + inn * .5f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.05f);
                    }
                }
                else if (best == 1)
                {
                    if (k < .20f)
                        propMesh.Add("gear", w + inn * .08f + Vector3.up * random.FloatBetween(1.7f, 2.4f),
                            rotation * Quaternion.Euler(0, 0, random.FloatBetween(0, 90)), 1.05f, 1);
                    else if (k < .38f)
                        propMesh.Add("chain", w + inn * .25f + Vector3.up * 4.3f, rotation, 1.1f, 1);
                    else if (k < .56f)
                        propMesh.Add("basalt", w + inn * .55f, rotation * Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.05f);
                    else if (k < .66f)
                        propMesh.Add("anvil", w + inn * .7f, rotation * Quaternion.Euler(0, random.FloatBetween(-50, 50), 0), 1);
                    else if (k < .78f)
                        propMesh.Add("bones", w + inn * .6f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.2f);
                    else if (k < .88f)
                        propMesh.Add("banner", w + inn * .06f + Vector3.up * 3.35f, rotation, 1.05f, 1);
                }
                else
                {
                    if (k < .26f)
                    {
                        propMesh.Add("crystal_big", w + inn * .55f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0),
                            random.FloatBetween(.85f, 1.2f));
                        Glow(lightSources, w + inn * .7f + Vector3.up * .9f, new Color(.35f, .85f, 1.05f), 5, .22f);
                    }
                    else if (k < .48f)
                    {
                        propMesh.Add("crystal_small", w + inn * .45f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.4f);
                        Glow(lightSources, w + inn * .5f + Vector3.up * .4f, new Color(.65f, .4f, 1f), 3.2f, .12f);
                    }
                    else if (k < .66f)
                    {
                        propMesh.Add("rock_a", w + inn * .55f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.05f);
                    }
                    else if (k < .78f)
                    {
                        propMesh.Add("skulls", w + inn * .5f, rotation, 1);
                    }
                    else if (k < .90f)
                    {
                        propMesh.Add("stalactite", w + inn * .4f + Vector3.up * 4.3f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0),
                            1.2f, 1);
                    }
                }
            }
        }

        /// <summary>Light and decoration of a corridor, from p0 to p1. Side points to its right wall.</summary>
        static void DressLink(Corridor corridor, Vector3 startPoint, Vector3 p1, Vector3 side)
        {
            var lightSources = corridor.lights;
            var offset = (p1 - startPoint).normalized;
            float length = (p1 - startPoint).magnitude;
            if (!corridor.secret)
            {
                Torch(lightSources, corridor.middle - offset * (length * .28f) + side * (corridor.Half(length * .22f, 1) - .02f)
                    + Vector3.up * 1.7f, -side, .9f);
                Torch(lightSources, corridor.middle + offset * (length * .28f) - side * (corridor.Half(length * .78f, -1) - .02f)
                    + Vector3.up * 1.7f, side, .9f);
            }
            else
            {
                Glow(lightSources, corridor.middle + Vector3.up * 1.5f, biome.accent * .7f, 6, .1f);
            }
        }

        /// <summary>Beams, chandeliers, icicles and stone teeth under the roof.</summary>
        static void DressRoof(Room room, SeededRandom random)
        {
            float halfWidth = room.HalfWidth;
            float halfHeight = room.HalfHeight;
            var middle = room.center;
            var lightSources = room.lights;
            int best = System.Array.IndexOf(Biome.All, biome);
            if (best == 0 || best == 1)
            {
                for (int i = -1; i <= 1; i++)
                    propMesh.Add("beam", middle + new Vector3(0, 4.02f, i * halfHeight * .55f), Quaternion.identity,
                        new Vector3(halfWidth / 2f, 1.15f, 1.2f), 1);
            }

            if (best == 2)
            {
                for (int i = 0; i < 5; i++)
                    propMesh.Add("stalactite",
                        middle + new Vector3(random.FloatBetween(-halfWidth + 1.5f, halfWidth - 1.5f), 4.9f,
                        random.FloatBetween(-halfHeight + 1.5f, halfHeight - 1.5f)), Quaternion.Euler(0, random.FloatBetween(0, 360), 0),
                        random.FloatBetween(.8f, 1.3f), 1);
            }

            if (best == 4)
            {
                if (room.width >= 7 && room.height >= 7)
                {
                    hallMesh.Add("chandelier", middle + Vector3.up * 3.95f, Quaternion.Euler(0, random.FloatBetween(0, 90), 0), .85f, 1);
                    Glow(lightSources, middle + Vector3.up * 4.05f, biome.torch * .8f, 8, .22f);
                }

                for (int i = 0; i < 6; i++)
                {
                    float floatBetween = random.FloatBetween(-halfWidth + 1.2f, halfWidth - 1.2f);
                    float b = random.FloatBetween(-halfHeight + 1.2f, halfHeight - 1.2f);
                    if (Mathf.Abs(floatBetween) + Mathf.Abs(b) > 2)
                        hallMesh.Add("icicles",
                            middle + new Vector3(floatBetween,
                            4.35f + 1.1f * (1 - floatBetween * floatBetween / halfWidth / halfWidth)
                            * (1 - b * b / halfHeight / halfHeight), b), Quaternion.Euler(0, random.FloatBetween(0, 360), 0),
                            random.FloatBetween(.8f, 1.3f), 1);
                }
            }
        }

        /// <summary>Pots, crates and barrels.</summary>
        static void Breakables(Room room, SeededRandom random)
        {
            float halfWidth = room.HalfWidth;
            float halfHeight = room.HalfHeight;
            var middle = room.center;
            if (room.type != RoomType.Boss && room.type != RoomType.Exit && room.type != RoomType.Challenge && room.type != RoomType.Climb
                && room.type != RoomType.Levers)
            {
                int count = room.Fight || room.type == RoomType.Arena ? random.IntBetween(3, 6) : random.IntBetween(1, 3);
                for (int i = 0; i < count * 3 && room.breakables.Count < count * 2; i++)
                {
                    int sx = random.Chance(.5f) ? 1 : -1;
                    int sz = random.Chance(.5f) ? 1 : -1;
                    var point = middle + new Vector3(sx * (halfWidth - random.FloatBetween(.75f, 2.2f)), 0,
                        sz * (halfHeight - random.FloatBetween(.75f, 2.2f)));
                    if (room.WalkCode(point) != 0 || Mathf.Abs(point.x - middle.x) < 2 || Mathf.Abs(point.z - middle.z) < 2)
                        continue;
                    bool bad = false;
                    foreach (var breakable in room.breakables)
                    {
                        if ((breakable.position - point).sqrMagnitude < .55f)
                            bad = true;
                    }

                    foreach (var trap in room.traps)
                    {
                        if ((trap.position - point).sqrMagnitude < 2)
                            bad = true;
                    }

                    if (Mathf.Abs(point.x - middle.x) > halfWidth - 1 && Mathf.Abs(point.z - middle.z) > halfHeight - 1)
                        bad = true;
                    if (bad)
                        continue;
                    Breakable(room, point, random.Weighted(4, 2, 2) switch
                    {
                        0 => "pot",
                        1 => "crate",
                        _ => "barrel"
                    }, random.FloatBetween(0, 360));
                }
            }
        }

        static readonly string[][] bits =
        {
            new[] { "rubble", "rock_c", "fern", "bones", "shroom_small", "rock_c" },
            new[] { "rubble", "rock_c", "bones", "basalt", "rubble", "rock_c" },
            new[] { "crystal_small", "rubble", "rock_c", "crystal_small", "bones", "rock_c" },
            new[] { "rubble", "rock_c", "rubble", "rock_c", "rubble", "rock_c" },
            new[] { "crystal_small", "rubble", "rock_c", "crystal_small", "rubble", "rock_c" }
        };
        /// <summary>Small stones, bones, plants and crystals on the floor. Only to look at.</summary>
        static void Clutter(Room room, SeededRandom random)
        {
            int best = System.Array.IndexOf(Biome.All, biome);
            int count = room.width * room.height / 4;
            int put = 0;
            for (int i = 0; i < count * 3 && put < count; i++)
            {
                var point = room.center + new Vector3(random.FloatBetween(-room.HalfWidth + .5f, room.HalfWidth - .5f), 0,
                    random.FloatBetween(-room.HalfHeight + .5f, room.HalfHeight - .5f));
                if (room.WalkCode(point) != 0 || NearCell(room, point))
                    continue;
                float edge = Mathf.Min(room.HalfWidth - Mathf.Abs(point.x - room.center.x),
                    room.HalfHeight - Mathf.Abs(point.z - room.center.z));
                if (edge > 1.6f && random.Chance(.55f))
                    continue;
                if (!room.Fight && (point - room.center).magnitude < 2.6f || (point - room.center).magnitude < 1)
                    continue;
                if (edge < 1.8f && (Mathf.Abs(point.x - room.center.x) < 1.7f || Mathf.Abs(point.z - room.center.z) < 1.7f))
                    continue;
                bool bad = false;
                foreach (var trap in room.traps)
                {
                    if ((trap.position - point).Flat().sqrMagnitude < 1.9f)
                        bad = true;
                }

                foreach (var breakable in room.breakables)
                {
                    if ((breakable.position - point).sqrMagnitude < .3f)
                        bad = true;
                }

                if (bad)
                    continue;
                put++;
                string key = bits[best][random.IntBelow(6)];
                float s = key == "basalt" ? random.FloatBetween(.18f, .30f) : key == "fern" ? random.FloatBetween(.28f, .55f)
                    : key == "bones" ? random.FloatBetween(.55f, .9f) : key == "rubble" ? random.FloatBetween(.35f, .7f)
                    : key == "crystal_small" ? random.FloatBetween(.25f, .55f) : random.FloatBetween(.35f, .8f);
                propMesh.Add(key, point, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), s, .7f);
            }
        }
    }
}
