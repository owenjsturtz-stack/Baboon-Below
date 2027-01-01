using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The map of a floor: which rooms there are, how they hang together and where they stand. Everything here comes from the seed and uses whole numbers, so every headset gets the same floor.</summary>
    public static partial class World
    {
        const int Branches = 0;
        const int Snake = 1;
        const int Ring = 2;
        const int Hub = 3;
        const int Maze = 4;
        const int Wings = 5;
        const int Spine = 6;
        const int Eight = 7;
        public static readonly string[] StyleName = { "branches", "snake", "ring", "hub", "maze", "two wings", "spine", "figure eight" };
        /// <summary>The kind of floor we are on, and which rooms it likes: 0 all sizes, 1 few big ones, 2 many small ones, 3 all sizes with long ways.</summary>
        public static int style, sizes;
        static readonly Dictionary<Vector2Int, Room> used = new Dictionary<Vector2Int, Room>();
        static Room tip;
        static Vector2Int cellLo, cellHi;
        /// <summary>Deals the kinds of floors like cards: every kind comes once before one comes again, and never twice in a row.</summary>
        static int Deal(int seed, int floor, int count, int salt)
        {
            int[] Hand(int k)
            {
                var l = new int[count];
                for (int i = 0; i < count; i++)
                    l[i] = i;
                new SeededRandom(seed * 13 + k * 7877 + salt).Shuffle(l);
                return l;
            }

            int b = floor / count;
            var hand = Hand(b);
            if (b > 0 && hand[0] == Hand(b - 1)[count - 1])
                (hand[0], hand[1]) = (hand[1], hand[0]);
            return hand[floor % count];
        }

        /// <summary>Nobody starts in a maze: then the first two floors change places.</summary>
        static int StyleOf(int seed, int floor) => Deal(seed, floor < 2 && Deal(seed, 0, 8, 3) == Maze ? 1 - floor : floor, 8, 3);
        public static char[] Letters(Room room)
        {
            var l = new char[room.width * room.height];
            for (int i = 0; i < l.Length; i++)
                l[i] = room.map[i % room.width, i / room.width];
            return l;
        }

        /// <summary>Draws the map of a floor. Everyone with the same seed gets the same floor.</summary>
        public static void Plan(int seed, int floor)
        {
            var random = new SeededRandom(seed * 31 + floor * 977 + 5);
            rooms.Clear();
            links.Clear();
            used.Clear();
            shown.Clear();
            tip = null;
            int fi = floor % 6;
            bool boss = fi % 2 == 1;
            style = StyleOf(seed, floor);
            sizes = Deal(seed, floor, 4, 71);
            if (style == Maze && sizes == 1)
                sizes = 2;
            int fights = 4 + (fi >= 2 ? 1 : 0);
            int extra = sizes == 1 ? 5 : sizes == 2 ? 7 : 6;
            Draw(random, fights + extra + 2);
            Depths();
            // the last room is far away at a dead end, special rooms like dead ends too
            bool Leaf(Room room) => DoorsOf(room) == 1 && room.id != 0;
            var leaves = rooms.FindAll(Leaf);
            leaves.Sort((firstRoom, secondRoom) => secondRoom.depth != firstRoom.depth ? secondRoom.depth.CompareTo(firstRoom.depth)
                : firstRoom.id.CompareTo(secondRoom.id));
            var end = tip != null && Leaf(tip) && tip.depth >= leaves[0].depth - 1 ? tip : leaves[0];
            leaves.Remove(end);
            foreach (var room in rooms)
                room.type = RoomType.Combat;
            end.type = boss ? RoomType.Boss : RoomType.Exit;
            rooms[0].type = RoomType.Start;
            end.size = -1;
            var roomTypes = new List<RoomType> { RoomType.Treasure, RoomType.Shop, RoomType.Shrine };
            var ex = new List<RoomType>
            {
                RoomType.Rest, RoomType.Challenge, RoomType.Cursed, RoomType.Treasure, RoomType.Climb, RoomType.Levers, RoomType.Well,
                RoomType.Smith, RoomType.Captive
            };
            if (floor > 0)
            {
                ex.Add(RoomType.Arena);
                ex.Add(RoomType.Idol);
            }

            random.Shuffle(ex);
            for (int i = 3; i < extra; i++)
                roomTypes.Add(ex[i - 3]);
            if (boss && !roomTypes.Contains(RoomType.Rest))
                roomTypes[4] = RoomType.Rest;
            var free = rooms.FindAll(room => room.type == RoomType.Combat && room.size < 2);
            int more = rooms.FindAll(room => room.type == RoomType.Combat).Count - free.Count;
            random.Shuffle(leaves);
            foreach (var room in leaves)
            {
                if (roomTypes.Count == 0)
                    break;
                if (room.size > 1 || room.depth < 2 && free.Count + more > fights + 4)
                    continue;
                room.type = roomTypes[0];
                roomTypes.RemoveAt(0);
                free.Remove(room);
            }

            random.Shuffle(free);
            foreach (var roomType in roomTypes)
            {
                if (free.Count + more <= fights || free.Count == 0)
                    break;
                int i = free.FindIndex(room => room.depth >= 2);
                if (i < 0)
                    i = 0;
                free[i].type = roomType;
                free.RemoveAt(i);
            }

            free = rooms.FindAll(room => room.type == RoomType.Combat);
            free.Sort((firstRoom, secondRoom) => secondRoom.depth != firstRoom.depth ? secondRoom.depth.CompareTo(firstRoom.depth)
                : firstRoom.id.CompareTo(secondRoom.id));
            int el = Mathf.Min(1 + (fi >= 3 ? 1 : 0) + (CurseRules.Level >= 3 ? 1 : 0), Mathf.Max(0, free.Count - 2));
            for (int i = 0; i < el; i++)
            {
                var room = free[random.IntBelow(Mathf.Min(3, free.Count))];
                room.type = RoomType.Elite;
                free.Remove(room);
            }

            // rewards shown on the doors
            var rewardTypes = new List<RewardType>();
            while (rewardTypes.Count < 12)
            {
                rewardTypes.Add(RewardType.Boon);
                rewardTypes.Add(RewardType.Bananas);
                rewardTypes.Add(RewardType.Weapon);
                rewardTypes.Add(RewardType.Boon);
                rewardTypes.Add(RewardType.Heal);
                rewardTypes.Add(RewardType.Gear);
                rewardTypes.Add(RewardType.Bananas);
                if (fi % 2 == 1)
                    rewardTypes.Add(RewardType.Golden);
                rewardTypes.Add(RewardType.MaxHp);
            }

            var head = rewardTypes.GetRange(0, 3);
            rewardTypes.RemoveRange(0, 3);
            random.Shuffle(head);
            random.Shuffle(rewardTypes);
            rewardTypes.InsertRange(0, head);
            int best = 0;
            var order = new List<Room>(rooms);
            order.Sort((firstRoom, secondRoom) => firstRoom.depth != secondRoom.depth ? firstRoom.depth.CompareTo(secondRoom.depth)
                : firstRoom.id.CompareTo(secondRoom.id));
            foreach (var room in order)
            {
                if (room.type == RoomType.Combat)
                    room.reward = rewardTypes[best++ % rewardTypes.Count];
                else if (room.type == RoomType.Elite)
                    room.reward = random.Chance(.4f) ? RewardType.Boon : random.Chance(.5f) ? RewardType.Weapon : RewardType.Gear;
                else if (room.type == RoomType.Boss)
                    room.reward = RewardType.Boon;
            }

            // a few extra doors make loops
            float loop = style switch
            {
                Branches => .35f,
                Maze => .45f,
                Spine => .2f,
                Snake => .06f,
                _ => .12f
            };
            foreach (var room in rooms)
            {
                for (int d = 0; d < 2; d++)
                {
                    if (room.link[d] < 0 && used.TryGetValue(room.cell + new Vector2Int(stepX[d], stepZ[d]), out var otherRoom)
                        && otherRoom != end && room != end && (style == Maze || (room.Fight || room.id == 0) && otherRoom.Fight)
                        && random.Chance(loop))
                        Join(room, otherRoom);
                }
            }

            // one secret room behind a cracked wall, sometimes two
            var hosts = rooms.FindAll(room => room.type == RoomType.Combat || room.type == RoomType.Elite);
            random.Shuffle(hosts);
            int hidden = random.Chance(.35f) ? 2 : 1;
            for (int t = 0; t < 2 && hidden > 0; t++)
            {
                foreach (var room in hosts)
                {
                    int intBelow = random.IntBelow(4);
                    for (int k = 0; k < 4; k++)
                    {
                        int d = intBelow + k & 3;
                        var c = room.cell + new Vector2Int(stepX[d], stepZ[d]);
                        if (room.link[d] >= 0 || used.ContainsKey(c) || t == 0 && Crowd(c) > 1)
                            continue;
                        var s = NewRoom(random, c, room);
                        s.type = RoomType.Secret;
                        s.depth = room.depth + 1;
                        hidden--;
                        break;
                    }

                    if (hidden <= 0)
                        break;
                }
            }

            foreach (var room in rooms)
                Shape(room, floor);
            foreach (var room in rooms)
            {
                for (int d = 0; d < 2; d++)
                {
                    if (room.link[d] >= 0)
                    {
                        var otherRoom = rooms[room.link[d]];
                        var corridor = new Corridor
                        {
                            roomA = room,
                            roomB = otherRoom,
                            direction = d,
                            secret = room.type == RoomType.Secret || otherRoom.type == RoomType.Secret,
                            sealedDoor = otherRoom == end || room == end
                        };
                        links.Add(corridor);
                        room.links.Add(corridor);
                        otherRoom.links.Add(corridor);
                    }
                }
            }

            Place(new SeededRandom(seed * 7 + floor * 131 + 77));
            foreach (var room in rooms)
            {
                Grid(room);
                room.theme = Theme(room, new SeededRandom(room.seed + 909));
            }

            foreach (var corridor in links)
                Hallway(corridor);
        }

        // ---------- the shape of a floor
        static int DirectionTo(Vector2Int cell, Vector2Int b)
        {
            for (int direction = 0; direction < 4; direction++)
            {
                if (cell.x + stepX[direction] == b.x && cell.y + stepZ[direction] == b.y)
                    return direction;
            }

            return -1;
        }

        static int DoorsOf(Room room)
        {
            int count = 0;
            foreach (int l in room.link)
            {
                if (l >= 0)
                    count++;
            }

            return count;
        }

        static int Crowd(Vector2Int cell)
        {
            int count = 0;
            for (int direction = 0; direction < 4; direction++)
            {
                if (used.ContainsKey(cell + new Vector2Int(stepX[direction], stepZ[direction])))
                    count++;
            }

            return count;
        }

        static void Join(Room roomA, Room roomB)
        {
            int direction = DirectionTo(roomA.cell, roomB.cell);
            if (direction < 0)
                return;
            roomA.link[direction] = roomB.id;
            roomB.link[(direction + 2) & 3] = roomA.id;
        }

        static Room NewRoom(SeededRandom random, Vector2Int c, Room from)
        {
            var room = new Room { id = rooms.Count, cell = c, seed = (int)(random.Next() & 0xFFFFFF) };
            cellLo = rooms.Count == 0 ? c : Vector2Int.Min(cellLo, c);
            cellHi = rooms.Count == 0 ? c : Vector2Int.Max(cellHi, c);
            rooms.Add(room);
            used[c] = room;
            if (from != null)
                Join(from, room);
            return room;
        }

        /// <summary>Adds a room next to one that is already there.</summary>
        static void Twig(SeededRandom random)
        {
            for (int t = 0; t < 600; t++)
            {
                var room = rooms[style == Branches && random.Chance(.55f) ? rooms.Count - 1 - random.IntBelow(Mathf.Min(3, rooms.Count))
                    : random.IntBelow(rooms.Count)];
                int direction = random.IntBelow(4);
                var c = room.cell + new Vector2Int(stepX[direction], stepZ[direction]);
                if (room == tip || used.ContainsKey(c))
                    continue;
                var lo = Vector2Int.Min(cellLo, c);
                var hi = Vector2Int.Max(cellHi, c);
                if (t < 500 && (Mathf.Max(hi.x - lo.x, hi.y - lo.y) > 7 || DoorsOf(room) > (room.id == 0 ? 1 : 2) || Crowd(c) > 1
                    && random.Chance(.85f)))
                    continue;
                NewRoom(random, c, room);
                return;
            }
        }

        static void Depths()
        {
            foreach (var room in rooms)
                room.depth = 99;
            var l = new List<Room> { rooms[0] };
            rooms[0].depth = 0;
            for (int i = 0; i < l.Count; i++)
            {
                foreach (int k in l[i].link)
                {
                    if (k >= 0 && rooms[k].depth > l[i].depth + 1)
                    {
                        rooms[k].depth = l[i].depth + 1;
                        l.Add(rooms[k]);
                    }
                }
            }
        }

    }
}
