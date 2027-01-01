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
            bigPiece = false;
            foreach (var edge in room.edges)
            {
                var w = edge.foot;
                var inn = edge.inward;
                int count = (edge.side % 2 == 0 ? room.width : room.height) / 2;
                if (edge.door)
                {
                    Doorway(room, edge);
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
                if (best == 0)
                    CryptWall(lightSources, random, w, inn, rotation, k);
                else if (best == 1)
                    ForgeWall(random, w, inn, rotation, k);
                else if (best == 2)
                    MineWall(lightSources, random, w, inn, rotation, k);
                else
                    PalaceWall(room, lightSources, random, w, inn, rotation, k);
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
                // the open door needs the first meter and a half of the wall
                float away = Mathf.Min(Mathf.Max(length * .28f, 1.66f), length * .5f - .3f);
                Torch(lightSources, corridor.middle - offset * away + side * (corridor.Half(length * .5f - away, 1) - .02f)
                    + Vector3.up * 1.7f, -side, .9f);
                Torch(lightSources, corridor.middle + offset * away - side * (corridor.Half(length * .5f + away, -1) - .02f)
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
            if (best <= 2 && !OpenToSky(room))
                RoofBeams(room);
            if (best is 1 or 2 && room.type == RoomType.Boss)
                HallLights(room);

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
            new[] { "stones_loose", "rock_c", "fern", "rubble", "fern", "stones_loose" },
            new[] { "rubble", "stones_loose", "stones_loose", "basalt", "rubble", "stones_loose" },
            new[] { "crystal_small", "rubble", "stones_loose", "boulder", "stones_loose", "rubble" },
            new[] { "rubble", "rock_c", "rubble", "rock_c", "rubble", "rock_c" },
            new[] { "rubble", "stones_loose", "boulder", "stones_loose", "rubble", "stones_loose" }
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
                    : key == "bones" ? random.FloatBetween(.55f, .9f) : key == "rubble" ? random.FloatBetween(.35f, .7f) : key == "boulder" ? random.FloatBetween(.30f, .5f) : key == "stones_loose" ? random.FloatBetween(.55f, 1.0f)
                    : key == "crystal_small" ? random.FloatBetween(.25f, .55f) : random.FloatBetween(.35f, .8f);
                Batch(key).Add(key, point, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), s, .7f);
            }
        }
    }
}
