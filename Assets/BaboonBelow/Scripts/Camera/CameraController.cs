using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BB
{
    /// <summary>
    /// The film camera: decides where it is, what it sees and how often it paints its picture.
    /// The picture is used by the tablet in your hands, by photos, by videos and by the game window on a PC.
    /// It only works while somebody needs the picture, so it costs nothing otherwise.
    /// </summary>
    public static class CameraController
    {
        const float LookDown = 25;
        const float WallGap = .11f;
        const float HeadLift = .12f;
        static readonly Vector2Int small = new Vector2Int(640, 360);
        static readonly Vector2Int medium = new Vector2Int(1280, 720);
        static readonly Vector2Int full = new Vector2Int(1920, 1080);
        static Camera film, window;
        static Transform filmT, windowQuad;
        static Material windowMat;
        static RenderTexture picture, photo;
        static Action<RenderTexture> photoReady;
        static float nextPaint, yaw, reach, lastPaint;
        static bool painted, photoPainted, jump, wasOn;
        static Vector3 pos, pivot;
        static Quaternion rot = Quaternion.identity;
        static Matrix4x4 bodyWas = Matrix4x4.identity;
        static CameraView shown;
        static readonly List<Transform> parts = new List<Transform>();
        static CameraSettings Set => SaveSystem.Data.camera;
        /// <summary>The newest finished picture.</summary>
        public static RenderTexture Picture => picture;
        public static bool OnQuest => Application.platform == RuntimePlatform.Android;
        /// <summary>Only a PC has a window. With a headset it shows the film big, with the keyboard it gets a corner.</summary>
        public static bool HasWindow => !OnQuest;
        /// <summary>The film goes on without the tablet while a video is being made or the PC window shows it.</summary>
        public static bool NeededWithoutTablet => CameraRecorder.Recording || HasWindow && Set.window;
        public static bool On => (CameraTablet.Out || NeededWithoutTablet) && DungeonRun.phase != RunPhase.Loading;
        /// <summary>A selfie needs the tablet. While it is put away, the film goes on from behind.</summary>
        public static CameraView View => Set.View == CameraView.Selfie && !CameraTablet.Out ? CameraView.ThirdPerson : Set.View;
        /// <summary>A selfie looks like a mirror on the screen. The photo itself is not mirrored.</summary>
        public static bool Mirrored => View == CameraView.Selfie && !Set.selfieBack;
        public static Vector3 Position => pos;
        public static Quaternion Rotation => rot;

        public static void Init()
        {
            film = window = null;
            filmT = windowQuad = null;
            windowMat = null;
            photoReady = null;
            painted = photoPainted = wasOn = false;
            jump = true;
            Drop(ref picture);
            Drop(ref photo);
        }

        /// <summary>Start from the new place at once instead of flying there.</summary>
        public static void Jump() => jump = true;
        /// <summary>The next picture is a big one. It is handed over as soon as it is painted.</summary>
        public static void TakePicture(Action<RenderTexture> ready) => photoReady = ready;
        /// <summary>Runs once per frame after everybody has moved.</summary>
        public static void Late(float deltaTime)
        {
            HandOver();
            bool on = On;
            if (film)
                film.enabled = false;
            if (!on)
            {
                if (wasOn)
                    Off();
                wasOn = false;
                ShowWindow(false);
                return;
            }

            if (!wasOn)
            {
                wasOn = true;
                jump = true;
                if (!film)
                    Create();
            }

            if (shown != View)
            {
                shown = View;
                jump = true;
            }

            Move(deltaTime);
            filmT.SetPositionAndRotation(pos, rot);
            ShowWindow(HasWindow && Set.window);
            Paint();
        }

        // ---------- where the camera is
        static void Move(float deltaTime)
        {
            var movement = PlayerMovement.Instance;
            float calm = Set.smooth[(int)shown] / 100f;
            switch (shown)
            {
                case CameraView.FirstPerson:
                {
                    // small shaking of the head is taken out, but the camera never falls behind when you run
                    Carry(movement);
                    var target = movement.head + movement.headRot * Vector3.forward * .03f;
                    pos = target + Vector3.ClampMagnitude(Vector3.Lerp(pos, target, Follow(calm * .16f, deltaTime)) - target, .10f);
                    rot = Quaternion.Slerp(rot, movement.headRot, Follow(calm * .40f, deltaTime));
                    if (jump)
                    {
                        pos = target;
                        rot = movement.headRot;
                    }

                    break;
                }

                case CameraView.ThirdPerson:
                {
                    float yawTo = movement.Yaw + (Set.thirdFront ? 180 : 0);
                    float want = Set.distance * CameraSettings.MetresPerStep;
                    var head = movement.head + Vector3.up * HeadLift;
                    yaw = Mathf.LerpAngle(yaw, yawTo, Follow(.03f + calm * .55f, deltaTime));
                    pivot = head + Vector3.ClampMagnitude(Vector3.Lerp(pivot, head, Follow(calm * .22f, deltaTime)) - head, .6f);
                    if (jump)
                    {
                        yaw = yawTo;
                        pivot = head;
                    }

                    // walls push the camera closer at once, and it goes back slowly
                    var back = Quaternion.Euler(LookDown, yaw, 0) * Vector3.back;
                    float free = Physics.SphereCast(pivot, WallGap, back, out var hit, want, GameConstants.Sight,
                        QueryTriggerInteraction.Ignore) ? hit.distance : want;
                    reach = jump || free < reach ? free : Mathf.MoveTowards(reach, free, deltaTime * 2.5f);
                    pos = pivot + back * reach;
                    rot = Quaternion.LookRotation(-back);
                    break;
                }

                default:
                {
                    CameraTablet.Lens(Set.selfieBack, out var target, out var turn);
                    if (CameraTablet.InMyHand)
                        Carry(movement);
                    pos = Vector3.Lerp(pos, target, Follow(calm * .25f, deltaTime));
                    rot = Quaternion.Slerp(rot, turn, Follow(calm * .35f, deltaTime));
                    if (jump)
                    {
                        pos = target;
                        rot = turn;
                    }

                    break;
                }
            }

            bodyWas = movement.root.localToWorldMatrix;
            jump = false;
        }

        static float Follow(float seconds, float deltaTime) => seconds < .001f ? 1 : 1 - Mathf.Exp(-deltaTime / seconds);
        /// <summary>Moves the camera along with the body, so that only the movement of head or hand is made calm.</summary>
        static void Carry(PlayerMovement movement)
        {
            if (!jump)
                pos = movement.root.localToWorldMatrix.MultiplyPoint3x4(bodyWas.inverse.MultiplyPoint3x4(pos));
        }

        /// <summary>In an upright picture the number means the short side, so people stay the same size.</summary>
        static float Angle(int fov) => !Set.tall ? fov : 2 * Mathf.Atan(Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * 16 / 9) * Mathf.Rad2Deg;
        // ---------- painting the picture
        static void Paint()
        {
            // the headset paints the small picture 24 times a second, that is enough to aim and saves power
            bool win = HasWindow && Set.window;
            float rate = win ? 0 : CameraRecorder.Recording ? CameraRecorder.Fps : OnQuest ? 24 : 45;
            float now = Time.unscaledTime;
            bool big = photoReady != null;
            if (!big && rate > 0 && now < nextPaint)
                return;
            if (rate > 0)
                nextPaint = Mathf.Max(nextPaint + 1 / rate, now - .5f / rate);
            var size = big ? full : win ? full : CameraRecorder.Recording || !OnQuest ? medium : small;
            var paper = big ? Fit(ref photo, size, false) : Fit(ref picture, size, true);
            var eyes = PlayerMovement.Instance.camera;
            film.clearFlags = eyes.clearFlags;
            film.backgroundColor = eyes.backgroundColor;
            film.farClipPlane = eyes.farClipPlane;
            film.fieldOfView = Angle(Set.fov[(int)shown]);
            film.cullingMask = Seen(shown);
            film.targetTexture = paper;
            HideMenus();
            painted = true;
            photoPainted = big;
            lastPaint = now;
            // tests without a window have to ask for the picture
            if (Application.isBatchMode)
                film.Render();
            else
                film.enabled = true;
        }

        /// <summary>The picture of the last frame is finished now: give it to the photo album or the video.</summary>
        static void HandOver()
        {
            if (!painted)
                return;
            painted = false;
            if (photoPainted)
            {
                photoPainted = false;
                var ready = photoReady;
                photoReady = null;
                ready?.Invoke(photo);
            }
            else
            {
                CameraRecorder.Frame(picture, lastPaint);
            }
        }

        static RenderTexture Fit(ref RenderTexture picture, Vector2Int size, bool mips)
        {
            int w = Set.tall ? size.y : size.x;
            int h = Set.tall ? size.x : size.y;
            if (picture && picture.width == w && picture.height == h)
            {
                if (!picture.IsCreated())
                    picture.Create();
                return picture;
            }

            Drop(ref picture);
            picture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "film " + w + "x" + h,
                antiAliasing = 4,
                useMipMap = mips,
                autoGenerateMips = mips,
                filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            picture.Create();
            return picture;
        }

        static void Drop(ref RenderTexture picture)
        {
            if (!picture)
                return;
            if (film && film.targetTexture == picture)
                film.targetTexture = null;
            picture.Release();
            Helpers.Kill(picture);
            picture = null;
        }

        /// <summary>The big photo needs a lot of memory, so it goes away as soon as it is saved.</summary>
        public static void ForgetPhoto()
        {
            if (photoReady == null && !photoPainted)
                Drop(ref photo);
        }

        static void Off()
        {
            painted = photoPainted = false;
            photoReady = null;
            Drop(ref picture);
        }

        // ---------- what the camera sees
        static int Seen(CameraView cameraView)
        {
            int hidden = 1 << GameConstants.Eyes | 1 << GameConstants.Window | (cameraView == CameraView.FirstPerson
                ? 1 << GameConstants.Film : 1 << GameConstants.Mine);
            if (cameraView != CameraView.ThirdPerson)
                hidden |= 1 << GameConstants.Tablet;
            return ~hidden;
        }

        /// <summary>Menus, health and everything else that floats in your view belongs to you and is never on film.</summary>
        static void HideMenus()
        {
            OnlyForMe(GameMenus.Root);
            OnlyForMe(HUD.Root);
            OnlyForMe(PlayerMovement.Instance.camT);
            OnlyForMe(OwnerMenu.Held);
            OnlyForMe(ModeratorMenus.Held);
        }

        static void OnlyForMe(Transform target)
        {
            if (!target)
                return;
            target.GetComponentsInChildren(true, parts);
            foreach (var parent in parts)
            {
                if (parent.gameObject.layer != GameConstants.Eyes)
                    parent.gameObject.layer = GameConstants.Eyes;
            }

            parts.Clear();
        }

        static void Create()
        {
            var created = new GameObject("Film camera");
            filmT = created.transform;
            filmT.SetParent(GameManager.Instance.transform, false);
            film = created.AddComponent<Camera>();
            film.enabled = false;
            film.nearClipPlane = .05f;
            film.allowHDR = false;
            film.depth = -10;
            Plain(film);
        }

        static void Plain(Camera camera)
        {
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            var universalAdditionalCameraData = camera.GetUniversalAdditionalCameraData();
            universalAdditionalCameraData.allowXRRendering = false;
            universalAdditionalCameraData.renderPostProcessing = false;
            universalAdditionalCameraData.renderShadows = false;
        }

        // ---------- the game window on a PC
        static void ShowWindow(bool on)
        {
            if (!on)
            {
                if (window && window.enabled)
                {
                    window.enabled = false;
                    windowQuad.gameObject.SetActive(false);
                }

                return;
            }

            if (!window)
            {
                var created = new GameObject("Window camera");
                created.transform.SetParent(GameManager.Instance.transform, false);
                created.transform.position = new Vector3(0, -700, 0);
                window = created.AddComponent<Camera>();
                window.orthographic = true;
                window.orthographicSize = .5f;
                window.nearClipPlane = .1f;
                window.farClipPlane = 2;
                window.clearFlags = CameraClearFlags.SolidColor;
                window.backgroundColor = Color.black;
                window.cullingMask = 1 << GameConstants.Window;
                window.depth = 60;
                window.allowHDR = false;
                window.allowMSAA = false;
                Plain(window);
                windowMat = new Material(AssetLoader.Shader("Film"))
                {
                    name = "film window"
                };
                windowQuad = Helpers.NewObject("film", created.transform, MeshShapes.Quad, windowMat).transform;
                windowQuad.localPosition = Vector3.forward;
                windowQuad.gameObject.layer = GameConstants.Window;
            }

            if (!window.enabled)
            {
                window.enabled = true;
                windowQuad.gameObject.SetActive(true);
            }

            window.rect = ControllerInput.mode == ControllerInput.Mode.Desktop ? new Rect(.66f, .03f, .32f, .32f) : new Rect(0, 0, 1, 1);
            // black edges when the window has another shape than the film
            float shape = Set.tall ? 9f / 16 : 16f / 9;
            float width = Mathf.Min(shape, window.aspect);
            windowQuad.localScale = new Vector3(width, width / shape, 1);
            windowMat.SetTexture(ShaderIds.Main, picture);
        }
    }
}
