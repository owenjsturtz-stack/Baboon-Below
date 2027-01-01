using UnityEngine;

namespace BB
{
    /// <summary>Where somebody stands: which room, how high the floor is, and whether there is a pit.</summary>
    public static partial class World
    {
        // ---------- questions the rest of the game asks
        public static Room RoomAt(Vector3 point)
        {
            if (currentRoom != null && currentRoom.Contains(point, -.3f))
                return currentRoom;
            foreach (var room in rooms)
            {
                if (room.Contains(point, -.3f))
                    return room;
            }

            return currentRoom;
        }

        /// <summary>Somewhere no player should ever be, for example behind a wall.</summary>
        public static bool Lost(Vector3 point)
        {
            if (MainMenu.IsOpen)
                return OutOfYard(point);
            if (DungeonRun.phase == RunPhase.Camp)
                return !OwnerRoom.Contains(point) && !ModeratorHallway.Contains(point)
                    && (Mathf.Abs(point.x) > 13.6f || point.z < -11.8f || point.z > 16 || point.y < -1.5f || point.y > 12);
            if (DungeonRun.phase != RunPhase.Dungeon || !ready || rooms.Count == 0)
                return false;
            if (point.y > 9)
                return true;
            foreach (var room in rooms)
            {
                if (room.Contains(point, -.75f))
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if (room.Tile(point + new Vector3((i & 1) == 0 ? -.75f : .75f, 0, (i & 2) == 0 ? -.75f : .75f)) != 'W')
                            return false;
                    }

                    return true;
                }
            }

            foreach (var corridor in links)
            {
                if (corridor.Contains(point, .75f))
                    return false;
            }

            return true;
        }

        static Room Inside(Vector3 point, float inset)
        {
            foreach (var room in rooms)
            {
                if (room.Contains(point, inset))
                    return room;
            }

            return null;
        }

        public static float GroundY(Vector3 point)
        {
            var room = Inside(point, 0);
            if (room == null || room.walkable == null)
                return 0;
            char letter = room.Tile(point);
            float topOf = TopOf(letter);
            if (topOf > 0)
                return point.y > topOf - .3f ? topOf : 0;
            return Deep(letter) && (letter != '=' || point.y < -.3f) ? -4 : 0;
        }

        public static bool IsPit(Vector3 point)
        {
            var room = Inside(point, 0);
            if (room == null)
            {
                if (point.y < -.3f)
                {
                    foreach (var corridor in links)
                    {
                        foreach (var corridorPart in corridor.parts)
                        {
                            if (corridorPart.pit && corridor.InPart(point, corridorPart, .1f))
                                return true;
                        }
                    }
                }

                return false;
            }

            char letter = room.Tile(point);
            return Deep(letter) && (letter != '=' || point.y < -.3f);
        }

        public static bool NearPit(Vector3 point, float radius)
        {
            var room = Inside(point, 0);
            if (room == null || room.holes.Count == 0)
                return false;
            foreach (var hole in room.holes)
            {
                if (Mathf.Abs(hole.x - point.x) < 1 + radius && Mathf.Abs(hole.z - point.z) < 1 + radius)
                    return true;
            }

            return false;
        }

        public static bool Sees(Vector3 start, Vector3 end) => !Physics.Linecast(start, end, GameConstants.Sight,
            QueryTriggerInteraction.Ignore);
        public static Vector3 Clamp(Vector3 point, float radius)
        {
            var room = RoomAt(point);
            if (room == null || room.walkable == null)
                return point.WithY(Mathf.Max(0, point.y));
            point.x = Mathf.Clamp(point.x, room.center.x - room.HalfWidth + radius + .15f, room.center.x + room.HalfWidth - radius - .15f);
            point.z = Mathf.Clamp(point.z, room.center.z - room.HalfHeight + radius + .15f,
                room.center.z + room.HalfHeight - radius - .15f);
            if (room.WalkCode(point) != 0)
            {
                float b = 1e9f;
                var offset = point;
                for (int i = 0; i < room.walkable.Length; i++)
                {
                    if (room.walkable[i] == 0)
                    {
                        var middle = room.CellPos(i);
                        float distance = (middle - point).Flat().sqrMagnitude;
                        if (distance < b)
                        {
                            b = distance;
                            offset = middle;
                        }
                    }
                }

                point = offset;
            }

            point.y = 0;
            return point;
        }

        /// <summary>Moves a monster and stops it at walls. Returns true when it bumped into something.</summary>
        public static bool MoveFoe(ref Vector3 point, Vector3 delta, float radius, bool fly, bool knocked)
        {
            var room = RoomAt(point);
            if (room == null || room.walkable == null)
            {
                point += delta;
                return false;
            }

            bool hit = false;
            radius = Mathf.Min(radius, .48f);
            int now = room.WalkCode(point);
            bool Bad(Vector3 vector)
            {
                for (int i = 0; i < 4; i++)
                {
                    int count = room.WalkCode(vector + new Vector3((i & 1) == 0 ? -radius : radius, 0, (i & 2) == 0 ? -radius : radius)
                        * .8f);
                    if (count == 1 || count == 2 && !(fly && vector.y > 1.3f) || count == 3 && !fly && !knocked)
                        return true;
                }

                return false;
            }

            bool stuck = Bad(point);
            delta.y = 0;
            var start = new Vector3(point.x + delta.x, point.y, point.z);
            if (Mathf.Abs(start.x - room.center.x) > room.HalfWidth - radius - .12f || !stuck && Bad(start))
                hit = Mathf.Abs(delta.x) > Mathf.Abs(delta.z) * .7f;
            else
                point = start;
            start = new Vector3(point.x, point.y, point.z + delta.z);
            if (Mathf.Abs(start.z - room.center.z) > room.HalfHeight - radius - .12f || !stuck && Bad(start))
                hit |= Mathf.Abs(delta.z) > Mathf.Abs(delta.x) * .7f;
            else
                point = start;
            if (stuck)
            {
                var middle = Clamp(point, radius);
                point = Vector3.MoveTowards(point, new Vector3(middle.x, point.y, middle.z), delta.magnitude + .02f);
            }

            return hit;
        }

    }
}
