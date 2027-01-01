using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Tests that use only the hands: running, climbing and reaching.</summary>
    public static partial class TestRobot
    {
        static Vector3 FromHead(Vector3 offset) => PlayerMovement.Instance.head + Quaternion.Euler(0, yaw, 0) * offset;
        static Vector3 ToHead(Vector3 w) => Quaternion.Euler(0, -yaw, 0) * (w - PlayerMovement.Instance.head);
        static System.Collections.IEnumerator Move(int height, Vector3 target, float t)
        {
            var start = height == 0 ? leftHandGoal : rightHandGoal;
            for (float progress = 0; progress < t; progress += Time.deltaTime)
            {
                var point = Vector3.Lerp(start, target, progress / t);
                if (height == 0)
                    leftHandGoal = point;
                else
                    rightHandGoal = point;
                yield return null;
            }

            if (height == 0)
                leftHandGoal = target;
            else
                rightHandGoal = target;
            yield return null;
        }

        static System.Collections.IEnumerator Climb(Collider collider, Vector3 mid, string where)
        {
            var b = collider.bounds;
            var normal = collider is CapsuleCollider ? (mid - b.center).Flat().normalized : b.size.x < b.size.z
                ? new Vector3(Mathf.Sign(mid.x - b.center.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(mid.z - b.center.z));
            if (normal.sqrMagnitude < .1f)
                normal = Vector3.forward;
            mgL = mgR = 0;
            leftHandGoal = new Vector3(-.25f, -.35f, .2f);
            rightHandGoal = new Vector3(.25f, -.35f, .2f);
            PlayerMovement.Instance.Teleport(b.center.WithY(0) + normal * .55f, Helpers.YawOf(-normal));
            yaw = Helpers.YawOf(-normal);
            pitch = -20;
            yield return new WaitForSeconds(.8f);
            float y0 = PlayerMovement.Instance.Feet.y;
            float top = y0;
            int grabs = 0;
            int tries = 0;
            for (int i = 0; i < 12; i++)
            {
                int height = i % 2;
                var point = collider.ClosestPoint(FromHead(new Vector3(height == 0 ? -.13f : .13f, .22f, .5f)));
                if (point.y > b.max.y - .08f)
                    break;
                tries++;
                yield return Move(height, ToHead(point), .16f);
                if (height == 0)
                    mgL = 1;
                else
                    mgR = 1;
                yield return null;
                yield return null;
                yield return null;
                if (PlayerMovement.Instance.hands[height].climb)
                    grabs++;
                if (height == 0)
                    mgR = 0;
                else
                    mgL = 0;
                var offset = height == 0 ? leftHandGoal : rightHandGoal;
                yield return Move(height, new Vector3(offset.x, -.30f, offset.z), .3f);
                top = Mathf.Max(top, PlayerMovement.Instance.Feet.y);
                if (i == 3)
                    TestSettings.Shot("climb");
            }

            TestSettings.Log("HANDS climbing " + collider.name + " in " + where + ": " + grabs + " of " + tries + " grabs, feet "
                + y0.ToString("0.00") + " > " + top.ToString("0.00") + " m, top " + b.max.y.ToString("0.00"));
            mgL = mgR = 0;
            yield return new WaitForSeconds(.8f);
        }

        public static System.Collections.IEnumerator Hands()
        {
            yield return new WaitForSeconds(.6f);
            int walls = 0;
            foreach (var collider in UnityEngine.Object.FindObjectsByType<Collider>())
            {
                if (collider.gameObject.layer == GameConstants.Climb && collider.bounds.min.y < 1.3f && walls++ < 2)
                    yield return Climb(collider, Vector3.zero, "the castle");
            }

            TestSettings.Log("HANDS climbable walls in the castle: " + walls);
            int sd = TestSettings.seed;
            if (sd == 0)
            {
                for (sd = 1; sd < 900; sd++)
                {
                    World.Plan(sd, Mathf.Max(0, TestSettings.floor));
                    if (World.rooms.Exists(otherRoom => otherRoom.type == RoomType.Climb)
                        && World.rooms.Exists(otherRoom => otherRoom.type == RoomType.Levers))
                        break;
                }

                World.rooms.Clear();
                World.links.Clear();
                TestSettings.Log("HANDS using seed " + sd);
            }

            MultiplayerManager
                .SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(sd).Byte(0).Byte(0).Float(MultiplayerManager.Clock)
                .Byte(Mathf.Max(0, TestSettings.realm)));
            GameManager.Instance.StartCoroutine(Jump(Mathf.Max(0, TestSettings.floor)));
            yield return new WaitForSeconds(1);
            while (DungeonRun.phase != RunPhase.Dungeon || !World.ready || DungeonRun.floor != Mathf.Max(0, TestSettings.floor))
                yield return null;
            yield return new WaitForSeconds(1);
            foreach (var q in World.rooms)
            {
                q.state = RoomState.Done;
                q.taken = true;
            }

            var rest = rightHandGoal;
            Room pr = null;
            Breakable breakable = null;
            foreach (var q in World.rooms)
            {
                foreach (var k in q.breakables)
                {
                    if (breakable == null && k.kind != "crackwall" && !k.gone)
                    {
                        breakable = k;
                        pr = q;
                    }
                }
            }

            if (breakable != null)
            {
                var direction = (pr.center - breakable.position).Flat().normalized;
                PlayerMovement.Instance.Teleport(breakable.position + direction * .70f, Helpers.YawOf(-direction));
                yaw = Helpers.YawOf(-direction);
                pitch = 30;
                yield return new WaitForSeconds(.6f);
                yield return Move(1,
                    ToHead(breakable.position + direction * (breakable.radius + .05f) + Vector3.up * breakable.height * .6f), .4f);
                mgR = 1;
                yield return new WaitForSeconds(.15f);
                TestSettings.Log("HANDS grabbed " + breakable.kind + ": holding " + GameMenus.holding[1] + " gone " + breakable.gone);
                TestSettings.Shot("pot");
                yaw = Helpers.YawOf(direction);
                pitch = 5;
                yield return Move(1, new Vector3(.25f, .05f, .05f), .3f);
                Enemy.Spawn(EnemyKind.Gloop, World.Free(pr, breakable.position + direction * 3.2f), 0, EliteKind.None, 1, 1);
                yield return new WaitForSeconds(1.2f);
                var enemy = Enemy.All.Find(otherEnemy => otherEnemy.kind == EnemyKind.Gloop && !otherEnemy.dead);
                float hp0 = enemy != null ? enemy.health : -1;
                if (enemy != null)
                    yaw = Helpers.YawOf(enemy.position - PlayerMovement.Instance.head);
                TestSettings.Shot("aim");
                yield return Move(1, new Vector3(.10f, .05f, .62f), .12f);
                mgR = 0;
                yield return new WaitForSeconds(1.2f);
                TestSettings.Log("HANDS threw it: holding " + GameMenus.holding[1] + " enemy health " + hp0 + " > "
                    + (enemy == null || enemy.dead ? 0 : enemy.health));
                foreach (var otherEnemy in Enemy.All.ToArray())
                    otherEnemy.Vanish();
            }

            RunInventory.back = new Weapon(WeaponKind.Sword);
            string was = RunInventory.weapons[1].Name + " / back " + RunInventory.back.Name;
            yield return Move(1, new Vector3(.12f, 0, -.22f), .3f);
            mgR = 1;
            yield return new WaitForSeconds(.1f);
            TestSettings.Log("HANDS back swap: " + was + " > " + RunInventory.weapons[1].Name + " / back " + RunInventory.back.Name);
            yield return Move(1, rest, .3f);
            TestSettings.Shot("sword");
            mgR = 0;
            yield return new WaitForSeconds(.3f);
            var thing = GameMenus.things.Find(interactable => interactable.label == "lever" && interactable.transform);
            if (thing != null)
            {
                var bs = thing.transform.parent;
                var front = bs.forward;
                PlayerMovement.Instance.Teleport(bs.position + front * .52f, Helpers.YawOf(-front));
                yaw = Helpers.YawOf(-front);
                pitch = 10;
                yield return new WaitForSeconds(.8f);
                yield return Move(1, ToHead(thing.Position), .4f);
                mgR = 1;
                yield return new WaitForSeconds(.12f);
                int hold = GameMenus.holding[1];
                float a0 = Vector3.SignedAngle(Vector3.up, thing.transform.up, bs.right);
                TestSettings.Shot("lever");
                float sz = bs.lossyScale.x;
                yield return Move(1, ToHead(bs.position + (Vector3.up * (.80f + .36f) + front * .38f) * sz), .6f);
                yield return new WaitForSeconds(.15f);
                TestSettings.Log("HANDS lever in " + thing.room.type + ": holding " + hold + " angle " + a0.ToString("0") + " > "
                    + Vector3.SignedAngle(Vector3.up, thing.transform.up, bs.right).ToString("0"));
                TestSettings.Shot("lever");
                mgR = 0;
                yield return Move(1, rest, .3f);
                TestSettings.Log("HANDS lever let go: holding " + GameMenus.holding[1]);
            }
            else
            {
                TestSettings.Log("HANDS no lever on this floor");
            }

            var find = World.rooms.Find(otherRoom => otherRoom.type == RoomType.Climb);
            if (find != null)
            {
                leftHandGoal = new Vector3(-.25f, -.35f, .3f);
                rightHandGoal = rest;
                PlayerMovement.Instance.Teleport(World.Free(find, find.center + Vector3.forward * 8), 180);
                yaw = 180;
                pitch = 0;
                yield return new WaitForSeconds(1.2f);
                TestSettings.Shot("tower");
            }

            Collider best = null;
            foreach (var collider in UnityEngine.Object.FindObjectsByType<Collider>())
            {
                if (collider.gameObject.layer == GameConstants.Climb && collider.bounds.size.y > 1.2f && collider.bounds.min.y < 1.3f
                    && World.RoomAt(collider.bounds.center) != null && (best == null || collider.bounds.size.y > best.bounds.size.y))
                    best = collider;
            }

            if (best)
            {
                var roomAt = World.RoomAt(best.bounds.center);
                yield return Climb(best, roomAt.center, roomAt.type.ToString());
            }
            else
            {
                TestSettings.Log("HANDS nothing to climb on this floor");
            }

            if (find != null)
            {
                var ch = GameMenus.things.Find(x => x.label == "chest" && x.room == find);
                if (ch != null)
                {
                    var old = new HashSet<Interactable>(GameMenus.things);
                    ch.onUse(1);
                    yield return new WaitForSeconds(1.5f);
                    foreach (var x in GameMenus.things)
                    {
                        if (!old.Contains(x) && x.room == find && x.transform && !x.gone)
                        {
                            int walkCode = find.WalkCode(x.transform.position);
                            TestSettings.Log("HANDS tower prize " + x.label + " at " + (x.transform.position - find.center).ToString("0.0")
                                + " ground " + walkCode);
                            break;
                        }
                    }
                }
                else
                {
                    TestSettings.Log("HANDS no chest in the tower room");
                }
            }

            TestSettings.Report("hands done");
            TestSettings.Quit();
        }

        // ---------- pictures of the arms: from your own eyes, and of a friend from the side
        public static System.Collections.IEnumerator ArmPics()
        {
            yield return new WaitForSeconds(.6f);
            var place = new Vector3(0, 0, .6f);
            var player = Player.Add(3, false);
            player.SetInfo("Friend", 0, 0);
            var rotation = Quaternion.Euler(0, 200, 0);
            var poses = new (string n, Vector3 l, Vector3 r, float up)[]
            {
                ("rest", new Vector3(-.24f, -.36f, .22f), new Vector3(.24f, -.36f, .22f), 0),
                ("near", new Vector3(-.14f, -.22f, .20f), new Vector3(.14f, -.22f, .20f), 0),
                ("run", new Vector3(-.2f, -.62f, .34f), new Vector3(.2f, -.56f, -.30f), .04f),
                ("forward", new Vector3(-.12f, -.12f, .66f), new Vector3(.12f, -.12f, .66f), 0),
                ("high", new Vector3(-.22f, .34f, .30f), new Vector3(.2f, -.5f, .2f), 0),
                ("wide", new Vector3(-.70f, -.14f, .10f), new Vector3(.70f, -.14f, .10f), 0),
                ("down", new Vector3(-.2f, -.58f, .10f), new Vector3(.2f, -.58f, .10f), 0)
            };
            foreach (var pose in poses)
            {
                leftHandGoal = pose.l;
                rightHandGoal = pose.r;
                mgL = mgR = 0;
                PlayerMovement.Instance.Teleport(place + new Vector3(.25f, 0, -1.25f), 0);
                yaw = -10;
                pitch = 14;
                var hp = place + Vector3.up * (.64f + pose.up);
                void Tell()
                {
                    var message = new MessageBuffer();
                    message.Short((int)(Time.unscaledTimeAsDouble * 1000 % 65536)).Vector(hp).Turn(rotation);
                    foreach (var h in new[] { pose.l, pose.r })
                    {
                        int width = new Weapon(WeaponKind.Fist).Pack;
                        message.Near(rotation * h).Turn(rotation * Quaternion.Euler(20, 0, 0)).Byte(0).Short(width).Byte(width >> 16);
                    }

                    message.Short(100).Short(100);
                    player.ReadPose(message);
                }

                for (float t = 0; t < 1.2f; t += Time.deltaTime)
                {
                    Tell();
                    yield return null;
                }

                TestSettings.hideMe = true;
                Tell();
                yield return null;
                Tell();
                yield return null;
                TestSettings.Shot("friend_" + pose.n);
                Tell();
                yield return null;
                Tell();
                yield return null;
                TestSettings.hideMe = false;
                PlayerMovement.Instance.Teleport(new Vector3(6.5f, 0, 4), 90);
                yaw = 90;
                pitch = pose.n is "forward" or "high" ? 0 : 26;
                yield return new WaitForSeconds(.4f);
                TestSettings.Shot("own_" + pose.n);
                yield return null;
                yield return null;
            }

            GameMenus.Pause();
            yield return new WaitForSecondsRealtime(.8f);
            TestSettings.Shot("menu");
            yield return new WaitForSecondsRealtime(.3f);
            GameMenus.Close();
            TestSettings.Report("arms done");
            TestSettings.Quit();
        }

    }
}
