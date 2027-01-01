using UnityEngine;

namespace BB
{
    /// <summary>The camp in the first room of a floor: tent, fire, log and a signpost.</summary>
    public static partial class World
    {
        /// <summary>The tip of the arrow model points to its left side.</summary>
        const float ArrowTip = 1;

        /// <summary>A tent, a fire and a log in the first room, as far from the doors as possible. Comes before the walls get their things.</summary>
        static void CampPlace(Room room)
        {
            var best = Vector3.zero;
            float most = 0;
            for (float x = 1.5f - room.HalfWidth; x <= room.HalfWidth - 1.5f; x += .5f)
            {
                for (float z = 1.5f - room.HalfHeight; z <= room.HalfHeight - 1.5f; z += .5f)
                {
                    var point = room.center + new Vector3(x, 0, z);
                    float far = new Vector2(x, z).magnitude + Dice(room.seed, Mathf.RoundToInt(x * 2), Mathf.RoundToInt(z * 2)) * .8f;
                    if (far <= most || !CampFits(room, point, 1.15f) || !CampFits(room, Fireplace(room, point), .6f))
                        continue;
                    most = far;
                    best = point;
                }
            }

            if (most == 0)
                return;
            var fire = Fireplace(room, best);
            var toMiddle = (fire - best).normalized;
            var side = Vector3.Cross(Vector3.up, toMiddle);
            campMesh.Add("tent_big", best, Quaternion.LookRotation(toMiddle), 1);
            TakeFloor(room, best, 1.3f);
            Campfire(room, fire);
            TakeFloor(room, fire, .6f);
            foreach (var seat in new[] { fire + side * 1.2f, fire - side * 1.2f })
            {
                if (!CampFits(room, seat, .5f))
                    continue;
                campMesh.Add("log_bench", seat, Quaternion.LookRotation(toMiddle) * Quaternion.Euler(0, 90 + Dice(room.seed, 72) * 24 - 12, 0), .92f);
                TakeFloor(room, seat, .8f);
                break;
            }

            Signpost(room, fire);
            for (int i = 0; i < room.edges.Count; i++)
            {
                var edge = room.edges[i];
                if (!edge.door && (edge.foot - best).Flat().magnitude < 2.1f)
                    edge.near = true;
                room.edges[i] = edge;
            }
        }

        static Vector3 Fireplace(Room room, Vector3 tent) => tent + (room.center - tent).Flat().normalized * 2.1f;

        /// <summary>Nothing else may be put on this piece of floor.</summary>
        static void TakeFloor(Room room, Vector3 point, float around)
        {
            for (int i = 0; i < room.walkable.Length; i++)
            {
                if (room.walkable[i] == 0 && (room.CellPos(i) - point).Flat().magnitude < around)
                    room.walkable[i] = 1;
            }
        }

        /// <summary>Whether there is free floor around a point, away from the middle of the room, every door and the notice board.</summary>
        static bool CampFits(Room room, Vector3 point, float around)
        {
            for (int i = 0; i < 9; i++)
            {
                if (room.WalkCode(point + new Vector3(i % 3 - 1, 0, i / 3 - 1) * around) != 0)
                    return false;
            }

            foreach (var edge in room.edges)
            {
                if (edge.door && (edge.foot - point).Flat().magnitude < 1.6f + around)
                    return false;
            }

            var forward = Rewards.DoorDir(room);
            var notice = room.center - forward * 2.6f + Vector3.Cross(Vector3.up, forward) * 2.1f;
            return (point - room.center).Flat().magnitude > .7f + around && (point - notice).Flat().magnitude > .5f + around;
        }

        /// <summary>A post with one arrow for every door, so that everybody can choose a way at the fire.</summary>
        static void Signpost(Room room, Vector3 fire)
        {
            var middle = room.center;
            var away = (middle - fire).Flat().normalized;
            var side = Vector3.Cross(Vector3.up, away);
            foreach (var step in new[] { side * 1.5f, side * -1.5f, away * 1.6f, side * 1.1f, side * -1.1f })
            {
                var foot = middle + step;
                if (room.WalkCode(foot) != 0 || (foot - fire).Flat().magnitude < 1.3f)
                    continue;
                ruinMesh.Add("signpost_pole", foot, Quaternion.LookRotation(-away), .84f);
                TakeFloor(room, foot, .45f);
                int place = 0;
                foreach (var link in room.links)
                {
                    if (link.secret)
                        continue;
                    int direction = link.roomA == room ? link.direction : (link.direction + 2) % 4;
                    var way = new Vector3(stepX[direction], 0, stepZ[direction]);
                    ArrowPlank(room, foot + Vector3.up * (1.78f - .33f * place++), way, DoorName(link.Other(room)));
                }

                return;
            }
        }

        /// <summary>A plank whose tip shows the way. It can be read from both sides.</summary>
        static void ArrowPlank(Room room, Vector3 place, Vector3 way, string line)
        {
            var across = Vector3.Cross(way, Vector3.up);
            place += way * .26f;
            ruinMesh.Add("arrow_plank", place, Quaternion.LookRotation(across), new Vector3(ArrowTip, 1.12f, 2.2f), 1);
            for (int s = -1; s <= 1; s += 2)
            {
                var label = SignText(room.root, line, new Vector2(.94f, .20f), 1.7f, signPaint);
                label.transform.SetPositionAndRotation(place + across * (.078f * s) - way * .07f, Quaternion.LookRotation(-across * s));
            }
        }
    }
}
