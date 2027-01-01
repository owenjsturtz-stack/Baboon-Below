using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The robot plays a dungeon run: finds rooms, opens doors, takes rewards.</summary>
    public static partial class TestRobot
    {
        static void Stuck(float deltaTime)
        {
            var point = PlayerMovement.Instance.head;
            if (TestSettings.paws && Time.time > lastLog + (TestSettings.extra.TryGetValue("-bb-often", out var often) ? TestSettings.Number(often) : 15))
            {
                lastLog = Time.time;
                TestSettings.Log("DOING " + doing + " at " + point.ToString("0.0")
                    + (World.currentRoom != null ? " room " + World.currentRoom.id + " " + World.currentRoom.type + " "
                    + World.currentRoom.state + " local " + (point - World.currentRoom.center).ToString("0.0") : "") + " speed "
                    + PlayerMovement.Instance.velocity.magnitude.ToString("0.0") + " feet "
                    + PlayerMovement.Instance.Feet.y.ToString("0.00") + " hold " + PlayerMovement.Instance.anchored);
                if (World.currentRoom != null && World.currentRoom != mapOf)
                {
                    mapOf = World.currentRoom;
                    var room = World.currentRoom;
                    for (int z = 0; z < room.height; z++)
                    {
                        string row = "";
                        for (int x = 0; x < room.width; x++)
                            row += room.map[x, z];
                        string nav = "";
                        int count = Mathf.RoundToInt(Mathf.Sqrt(room.walkable.Length / (float)(room.width * room.height)));
                        for (int k = 0; k < count; k++)
                        {
                            nav += "  ";
                            for (int x = 0; x < room.width * count; x++)
                                nav += room.walkable[(z * count + k) * room.width * count + x];
                        }

                        TestSettings.Log("MAP " + room.id + " " + row + nav);
                    }
                }

                if (World.currentRoom != null)
                    TestSettings.Log("NAV " + World.currentRoom.WalkCode(PlayerMovement.Instance.Feet) + " links "
                        + string.Join(" ",
                        World.currentRoom.links.ConvertAll(corridor => corridor.Other(World.currentRoom).id + ":"
                        + (corridor.middle - World.currentRoom.center).ToString("0.0"))));
            }

            bool tryMove = TestSettings.paws ? pawGo : ControllerInput.walk.magnitude > .3f;
            if (tryMove && (point - lastP).Flat().magnitude < deltaTime * .4f)
                stuckT += deltaTime;
            else
                stuckT = Mathf.Max(0, stuckT - deltaTime * 2);
            lastP = point;
            if (stuckT > .8f && Mathf.Repeat(stuckT, .8f) < deltaTime * 1.5f)
            {
                HopUp();
                strafe = -strafe;
            }

            if (stuckT > 5)
            {
                stuckT = 0;
                TestSettings.stuck++;
                TestSettings.Log("STUCK at " + point.ToString("0.0") + " room "
                    + (World.currentRoom != null ? World.currentRoom.id + " " + World.currentRoom.type + " local "
                    + (point - World.currentRoom.center).ToString("0.0") : "-") + " doing " + doing);
                if (World.currentRoom != null)
                    PlayerMovement.Instance.Teleport(World.Free(World.currentRoom, World.currentRoom.center), yaw);
                tried.Clear();
            }
        }

        // ---------- inside the temple
        static Room Here()
        {
            var point = PlayerMovement.Instance.head;
            foreach (var room in World.rooms)
            {
                if (room.Contains(point, 0))
                    return room;
            }

            return null;
        }

        static Dictionary<int, int> Dist(Room room)
        {
            var d = new Dictionary<int, int>
            {
                {
                    room.id,
                    0
                }
            };
            var rooms = new Queue<Room>();
            rooms.Enqueue(room);
            while (rooms.Count > 0)
            {
                var roomA = rooms.Dequeue();
                foreach (var corridor in roomA.links)
                {
                    if (corridor.secret && !corridor.opened)
                        continue;
                    var otherRoom = corridor.Other(roomA);
                    if (d.ContainsKey(otherRoom.id))
                        continue;
                    if (corridor.sealedDoor && DungeonRun.SealsLeft > 0 && !corridor.opened)
                        continue;
                    d[otherRoom.id] = d[roomA.id] + 1;
                    rooms.Enqueue(otherRoom);
                }
            }

            return d;
        }

        static Vector3 DoorIn(Corridor corridor, Room room, float inset)
        {
            var offset = (corridor.middle - room.center).Flat().normalized;
            float height = Mathf.Abs(offset.x) > .5f ? room.HalfWidth : room.HalfHeight;
            return room.center + offset * (height - inset);
        }

        static void GoRoom(Room room, float deltaTime)
        {
            var here = Here();
            var point = PlayerMovement.Instance.Feet;
            var dist = Dist(room);
            Vector3 direction;
            if (here == null)
            {
                Corridor best = null;
                float bestDistance = 1e9f;
                foreach (var corridor in World.links)
                {
                    float squaredLength = (corridor.middle - point).Flat().sqrMagnitude;
                    foreach (var corridorPart in corridor.parts)
                    {
                        if (corridor.InPart(point, corridorPart, .3f))
                            squaredLength = -1;
                    }

                    if (squaredLength < bestDistance)
                    {
                        bestDistance = squaredLength;
                        best = corridor;
                    }
                }

                int da = dist.TryGetValue(best.roomA.id, out var x) ? x : 99;
                int db = dist.TryGetValue(best.roomB.id, out var y) ? y : 99;
                var side = da < db ? best.roomA : best.roomB;
                direction = DoorIn(best, side, 1f) - point;
            }
            else if (here == room)
            {
                direction = World.Flow(point, World.Free(room, room.center));
            }
            else
            {
                Corridor nx = null;
                int bd = 99;
                foreach (var corridor in here.links)
                {
                    if (corridor.secret && !corridor.opened)
                        continue;
                    var otherRoom = corridor.Other(here);
                    if (dist.TryGetValue(otherRoom.id, out var k) && k < bd)
                    {
                        bd = k;
                        nx = corridor;
                    }
                }

                if (nx == null)
                    return;
                var doorIn = DoorIn(nx, here, .7f);
                direction = (doorIn - point).Flat().magnitude < .55f ? nx.middle - point : World.Flow(point, doorIn);
            }

            if (direction.sqrMagnitude > .001f)
            {
                LookAt(PlayerMovement.Instance.head + direction.Flat().normalized * 3 + Vector3.down * .5f, deltaTime, 6);
                Walk(direction);
            }
        }

        static int WorstHand => RunInventory.weapons[0].Damage * (RunInventory.weapons[0].Type.Caster ? 2
            : 1) < RunInventory.weapons[1].Damage * (RunInventory.weapons[1].Type.Caster ? 2 : 1) ? 0 : 1;

        static void Play(float deltaTime)
        {
            var movement = PlayerMovement.Instance;
            var localPlayer = Player.LocalPlayer;
            var here = Here();
            foreach (var projectile in Projectile.All)
            {
                if (projectile.kind == ProjectileKind.Wave && projectile.owner < 0)
                {
                    float distance = (movement.Feet - projectile.position).Flat().magnitude - projectile.age * projectile.velocity.x;
                    if (distance > 0 && distance < 1.5f && movement.grounded && Helpers.Chance(.35f))
                        HopUp();
                }
            }

            if (DungeonRun.InFight)
            {
                Fight(deltaTime);
                return;
            }

            slamT = -1;
            var things = GameMenus.things;
            Interactable want = null;
            float bestDistance = 1e9f;
            foreach (var thing in things)
            {
                if (!thing.IsAvailable || thing.onUse == null || skip.Contains(thing) || thing.room != World.currentRoom || here == null)
                    continue;
                if (thing.label == "lever" && thing.room.type == RoomType.Levers && thing != SpecialRooms.Hint(thing.room))
                    continue;
                if (thing.label == "weapon")
                {
                    var weapon = thing.data();
                    int worst = WorstHand;
                    if (weapon.Damage * (weapon.Type.Caster ? 2.2f : 1) < RunInventory.weapons[worst].Damage * 1.05f
                        || Time.time - thing.bornAt > 25)
                    {
                        skip.Add(thing);
                        continue;
                    }
                }

                if (thing.label == "fruit" && localPlayer.health > localPlayer.maxHp * .75f && !thing.title().StartsWith("Big"))
                    continue;
                float distance = (thing.Position - movement.head).Flat().magnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    want = thing;
                }
            }

            if (want != null)
            {
                doing = "take " + want.label;
                useT += deltaTime * 2;
                LookAt(want.Position, deltaTime);
                if (bestDistance > .45f)
                {
                    var forward = World.Flow(movement.Feet, want.Position.WithY(0));
                    Walk(forward.sqrMagnitude > .01f ? forward : want.Position - movement.Feet, bestDistance < .9f ? .5f : 1);
                }

                if (bestDistance < .95f)
                {
                    reach = want.Position;
                    if (useT > (want.label == "lever" ? 60 : 7))
                    {
                        skip.Add(want);
                        TestSettings.Log("could not take " + want.label);
                        useT = 0;
                    }

                    if (want.label == "weapon" ? useT > 1.2f : Mathf.Repeat(useT, 3) > 2.9f)
                    {
                        want.onUse(want.label == "weapon" ? WorstHand : 1);
                        if (want.label == "weapon")
                        {
                            skip.Add(want);
                            useT = 0;
                        }
                    }
                }
                else if (useT > 25)
                {
                    skip.Add(want);
                    TestSettings.Log("could not reach " + want.label + " dist " + bestDistance.ToString("0.0"));
                    useT = 0;
                }

                return;
            }

            useT = 0;
            foreach (var button in GameMenus.btns)
            {
                if (!button.Shown || !button.IsUsable || here == null || (button.transform.position - movement.head).magnitude > 3.2f
                    || button.label.text.StartsWith("NEW") || button.label.text.StartsWith("GO")
                    || tried.Contains(button.transform.GetHashCode()) || Helpers.Chance(.5f))
                    continue;
                tried.Add(button.transform.GetHashCode());
                TestSettings.Log("press " + button.label.text.Replace("\n", " / "));
                button.Press(1);
                return;
            }

            foreach (var offset in Stuffs())
            {
                doing = "orb";
                LookAt(offset, deltaTime);
                Walk(World.Flow(movement.Feet, offset.WithY(0)));
                if (offset.y > 1.2f && (offset - movement.head).Flat().magnitude < .8f)
                    HopUp();
                reach = (offset - movement.head).magnitude < 1.1f ? offset : Vector3.zero;
                return;
            }

            Room go = null;
            int gd = 99;
            var hr = World.currentRoom;
            var dist = Dist(hr);
            bool exitOnly = TestSettings.rush && DungeonRun.SealsLeft == 0;
            foreach (var otherRoom in World.rooms)
            {
                if (otherRoom.seen && !(otherRoom.Fight && otherRoom.state != RoomState.Done) && !(otherRoom.type == RoomType.Exit)
                    && !(otherRoom.type == RoomType.Boss))
                    continue;
                if (!dist.TryGetValue(otherRoom.id, out var k))
                    continue;
                if (otherRoom.type == RoomType.Exit || otherRoom.type == RoomType.Boss)
                    k += exitOnly ? -50 : 50;
                else if (TestSettings.rush && !otherRoom.Fight)
                    k += 20;
                if (k < gd)
                {
                    gd = k;
                    go = otherRoom;
                }
            }

            if (go == null)
            {
                doing = "nothing to do";
                foreach (var otherRoom in World.rooms)
                {
                    if (otherRoom.type == RoomType.Boss || otherRoom.type == RoomType.Exit)
                        go = otherRoom;
                }
            }

            if (go == null)
                return;
            doing = "go to " + go.id + " " + go.type;
            if (go == here && Exit(out var ex))
            {
                doing = "jump in";
                LookAt(ex + Vector3.up * .4f, deltaTime);
                var forward = World.Flow(movement.Feet, ex);
                if ((ex - movement.Feet).Flat().magnitude > .5f)
                    Walk(forward.sqrMagnitude > .01f ? forward : ex - movement.Feet);
                if (DungeonRun.FloorInWorld == 5 && DungeonRun.won
                    && (TestSettings.floor < 0 || DungeonRun.floor >= TestSettings.floor + 0))
                {
                    foreach (var button in GameMenus.btns)
                    {
                        if (button.Shown && button.label.text == "TAKE IT HOME")
                        {
                            TestSettings.Shot("win");
                            button.Press(1);
                            return;
                        }
                    }
                }

                return;
            }

            GoRoom(go, deltaTime);
        }

        static bool Exit(out Vector3 point)
        {
            point = default;
            foreach (var target in World.currentRoom.root.GetComponentsInChildren<Transform>())
            {
                if (target.name == "way down")
                {
                    point = target.position;
                    return true;
                }
            }

            return false;
        }

        static IEnumerable<Vector3> Stuffs()
        {
            if (World.currentRoom == null || World.currentRoom.type != RoomType.Challenge)
                yield break;
            Transform board = null;
            float bestDistance = 1e9f;
            foreach (Transform target in World.currentRoom.root)
            {
                if (target.name == "orb" && target.gameObject.activeSelf)
                {
                    float distance = (target.position - PlayerMovement.Instance.head).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        board = target;
                    }
                }
            }

            if (board)
                yield return board.position;
        }

    }
}
