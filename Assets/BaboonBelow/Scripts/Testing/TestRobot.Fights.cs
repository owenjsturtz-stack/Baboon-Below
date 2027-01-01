using System;
using System.Collections;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Test steps for the golden idol and for the balance of monsters: "begin" starts a run, "idol room", "idol lift", "idol door", "idol wait",
    /// "foe Brute 1" puts one monster of this kind in front of the robot, and "place Climb 4.3 3.7 90" puts the robot into a room of this kind,
    /// on top of whatever is there.
    /// </summary>
    public static partial class TestRobot
    {
        static bool carriesIdol;
        static int pressingHand = -1;
        static float highestHead;

        /// <summary>What the hands do in these tests: hold the idol, or press one hand deep into the floor.</summary>
        static void FightHands()
        {
            if (carriesIdol)
                ControllerInput.Right.grip = 1;
            if (pressingHand < 0)
                return;
            var movement = PlayerMovement.Instance;
            var place = movement.Feet + Quaternion.Euler(0, yaw, 0) * new Vector3(pressingHand == 0 ? -.26f : .26f, -.25f, .2f);
            if (pressingHand == 0)
                ControllerInput.Left.position = ToLocal(place);
            else
                ControllerInput.Right.position = ToLocal(place);
            highestHead = Mathf.Max(highestHead, movement.head.y);
        }

        static IEnumerator Press(int hand)
        {
            float before = highestHead = PlayerMovement.Instance.head.y;
            pressingHand = hand;
            yield return new WaitForSeconds(.6f);
            pressingHand = -1;
            TestSettings.Log("PRESS " + (hand == 0 ? "left" : "right") + " hand, idol in the right one: " + carriesIdol + ", head went up "
                + ((highestHead - before) * 100).ToString("0") + " cm");
        }

        static Room IdolRoom => World.rooms.Find(room => room.type == RoomType.Idol);

        static bool StepFights(string step, string[] words, ref Func<bool> ok, ref float max)
        {
            if (step == "begin")
            {
                int seed = TestSettings.seed != 0 ? TestSettings.seed : 1;
                int floor = Mathf.Max(0, TestSettings.floor);
                MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(seed).Byte(0).Byte(false)
                    .Float(MultiplayerManager.Clock).Byte(Mathf.Max(0, TestSettings.realm)));
                GameManager.Instance.StartCoroutine(Jump(floor));
                ok = () => DungeonRun.phase == RunPhase.Dungeon && World.ready && DungeonRun.floor == floor;
                max = 20;
                return true;
            }

            if (step == "place")
            {
                float Number(int i) => words.Length > i ? TestSettings.Number(words[i]) : 0;
                var target = World.rooms.Find(room => room.type.ToString() == words[1]);
                if (target == null)
                {
                    TestSettings.Log("PLACE there is no " + words[1] + " on this floor");
                    return true;
                }

                var above = target.center + new Vector3(Number(2), 3, Number(3)); // below the ceiling
                if (Physics.Raycast(above, Vector3.down, out var ground, 20, 1 << GameConstants.World))
                    above = ground.point;
                PlayerMovement.Instance.Teleport(above, Number(4));
                yaw = Number(4);
                pitch = 8;
                look = true;
                TestSettings.Log("PLACE on the height " + above.y.ToString("0.00") + " in " + target.type);
                return true;
            }

            if (step == "foe")
            {
                var kind = (EnemyKind)Enum.Parse(typeof(EnemyKind), words[1]);
                var movement = PlayerMovement.Instance;
                var place = World.Free(World.currentRoom, movement.Feet + movement.headRot * Vector3.forward * 2.5f);
                Enemy.Spawn(kind, place, movement.Yaw + 180, EliteKind.None, TestSettings.Number(words[2]), DungeonRun.DmgMul);
                return true;
            }

            if (step == "press")
            {
                GameManager.Instance.StartCoroutine(Press(words[1] == "left" ? 0 : 1));
                return true;
            }

            if (step != "idol")
                return false;
            var room = IdolRoom;
            if (room == null)
            {
                TestSettings.Log("IDOL no such room on this floor");
                return true;
            }

            var idol = GameMenus.things.Find(thing => thing.title != null && thing.room == room && thing.title() == "The Golden Idol");
            switch (words[1])
            {
                case "room":
                    PlayerMovement.Instance.Teleport(World.Free(room, idol.transform.position + (room.center - idol.transform.position)
                        .Flat().normalized * 1.1f), Helpers.YawOf((idol.transform.position - room.center).Flat()));
                    look = true;
                    yaw = Helpers.YawOf((idol.transform.position - room.center).Flat());
                    pitch = 14;
                    break;
                case "lift":
                    TestSettings.Log("IDOL may be lifted: " + idol.IsAvailable);
                    carriesIdol = true;
                    idol.onUse(1);
                    ok = () => SpecialRooms.IdolAwake && GameMenus.CarriesHeavy(1);
                    max = 3;
                    break;
                case "door":
                    PlayerMovement.Instance.Teleport(room.links[0].middle, 0);
                    ok = () => !SpecialRooms.IdolAwake && !GameMenus.CarriesHeavy(1);
                    max = 3;
                    break;
                case "drop":
                    carriesIdol = false;
                    ok = () => SpecialRooms.IdolAwake && !GameMenus.CarriesHeavy(1);
                    max = 2;
                    break;
                case "wait":
                    ok = () => !SpecialRooms.IdolAwake;
                    max = 30;
                    break;
            }

            return true;
        }
    }
}
