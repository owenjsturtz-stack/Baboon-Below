using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Turns the plan of a floor into rooms, walls and doors.</summary>
    public static partial class World
    {
        /// <summary>Puts the rooms of a floor on squared paper. Every kind of floor has its own way.</summary>
        static void Draw(SeededRandom random, int total)
        {
            int turn = random.IntBelow(8);
            Vector2Int C(int x, int row)
            {
                if ((turn & 1) != 0)
                    x = -x;
                if ((turn & 2) != 0)
                    row = -row;
                return (turn & 4) != 0 ? new Vector2Int(row, x) : new Vector2Int(x, row);
            }

            Room Go(int x, int row, Room from) => NewRoom(random, C(x, row), from);
            switch (style)
            {
                case Snake:
                {
                    int count = total - 2 - random.IntBelow(2);
                    int x = 0;
                    int y = 0;
                    int way = 1;
                    var room = Go(0, 0, null);
                    while (rooms.Count < count && y < 6)
                    {
                        int run = 1 + random.IntBelow(3);
                        int up = random.Chance(.3f) ? 2 : 1;
                        for (; run > 0 && rooms.Count < count; run--)
                            room = Go(x += way, y, room);
                        for (; up > 0 && rooms.Count < count; up--)
                            room = Go(x, ++y, room);
                        way = -way;
                    }

                    tip = room;
                    break;
                }

                case Ring:
                {
                    var s = total > 11 ? Go(0, -2, null) : null;
                    int[] rx = { 0, 1, 1, 1, 0, -1, -1, -1 };
                    int[] ry = { -1, -1, 0, 1, 1, 1, 0, -1 };
                    var ring = new Room[8];
                    int gap = random.Chance(.4f) ? 1 + random.IntBelow(6) : -1;
                    for (int i = 0; i < 8; i++)
                        ring[i] = Go(rx[i], ry[i], i == 0 ? s : ring[i - 1]);
                    Join(ring[7], ring[0]);
                    int k = random.Chance(.5f) ? 0 : 2;
                    var m = Go(0, 0, ring[k]);
                    if (random.Chance(.8f))
                        Join(m, ring[k + 4]);
                    m.size = 3;
                    if (gap > 0)
                    {
                        var roomA = ring[gap];
                        var roomB = ring[gap + 1];
                        int direction = DirectionTo(roomA.cell, roomB.cell);
                        roomA.link[direction] = -1;
                        roomB.link[(direction + 2) & 3] = -1;
                    }

                    int intBelow = random.IntBelow(3);
                    tip = intBelow == 0 ? Go(0, 2, ring[4]) : intBelow == 1 ? Go(2, 1, ring[3]) : Go(-2, 1, ring[5]);
                    break;
                }

                case Hub:
                {
                    Room h = null;
                    int count = random.Chance(.35f) ? 0 : 1 + random.IntBelow(2);
                    for (int i = count; i >= 0; i--)
                        h = Go(0, -i, h);
                    h.size = count == 0 ? 1 : 2 + random.IntBelow(2);
                    var arm = new List<(Room q, int d)>();
                    for (int direction = 0; direction < 4; direction++)
                    {
                        var c = h.cell + new Vector2Int(stepX[direction], stepZ[direction]);
                        if (!used.ContainsKey(c))
                            arm.Add((NewRoom(random, c, h), direction));
                    }

                    for (int t = 0; t < 900 && rooms.Count < total; t++)
                    {
                        int i = random.Chance(.35f) ? 0 : random.IntBelow(arm.Count);
                        int direction = random.Chance(.55f) ? arm[i].d : random.IntBelow(4);
                        var c = arm[i].q.cell + new Vector2Int(stepX[direction], stepZ[direction]);
                        if (used.ContainsKey(c) || Crowd(c) > 1 || Mathf.Abs(c.x - h.cell.x) > 4 || Mathf.Abs(c.y - h.cell.y) > 4)
                            continue;
                        arm[i] = (NewRoom(random, c, arm[i].q), direction);
                    }

                    break;
                }

                case Maze:
                {
                    int width = total > 12 ? 4 : random.Chance(.4f) ? 5 : 4;
                    int height = total > 12 ? 4 : 3;
                    var l = new List<(int x, int y, Room q)>
                    {
                        (0, 0, Go(0, 0, null))
                    };
                    while (rooms.Count < total && l.Count > 0)
                    {
                        var(x, y, otherRoom) = l[l.Count - 1];
                        int d0 = random.IntBelow(4);
                        int k = 0;
                        for (; k < 4; k++)
                        {
                            int direction = d0 + k & 3;
                            int a = x + stepX[direction];
                            int b = y + stepZ[direction];
                            if (a < 0 || b < 0 || a >= width || b >= height || used.ContainsKey(C(a, b)))
                                continue;
                            l.Add((a, b, Go(a, b, otherRoom)));
                            break;
                        }

                        if (k == 4)
                            l.RemoveAt(l.Count - 1);
                    }

                    break;
                }

                case Wings:
                {
                    var s = Go(0, 0, null);
                    int far = random.Chance(.5f) ? 1 : -1;
                    for (int g = -1; g < 2; g += 2)
                    {
                        var roomA = Go(g, 0, s);
                        var roomB = Go(2 * g, 0, roomA);
                        var c = Go(2 * g, 1, roomB);
                        if (random.Chance(.7f))
                        {
                            var d = Go(g, 1, c);
                            Join(d, roomA);
                        }

                        if (g == far)
                            tip = random.Chance(.5f) ? Go(2 * g, 2, c) : Go(3 * g, 1, c);
                    }

                    break;
                }

                case Spine:
                {
                    int count = total > 12 ? 6 : 5;
                    Room room = null;
                    var l = new List<Room>();
                    for (int i = 0; i < count; i++)
                        l.Add(room = Go(i, 0, room));
                    tip = room;
                    var slot = new List<int>();
                    for (int i = 1; i < count - 1; i++)
                    {
                        slot.Add(i);
                        slot.Add(-i);
                    }

                    random.Shuffle(slot);
                    foreach (int i in slot)
                    {
                        if (rooms.Count >= total)
                            break;
                        int x = Mathf.Abs(i);
                        int y = i > 0 ? 1 : -1;
                        var roomA = Go(x, y, l[x]);
                        if (rooms.Count < total && random.Chance(.35f))
                            Go(x, 2 * y, roomA);
                    }

                    break;
                }

                case Eight:
                {
                    var roomA = Go(0, 0, total > 11 ? Go(-1, 0, null) : null);
                    var roomB = Go(1, 0, roomA);
                    var m = Go(1, 1, roomB);
                    Join(Go(0, 1, m), roomA);
                    m.size = 2;
                    var e = Go(2, 1, m);
                    var f = Go(2, 2, e);
                    Join(Go(1, 2, f), m);
                    tip = random.Chance(.5f) ? Go(3, 2, f) : Go(2, 3, f);
                    break;
                }

                default:
                    NewRoom(random, Vector2Int.zero, null);
                    break;
            }

            for (int t = 0; t < 40 && rooms.Count < total; t++)
                Twig(random);
        }

        // ---------- where the rooms stand
        /// <summary>First every row and column gets plenty of space. Then the floor is pulled together, corridor by corridor, until each one has the length it wants or something is in the way. Rooms with a door between them stay in line. All numbers are meters.</summary>
        static void Place(SeededRandom random)
        {
            int count = rooms.Count;
            var p = new[] { new int[count], new int[count] };
            int Half(int ax, Room room) => ax == 0 ? room.width : room.height;
            int At(int ax, Room room) => ax == 0 ? room.cell.x : room.cell.y;
            for (int ax = 0; ax < 2; ax++)
            {
                int at = 0;
                int before = 0;
                for (int c = ax == 0 ? cellLo.x : cellLo.y; c <= (ax == 0 ? cellHi.x : cellHi.y); c++)
                {
                    int big = 0;
                    foreach (var room in rooms)
                    {
                        if (At(ax, room) == c)
                            big = Mathf.Max(big, Half(ax, room));
                    }

                    at += before + big + 13;
                    before = big;
                    foreach (var room in rooms)
                    {
                        if (At(ax, room) == c)
                            p[ax][room.id] = at;
                    }
                }
            }

            int Ax(Corridor corridor) => corridor.direction == 1 ? 0 : 1;
            int Len(Corridor corridor)
            {
                int ax = Ax(corridor);
                return p[ax][corridor.roomB.id] - p[ax][corridor.roomA.id] - Half(ax, corridor.roomA) - Half(ax, corridor.roomB);
            }

            // the ground of a corridor, with space for niches: twice its middle and twice its half size
            void Lane(Corridor corridor, out int x, out int z, out int w, out int h)
            {
                int ax = Ax(corridor);
                int length = Len(corridor);
                int s = 2 * (p[ax][corridor.roomA.id] + Half(ax, corridor.roomA)) + length;
                int o = 2 * p[1 - ax][corridor.roomA.id];
                x = ax == 0 ? s : o;
                z = ax == 0 ? o : s;
                w = ax == 0 ? length : 6;
                h = ax == 0 ? 6 : length;
            }

            bool Hit(Room firstRoom, Room secondRoom) => Mathf.Abs(p[0][firstRoom.id] - p[0][secondRoom.id]) < firstRoom.width
                + secondRoom.width + 4 && Mathf.Abs(p[1][firstRoom.id] - p[1][secondRoom.id]) < firstRoom.height + secondRoom.height + 4;
            bool Linked(Room firstRoom, Room secondRoom)
            {
                foreach (int k in firstRoom.link)
                {
                    if (k == secondRoom.id)
                        return true;
                }

                return false;
            }

            bool Crossed()
            {
                for (int i = 0; i < links.Count; i++)
                {
                    var corridor = links[i];
                    Lane(corridor, out int x, out int z, out int w, out int h);
                    foreach (var room in rooms)
                    {
                        if (room != corridor.roomA && room != corridor.roomB && Mathf.Abs(x - 2 * p[0][room.id]) < w + 2 * room.width + 3
                            && Mathf.Abs(z - 2 * p[1][room.id]) < h + 2 * room.height + 3)
                            return true;
                    }

                    for (int j = 0; j < i; j++)
                    {
                        Lane(links[j], out int a, out int b, out int c, out int d);
                        if (Mathf.Abs(x - a) < w + c + 2 && Mathf.Abs(z - b) < h + d + 2)
                            return true;
                    }
                }

                return false;
            }

            var go = new bool[count];
            var todo = new List<Room>();
            bool Pull(Corridor corridor)
            {
                int ax = Ax(corridor);
                int i = 0;
                System.Array.Clear(go, 0, count);
                todo.Clear();
                go[corridor.roomB.id] = true;
                todo.Add(corridor.roomB);
                while (true)
                {
                    for (; i < todo.Count; i++)
                    {
                        var room = todo[i];
                        foreach (var k in room.links)
                        {
                            var otherRoom = k.Other(room);
                            if (go[otherRoom.id] || Ax(k) == ax && k.roomB == room && Len(k) > 3)
                                continue;
                            if (otherRoom == corridor.roomA)
                                return false;
                            go[otherRoom.id] = true;
                            todo.Add(otherRoom);
                        }
                    }

                    foreach (var room in todo)
                        p[ax][room.id]--;
                    Room bad = null;
                    foreach (var room in todo)
                    {
                        foreach (var otherRoom in rooms)
                        {
                            if (!go[otherRoom.id] && Hit(room, otherRoom) && !Linked(room, otherRoom))
                            {
                                bad = otherRoom;
                                break;
                            }
                        }

                        if (bad != null)
                            break;
                    }

                    if (bad == null && !Crossed())
                        return true;
                    foreach (var room in todo)
                        p[ax][room.id]++;
                    if (bad == null || bad == corridor.roomA)
                        return false;
                    go[bad.id] = true;
                    todo.Add(bad);
                }
            }

            foreach (var corridor in links)
                corridor.want = corridor.secret ? 3 + random.IntBelow(2) : random.Weighted(sizes == 3 ? 1 : 3, 4, sizes == 3 ? 6 : 3) switch
                {
                    0 => 3 + random.IntBelow(2),
                    1 => 5 + random.IntBelow(3),
                    _ => 8 + random.IntBelow(5)};
            for (int t = 0; t < 3; t++)
            {
                foreach (var corridor in links)
                {
                    while (Len(corridor) > corridor.want && Pull(corridor))
                    {
                    }
                }
            }

            foreach (var room in rooms)
                room.center = new Vector3(p[0][room.id] - p[0][0], 0, p[1][room.id] - p[1][0]);
        }

        /// <summary>Gives a corridor its shape: straight, with niches, a wide hall, or a bridge over a pit. The ends and the door in the middle always stay narrow.</summary>
        static void Hallway(Corridor corridor)
        {
            var random = new SeededRandom(corridor.roomA.seed * 3 + corridor.roomB.seed * 5 + 11);
            float len = corridor.direction == 1 ? corridor.roomB.center.x - corridor.roomA.center.x - corridor.roomA.HalfWidth
                - corridor.roomB.HalfWidth : corridor.roomB.center.z - corridor.roomA.center.z - corridor.roomA.HalfHeight
                - corridor.roomB.HalfHeight;
            float m = len * .5f;
            corridor.parts.Clear();
            corridor.kind = corridor.secret || len < 6 ? 0 : len < 8 ? random.Weighted(3, 3, 2) : random.Weighted(2, 3, 2.5f, 3.5f);
            void P(float a, float b, float lf, float rt, bool pit = false)
            {
                if (b - a < .05f)
                    return;
                int k = corridor.parts.Count - 1;
                if (k >= 0 && !pit && !corridor.parts[k].pit && corridor.parts[k].leftWidth == lf && corridor.parts[k].rightWidth == rt)
                {
                    var corridorPart = corridor.parts[k];
                    corridorPart.end = b;
                    corridor.parts[k] = corridorPart;
                }
                else
                {
                    corridor.parts.Add(new CorridorPart { start = a, end = b, leftWidth = lf, rightWidth = rt, pit = pit });
                }
            }

            const float N = 1.5f;
            const float E = .8f;
            if (corridor.kind == 0)
            {
                P(0, len, N, N);
                return;
            }

            int both = random.IntBelow(3);
            float wide = corridor.kind == 3 && random.Chance(.4f) ? N : 2.6f;
            P(0, E, N, N);
            for (int height = 0; height < 2; height++)
            {
                float a = height == 0 ? E : m + E;
                float b = height == 0 ? m - E : len - E;
                float c = (a + b) * .5f;
                bool on = both == 2 || both == height;
                if (!on)
                {
                    P(a, b, N, N);
                }
                else if (corridor.kind == 1)
                {
                    float s = Mathf.Min(1.2f, (b - a) * .5f);
                    bool left = random.Chance(.5f);
                    P(a, c - s, N, N);
                    P(c - s, c + s, left ? 2.8f : N, left ? N : 2.8f);
                    P(c + s, b, N, N);
                }
                else if (corridor.kind == 2)
                {
                    P(a, b, wide, wide);
                }
                else
                {
                    float s = b - a > 5 ? 2 : 1;
                    P(a, c - s, wide, wide);
                    P(c - s, c + s, wide, wide, true);
                    P(c + s, b, wide, wide);
                }

                if (height == 0)
                    P(m - E, m + E, N, N);
            }

            P(len - E, len, N, N);
        }
    }
}
