using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The buttons on the camera and what they show.</summary>
    public static partial class CameraTablet
    {
        static void Refresh()
        {
            var cameraSettings = Set;
            if (!Frozen)
                frozen = null;
            flash = Mathf.MoveTowards(flash, 0, Time.unscaledDeltaTime * 3.5f);
            screenMat.SetTexture(ShaderIds.Main, frozen ? frozen : CameraController.Picture ? CameraController.Picture
                : Texture2D.blackTexture);
            screenMat.SetFloat(ShaderIds.Mirror, !frozen && CameraController.Mirrored ? 1 : 0);
            screenMat.SetFloat(ShaderIds.Flash, flash);
            if (tallWas != cameraSettings.tall || pop < 1)
            {
                tallWas = cameraSettings.tall;
                screen.localScale = cameraSettings.tall ? new Vector3(ScreenH * 9 / 16, ScreenH, 1) : new Vector3(ScreenW, ScreenH, 1);
            }

            for (int i = 0; i < views.Length; i++)
                views[i].Color_(i == cameraSettings.view ? GameMenus.Gold : GameMenus.Wood);
            fovText.text = Number(cameraSettings.Fov);
            smoothText.text = Number(cameraSettings.Smooth);
            bool far = cameraSettings.HasDistance;
            distanceText.text = far ? Number(cameraSettings.Distance) : "-";
            if (minus.transform.gameObject.activeSelf != far)
            {
                minus.transform.gameObject.SetActive(far);
                plus.transform.gameObject.SetActive(far);
                distanceText.gameObject.SetActive(far);
                distanceName.gameObject.SetActive(far);
            }

            follow.Color_(cameraSettings.follow && cameraSettings.View == CameraView.Selfie ? GameMenus.Green : GameMenus.Grey);
            int left = CameraPhotos.Countdown;
            string code = left > 0 ? Number(left) : "";
            if (countText.text != code)
                countText.text = code;
            bool recording = CameraRecorder.Recording;
            if (recDot.gameObject.activeSelf != recording)
                recDot.gameObject.SetActive(recording);
            string t = recording ? Helpers.Time(CameraRecorder.Seconds) : CameraRecorder.Saving ? "SAVING" : "";
            if (recText.text != t)
                recText.text = t;
            if (recording)
                recDot.localScale = Vector3.one * (.011f + .002f * Mathf.Sin(Time.unscaledTime * 5));
            if (note.text != "" && Time.unscaledTime > noteUntil)
                note.text = "";
        }

        static string Number(int count) => numbers[count] ??= count.ToString();
        // ---------- building it
        static void Build()
        {
            root = new GameObject("Film camera tablet").transform;
            root.SetParent(GameManager.Instance.transform, false);
            buttons.Clear();
            var model = Helpers.NewObject("model", root, AssetLoader.Mesh("cam_body"), AssetLoader.Char("Camera"));
            model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            screenMat = new Material(AssetLoader.Shader("Film"))
            {
                name = "film screen"
            };
            screen = Helpers.NewObject("screen", root, MeshShapes.Quad, screenMat).transform;
            screen.localPosition = screenAt;
            tallWas = !Set.tall;
            recDot = Helpers.NewObject("recording", root, MeshShapes.Sphere, AssetLoader.Flat(new Color(1, .10f, .08f), 1.2f)).transform;
            recDot.localPosition = screenAt + new Vector3(-ScreenW * .5f + .014f, ScreenH * .5f - .014f, -.002f);
            recText = Say("", .20f, new Vector2(screenAt.x - ScreenW * .5f + .052f, screenAt.y + ScreenH * .5f - .014f), Color.white);
            recText.transform.localPosition += Vector3.back * .004f;
            countText = Say("", 1.3f, screenAt, new Color(1, .9f, .4f));
            countText.transform.localPosition += Vector3.back * .004f;
            note = Say("", .125f, new Vector2(-.062f, -.1262f), GameMenus.Cream);
            // under the picture: where the camera looks from, then the two things it makes
            views = new[]
            {
                Button(-.186f, -.0955f, .056f, .038f, "SELFIE", GameMenus.Wood, () => Show(CameraView.Selfie)),
                Button(-.127f, -.0955f, .056f, .038f, "FIRST\nPERSON", GameMenus.Wood, () => Show(CameraView.FirstPerson)),
                Button(-.068f, -.0955f, .056f, .038f, "THIRD\nPERSON", GameMenus.Wood, () => Show(CameraView.ThirdPerson))
            };
            Button(-.002f, -.0955f, .058f, .038f, "PHOTO", GameMenus.Blue, CameraPhotos.Press);
            video = Button(.061f, -.0955f, .058f, .038f, "", GameMenus.Red, VideoButton);
            video.text = VideoText;
            // right side: the numbers, then the switches
            fovText = Row(.098f, "FOV", direction => Set.ChangeFov(direction), out _, out _, out _);
            smoothText = Row(.052f, "SMOOTHING", direction => Set.ChangeSmooth(direction), out _, out _, out _);
            distanceText = Row(.006f, "DISTANCE", direction => Set.ChangeDistance(direction), out minus, out plus, out distanceName);
            flip = Button(.1285f, -.031f, .056f, .031f, "", GameMenus.Blue, Flip);
            flip.isAllowed = () => Set.View != CameraView.FirstPerson;
            flip.text = FlipText;
            follow = Button(.1875f, -.031f, .056f, .031f, "", GameMenus.Grey, () =>
            {
                Set.follow = !Set.follow;
                SaveSystem.Dirty();
            });
            follow.isAllowed = () => Set.View == CameraView.Selfie;
            follow.text = () => Set.follow ? "FOLLOW\nON" : "FOLLOW\nOFF";
            shape = Button(.1285f, -.066f, .056f, .031f, "", GameMenus.Blue, () =>
            {
                if (CameraRecorder.Recording)
                {
                    Tell("Not while filming");
                    return;
                }

                Set.tall = !Set.tall;
                SaveSystem.Dirty();
            });
            shape.text = () => Set.tall ? "SHAPE\nTALL" : "SHAPE\nWIDE";
            timer = Button(.1875f, -.066f, .056f, .031f, "", GameMenus.Blue, () =>
            {
                Set.NextTimer();
                SaveSystem.Dirty();
            });
            timer.text = () => Set.timer == 0 ? "TIMER\nOFF" : Set.timer == 1 ? "TIMER\n3 SEC" : "TIMER\n10 SEC";
            Button(.158f, -.1005f, .115f, .029f, "PUT AWAY", GameMenus.Wood, PutAway);
            foreach (var target in root.GetComponentsInChildren<Transform>(true))
                target.gameObject.layer = GameConstants.Tablet;
        }

        static TextMeshPro Say(string text, float size, Vector2 at, Color color)
        {
            var label = GameMenus.Text(root, text, size, color);
            label.transform.localPosition = new Vector3(at.x, at.y, -.0125f);
            return label;
        }

        static PushButton Button(float x, float y, float width, float height, string text, Color color, Action action)
        {
            var button = new PushButton(root, new Vector3(x, y, ButtonZ), width, height, text, color, action, .135f)
            {
                film = true
            };
            button.label.textWrappingMode = TextWrappingModes.NoWrap;
            button.label.lineSpacing = -18;
            button.transform.GetComponent<MeshFilter>().sharedMesh = MeshShapes.RoundBox(new Vector3(width * .5f, height * .5f, .009f),
                .006f);
            button.label.transform.localPosition = new Vector3(0, 0, -.0115f);
            buttons.Add(button);
            return button;
        }

        static TextMeshPro Row(float y, string name, Action<int> change, out PushButton less, out PushButton more, out TextMeshPro title)
        {
            title = Say(name, .125f, new Vector2(.158f, y + .0215f), GameMenus.Cream);
            less = Button(.1165f, y, .032f, .028f, "-", GameMenus.Grey, () =>
            {
                change(-1);
                SaveSystem.Dirty();
            });
            more = Button(.1995f, y, .032f, .028f, "+", GameMenus.Grey, () =>
            {
                change(1);
                SaveSystem.Dirty();
            });
            return Say("", .24f, new Vector2(.158f, y), Color.white);
        }

        // ---------- what the buttons do
        static void Show(CameraView cameraView)
        {
            Set.view = (int)cameraView;
            SaveSystem.Dirty();
        }

        static void Flip()
        {
            if (Set.View == CameraView.Selfie)
                Set.selfieBack = !Set.selfieBack;
            else
                Set.thirdFront = !Set.thirdFront;
            SaveSystem.Dirty();
            CameraController.Jump();
        }

        static string FlipText() => Set.View switch
        {
            CameraView.Selfie => Set.selfieBack ? "LENS\nBACK" : "LENS\nFRONT",
            CameraView.ThirdPerson => Set.thirdFront ? "FROM\nFRONT" : "FROM\nBEHIND",
            _ => "FLIP"
        };
        static void VideoButton()
        {
            if (CameraController.HasWindow && !CameraController.OnQuest)
            {
                Set.window = !Set.window;
                SaveSystem.Dirty();
                Tell(Set.window ? "The PC window shows the film now" : "The PC window shows your eyes again", 6);
            }
            else
            {
                CameraRecorder.Press();
            }
        }

        static string VideoText() => CameraController.OnQuest ? CameraRecorder.Recording ? "STOP" : CameraRecorder.Saving ? "SAVING"
            : "VIDEO" : Set.window ? "WINDOW\nFILM" : "WINDOW\nEYES";
    }
}
