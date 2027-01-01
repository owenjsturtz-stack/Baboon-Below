using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Runs through doors on the hands and checks that nobody gets lost.</summary>
    public static partial class TestRobot
    {
        /// <summary>Both hands take turns: down in front, push the floor back, up and forward again.</summary>
        static void Gait(float deltaTime)
        {
            if (!gait)
                return;
            gaitT += deltaTime * gaitSpeed;
            leftHandGoal = PawAt(gaitT, 0);
            rightHandGoal = PawAt(gaitT, 1);
        }

        static System.Collections.IEnumerator RunTo(Vector3 target, float limit, float near = .8f)
        {
            gait = true;
            float t = 0;
            while (t < limit)
            {
                var vector = (target - PlayerMovement.Instance.head).Flat();
                if (vector.magnitude < near)
                    break;
                yaw = Mathf.LerpAngle(yaw, Helpers.YawOf(vector), Helpers.Damp(10, Time.deltaTime));
                t += Time.deltaTime;
                yield return null;
            }

            gait = false;
            leftHandGoal = new Vector3(-.25f, -.35f, .3f);
            rightHandGoal = new Vector3(.25f, -.35f, .3f);
        }

        public static System.Collections.IEnumerator Doors()
        {
            yield return new WaitForSeconds(.6f);
            int b0 = TestSettings.backs;
            pitch = 12;
            yield return RunTo(new Vector3(0, 0, 8), 12);
            TestSettings.Log("DOORS castle: ran to " + PlayerMovement.Instance.head.ToString("0.0") + ", brought back "
                + (TestSettings.backs - b0));
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(TestSettings.seed != 0 ? TestSettings.seed
                : 5).Byte(0).Byte(0).Float(MultiplayerManager.Clock).Byte(Mathf.Max(0, TestSettings.realm)));
            GameManager.Instance.StartCoroutine(Jump(Mathf.Max(0, TestSettings.floor)));
            yield return new WaitForSeconds(1);
            while (DungeonRun.phase != RunPhase.Dungeon || !World.ready || DungeonRun.floor != Mathf.Max(0, TestSettings.floor))
                yield return null;
            yield return new WaitForSeconds(1);
            foreach (var room in World.rooms)
            {
                room.state = RoomState.Done;
                room.taken = true;
            }

            int ok = 0;
            int all = 0;
            b0 = TestSettings.backs;
            float now = Time.time;
            foreach (var corridor in new List<Corridor>(World.links))
            {
                for (int way = 0; way < 2; way++)
                {
                    if (corridor.secret)
                        continue;
                    var firstRoom = way == 0 ? corridor.roomA : corridor.roomB;
                    var secondRoom = way == 0 ? corridor.roomB : corridor.roomA;
                    var vector = (secondRoom.center - firstRoom.center).Flat().normalized;
                    float ha = Mathf.Abs(vector.x) > .5f ? firstRoom.HalfWidth : firstRoom.HalfHeight;
                    float hb = Mathf.Abs(vector.x) > .5f ? secondRoom.HalfWidth : secondRoom.HalfHeight;
                    var from = World.Free(firstRoom, firstRoom.center + vector * (ha - 1.5f));
                    var target = secondRoom.center - vector * (hb - 1.2f);
                    PlayerMovement.Instance.Teleport(from, Helpers.YawOf(vector));
                    yaw = Helpers.YawOf(vector);
                    all++;
                    int n0 = TestSettings.backs;
                    float s0 = Time.time;
                    yield return new WaitForSeconds(.35f);
                    yield return RunTo(firstRoom.center + vector * (ha - .2f), 12, .6f);
                    yield return RunTo(target, 25, 1);
                    bool there = secondRoom.Contains(PlayerMovement.Instance.head, -.2f);
                    if (there)
                        ok++;
                    TestSettings.Log("DOORS " + firstRoom.type + " > " + secondRoom.type + ": "
                        + (there ? "arrived" : "NOT THERE, at " + PlayerMovement.Instance.head.ToString("0.0")) + " after "
                        + (Time.time - s0).ToString("0.0") + " s, brought back " + (TestSettings.backs - n0));
                    if (!there)
                    {
                        foreach (var collider in Physics.OverlapSphere(PlayerMovement.Instance.head + Vector3.down * .2f, 1.1f,
                            GameConstants.HandMask, QueryTriggerInteraction.Ignore))
                            TestSettings.Log("NEAR " + collider.name + " on " + LayerMask.LayerToName(collider.gameObject.layer)
                                + collider.gameObject.layer + " middle " + collider.bounds.center.ToString("0.0") + " size "
                                + collider.bounds.size.ToString("0.0") + " away "
                                + (collider is MeshCollider m && !m.convex ? -1
                                : (collider.ClosestPoint(PlayerMovement.Instance.head) - PlayerMovement.Instance.head).magnitude)
                                .ToString("0.00"));
                        TestSettings.Log("HANDS left " + PlayerMovement.Instance.hands[0].position.ToString("0.00") + " right "
                            + PlayerMovement.Instance.hands[1].position.ToString("0.00") + " goal " + secondRoom.center.ToString("0.0")
                            + " from " + firstRoom.center.ToString("0.0"));
                        TestSettings.Shot("lost");
                    }

                    if (all == 1)
                        TestSettings.Shot("door");
                }
            }

            TestSettings.Log("DOORS " + ok + " of " + all + " ways walked, brought back " + (TestSettings.backs - b0) + " times, farthest "
                + TestSettings.backMax.ToString("0.0") + " m");
            TestSettings.Log("ARMS length " + TestSettings.armLen.ToString("0.000") + " m, stretched in "
                + (100f * TestSettings.armOver / Mathf.Max(1, TestSettings.armN)).ToString("0") + " % of the time, on average "
                + (TestSettings.armSum / Mathf.Max(1, TestSettings.armN)).ToString("0.00") + " x, most "
                + TestSettings.armMax.ToString("0.00") + " x");
            yield return Behind();
            LostMap();
            TestSettings.Report("doors done");
            TestSettings.Quit();
        }

        /// <summary>Pushes the player behind a wall by force. The game has to notice it and bring them back to a spot close by.</summary>
        static System.Collections.IEnumerator Behind()
        {
            foreach (var room in new[] { World.rooms[0], World.rooms[World.rooms.Count / 2] })
            {
                int direction = 0;
                while (direction < 3 && room.link[direction] >= 0)
                    direction++;
                if (room.link[direction] >= 0)
                    continue;
                var offset = direction == 0 ? Vector3.forward : direction == 1 ? Vector3.right : direction == 2 ? Vector3.back
                    : Vector3.left;
                float half = direction % 2 == 0 ? room.HalfHeight : room.HalfWidth;
                PlayerMovement.Instance.Teleport(World.Free(room, room.center - offset * (half - 2)), Helpers.YawOf(offset));
                yaw = Helpers.YawOf(offset);
                yield return new WaitForSeconds(.4f);
                yield return RunTo(room.center + offset * (half - 1.4f), 6, .5f);
                yield return null;
                var was = PlayerMovement.Instance.head;
                int n0 = TestSettings.backs;
                var jump = room.center + offset * (half + 2.2f) + Vector3.up * .7f - was;
                PlayerMovement.Instance.root.position += jump;
                PlayerMovement.Instance.head += jump;
                float t = 0;
                while (TestSettings.backs == n0 && t < 4)
                {
                    t += Time.deltaTime;
                    yield return null;
                }

                TestSettings.Log("BEHIND the wall of " + room.type + ": "
                    + (TestSettings.backs > n0 ? "brought back after " + t.ToString("0.0") + " s, "
                    + (PlayerMovement.Instance.head - was).Flat().magnitude.ToString("0.0") + " m away from where the player was"
                    : "NOT BROUGHT BACK, at " + PlayerMovement.Instance.head.ToString("0.0")));
                yield return new WaitForSeconds(.3f);
            }
        }

        /// <summary>Plans many floors and asks for every corridor and every free tile whether the game would think that a player is lost there. Also checks that places behind walls still count as lost.</summary>
        static void LostMap()
        {
            int floors = 0;
            int spots = 0;
            int wrong = 0;
            int outside = 0;
            int missed = 0;
            float longest = 0;
            for (int sd = 1; sd <= 250; sd++)
            {
                for (int f = 0; f < 6; f++)
                {
                    World.Plan(sd, f);
                    floors++;
                    foreach (var corridor in World.links)
                    {
                        bool x = corridor.direction % 2 == 1;
                        var vector = (corridor.roomB.center - corridor.roomA.center).normalized;
                        var start = Vector3.Cross(Vector3.up, vector);
                        float length = (corridor.roomB.center - corridor.roomA.center).magnitude;
                        longest = Mathf.Max(longest,
                            length - (x ? corridor.roomA.HalfWidth + corridor.roomB.HalfWidth
                            : corridor.roomA.HalfHeight + corridor.roomB.HalfHeight));
                        for (float k = 0; k <= length; k += .5f)
                        {
                            for (int width = -2; width <= 2; width++)
                            {
                                for (int height = 0; height < 3; height++)
                                {
                                    spots++;
                                    if (World.Lost(corridor.roomA.center + vector * k + start * (width * .7f)
                                        + Vector3.up * (.3f + height * 1.2f)))
                                        wrong++;
                                }
                            }
                        }
                    }

                    foreach (var room in World.rooms)
                    {
                        for (int i = 0; i < room.walkable.Length; i++)
                        {
                            spots++;
                            if (World.Lost(room.CellPos(i) + Vector3.up * .7f))
                                wrong++;
                        }

                        for (int a = 0; a < 24; a++)
                        {
                            var point = room.center + Helpers.OnCircle(a * .2618f, 1) * 12.9f + Vector3.up * .7f;
                            bool near = false;
                            foreach (var otherRoom in World.rooms)
                            {
                                if (otherRoom.Contains(point, -1))
                                    near = true;
                            }

                            foreach (var corridor in room.links)
                            {
                                var middle = (point - room.center);
                                var way = (corridor.Other(room).center - room.center).Flat().normalized;
                                if (Vector3.Dot(middle, way) > 0 && Mathf.Abs(Vector3.Dot(middle, Vector3.Cross(Vector3.up, way))) < 2.6f)
                                    near = true;
                            }

                            foreach (var corridor in World.links)
                            {
                                if (corridor.Contains(point, 1.1f))
                                    near = true;
                            }

                            if (near)
                                continue;
                            outside++;
                            if (!World.Lost(point))
                                missed++;
                        }
                    }
                }
            }

            TestSettings.Log("LOSTMAP " + floors + " floors, longest corridor " + longest.ToString("0.0") + " m, " + spots
                + " good places, wrongly lost " + wrong + "; " + outside + " places behind walls, not noticed " + missed);
        }

        // ---------- the headset's own menu opens and closes while you play alone
        static bool Seen()
        {
            foreach (var renderer in Player.LocalPlayer.body.root.GetComponentsInChildren<Renderer>())
            {
                if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    return true;
            }

            return false;
        }

        // ---------- does arm swinging really move you?
        static void WalkTest(float deltaTime)
        {
            think += deltaTime;
            yaw = 0;
            pitch = 20;
            ControllerInput.headRot = ToLocal(Quaternion.Euler(pitch, yaw, 0));
            phase += deltaTime / .62f;
            for (int i = 0; i < 2; i++)
            {
                float repeat = Mathf.Repeat(phase + i * .5f, 1);
                float z;
                float y;
                if (repeat < .42f)
                {
                    float progress = repeat / .42f;
                    z = Mathf.Lerp(.42f, -.36f, progress);
                    y = -.68f;
                }
                else
                {
                    float progress = (repeat - .42f) / .58f;
                    z = Mathf.Lerp(-.36f, .42f, progress);
                    y = -.68f + .34f * Mathf.Sin(progress * Mathf.PI);
                }

                var point = ControllerInput.headPos + ToLocal(Quaternion.identity) * new Vector3(i == 0 ? -.2f : .2f, y, z);
                if (i == 0)
                {
                    ControllerInput.Left.position = point;
                    ControllerInput.Left.rotation = ToLocal(Quaternion.Euler(20, 0, 0));
                    ControllerInput.Left.grip = 0;
                }
                else
                {
                    ControllerInput.Right.position = point;
                    ControllerInput.Right.rotation = ToLocal(Quaternion.Euler(20, 0, 0));
                    ControllerInput.Right.grip = 0;
                }
            }

            walkMax = Mathf.Max(walkMax, PlayerMovement.Instance.velocity.Flat().magnitude);
            if (think > lastLog + .25f)
            {
                lastLog = think;
                TestSettings.Log("walk pos " + PlayerMovement.Instance.head.ToString("0.00") + " vel "
                    + PlayerMovement.Instance.velocity.ToString("0.00") + " ground " + PlayerMovement.Instance.grounded + " hands "
                    + PlayerMovement.Instance.hands[0].touch + PlayerMovement.Instance.hands[1].touch);
            }

            if (think > 7)
            {
                TestSettings.Report("walk test done, top speed " + walkMax.ToString("0.00"));
                TestSettings.Quit();
            }
        }
    }
}
