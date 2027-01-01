using UnityEngine;

namespace BB
{
    /// <summary>Makes up new room shapes, so that every floor is different.</summary>
    public static partial class World
    {
        /// <summary>Makes up a room: a shape, then pillars, blocks, pits and traps in a pattern. Returns null when the idea did not work out.</summary>
        static char[, ] Invent(SeededRandom random, int size, int level)
        {
            int[] dim = size == 0 ? new[] { 7, 7, 9, 5, 7, 5 }

            : size == 1 ? new[] { 9, 9, 9, 7, 11, 5, 11, 7 }

            : size == 2 ? new[] { 11, 9, 11, 11, 13, 7, 13, 9 }

            : new[] { 13, 11, 13, 13, 15, 9 };
            int i = random.IntBelow(dim.Length / 2) * 2;
            int width = dim[i];
            int height = dim[i + 1];
            if (random.Chance(.5f))
                (width, height) = (height, width);
            var map = Plain(width, height);
            int a = width / 2;
            int b = height / 2;
            int intBelow = random.IntBelow(4);
            int open = 0;
            int free = 0;
            // sym 0 and 1: mirrored both ways, 2: mirrored once, 3: turned by half. The tiles at the doors always stay free
            void Set(int x, int z, char letter)
            {
                for (int t = 0; t < 4; t++)
                {
                    if (t != 0 && (intBelow == 2 && t != 1 || intBelow == 3 && t != 3))
                        continue;
                    int u = (t & 1) != 0 ? width - 1 - x : x;
                    int v = (t & 2) != 0 ? height - 1 - z : z;
                    if (u < 0 || v < 0 || u >= width || v >= height || map[u, v] != '.' || (v == 0 || v == height - 1)
                        && Mathf.Abs(u - a) < 2 || (u == 0 || u == width - 1) && Mathf.Abs(v - b) < 2)
                        continue;
                    map[u, v] = letter;
                }
            }

            switch (random.IntBelow(8))
            {
                case 1:
                {
                    int u = 1 + random.IntBelow(a - 1);
                    int v = 1 + random.IntBelow(b - 1);
                    for (int x = 0; x < u; x++)
                    {
                        for (int z = 0; z < v; z++)
                            Set(x, z, 'W');
                    }

                    break;
                } // cut corners

                case 2:
                {
                    int u = 2 + random.IntBelow(Mathf.Min(a, b) - 1);
                    for (int x = 0; x < u; x++)
                    {
                        for (int z = 0; x + z < u; z++)
                        {
                            if (x < a - 1 && z < b - 1)
                                Set(x, z, 'W');
                        }
                    }

                    break;
                } // slanted corners

                case 3:
                {
                    int u = 1 + random.IntBelow(Mathf.Max(1, a - 2));
                    Set(u, 0, 'W');
                    if (height > 7)
                        Set(u, 1, 'W');
                    if (random.Chance(.5f))
                        Set(0, 1 + random.IntBelow(Mathf.Max(1, b - 2)), 'W');
                    break;
                } // short walls that make bays

                case 4:
                    if (a > 3 && b > 3)
                    {
                        int u = random.IntBelow(a - 2);
                        int v = random.IntBelow(b - 2);
                        for (int x = a - u; x <= a; x++)
                        {
                            for (int z = b - v; z <= b; z++)
                            {
                                Set(x, z, 'W');
                                Set(x, height - 1 - z, 'W');
                                Set(width - 1 - x, z, 'W');
                            }
                        }
                    }

                    break; // a block of stone in the middle
                case 5:
                    if (a > 3)
                    {
                        int u = Mathf.Min(1, a - 3);
                        int v = b > 3 ? Mathf.Min(1, b - 3) : 0;
                        for (int x = 0; x <= u; x++)
                        {
                            for (int z = 0; z <= v; z++)
                                Set(1 + x, 1 + z, 'W');
                        }
                    }

                    break; // four thick piers
                case 6:
                    if (a > 3)
                    {
                        for (int z = 0; z < b - 1; z++)
                            Set(a - 2, z, 'W');
                    }

                    break; // chambers next to each other
            }

            string all = level == 0 ? "##BbbLoyi" : level == 1 ? "#BbLoy~~^v" : level == 2 ? "#BbY~~~^vA" : "#Bo~~^^vvAA";
            int count = 1 + random.IntBelow(2) + width * height / (intBelow < 2 ? 34 : 22);
            for (int t = 0; t < count; t++)
            {
                char letter = all[random.IntBelow(all.Length)];
                int x = random.IntBelow(intBelow == 3 ? width : a + 1);
                int z = random.IntBelow(intBelow == 2 ? height : b + 1);
                if (letter == 'y' || letter == 'Y')
                {
                    if (random.Chance(.5f))
                        x = 0;
                    else
                        z = 0;
                }

                Set(x, z, letter);
                if (letter == '~' && random.Chance(.7f))
                {
                    Set(x + 1, z, letter);
                    Set(x, z + 1, letter);
                    if (random.Chance(.6f))
                        Set(x + 1, z + 1, letter);
                }

                if (letter == 'B' && random.Chance(.6f))
                    Set(x, z + 1, 'b');
                if (letter == '#' && random.Chance(.3f) && x > 1)
                    Set(x - 2, z, letter);
            }

            foreach (char letter in map)
            {
                if (letter != 'W')
                    open++;
                if (NavOf(letter) == 0)
                    free++;
            }

            return free * 100 < open * 58 || open * 100 < width * height * 55 || !Fits(map, 15) ? null : map;
        }

