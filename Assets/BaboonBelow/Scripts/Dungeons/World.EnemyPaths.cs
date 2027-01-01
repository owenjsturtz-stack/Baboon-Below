using UnityEngine;

namespace BB
{
    /// <summary>How monsters find their way.</summary>
    public static partial class World
    {
        sealed class FlowField
        {
            public Room room;
            public int cell;
            public int[] distances;
            public float time;
        }

        static int[] WalkDistances(Room room, int s)
        {
            var d = new int[room.walkable.Length];
            for (int i = 0; i < d.Length; i++)
                d[i] = -1;
            if (s < 0)
                return d;
            searchQueue.Clear();
            d[s] = 0;
            searchQueue.Enqueue(s);
            while (searchQueue.Count > 0)
            {
                int dequeue = searchQueue.Dequeue();
                int column = dequeue % room.navWidth;
                int z = dequeue / room.navWidth;
                for (int k = 0; k < 4; k++)
                {
                    int a = column + stepX[k];
                    int b = z + stepZ[k];
                    if (a < 0 || b < 0 || a >= room.navWidth || b >= room.navHeight)
                        continue;
                    int j = b * room.navWidth + a;
                    if (d[j] >= 0 || room.walkable[j] != 0)
                        continue;
                    d[j] = d[dequeue] + 1;
                    searchQueue.Enqueue(j);
                }
            }

            return d;
        }

        static bool Line(Room room, Vector3 start, Vector3 end)
        {
            var vector = (end - start).Flat();
            float length = vector.magnitude;
            int count = Mathf.CeilToInt(length / .35f);
            if (length < .01f)
                return true;
            var s = Vector3.Cross(Vector3.up, vector / length) * .34f;
            for (int i = 1; i <= count; i++)
            {
                var point = start + vector * i / count;
                if (room.WalkCode(point + s) != 0 || room.WalkCode(point - s) != 0)
                    return false;
            }

            return true;
        }

        /// <summary>Which way to walk to get to a spot, around pillars and pits.</summary>
        public static Vector3 Flow(Vector3 point, Vector3 target)
        {
            var otherRoom = RoomAt(point);
            if (otherRoom == null || otherRoom.walkable == null)
                return (target - point).Flat().normalized;
            target.x = Mathf.Clamp(target.x, otherRoom.center.x - otherRoom.HalfWidth + .5f,
                otherRoom.center.x + otherRoom.HalfWidth - .5f);
            target.z = Mathf.Clamp(target.z, otherRoom.center.z - otherRoom.HalfHeight + .5f,
                otherRoom.center.z + otherRoom.HalfHeight - .5f);
            if (Line(otherRoom, point, target))
                return (target - point).Flat().normalized;
            int tc = otherRoom.Cell(target);
            if (otherRoom.walkable[tc] != 0)
                tc = otherRoom.Cell(Clamp(target, .3f));
            FlowField flowField = null;
            foreach (var g in fields)
            {
                if (g.room == otherRoom && g.cell == tc)
                {
                    flowField = g;
                    break;
                }
            }

            if (flowField == null)
            {
                if (fields.Count > 7)
                    fields.RemoveAt(0);
                fields.Add(flowField = new FlowField { room = otherRoom, cell = tc, distances = WalkDistances(otherRoom, tc) });
            }

            int i = otherRoom.Cell(point);
            if (i < 0)
                return (otherRoom.center - point).Flat().normalized;
            int column = i % otherRoom.navWidth;
            int z = i / otherRoom.navWidth;
            int best = flowField.distances[i] < 0 ? 99999 : flowField.distances[i];
            var direction = Vector3.zero;
            for (int a = -1; a <= 1; a++)
            {
                for (int b = -1; b <= 1; b++)
                {
                    if (a == 0 && b == 0)
                        continue;
                    int u = column + a;
                    int width = z + b;
                    if (u < 0 || width < 0 || u >= otherRoom.navWidth || width >= otherRoom.navHeight)
                        continue;
                    int j = width * otherRoom.navWidth + u;
                    if (flowField.distances[j] < 0 || a != 0 && b != 0
                        && (otherRoom.walkable[z * otherRoom.navWidth + u] != 0
                        || otherRoom.walkable[width * otherRoom.navWidth + column] != 0))
                        continue;
                    if (flowField.distances[j] < best)
                    {
                        best = flowField.distances[j];
                        direction = (otherRoom.CellPos(j) - point).Flat();
                    }
                }
            }

            return direction.sqrMagnitude < 1e-4f ? i == tc ? (target - point).Flat().normalized : Vector3.zero : direction.normalized;
        }

        public static Vector3 FlowBig(Vector3 point, Vector3 target, Vector3 straight) => straight;
        /// <summary>A free spot in the room between two distances from a point.</summary>
        public static Vector3 Spot(Vector3 around, float min, float max)
        {
            var room = RoomAt(around);
            if (room == null || room.spots.Count == 0)
                return around;
            for (int i = 0; i < 40; i++)
            {
                var start = room.spots[Random.Range(0, room.spots.Count)];
                float distance = (start - around).Flat().magnitude;
                if (distance >= min && distance <= max)
                    return start;
            }

            return room.spots[Random.Range(0, room.spots.Count)];
        }

        /// <summary>The closest open floor to a wished place, with some room around it.</summary>
        public static Vector3 Free(Room room, Vector3 point, float clear = .7f)
        {
            // narrow rooms, like the ledge around the climbing tower, have no roomy spot. Then a tighter one will do
            for (int t = 0; t < 3; t++)
            {
                float edge = t == 0 ? 1.2f : t == 1 ? .8f : .4f;
                float ring = t == 0 ? clear + .3f : t == 1 ? .45f : .1f;
                Vector3 best = room.center;
                float bestDistance = 1e9f;
                for (int i = 0; i < room.walkable.Length; i++)
                {
                    if (room.walkable[i] != 0)
                        continue;
                    var middle = room.CellPos(i);
                    if (Mathf.Abs(middle.x - room.center.x) > room.HalfWidth - edge || Mathf.Abs(middle.z - room.center.z) > room.HalfHeight
                        - edge)
                        continue;
                    bool ok = true;
                    for (int k = 0; k < 8 && ok; k++)
                    {
                        if (room.WalkCode(middle + Helpers.OnCircle(k * .785f, ring)) != 0)
                            ok = false;
                    }

                    if (ok)
                    {
                        foreach (var trap in room.traps)
                        {
                            if ((trap.position - middle).Flat().magnitude < 1.25f)
                            {
                                ok = false;
                                break;
                            }
                        }
                    }

                    if (!ok)
                        continue;
                    float distance = (middle - point).Flat().sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = middle;
                    }
                }

                if (bestDistance < 1e8f)
                    return (point - best).Flat().magnitude < .75f && room.WalkCode(point) == 0 ? point.WithY(0) : best;
            }

            return room.center;
        }

        /// <summary>Keeps a place inside the room.</summary>
        public static Vector3 Local(Room room, Vector3 point) =>
            new Vector3(Mathf.Clamp(point.x, room.center.x - room.HalfWidth + .5f, room.center.x + room.HalfWidth - .5f), point.y,
            Mathf.Clamp(point.z, room.center.z - room.HalfHeight + .5f, room.center.z + room.HalfHeight - .5f));
    }
}
