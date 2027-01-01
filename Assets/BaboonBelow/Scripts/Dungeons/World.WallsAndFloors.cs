using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The bones of the dungeon: walls, roofs, tiles and corridors, built from the plans of the rooms.</summary>
    public static partial class World
    {
        const float Lintel = 3.1f;
        const float BarH = 1.95f;
        /// <summary>Finds every piece of wall around the open floor of a room. Decorations, torches and corners go by this list.</summary>
        static void Edges(Room room)
        {
            room.edges.Clear();
            for (int x = 0; x < room.width; x++)
            {
                for (int z = 0; z < room.height; z++)
                {
                    if (room.map[x, z] == 'W')
                        continue;
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int a = x + stepX[direction];
                        int b = z - stepZ[direction];
                        bool rim = a < 0 || b < 0 || a >= room.width || b >= room.height;
                        if (!rim && room.map[a, b] != 'W')
                            continue;
                        var offset = new Vector3(stepX[direction], 0, stepZ[direction]);
                        int i = direction % 2 == 0 ? x - room.width / 2 : z - room.height / 2;
                        bool open = rim && room.link[direction] >= 0;
                        room.edges.Add(new WallEdge { foot = room.TilePos(x, z) + offset, inward = -offset, side = direction, tile = i,
                            door = open && i == 0, near = open && Mathf.Abs(i) == 1 });
                    }
                }
            }
        }

        // ---------- roofs
        /// <summary>How far every corner of a tile is from the next wall. The roof starts at the walls and rises from there.</summary>
        static void Vault(Room room)
        {
            var f = new float[room.width + 1, room.height + 1];
            bool Rim(int x, int z) => room.Stone(x, z) || room.Stone(x - 1, z) || room.Stone(x, z - 1) || room.Stone(x - 1, z - 1);
            var rim = new List<Vector2Int>();
            for (int x = 0; x <= room.width; x++)
            {
                for (int z = 0; z <= room.height; z++)
                {
                    if (Rim(x, z))
                        rim.Add(new Vector2Int(x, z));
                }
            }

            for (int x = 0; x <= room.width; x++)
            {
                for (int z = 0; z <= room.height; z++)
                {
                    int b = 9999;
                    foreach (var cell in rim)
                        b = Mathf.Min(b, (cell.x - x) * (cell.x - x) + (cell.y - z) * (cell.y - z));
                    f[x, z] = Mathf.Sqrt(b);
                }
            }

            room.wallDistance = f;
        }

        static float Rise(Room room, int x, int z)
        {
            float forward = Mathf.Clamp01(room.wallDistance[x, z] / 3);
            return room.vault * forward * (2 - forward);
        }

        /// <summary>How high the roof is over a point. Whatever hangs from the roof starts here.</summary>
        public static float RoofY(Room room, Vector3 point)
        {
            if (room.wallDistance == null)
                Vault(room);
            float clamp = Mathf.Clamp((point.x - room.center.x) * .5f + room.width * .5f, 0, room.width - .001f);
            float b = Mathf.Clamp(room.height * .5f - (point.z - room.center.z) * .5f, 0, room.height - .001f);
            int x = (int)clamp;
            int z = (int)b;
            clamp -= x;
            b -= z;
            return room.ceilingHeight + Mathf.Lerp(Mathf.Lerp(Rise(room, x, z), Rise(room, x + 1, z), clamp),
                Mathf.Lerp(Rise(room, x, z + 1), Rise(room, x + 1, z + 1), clamp), b);
        }

        /// <summary>The ceiling: low at the walls, higher in the middle, and only over open floor.</summary>
        static void Roof(Room room)
        {
            if (OpenToSky(room))
                NightRing(room);
            else if (biome.cut.isRock)
                RockLayer(room, false);
            else
                StoneRoof(room);
        }

        // ---------- walls
        /// <summary>A piece of wall. At both ends, -1 fits into a corner of the room, 1 goes around a corner that sticks out, and 0 ends at a door.</summary>
        static void Wall(LitMeshBuilder mesh, Vector3 start, Vector3 end, Vector3 inn, float y0, float y1, float moss, bool trim = true,
            float e0 = 0, float e1 = 0)
        {
            if (biome.cut.isRock)
                RockWall(mesh, start, end, inn, y0, y1, moss, e0, e1);
            else
                StoneWall(mesh, start, end, inn, y0, y1, moss, trim, e0, e1);
        }

        /// <summary>One straight wall of a room: side d of the tiles a to b in a row or column. A door leaves a gap.</summary>
        static void Strip(Room room, int direction, int line, int a, int b)
        {
            bool ew = direction % 2 == 1;
            int count = ew ? room.height : room.width;
            Vector3 At(int i) => ew ? room.TilePos(line, i) : room.TilePos(i, line);
            bool St(int i) => ew ? room.Stone(line, i) : room.Stone(i, line);
            var offset = new Vector3(stepX[direction], 0, stepZ[direction]);
            var target = ew ? Vector3.back : Vector3.right;
            var startPoint = At(a) + offset - target;
            var p1 = At(b) + offset + target;
            float e0 = St(a - 1) ? -1 : 1;
            float e1 = St(b + 1) ? -1 : 1;
            float up = room.ceilingHeight + room.vault + .5f;
            if (OpenToSky(room))
                Battlements(startPoint, p1, -offset, room.ceilingHeight);
            bool rim = line == (direction == 1 ? room.width - 1 : direction == 2 ? room.height - 1 : 0);
            if (!rim || room.link[direction] < 0 || a > count / 2 || b < count / 2)
            {
                Wall(wallMesh, startPoint, p1, -offset, 0, room.ceilingHeight, 1, true, e0, e1);
                if (rim)
                    AddWallCollider(room, startPoint, p1, offset, 0, up, .6f);
                return;
            }

            var middle = At(count / 2) + offset;
            var m0 = middle - target * 1.5f;
            var m1 = middle + target * 1.5f;
            Wall(wallMesh, startPoint, m0, -offset, 0, room.ceilingHeight, 1, true, e0, 0);
            Wall(wallMesh, m1, p1, -offset, 0, room.ceilingHeight, 1, true, 0, e1);
            Wall(wallMesh, m0, m1, -offset, Lintel, room.ceilingHeight, 1, false);
            AddWallCollider(room, startPoint, m0, offset, 0, up, .6f);
            AddWallCollider(room, m1, p1, offset, 0, up, .6f);
            AddWallCollider(room, m0, m1, offset, Lintel, up, .6f);
        }

        /// <summary>Walls with their doorways, stone blocks, corners and the ceiling.</summary>
        static void Shell(Room room, SeededRandom random)
        {
            for (int direction = 0; direction < 4; direction++)
            {
                bool ew = direction % 2 == 1;
                int nl = ew ? room.width : room.height;
                int na = ew ? room.height : room.width;
                for (int l = 0; l < nl; l++)
                {
                    for (int a = 0; a < na; a++)
                    {
                        bool Face(int i) => i < na && !(ew ? room.Stone(l, i) : room.Stone(i, l))
                            && (ew ? room.Stone(l + stepX[direction], i) : room.Stone(i, l - stepZ[direction]));
                        if (!Face(a))
                            continue;
                        int b = a;
                        while (Face(b + 1))
                            b++;
                        Strip(room, direction, l, a, b);
                        a = b;
                    }
                }
            }

            float up = room.ceilingHeight + room.vault + .15f;
            Rects(room, letter => letter == 'W',
                (middle, x, z) => Helpers.NewBoxCollider(room.root, middle + Vector3.up * (up * .5f - .5f), new Vector3(x, up + 1, z),
                GameConstants.World, "stone"));
            Corners(room, random);
            Roof(room);
            Helpers.NewBoxCollider(room.root, Vector3.up * (up + .2f), new Vector3(room.HalfWidth * 2 + 1, .4f, room.HalfHeight * 2 + 1),
                GameConstants.World, "ceiling");
        }

        /// <summary>Pillars or slanted stones in the corners of a room.</summary>
        static void Corners(Room room, SeededRandom random)
        {
            int best = System.Array.IndexOf(Biome.All, biome);
            int put = 0;
            bool slant = room.type != RoomType.Boss && random.Chance(.3f);
            for (int x = 0; x <= room.width; x++)
            {
                for (int z = 0; z <= room.height; z++)
                {
                    bool stone = room.Stone(x - 1, z - 1);
                    bool ne = room.Stone(x, z - 1);
                    bool sw = room.Stone(x - 1, z);
                    bool se = room.Stone(x, z);
                    if ((stone ? 1 : 0) + (ne ? 1 : 0) + (sw ? 1 : 0) + (se ? 1 : 0) != 3 || put > 11)
                        continue;
                    var i = new Vector3(!ne || !se ? 1 : -1, 0, !stone || !ne ? 1 : -1);
                    var point = room.center + new Vector3(x * 2 - room.HalfWidth, 0, room.HalfHeight - z * 2);
                    bool door = false;
                    for (int direction = 0; direction < 4; direction++)
                    {
                        if (room.link[direction] >= 0
                            && (room.center + new Vector3(stepX[direction] * room.HalfWidth, 0, stepZ[direction] * room.HalfHeight) - point)
                            .Flat().sqrMagnitude < 10)
                            door = true;
                    }

                    if (door)
                        continue;
                    put++;
                    if (slant)
                    {
                        const float L = .92f;
                        var start = point + new Vector3(i.x * L, 0, 0);
                        var end = point + new Vector3(0, 0, i.z * L);
                        var inn = i.normalized;
                        Wall(wallMesh, start - inn * .06f, end - inn * .06f, inn, 0, room.ceilingHeight + .25f, 1);
                        var boxCollider = Helpers.NewBoxCollider(room.root,
                            (start + end) * .5f - inn * .41f - room.center + Vector3.up * room.ceilingHeight * .5f,
                            new Vector3(1.5f, room.ceilingHeight, .6f), GameConstants.World, "corner");
                        boxCollider.transform.rotation = Quaternion.LookRotation(inn);
                    }
                    else
                    {
                        if (best == 4)
                            Solid(room, "column", point + i * .28f, Quaternion.identity, new Vector3(.86f, .90f * room.ceilingHeight / 4.4f, .86f));
                        else
                            Pillar(point + i * .22f, .33f, room.ceilingHeight + .1f);
                    }
                }
            }
        }

        /// <summary>Puts tiles of the same kind together to as few rectangles as possible. Gives the middle and the size in meters.</summary>
        static void Rects(Room room, System.Func<char, bool> take, System.Action<Vector3, float, float> put)
        {
            var done = new bool[room.width, room.height];
            bool Ok(int x, int z) => x < room.width && z < room.height && !done[x, z] && take(room.map[x, z]);
            for (int z = 0; z < room.height; z++)
            {
                for (int x = 0; x < room.width; x++)
                {
                    if (!Ok(x, z))
                        continue;
                    int x1 = x;
                    int z1 = z;
                    while (Ok(x1 + 1, z))
                        x1++;
                    for (bool ok = true; ok;)
                    {
                        for (int i = x; i <= x1 && ok; i++)
                            ok = Ok(i, z1 + 1);
                        if (ok)
                            z1++;
                    }

                    for (int i = x; i <= x1; i++)
                    {
                        for (int j = z; j <= z1; j++)
                            done[i, j] = true;
                    }

                    put((room.TilePos(x, z) + room.TilePos(x1, z1)) * .5f - room.center, (x1 - x + 1) * 2, (z1 - z + 1) * 2);
                }
            }
        }

        /// <summary>The floor you stand on. Pits stay open, and the way down has a lid of its own.</summary>
        static void FloorBoxes(Room room)
        {
            Rects(room, letter => !Deep(letter) && letter != 'X',
                (middle, x, z) => Helpers.NewBoxCollider(room.root, middle + Vector3.down * .5f, new Vector3(x, 1, z), GameConstants.World,
                "floor"));
            Rects(room, letter => letter == 'X',
                (middle, x, z) => room.plugCol = Helpers.NewBoxCollider(room.root, middle + Vector3.down * .5f, new Vector3(2, 1, 2),
                GameConstants.World, "lid"));
        }

        /// <summary>A pillar that carries the roof, the way this world builds them.</summary>
        static void Pillar(Vector3 foot, float radius, float height)
        {
            if (biome.cut.isRock)
                RockPillar(wallMesh, foot, radius, height);
            else
                DrumPillar(wallMesh, foot, radius, height);
        }

        // ---------- corridors
        /// <summary>A flat piece of floor or roof. Its rows run along the corridor.</summary>
        static void HallSlab(LitMeshBuilder mesh, Vector3 corner, float width, float depth, bool alongX, bool floor, System.Func<Vector3, float> shade)
        {
            if (biome.cut.isRock)
                RockSlab(mesh, corner, width, depth, floor, shade);
            else
                Slabs(mesh, (along, across) => corner + (alongX ? new Vector3(along, 0, across) : new Vector3(across, 0, along)), 0,
                    alongX ? width : depth, 0, alongX ? depth : width, PlaceNumber(corner) + (floor ? 1 : 2), floor, shade);
        }

        /// <summary>The corner between the side wall of a part and the next part: 1 sticks out into the hallway, -1 goes back into a corner, and 0 is a door or a wall that simply goes on.</summary>
        static float CornerAt(Corridor corridor, int part, int step, bool left)
        {
            int other = part + step;
            if (other < 0 || other >= corridor.parts.Count)
                return 0;
            float mine = left ? corridor.parts[part].leftWidth : corridor.parts[part].rightWidth;
            float next = left ? corridor.parts[other].leftWidth : corridor.parts[other].rightWidth;
            return Mathf.Abs(next - mine) < .01f ? 0 : next > mine ? 1 : -1;
        }

        /// <summary>Floor, walls and roof of a corridor, piece by piece. Pits have a bridge in the middle.</summary>
        static void HallShell(Corridor corridor, Vector3 startPoint, Vector3 offset, Vector3 side)
        {
            const float lintel = Lintel;
            bool ew = corridor.direction == 1;
            float most = 1.5f;
            float len = 0;
            foreach (var corridorPart in corridor.parts)
            {
                most = Mathf.Max(most, Mathf.Max(corridorPart.leftWidth, corridorPart.rightWidth));
                len = corridorPart.end;
            }

            for (int i = 0; i < corridor.parts.Count; i++)
            {
                var corridorPart = corridor.parts[i];
                float n = corridorPart.end - corridorPart.start;
                var m = startPoint + offset * ((corridorPart.start + corridorPart.end) * .5f);
                var u = m + side * ((corridorPart.rightWidth - corridorPart.leftWidth) * .5f);
                Vector3 At(float s, float width) => startPoint + offset * s + side * width;
                Vector3 Size(float a, float y, float width) => ew ? new Vector3(a, y, width) : new Vector3(width, y, a);
                float wx = ew ? n : corridorPart.leftWidth + corridorPart.rightWidth;
                float wz = ew ? corridorPart.leftWidth + corridorPart.rightWidth : n;
                float Dark_(Vector3 vector)
                {
                    float width = Vector3.Dot(vector - m, side);
                    return Mathf.Lerp(.55f, 1,
                        Mathf.Clamp01(Mathf.Min(width + corridorPart.leftWidth, corridorPart.rightWidth - width) / .9f));
                }

                Wall(wallMesh, At(corridorPart.start, -corridorPart.leftWidth), At(corridorPart.end, -corridorPart.leftWidth), side, 0,
                    lintel, 1, false, CornerAt(corridor, i, -1, true), CornerAt(corridor, i, 1, true));
                Wall(wallMesh, At(corridorPart.start, corridorPart.rightWidth), At(corridorPart.end, corridorPart.rightWidth), -side, 0,
                    lintel, 1, false, CornerAt(corridor, i, -1, false), CornerAt(corridor, i, 1, false));
                for (int k = -1; k <= 1; k += 2)
                {
                    float width = k < 0 ? corridorPart.leftWidth : corridorPart.rightWidth;
                    Helpers.NewBoxCollider(corridor.root, At((corridorPart.start + corridorPart.end) * .5f, k * (width + most + .6f) * .5f)
                        + Vector3.up * lintel * .5f - corridor.middle, Size(n, lintel, most + .6f - width), GameConstants.World, "wall");
                    if (i + 1 == corridor.parts.Count)
                        continue;
                    var next = corridor.parts[i + 1];
                    float v = k < 0 ? next.leftWidth : next.rightWidth;
                    if (Mathf.Abs(v - width) > .01f)
                        Wall(wallMesh, At(corridorPart.end, k * width), At(corridorPart.end, k * v), v > width ? offset : -offset, 0,
                            lintel, 1, false, v > width ? 1 : -1, v > width ? -1 : 1);
                }

                HallSlab(wallMesh, u + new Vector3(-wx * .5f, lintel, -wz * .5f), wx, wz, ew, false, Dark_);
                if (!corridorPart.pit)
                {
                    HallSlab(floorMesh, u - new Vector3(wx * .5f, 0, wz * .5f), wx, wz, ew, true, Dark_);
                    Helpers.NewBoxCollider(corridor.root, u - corridor.middle + Vector3.down * .5f, new Vector3(wx, 1, wz),
                        GameConstants.World, "floor");
                    continue;
                }

                // the pit goes down between the walls, and the bridge keeps the way safe
                float bot = lava ? -1.2f : -4;
                Sink(corridor.root, At(corridorPart.start, -corridorPart.leftWidth), At(corridorPart.end, -corridorPart.leftWidth), side,
                    bot);
                Sink(corridor.root, At(corridorPart.start, corridorPart.rightWidth), At(corridorPart.end, corridorPart.rightWidth), -side,
                    bot);
                Sink(corridor.root, At(corridorPart.start, -corridorPart.leftWidth), At(corridorPart.start, corridorPart.rightWidth),
                    offset, bot);
                Sink(corridor.root, At(corridorPart.end, -corridorPart.leftWidth), At(corridorPart.end, corridorPart.rightWidth), -offset,
                    bot);
                for (float s = corridorPart.start + 1; s < corridorPart.end; s += 2)
                    Bridge(corridor.root, At(s, 0), ew);
                var created = Helpers.NewObject(lava ? "lava" : "dark", corridor.root, MeshShapes.Disc, lava ? lavaM : Dark);
                created.transform.position = u + Vector3.up * (lava ? -.42f : -3.9f);
                created.transform.localScale = new Vector3(wx, 1, wz);
                if (lava)
                    corridor.lights.Add(new LightSource(u + Vector3.up * .1f, new Color(1.0f, .36f, .08f), 4.2f));
            }

            Helpers.NewBoxCollider(corridor.root, startPoint + offset * len * .5f - corridor.middle + Vector3.up * (lintel + .25f),
                ew ? new Vector3(len, .5f, most * 2 + 1.2f) : new Vector3(most * 2 + 1.2f, .5f, len), GameConstants.World, "ceiling");
        }

    }
}
