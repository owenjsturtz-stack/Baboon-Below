using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BB
{
    /// <summary>Test steps for the film camera, used in scripts for the test robot: film on, film view third, film fov 90, film shot NAME ...</summary>
    public static partial class TestRobot
    {
        static bool StepCamera(string step, string[] words, ref Func<bool> ok, ref float max)
        {
            if (step != "film")
                return false;
            var cameraSettings = SaveSystem.Data.camera;
            string what = words.Length > 1 ? words[1] : "";
            string value = words.Length > 2 ? words[2] : "";
            int Number() => int.Parse(value);
            switch (what)
            {
                case "on":
                    CameraTablet.TakeOut();
                    break;
                case "off":
                    CameraTablet.PutAway();
                    break;
                case "view":
                    cameraSettings.view = (int)Enum.Parse(typeof(CameraView), value == "first" ? "FirstPerson" : value == "third"
                        ? "ThirdPerson" : "Selfie");
                    break;
                case "fov":
                    cameraSettings.fov[cameraSettings.view] = Number();
                    break;
                case "smooth":
                    cameraSettings.smooth[cameraSettings.view] = Number();
                    break;
                case "distance":
                    cameraSettings.distance = cameraSettings.followDistance = Number();
                    break;
                case "timer":
                    cameraSettings.timer = Number();
                    break;
                case "flip":
                    if (cameraSettings.View == CameraView.Selfie)
                        cameraSettings.selfieBack = !cameraSettings.selfieBack;
                    else
                        cameraSettings.thirdFront = !cameraSettings.thirdFront;
                    CameraController.Jump();
                    break;
                case "follow":
                    cameraSettings.follow = value != "off";
                    break;
                case "tall":
                    cameraSettings.tall = value != "off";
                    break;
                case "window":
                    cameraSettings.window = value != "off";
                    break;
                case "press":
                {
                    var button = GameMenus.btns.Find(pushButton => pushButton.film && pushButton.Shown
                        && pushButton.label.text.Replace("\n", " ") == string.Join(" ", words, 2, words.Length - 2));
                    if (button == null)
                        TestSettings.Log("FILM no button " + string.Join(" ", words, 2, words.Length - 2));
                    else
                        button.Press(1);
                    break;
                }

                case "photo":
                {
                    int was = CameraPhotos.saved;
                    CameraPhotos.Press();
                    max = 16;
                    ok = () => CameraPhotos.saved > was;
                    break;
                }

                case "hold":
                    filmHand = words.Length > 3 && words[3] == "right" ? 1 : 0;
                    filmHold = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    max = 3;
                    ok = () => CameraTablet.HeldBy == filmHand;
                    break;
                case "record":
                    CameraRecorder.Press();
                    break;
                case "saved":
                    max = 25;
                    ok = () => CameraRecorder.result != "";
                    break;
                case "state":
                    TestSettings.Log("FILM " + State());
                    break;
                case "shot":
                    FilmShot(value);
                    break;
                case "reload":
                {
                    string was = JsonUtility.ToJson(cameraSettings);
                    SaveSystem.Write();
                    SaveSystem.Load();
                    string now = JsonUtility.ToJson(SaveSystem.Data.camera);
                    TestSettings.Log("FILM after saving and loading: " + (was == now ? "the same" : "DIFFERENT " + was + " / " + now));
                    break;
                }

                default:
                    TestSettings.Log("UNKNOWN FILM STEP " + what);
                    break;
            }

            return true;
        }

        // ---------- a robot hand that takes the camera by one of its ropes and carries it
        static float filmHold = -1;
        static int filmHand;
        static void FilmHand(float deltaTime)
        {
            if (filmHold < 0)
                return;
            if (!CameraTablet.Out)
            {
                filmHold = -1;
                return;
            }

            filmHold -= deltaTime;
            var movement = PlayerMovement.Instance;
            bool have = CameraTablet.HeldBy == filmHand;
            float side = filmHand == 0 ? -1 : 1;
            var place = have ? movement.head + movement.headRot * new Vector3(.24f * side, -.08f, .44f)
                : CameraTablet.Root.TransformPoint(new Vector3(.272f * side, 0, 0));
            var turn = have ? movement.headRot * Quaternion.Euler(0, 6 * Mathf.Sin(Time.time * 3), 0) : CameraTablet.Root.rotation;
            float grip = have || (movement.hands[filmHand].position - place).magnitude < .06f ? 1 : 0;
            if (filmHold < 0)
                grip = 0;
            if (filmHand == 0)
            {
                ControllerInput.Left.position = ToLocal(place);
                ControllerInput.Left.rotation = ToLocal(turn);
                ControllerInput.Left.grip = grip;
            }
            else
            {
                ControllerInput.Right.position = ToLocal(place);
                ControllerInput.Right.rotation = ToLocal(turn);
                ControllerInput.Right.grip = grip;
            }
        }

        // ---------- a normal robot game with the camera out all the time: -bb-filming SECONDS_PER_VIEW
        internal static IEnumerator TestCamera() => TestSettings.extra.ContainsKey("-bb-filming") ? Filming() : null;
        static IEnumerator Filming()
        {
            float each = float.Parse(TestSettings.extra["-bb-filming"], System.Globalization.CultureInfo.InvariantCulture);
            var cameraSettings = SaveSystem.Data.camera;
            int count = 0;
            int walls = 0;
            int looks = 0;
            int held = 0;
            yield return new WaitForSeconds(3);
            while (true)
            {
                if (DungeonRun.phase == RunPhase.Loading || HUD.IsBlack)
                {
                    yield return null;
                    continue;
                }

                if (!CameraTablet.Out)
                {
                    CameraTablet.TakeOut();
                    yield return null;
                }

                cameraSettings.view = count % 3;
                cameraSettings.thirdFront = count % 6 > 2;
                cameraSettings.follow = count % 2 == 0;
                cameraSettings.tall = count % 7 == 6;
                cameraSettings.distance = 1 + count % 5;
                if (count % 4 == 1)
                {
                    filmHand = count / 4 % 2;
                    filmHold = each * .7f;
                }

                for (float end = Time.time + each; Time.time < end; looks++)
                {
                    yield return null;
                    if (!CameraController.On || DungeonRun.phase == RunPhase.Loading)
                        break;
                    if (CameraTablet.InMyHand)
                        held++;
                    if (CameraController.View == CameraView.ThirdPerson
                        && Physics.Linecast(PlayerMovement.Instance.head, CameraController.Position, out var hit, GameConstants.Sight,
                        QueryTriggerInteraction.Ignore))
                    {
                        if (walls++ < 8)
                            TestSettings.Log("FILM a wall is between me and the camera: " + hit.collider.name + " "
                                + hit.distance.ToString("0.00") + " of "
                                + (CameraController.Position - PlayerMovement.Instance.head).magnitude.ToString("0.00"));
                    }
                }

                if (DungeonRun.phase == RunPhase.Loading)
                    continue;
                FilmShot("run_" + count.ToString("000"));
                count++;
                if (count % 5 == 0)
                    TestSettings.Log("FILM " + count + " views, " + looks + " frames, wall in between " + walls + ", in my hand " + held
                        + " | " + State());
            }
        }

        static string State()
        {
            var cameraSettings = SaveSystem.Data.camera;
            var picture = CameraController.Picture;
            float far = (CameraController.Position - PlayerMovement.Instance.head).magnitude;
            return cameraSettings.View + " fov " + cameraSettings.Fov + " smoothing " + cameraSettings.Smooth + " distance "
                + cameraSettings.Distance + (cameraSettings.HasDistance ? "" : " (not used)") + ", out " + CameraTablet.Out + ", on "
                + CameraController.On + ", picture " + (picture ? picture.width + "x" + picture.height : "none") + ", "
                + far.ToString("0.00") + " m from my head, photos " + CameraPhotos.saved + " " + CameraPhotos.last + ", video "
                + CameraRecorder.frames + " frames, left out " + CameraRecorder.dropped + " " + CameraRecorder.result;
        }

        /// <summary>Saves what the film camera sees right now, next to the other test pictures.</summary>
        static void FilmShot(string name)
        {
            var picture = CameraController.Picture;
            if (!picture)
            {
                TestSettings.Log("FILM no picture");
                return;
            }

            var paper = new Texture2D(picture.width, picture.height, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            RenderTexture.active = picture;
            paper.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(TestSettings.shots, "film_" + name + ".png"), paper.EncodeToPNG());
            Helpers.Kill(paper);
        }
    }
}
