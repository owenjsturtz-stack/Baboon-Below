using System;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Test steps for what I see: "arms 1" holds both hands in front of the eyes, "arms 2" looks at the wrist, "arms 0" lets them down,
    /// "life 45" sets my health, "bananas 30" my money, and "sky 1" hides nothing but turns the face to the ceiling.
    /// </summary>
    public static partial class TestRobot
    {
        static int armPose;

        /// <summary>Holds the hands where a player would hold them to look at them.</summary>
        static void ShowArms()
        {
            if (armPose == 0)
                return;
            var movement = PlayerMovement.Instance;
            var turn = Quaternion.Euler(pitch, yaw, 0);
            if (armPose == 3)
            {
                CutPose(movement, turn);
                return;
            }

            bool watch = armPose == 2;
            ControllerInput.Left.position = ToLocal(movement.head + turn * (watch ? new Vector3(-.02f, -.10f, .30f) : new Vector3(-.19f, -.17f, .42f)));
            ControllerInput.Left.rotation = ToLocal(turn * (watch ? Quaternion.Euler(-4, 62, 18) : Quaternion.Euler(-14, 12, 8)));
            ControllerInput.Right.position = ToLocal(movement.head + turn * new Vector3(.20f, -.20f, .42f));
            ControllerInput.Right.rotation = ToLocal(turn * Quaternion.Euler(-20, -10, -6));
            ControllerInput.Left.grip = watch ? 1 : .15f;
            ControllerInput.Right.grip = .6f;
        }

        static float cutTime;
        static string cutPicture;

        /// <summary>Cuts with the right hand from the right to the left, again and again, and takes one picture right after a hit.</summary>
        static void CutPose(PlayerMovement movement, Quaternion turn)
        {
            cutTime = Mathf.Repeat(cutTime + Time.deltaTime, 1.05f);
            float way = Helpers.Smooth(.45f, .66f, cutTime);
            var swing = turn * Quaternion.Euler(0, Mathf.Lerp(78, -62, way), 0);
            ControllerInput.Right.grip = 1;
            ControllerInput.Right.position = ToLocal(movement.head + turn * new Vector3(.10f, 0, .05f) + swing * new Vector3(0, -.16f - .10f * way, .40f));
            ControllerInput.Right.rotation = ToLocal(swing * Quaternion.Euler(Mathf.Lerp(-52, 6, way), 0, 90));
            ControllerInput.Left.position = ToLocal(movement.head + turn * new Vector3(-.20f, -.24f, .40f));
            ControllerInput.Left.rotation = ToLocal(turn * Quaternion.Euler(-20, 15, 10));
            ControllerInput.Left.grip = .2f;
            if (cutPicture == null)
                return;
            foreach (var enemy in Enemy.All)
            {
                if (!enemy.JustHit)
                    continue;
                GameManager.Instance.StartCoroutine(HitPictures(cutPicture));
                cutPicture = null;
                return;
            }
        }

        /// <summary>The moment of the hit, and what flies around right after it.</summary>
        static System.Collections.IEnumerator HitPictures(string name)
        {
            TestSettings.Shot(name);
            yield return new WaitForSeconds(.09f);
            TestSettings.Shot(name + "_b");
            yield return new WaitForSeconds(.14f);
            TestSettings.Shot(name + "_c");
        }

        static bool StepView(string step, string[] words)
        {
            switch (step)
            {
                case "arms":
                    armPose = (int)TestSettings.Number(words[1]);
                    TestSettings.hideMe = armPose == 0;
                    yaw = Helpers.YawOf(PlayerMovement.Instance.camT.forward);
                    look = true;
                    return true;
                case "cut":
                    armPose = 3;
                    cutTime = 0;
                    cutPicture = words[1];
                    TestSettings.hideMe = false;
                    yaw = Helpers.YawOf(PlayerMovement.Instance.camT.forward);
                    look = true;
                    return true;
                case "life":
                    Player.LocalPlayer.health = TestSettings.Number(words[1]);
                    return true;
                case "over":
                    // the end of a run: over lost, over won or over home
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunEnd).Byte(words[1] == "won" ? 1 : 0)
                        .Byte(words[1] == "home" ? 1 : 0));
                    return true;
                case "bananas":
                    RunInventory.bananas = (int)TestSettings.Number(words[1]);
                    return true;
                case "see":
                    var me = Player.LocalPlayer;
                    var view = PlayerMovement.Instance;
                    TestSettings.Log("SEE body " + me.body.root.gameObject.activeInHierarchy + " skin " + me.body.skin.enabled + " layer " + me.body.skin.gameObject.layer
                        + " left " + view.camT.InverseTransformPoint(me.body.Bone("Hand_L")) + " right " + view.camT.InverseTransformPoint(me.body.Bone("Hand_R"))
                        + " asked " + ControllerInput.Left.position + " pose " + armPose + " mask " + view.camera.cullingMask + " away " + ControllerInput.away);
                    return true;
                case "boss":
                    var boss = Enemy.FindBoss();
                    if (boss != null && words[1] == "stun")
                        boss.Stagger(6);
                    TestSettings.Log("BOSS " + (boss == null ? "none" : boss.type.name + " size " + boss.scale + " state " + boss.state + " aim " + boss.AimPoint
                        + " at " + boss.position));
                    return true;
                case "pitch":
                    pitch = TestSettings.Number(words[1]);
                    return true;
                case "finger":
                case "point":
                case "slide":
                case "flip":
                    StartFinger(words[0], words[1], words.Length > 2 ? TestSettings.Number(words[2]) : 0);
                    return true;
                case "set":
                    var data = SaveSystem.Data;
                    TestSettings.Log("SET music " + data.music + " sounds " + data.sfx + " turning " + JoystickTurningSetting.On + " vibration " + data.haptics + " view " + data.healthInView + " numbers " + data.hitNumbers
                        + " angle " + data.weaponPitch + " blinkers " + data.vignette + " grip " + data.toggle + " | panel " + GameMenus.PanelOpen + " menu " + MainMenu.IsOpen + " head " + PlayerMovement.Instance.head.ToString("0.00"));
                    return true;
                case "met":
                    // the first N monsters count as beaten
                    for (int i = 0; i < (int)TestSettings.Number(words[1]); i++)
                        SaveSystem.Data.kindKills[i] = i * 3 + 1;
                    CastleHub.Hide();
                    CastleHub.Show();
                    return true;
                case "plan":
                    // a map of the castle: # solid at the height of the knees, + only higher up
                    for (float z = 15; z >= -11; z -= .5f)
                    {
                        string line = z.ToString("00.0").PadLeft(5) + " ";
                        for (float x = -13; x <= 13; x += .25f)
                        {
                            bool low = Physics.CheckBox(new Vector3(x, .45f, z), new Vector3(.12f, .25f, .24f), Quaternion.identity, GameConstants.Solid);
                            line += low ? "#" : Physics.CheckBox(new Vector3(x, 1.5f, z), new Vector3(.12f, .6f, .24f), Quaternion.identity, GameConstants.Solid) ? "+" : ".";
                        }

                        TestSettings.Log("PLAN " + line);
                    }

                    return true;
                case "wind":
                    windPicture = words[1];
                    return true;
                case "nofoe":
                    Enemy.ClearAll();
                    Projectile.ClearAll();
                    return true;
                case "hands":
                    StartLosingHands(words[1], TestSettings.Number(words[2]));
                    return true;
            }

            return false;
        }
    }
}
