using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Robot tests for floors and rooms. Only test builds use this.</summary>
    public static partial class TestRobot
    {
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepFloor(string first, string[] words, ref Func<bool> ok, ref float max)
        {
            if (first == "gaps")
            {
                Gaps();
                return true;
            }

            if (first != "tile")
                return false;
            LookAt(words[1][0]);
            return true;
        }

        /// <summary>Goes to the first tile of a kind and looks at it.</summary>
        static bool LookAt(char letter)
        {
            foreach (var room in World.rooms)
            {
                if (room.map != null)
                {
                    for (int x = 0; x < room.width; x++)
                    {
                        for (int z = 0; z < room.height; z++)
                        {
                            if (room.map[x, z] == letter)
                            {
                                var point = room.TilePos(x, z);
                                var delta = (room.center - point).Flat();
                                delta = delta.magnitude < .5f ? Vector3.forward : delta.normalized;
                                var place = World.Free(room, point + delta * 3.6f);
                                PlayerMovement.Instance.Teleport(place, Helpers.YawOf(point - place));
                                galAt = point + Vector3.up * (letter == 'H' ? 1.8f : .4f);
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>How far a hand stops from the picture of walls and things. Above zero it sinks in, below zero it stops in the air.</summary>
        static void Gaps()
        {
            if (World.feel.Count == 0)
                return;
            foreach (var room in World.rooms)
            {
                for (var target = room.root; target; target = target.parent)
                    target.gameObject.SetActive(true);
            }

            foreach (var corridor in World.links)
            {
                for (var target = corridor.root; target; target = target.parent)
                    target.gameObject.SetActive(true);
            }

            Physics.SyncTransforms();
            TestSettings.Log("SKIN triangles " + World.skinIn + " kept " + World.skinOut + " time " + World.skinMs.ToString("0") + " ms");
            foreach (bool thing in new[] { false, true })
            {
                var who = new Dictionary<string, int>();
                var soft = new Dictionary<string, int>();
                int ghost = 0;
                int count = 0;
                int sink = 0;
                int air = 0;
                float sum = 0;
                float worstIn = 0;
                float worstAir = 0;
                foreach (var q in World.feel)
                {
                    if (q.thing == thing && q.p.y < 3.6f)
                    {
                        var from = q.p + q.n * .30f;
                        if (Physics.CheckSphere(from, PlayerMovement.HandR, GameConstants.HandMask)
                            || Physics.Linecast(from, q.p + q.n * .02f, 0))
                            continue;
                        float want = .30f - PlayerMovement.HandR;
                        float got = Physics.SphereCast(from, PlayerMovement.HandR, -q.n, out var hit, .30f + .25f, GameConstants.HandMask)
                            ? hit.distance : .55f;
                        float g = got - want;
                        count++;
                        sum += Mathf.Abs(g);
                        if (g > .03f)
                        {
                            sink++;
                            string key = q.name + " y" + q.p.y.ToString("0")
                                + (q.name == "stone" ? " x" + q.p.x.ToString("0") + " z" + q.p.z.ToString("0") : "");
                            soft[key] = soft.TryGetValue(key, out int c) ? c + 1 : 1;
                        }

                        if (g < -.03f)
                        {
                            air++;
                            if (!(hit.collider is MeshCollider))
                            {
                                ghost++;
                                var key = hit.collider.name
                                    + (hit.collider.transform.parent ? "/" + hit.collider.transform.parent.name.Split(' ')[0] : "");
                                who[key] = who.TryGetValue(key, out int c) ? c + 1 : 1;
                            }
                        }

                        worstIn = Mathf.Max(worstIn, g);
                        worstAir = Mathf.Min(worstAir, g);
                    }
                }

                if (count > 0)
                    TestSettings.Log("FEEL " + (thing ? "things" : "walls") + " " + count + " spots, on average "
                        + (sum / count * 100).ToString("0.0") + " cm off, hand sinks in at " + (sink * 100f / count).ToString("0")
                        + " %, stops in the air at " + (air * 100f / count).ToString("0") + " %, worst " + (worstIn * 100).ToString("0")
                        + " and " + (worstAir * 100).ToString("0") + " cm, by something invisible " + (ghost * 100f / count).ToString("0.0")
                        + " %: " + string.Join(", ",
                        System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(who, x => x.Value), 9)) + " | sinks: "
                        + string.Join(", ", System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(soft, x => x.Value), 14)));
            }
        }

        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestFloor()
        {
            if (TestSettings.extra.TryGetValue("-bb-plans", out var name))
                return PlanTest(int.Parse(name));
            if (TestSettings.extra.TryGetValue("-bb-floorpic", out var text))
                return FloorPic(int.Parse(text));
            if (TestSettings.extra.TryGetValue("-bb-meshes", out var line))
                return Sizes(line);
            return null;
        }

        static IEnumerator Sizes(string line)
        {
            yield return null;
            foreach (var name in line.Split(','))
            {
                if (AssetLoader.Exists(name))
                {
                    var mesh = AssetLoader.Mesh(name);
                    TestSettings.Log("MESH " + name + " from " + mesh.bounds.min.ToString("0.00") + " to "
                        + mesh.bounds.max.ToString("0.00") + " triangles " + mesh.triangles.Length / 3);
                }
                else
                {
                    TestSettings.Log("MESH " + name + " is missing");
                }
            }

            TestSettings.Quit();
        }

        static void SetFloor(int seed, int k)
        {
            DungeonRun.seed = seed;
            DungeonRun.first = k % 3;
            DungeonRun.curse = k % 4 == 3 ? k / 4 % 11 : 0;
        }

        /// <summary>One number for everything the plan of a floor says.</summary>
        static uint HashFloor()
        {
            uint h = 2166136261;
            void A(int value)
            {
                h = (h ^ (uint)value) * 16777619;
            }

            foreach (var room in World.rooms)
            {
                A(room.id);
                A((int)room.type);
                A((int)room.reward);
                A(room.cell.x);
                A(room.cell.y);
                A(Mathf.RoundToInt(room.center.x * 100));
                A(Mathf.RoundToInt(room.center.z * 100));
                A(room.width);
                A(room.height);
                A(room.depth);
                A(room.seed);
                A(room.theme);
                A(Mathf.RoundToInt(room.ceilingHeight * 100));
                A(Mathf.RoundToInt(room.vault * 100));
                foreach (int l in room.link)
                    A(l);
                foreach (char letter in room.map)
                    A(letter);
                foreach (var n in room.walkable)
                    A(n);
            }

            foreach (var corridor in World.links)
            {
                A(corridor.roomA.id);
                A(corridor.roomB.id);
                A(corridor.direction);
                A(corridor.secret ? 1 : 0);
                A(corridor.sealedDoor ? 1 : 0);
                foreach (var bodyPart in corridor.parts)
                {
                    A(Mathf.RoundToInt(bodyPart.start * 100));
                    A(Mathf.RoundToInt(bodyPart.end * 100));
                    A(Mathf.RoundToInt(bodyPart.leftWidth * 100));
                    A(Mathf.RoundToInt(bodyPart.rightWidth * 100));
                    A(bodyPart.pit ? 1 : 0);
                }
            }

            return h;
        }

        /// <summary>The ground a room or a corridor covers: middle and half size.</summary>
        static Vector4 Ground(Room room) => new Vector4(room.center.x, room.center.z, room.HalfWidth, room.HalfHeight);
        static Vector4 Ground(Corridor corridor)
        {
            bool x = corridor.direction % 2 == 1;
            float s0 = x ? corridor.roomA.center.x + corridor.roomA.HalfWidth : corridor.roomA.center.z + corridor.roomA.HalfHeight;
            float s1 = x ? corridor.roomB.center.x - corridor.roomB.HalfWidth : corridor.roomB.center.z - corridor.roomB.HalfHeight;
            float width = 1.5f;
            foreach (var bodyPart in corridor.parts)
                width = Mathf.Max(width, Mathf.Max(bodyPart.leftWidth, bodyPart.rightWidth));
            return x ? new Vector4((s0 + s1) * .5f, corridor.roomA.center.z, (s1 - s0) * .5f, width)
                : new Vector4(corridor.roomA.center.x, (s0 + s1) * .5f, width, (s1 - s0) * .5f);
        }

        static bool Clash(Vector4 a, Vector4 b, float more) => Mathf.Abs(a.x - b.x) < a.z + b.z + more
            && Mathf.Abs(a.y - b.y) < a.w + b.w + more;
    }
}
