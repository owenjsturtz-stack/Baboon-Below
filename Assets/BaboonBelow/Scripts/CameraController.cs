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
        const float LookDown = 25, WallGap = .11f, HeadLift = .12f;
        static readonly Vector2Int small = new Vector2Int(640, 360), medium = new Vector2Int(1280, 720), full = new Vector2Int(1920, 1080);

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

        static CameraSettings Set => Save.D.camera;
        /// <summary>The newest finished picture.</summary>
        public static RenderTexture Picture => picture;
        public static bool OnQuest => Application.platform == RuntimePlatform.Android;
        /// <summary>Only a PC has a window. With a headset it shows the film big, with the keyboard it gets a corner.</summary>
        public static bool HasWindow => !OnQuest;
        /// <summary>The film goes on without the tablet while a video is being made or the PC window shows it.</summary>
        public static bool NeededWithoutTablet => CameraRecorder.Recording || HasWindow && Set.window;
        public static bool On => (CameraTablet.Out || NeededWithoutTablet) && Run.phase != Phase.Loading;
        /// <summary>A selfie needs the tablet. While it is put away, the film goes on from behind.</summary>
        public static CameraView View => Set.View == CameraView.Selfie && !CameraTablet.Out ? CameraView.ThirdPerson : Set.View;
        /// <summary>A selfie looks like a mirror on the screen. The photo itself is not mirrored.</summary>
        public static bool Mirrored => View == CameraView.Selfie && !Set.selfieBack;
        public static Vector3 Position => pos;
        public static Quaternion Rotation => rot;

        public static void Init()
        {
            film = window = null; filmT = windowQuad = null; windowMat = null; photoReady = null; painted = photoPainted = wasOn = false; jump = true;
            Drop(ref picture); Drop(ref photo);
        }
        /// <summary>Start from the new place at once instead of flying there.</summary>
        public static void Jump() => jump = true;
        /// <summary>The next picture is a big one. It is handed over as soon as it is painted.</summary>
        public static void TakePicture(Action<RenderTexture> ready) => photoReady = ready;

        /// <summary>Runs once per frame after everybody has moved.</summary>
        public static void Late(float dt)
        {
            HandOver();
            bool on = On; if (film) film.enabled = false;
            if (!on) { if (wasOn) Off(); wasOn = false; ShowWindow(false); return; }
            if (!wasOn) { wasOn = true; jump = true; if (!film) Create(); }
            if (shown != View) { shown = View; jump = true; }
            Move(dt); filmT.SetPositionAndRotation(pos, rot); ShowWindow(HasWindow && Set.window); Paint();
        }

        // ---------- where the camera is
        static void Move(float dt)
        {
            var r = Rig.I; float calm = Set.smooth[(int)shown] / 100f;
            switch (shown)
            {
                case CameraView.FirstPerson:
                    {
                        // small shaking of the head is taken out, but the camera never falls behind when you run
                        Carry(r); var to = r.head + r.headRot * Vector3.forward * .03f;
                        pos = to + Vector3.ClampMagnitude(Vector3.Lerp(pos, to, Follow(calm * .16f, dt)) - to, .10f);
                        rot = Quaternion.Slerp(rot, r.headRot, Follow(calm * .40f, dt)); if (jump) { pos = to; rot = r.headRot; }
                        break;
                    }
                case CameraView.ThirdPerson:
                    {
                        float yawTo = r.Yaw + (Set.thirdFront ? 180 : 0), want = Set.distance * CameraSettings.MetresPerStep; var head = r.head + Vector3.up * HeadLift;
                        yaw = Mathf.LerpAngle(yaw, yawTo, Follow(.03f + calm * .55f, dt)); pivot = head + Vector3.ClampMagnitude(Vector3.Lerp(pivot, head, Follow(calm * .22f, dt)) - head, .6f);
                        if (jump) { yaw = yawTo; pivot = head; }
                        // walls push the camera closer at once, and it goes back slowly
                        var back = Quaternion.Euler(LookDown, yaw, 0) * Vector3.back; float free = Physics.SphereCast(pivot, WallGap, back, out var hit, want, K.Sight, QueryTriggerInteraction.Ignore) ? hit.distance : want;
                        reach = jump || free < reach ? free : Mathf.MoveTowards(reach, free, dt * 2.5f); pos = pivot + back * reach; rot = Quaternion.LookRotation(-back);
                        break;
                    }
                default:
                    {
                        CameraTablet.Lens(Set.selfieBack, out var to, out var turn); if (CameraTablet.InMyHand) Carry(r);
                        pos = Vector3.Lerp(pos, to, Follow(calm * .25f, dt)); rot = Quaternion.Slerp(rot, turn, Follow(calm * .35f, dt)); if (jump) { pos = to; rot = turn; }
                        break;
                    }
            }
            bodyWas = r.root.localToWorldMatrix; jump = false;
        }
        static float Follow(float seconds, float dt) => seconds < .001f ? 1 : 1 - Mathf.Exp(-dt / seconds);
        /// <summary>Moves the camera along with the body, so that only the movement of head or hand is made calm.</summary>
        static void Carry(Rig r) { if (!jump) pos = r.root.localToWorldMatrix.MultiplyPoint3x4(bodyWas.inverse.MultiplyPoint3x4(pos)); }
        /// <summary>In an upright picture the number means the short side, so people stay the same size.</summary>
        static float Angle(int fov) => !Set.tall ? fov : 2 * Mathf.Atan(Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * 16 / 9) * Mathf.Rad2Deg;

        // ---------- painting the picture
        static void Paint()
        {
            // the headset paints the small picture 24 times a second, that is enough to aim and saves power
            bool win = HasWindow && Set.window; float rate = win ? 0 : CameraRecorder.Recording ? CameraRecorder.Fps : OnQuest ? 24 : 45, now = Time.unscaledTime;
            bool big = photoReady != null; if (!big && rate > 0 && now < nextPaint) return; if (rate > 0) nextPaint = Mathf.Max(nextPaint + 1 / rate, now - .5f / rate);
            var size = big ? full : win ? full : CameraRecorder.Recording || !OnQuest ? medium : small; var paper = big ? Fit(ref photo, size, false) : Fit(ref picture, size, true);
            var eyes = Rig.I.cam; film.clearFlags = eyes.clearFlags; film.backgroundColor = eyes.backgroundColor; film.farClipPlane = eyes.farClipPlane; film.fieldOfView = Angle(Set.fov[(int)shown]); film.cullingMask = Seen(shown); film.targetTexture = paper; HideMenus();
            painted = true; photoPainted = big; lastPaint = now;
            // tests without a window have to ask for the picture
            if (Application.isBatchMode) film.Render(); else film.enabled = true;
        }
        /// <summary>The picture of the last frame is finished now: give it to the photo album or the video.</summary>
        static void HandOver()
        {
            if (!painted) return; painted = false;
            if (photoPainted) { photoPainted = false; var ready = photoReady; photoReady = null; ready?.Invoke(photo); } else CameraRecorder.Frame(picture, lastPaint);
        }
        static RenderTexture Fit(ref RenderTexture t, Vector2Int size, bool mips)
        {
            int w = Set.tall ? size.y : size.x, h = Set.tall ? size.x : size.y; if (t && t.width == w && t.height == h) { if (!t.IsCreated()) t.Create(); return t; }
            Drop(ref t); t = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "film " + w + "x" + h, antiAliasing = 4, useMipMap = mips, autoGenerateMips = mips, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; t.Create(); return t;
        }
        static void Drop(ref RenderTexture t) { if (!t) return; if (film && film.targetTexture == t) film.targetTexture = null; t.Release(); U.Kill(t); t = null; }
        /// <summary>The big photo needs a lot of memory, so it goes away as soon as it is saved.</summary>
        public static void ForgetPhoto() { if (photoReady == null && !photoPainted) Drop(ref photo); }
        static void Off() { painted = photoPainted = false; photoReady = null; Drop(ref picture); }

        // ---------- what the camera sees
        static int Seen(CameraView v)
        {
            int hidden = 1 << K.Eyes | 1 << K.Window | (v == CameraView.FirstPerson ? 1 << K.Film : 1 << K.Mine); if (v != CameraView.ThirdPerson) hidden |= 1 << K.Tablet; return ~hidden;
        }
        /// <summary>Menus, health and everything else that floats in your view belongs to you and is never on film.</summary>
        static void HideMenus() { OnlyForMe(UI.Root); OnlyForMe(HUD.Root); OnlyForMe(Rig.I.camT); OnlyForMe(Mod.Held); OnlyForMe(StaffUi.Held); }
        static void OnlyForMe(Transform t)
        {
            if (!t) return; t.GetComponentsInChildren(true, parts); foreach (var p in parts) if (p.gameObject.layer != K.Eyes) p.gameObject.layer = K.Eyes; parts.Clear();
        }
        static void Create()
        {
            var g = new GameObject("Film camera"); filmT = g.transform; filmT.SetParent(Main.I.transform, false); film = g.AddComponent<Camera>(); film.enabled = false; film.nearClipPlane = .05f; film.allowHDR = false; film.depth = -10; Plain(film);
        }
        static void Plain(Camera c) { c.stereoTargetEye = StereoTargetEyeMask.None; var u = c.GetUniversalAdditionalCameraData(); u.allowXRRendering = false; u.renderPostProcessing = false; u.renderShadows = false; }

        // ---------- the game window on a PC
        static void ShowWindow(bool on)
        {
            if (!on) { if (window && window.enabled) { window.enabled = false; windowQuad.gameObject.SetActive(false); } return; }
            if (!window)
            {
                var g = new GameObject("Window camera"); g.transform.SetParent(Main.I.transform, false); g.transform.position = new Vector3(0, -700, 0); window = g.AddComponent<Camera>(); window.orthographic = true; window.orthographicSize = .5f; window.nearClipPlane = .1f; window.farClipPlane = 2; window.clearFlags = CameraClearFlags.SolidColor; window.backgroundColor = Color.black; window.cullingMask = 1 << K.Window; window.depth = 60; window.allowHDR = false; window.allowMSAA = false; Plain(window);
                windowMat = new Material(Res.Shader("Film")) { name = "film window" }; windowQuad = U.Go("film", g.transform, Shapes.Quad, windowMat).transform; windowQuad.localPosition = Vector3.forward; windowQuad.gameObject.layer = K.Window;
            }
            if (!window.enabled) { window.enabled = true; windowQuad.gameObject.SetActive(true); }
            window.rect = Inp.mode == Inp.Mode.Desktop ? new Rect(.66f, .03f, .32f, .32f) : new Rect(0, 0, 1, 1);
            // black edges when the window has another shape than the film
            float shape = Set.tall ? 9f / 16 : 16f / 9, w = Mathf.Min(shape, window.aspect); windowQuad.localScale = new Vector3(w, w / shape, 1); windowMat.SetTexture(P.Main, picture);
        }
    }
}