        /// <summary>Gives a room its shape. It depends on what is in the room, where its doors are and how deep we are.</summary>
        static void Shape(Room room, int floor)
        {
            var random = new SeededRandom(room.seed);
            int need = 0;
            int doors = 0;
            for (int direction = 0; direction < 4; direction++)
            {
                if (room.link[direction] >= 0)
                {
                    need |= 1 << direction;
                    doors++;
                }
            }

            var bossKind = DungeonRun.BossKind(floor);
            room.map = null;
            char letter = room.type switch
            {
                RoomType.Combat or RoomType.Elite => 'f',
                RoomType.Start => 'S',
                RoomType.Exit => 'e',
                RoomType.Shop => 's',
                RoomType.Levers or RoomType.Smith => 'm',
                RoomType.Climb => 't',
                RoomType.Arena => 'a',
                RoomType.Captive => 'p',
                RoomType.Challenge or RoomType.Idol => 'r',
                RoomType.Boss => bossKind == EnemyKind.Mossjaw ? '1' : bossKind == EnemyKind.Magmaw ? '2' : bossKind == EnemyKind.Widow
                ? '4' : '3',
                _ => 'c'
            };
            if (letter == 'f')
            {
                int level = floor == 0 ? room.depth > 1 && random.Chance(.3f) ? 1 : 0 : Mathf.Min(3, 1 + floor / 2);
                int sz = room.size;
                if (random.Chance(.45f))
                    level = random.IntBelow(level + 1);
                if (sz < 0)
                    sz = floor == 0 && room.depth <= 1 ? 0 : sizes == 1 ? 1 + random.Weighted(2, 4, 1) : sizes == 2 ? random.Weighted(6, 3)
                        : random.Weighted(3, 5, 2.5f);
                if (random.Chance(.32f))
                {
                    for (int t = 0; t < 8 && room.map == null; t++)
                        room.map = Invent(random, sz, level);
                }

                if (room.map != null)
                    madeRooms++;
                else
                    room.map = Take(random, letter, need, level, sz);
            }
            else
            {
                room.map = Take(random, letter, need, letter == 'S' && (doors > 2 || room.size > 0) ? 1 : 0, room.type == RoomType.Secret
                    ? 0 : -1);
            }

            if (room.map == null)
            {
                plainRooms++;
                room.map = Plain(7, 7);
            }

            room.width = room.map.GetLength(0);
            room.height = room.map.GetLength(1);
            if (CurseRules.Traps && room.Fight && room.type != RoomType.Boss)
            {
                for (int i = 0; i < 3; i++)
                {
                    int x = 1 + random.IntBelow(room.width - 2);
                    int z = 1 + random.IntBelow(room.height - 2);
                    if (room.map[x, z] == '.' && x != room.width / 2 && z != room.height / 2)
                        room.map[x, z] = random.Chance(.5f) ? '^' : 'v';
                }
            }

            room.open = 0;
            bool axe = false;
            bool tower = false;
            foreach (char c in room.map)
            {
                if (c != 'W')
                    room.open++;
                if (c == 'A' || c == 'i')
                    axe = true;
                if (c == 'C')
                    tower = true;
            }

            // small rooms are low, big halls are high, and what hangs from the roof needs its space
            int sizeOf = SizeOf(room.open);
            float lo = room.type == RoomType.Boss ? 5.4f : tower ? 4.8f
                : Mathf.Max(axe ? 4.4f : 0, sizeOf == 0 ? 3.6f : sizeOf == 1 ? 3.8f : sizeOf == 2 ? 4.6f : 5.4f);
            float hi = Mathf.Max(lo + .4f, sizeOf == 0 ? 4.6f : sizeOf == 1 ? 5.4f : 6.4f);
            room.ceilingHeight = Tall ? Mathf.Round(random.FloatBetween(lo, hi) * 5) / 5 : room.type == RoomType.Boss ? BossWalls : GameConstants.WallH;
            room.vault = random.Weighted(1, 4, 1.5f) switch
            {
                0 => .15f,
                1 => 1.1f,
                _ => 1.6f
            };
            room.wallDistance = null;
        }

    }
}
