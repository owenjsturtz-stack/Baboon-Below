using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>A simple robot that plays the game to test it.</summary>
    public static partial class TestRobot
    {
        static float yaw;
        static float pitch;
        static float leftSwing = -1;
        static float rightSwing = -1;
        static float think;
        static float stuckT;
        static float jumpT;
        static float nextSwing;
        static float phase;
        static float slamT = -1;
        static float useT;
        static float strafe = 1;
        static float strafeT;
        static float lastLog;
        static Vector3 lastP, goal;
        static Room lastRoom;
        static readonly HashSet<Interactable> skip = new HashSet<Interactable>();
        static readonly HashSet<int> tried = new HashSet<int>();
        static int runsDone;
        static int lastFloor = -1;
        static RunPhase lastPhase;
        static float walkMax, menuAt;
        static Vector3 walkFrom;
        static string doing = "";
        static Quaternion ToLocal(Quaternion q) => Quaternion.Inverse(PlayerMovement.Instance.root.rotation) * q;
        static Vector3 ToLocal(Vector3 w) => PlayerMovement.Instance.root.InverseTransformPoint(w);
        static void LookAt(Vector3 place, float deltaTime, float rate = 8)
        {
            var vector = place - PlayerMovement.Instance.head;
            if (vector.sqrMagnitude < .001f)
                return;
            yaw = Mathf.LerpAngle(yaw, Helpers.YawOf(vector), Helpers.Damp(rate, deltaTime));
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(-Mathf.Atan2(vector.y, vector.Flat().magnitude) * Mathf.Rad2Deg, -60, 60),
                Helpers.Damp(rate, deltaTime));
        }

        static Vector3 goDir;
        static float pawT;
        /// <summary>Walks like people do in a headset: no stick, only hands that push the floor away. A hand that is busy with a weapon doesn't help.</summary>
        static void Paws(float deltaTime)
        {
            var delta = goDir;
            goDir = Vector3.zero;
            pawGo = delta.sqrMagnitude > .09f;
            if (delta.sqrMagnitude < .01f || slamT >= 0)
            {
                chkT = 0;
                chkP = PlayerMovement.Instance.head;
                return;
            }

            chkT += deltaTime;
            if (chkT > 1.5f)
            {
                if ((PlayerMovement.Instance.head - chkP).Flat().magnitude < .9f)
                {
                    sideT = Helpers.RandomBetween(.8f, 1.5f);
                    sideS = -sideS;
                }

                chkT = 0;
                chkP = PlayerMovement.Instance.head;
            }

            if (sideT > 0)
            {
                sideT -= deltaTime;
                // it lets go of the vine it may be hanging on
                ControllerInput.Left.grip = ControllerInput.Right.grip = 0;
                delta = Quaternion.Euler(0, 85 * sideS, 0) * delta;
            }

            pawT += deltaTime * Mathf.Lerp(.5f, 1, delta.magnitude);
            var rotation = Quaternion.LookRotation(delta.normalized);
            var movement = PlayerMovement.Instance;
            for (int height = 0; height < 2; height++)
            {
                if (height == 0 ? leftSwing >= 0 : rightSwing >= 0 || pawBusy)
                    continue;
                var point = ToLocal(movement.head + rotation * PawAt(pawT, height));
                if (height == 0)
                    ControllerInput.Left.position = point;
                else
                    ControllerInput.Right.position = point;
            }
        }

        static bool pawBusy, pawGo;
        static float chkT, sideT;
        static int sideS = 1;
        static Vector3 chkP;
        /// <summary>Where a hand is while running: down in front, push the floor back, up and forward again.</summary>
        static Vector3 PawAt(float t, int height)
        {
            float repeat = Mathf.Repeat(t * 1.9f + height * .5f, 1);
            float z;
            float y;
            if (repeat < .5f)
            {
                z = Mathf.Lerp(.36f, -.32f, repeat * 2);
                y = -.72f;
            }
            else
            {
                float progress = (repeat - .5f) * 2;
                z = Mathf.Lerp(-.32f, .36f, progress);
                y = -.72f + .34f * Mathf.Sin(progress * Mathf.PI);
            }

            return new Vector3(height == 0 ? -.2f : .2f, y, z);
        }

        static void Walk(Vector3 direction, float speed = 1)
        {
            if (TestSettings.paws)
            {
                goDir = direction.Flat().normalized * Mathf.Clamp01(speed);
                return;
            }

            var local = Quaternion.Euler(0, -yaw, 0) * direction.Flat().normalized * speed;
            ControllerInput.walk = new Vector2(local.x, local.z);
        }

        /// <summary>People push off hard with both hands to get over things. The robot just takes off with the same speed.</summary>
        static void HopUp()
        {
            var movement = PlayerMovement.Instance;
            if (!movement.frozen && (movement.grounded || movement.anchored) && Time.time > jumpT)
            {
                jumpT = Time.time + .35f;
                movement.Launch(movement.velocity * .9f + Vector3.up * (4.7f - movement.velocity.y * .9f));
            }
        }

        public static void Drive(float deltaTime)
        {
            ControllerInput.headPos = new Vector3(0, 1.2f, 0);
            ControllerInput.walk = Vector2.zero;
            ControllerInput.Right.buttonA = false;
            ControllerInput.Left.trig = ControllerInput.Right.trig = 0;
            ControllerInput.Left.grip = ControllerInput.Right.grip = 1;
            ControllerInput.menu = false;
            if (DriveOnTestFloor())
                return;
            var movement = PlayerMovement.Instance;
            var localPlayer = Player.LocalPlayer;
            if (movement == null || localPlayer == null)
            {
                ControllerInput.headRot = Quaternion.identity;
                ControllerInput.SwingPose(ref ControllerInput.Right, 1, ref rightSwing, deltaTime);
                ControllerInput.SwingPose(ref ControllerInput.Left, -1, ref leftSwing, deltaTime);
                return;
            }

            if (DungeonRun.phase != lastPhase)
            {
                TestSettings.Report("now " + DungeonRun.phase);
                lastPhase = DungeonRun.phase;
                think = 0;
                tried.Clear();
                if (DungeonRun.phase == RunPhase.End)
                    TestSettings.Shot("end");
            }

            if (DungeonRun.phase == RunPhase.Dungeon && DungeonRun.floor != lastFloor)
            {
                lastFloor = DungeonRun.floor;
                TestSettings.Log("FLOOR " + (DungeonRun.floor + 1) + " " + World.biome.name + " rooms " + World.rooms.Count);
                skip.Clear();
                tried.Clear();
                lastRoom = null;
            }

            if (beat && DungeonRun.phase == RunPhase.Dungeon && Enemy.All.FindAll(enemy => !enemy.dead && enemy.Hittable).Count > 1)
            {
                beat = false;
                TestSettings.Log("DO beat " + GameOwner.Clear_() + " enemies at once");
            }

            if (TestSettings.friends > 0 || TestSettings.script != null && !TestSettings.playNow)
            {
                ControllerInput.Left.grip = ControllerInput.Right.grip = 0;
                Pose_(deltaTime);
                FilmHand(deltaTime);
                FightHands();
                ShowArms();
                return;
            }

            if (TestSettings.doors)
                Gait(deltaTime);
            if (TestSettings.hands)
            {
                ControllerInput.headRot = ToLocal(Quaternion.Euler(pitch, yaw, 0));
                ControllerInput.Left.position = ToLocal(FromHead(leftHandGoal));
                ControllerInput.Right.position = ToLocal(FromHead(rightHandGoal));
                ControllerInput.Left.rotation = ToLocal(Quaternion.Euler(20, yaw, 0) * leftHandTurn);
                ControllerInput.Right.rotation = ToLocal(Quaternion.Euler(20, yaw, 0) * rightHandTurn);
                ControllerInput.Left.grip = mgL;
                ControllerInput.Right.grip = mgR;
                return;
            }

            if (TestSettings.gallery)
            {
                LookAt(galAt, deltaTime, 30);
                ControllerInput.headRot = ToLocal(Quaternion.Euler(pitch, yaw, 0));
                ControllerInput.Left.grip = ControllerInput.Right.grip = 0;
                return;
            }

            if (TestSettings.walk)
            {
                WalkTest(deltaTime);
                return;
            }

            if (DungeonRun.phase == RunPhase.Camp)
            {
                InCamp(deltaTime);
            }
            else if (DungeonRun.phase == RunPhase.Dungeon)
            {
                think += deltaTime;
                if (TestSettings.stop == DungeonRun.floor && think > 4)
                {
                    TestSettings.stop = -2;
                    TestSettings.Log("leaving with " + Pack());
                    DungeonRun.ToCamp();
                    return;
                }

                if (TestSettings.stop == -3 && think > 1)
                {
                    TestSettings.stop = -4;
                    TestSettings.Log("back with " + Pack());
                }

                if (!localPlayer.down && !Rescue(deltaTime))
                    Play(deltaTime);
            }
            else if (DungeonRun.phase == RunPhase.End)
            {
                AtEnd(deltaTime);
            }

            ControllerInput.headRot = ToLocal(Quaternion.Euler(pitch, yaw, 0));
            if (useT > 0)
            {
                useT -= deltaTime;
            }

            if (slamT >= 0)
            {
                SlamPose(deltaTime);
            }
            else
            {
                ControllerInput.SwingPose(ref ControllerInput.Right, 1, ref rightSwing, deltaTime);
                ControllerInput.SwingPose(ref ControllerInput.Left, -1, ref leftSwing, deltaTime);
            }

            if (reach.sqrMagnitude > .01f)
            {
                ControllerInput.Right.position = ToLocal(reach);
                ControllerInput.Right.rotation = ToLocal(Quaternion.LookRotation(reach - movement.head));
                ControllerInput.Right.grip = Mathf.Repeat(Time.time, .5f) < .25f ? 0 : 1;
                reach = Vector3.zero;
                pawBusy = true;
            }
            else
            {
                pawBusy = false;
            }

            if (TestSettings.paws)
                Paws(deltaTime);
            FilmHand(deltaTime);
            Stuck(deltaTime);
        }

        static float bonkT = -1;
        static float pokeT = -1;
        static float tossT = -1;
        static float runT;
        static float flyT;
        static float airT;
        static bool look, holds, holdL, beat;
        static Transform pokeAt;
        /// <summary>The hands in tests with a list of steps: swing the hammer at somebody, hold it up, or hold up the menu.</summary>
        static void Pose_(float deltaTime)
        {
            var movement = PlayerMovement.Instance;
            var q = Quaternion.Euler(0, yaw, 0);
            if (!look)
                return;
            ControllerInput.headRot = ToLocal(Quaternion.Euler(pitch, yaw, 0));
            ControllerInput.Left.position = ToLocal(movement.head + q * new Vector3(-.26f, -.40f, .16f));
            ControllerInput.Right.position = ToLocal(movement.head + q * new Vector3(.26f, -.40f, .16f));
            ControllerInput.Left.rotation = ControllerInput.Right.rotation = ToLocal(q * Quaternion.Euler(30, 0, 0));
            if (holdL)
            {
                ControllerInput.Left.position = ToLocal(movement.head + q * new Vector3(-.13f, -.42f, .42f));
                ControllerInput.Left.rotation = ToLocal(q);
            }

            if (pokeT >= 0)
            {
                pokeT += Time.unscaledDeltaTime;
                if (!pokeAt || pokeT > .9f)
                {
                    pokeT = -1;
                    return;
                }

                float z = pokeT < .4f ? -.17f : pokeT < .7f ? Mathf.Lerp(-.17f, .025f, (pokeT - .4f) / .25f) : -.17f;
                var f = pokeAt.rotation;
                ControllerInput.Right.rotation = ToLocal(f);
                ControllerInput.Right.position =
                    ToLocal(pokeAt.parent.TransformPoint(new Vector3(pokeAt.localPosition.x, pokeAt.localPosition.y, -.012f))
                    + f * Vector3.forward * (z - .075f));
                return;
            }

            if (bonkT >= 0)
            {
                bonkT += deltaTime;
                float progress = Mathf.Clamp01((bonkT - .5f) / .20f);
                ControllerInput.Right.grip = 1;
                ControllerInput.Right.position = ToLocal(movement.head + q * Vector3.Lerp(new Vector3(.22f, .20f, .10f),
                    new Vector3(.08f, -.20f, .52f), progress));
                ControllerInput.Right.rotation = ToLocal(q * Quaternion.Euler(Mathf.Lerp(-90, 50, progress), 0, 0));
                if (bonkT > 1.2f)
                    bonkT = -1;
            }
            else if (tossT >= 0)
            {
                tossT += deltaTime;
                float progress = Mathf.Clamp01((tossT - .5f) / .16f);
                ControllerInput.Right.grip = tossT < .61f ? 1 : 0;
                ControllerInput.Right.position = ToLocal(movement.head + q * Vector3.Lerp(new Vector3(.22f, .05f, -.10f),
                    new Vector3(.12f, .08f, .62f), progress));
                ControllerInput.Right.rotation = ToLocal(q * Quaternion.Euler(-60, 0, 0));
                if (tossT > 1)
                    tossT = -1;
            }
            else if (holds)
            {
                ControllerInput.Right.grip = 1;
                ControllerInput.Right.position = ToLocal(movement.head + q * new Vector3(.20f, -.34f, .52f));
                ControllerInput.Right.rotation = ToLocal(q * Quaternion.Euler(-50, -30, 0));
            }

            if (runT > 0)
            {
                runT -= deltaTime;
                ControllerInput.walk = Vector2.up;
            }

            if (flyT > 0)
            {
                flyT -= deltaTime;
                ControllerInput.Right.buttonA = true;
            }

            if (airT > 0)
            {
                airT -= deltaTime;
                ControllerInput.Left.trig = ControllerInput.Right.trig = 1;
            }
        }

        static Vector3 reach;
        static void SlamPose(float deltaTime)
        {
            slamT += deltaTime;
            float progress = slamT;
            float y = progress < .25f ? .25f : progress < .40f ? Mathf.Lerp(.25f, -.85f, (progress - .25f) / .15f) : -.7f;
            for (int i = 0; i < 2; i++)
            {
                var point = ControllerInput.headPos + ControllerInput.headRot * Vector3.zero
                    + ToLocal(Quaternion.Euler(0, yaw, 0)) * new Vector3(i == 0 ? -.16f : .16f, y, .32f);
                if (i == 0)
                {
                    ControllerInput.Left.position = point;
                    ControllerInput.Left.rotation = ToLocal(Quaternion.Euler(30, yaw, 0));
                    ControllerInput.Left.grip = 0;
                }
                else
                {
                    ControllerInput.Right.position = point;
                    ControllerInput.Right.rotation = ToLocal(Quaternion.Euler(30, yaw, 0));
                    ControllerInput.Right.grip = 0;
                }
            }

            if (slamT > .6f)
                slamT = -1;
        }

        static void Swing()
        {
            if (Time.time < nextSwing)
                return;
            nextSwing = Time.time + .27f;
            if (rightSwing < 0)
                rightSwing = 0;
            else if (leftSwing < 0)
                leftSwing = 0;
        }

        static string Pack()
        {
            string text = "floor " + (DungeonRun.floor + 1) + " seed " + DungeonRun.seed + " hp " + Player.LocalPlayer.health.ToString("0")
                + "/" + Player.LocalPlayer.maxHp + " bananas " + RunInventory.bananas + " time "
                + Helpers.Time(MultiplayerManager.Clock - DungeonRun.startAt) + " " + RunInventory.weapons[0].Name + " / "
                + RunInventory.weapons[1].Name + " boons";
            foreach (int i in RunInventory.order)
                text += " " + (BoonKind)i + RunInventory.boon[i];
            return text;
        }

        /// <summary>Walks to a friend who is down and holds a hand on them.</summary>
        static bool Rescue(float deltaTime)
        {
            foreach (var player in Player.All)
            {
                if (player.local || !player.down)
                    continue;
                var here = Here();
                var otherRoom = World.RoomAt(player.head);
                if (here == null || here != otherRoom)
                    return false;
                doing = "rescue";
                LookAt(player.Chest, deltaTime);
                float distance = (player.Chest - PlayerMovement.Instance.head).Flat().magnitude;
                if (distance > .5f)
                    Walk(World.Flow(PlayerMovement.Instance.Feet, player.head.WithY(0)));
                if (distance < 1)
                    reach = player.Chest;
                return true;
            }

            return false;
        }

        static Room mapOf;
        // ---------- a photo studio for checking the models
        static Vector3 galAt = new Vector3(0, .6f, 3);
        static Vector3 leftHandGoal = new Vector3(-.25f, -.35f, .3f);
        static Vector3 rightHandGoal = new Vector3(.25f, -.35f, .3f);
        static float mgL, mgR;
        static Quaternion leftHandTurn = Quaternion.identity;
        static Quaternion rightHandTurn = Quaternion.identity;
        // ---------- running on the hands, the way people play in a headset: through every door of a floor and back
        static bool gait;
        static float gaitT;
        static float gaitSpeed = 1;
        static float dataAt;
    }
}
