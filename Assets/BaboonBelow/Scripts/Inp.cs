using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace BB
{
    public struct HandIn { public Vector3 pos; public Quaternion rot; public float grip, trig; public bool a, b; public Vector2 stick; }

    /// <summary>One place for all controls: headset, keyboard and mouse, or the automatic test player.</summary>
    public static class Inp
    {
        public enum Mode { XR, Desktop, Bot }
        public static Mode mode = Mode.Desktop;
        /// <summary>Walking with the keys. Only for the test mode on a PC and for test robots.</summary>
        public static Vector2 walk;
        public static HandIn L, R; public static Vector3 headPos = new Vector3(0, 1.2f, 0); public static Quaternion headRot = Quaternion.identity; public static bool menu, menuDown, click, swapBack; static bool menuWas; /// <summary>Calls the film camera: the stick that does not turn you is pressed in, V on the keyboard.</summary>
        public static bool film, filmDown; static bool filmWas; /// <summary>PC only: G holds things in front of you.</summary>
        public static bool carry;
        /// <summary>The headset's own menu is in front of the game, or nobody wears the headset. Your hands belong to that menu now, so the game hides them and does not listen.</summary>
        public static bool away; static Vector3 wasL, wasR; static float aliveAt; static bool Focused() { try { return UnityEngine.XR.OpenXR.OpenXRUtility.IsSessionFocused; } catch { return true; } }
        static HandIn Calm(HandIn h) { h.trig = 0; h.a = h.b = false; h.stick = Vector2.zero; return h; }
        /// <summary>From how the headset reports a held controller to "fingers forward, thumb up".</summary>
        public static readonly Quaternion GripFix = Quaternion.Euler(60, 0, 0);
        class XRHand { public InputAction pos, rot, grip, trig, a, b, stick, press, haptic; }
        static XRHand xl, xr; static InputAction hp, hr, menuA; static TrackedPoseDriver tpd;

        static InputAction Act(string type, params string[] b) { var a = new InputAction(type: type == "Button" ? InputActionType.Button : InputActionType.PassThrough, expectedControlType: type); foreach (var s in b) a.AddBinding(s); a.Enable(); return a; }
        static XRHand MakeHand(string h)
        {
            string p = "<XRController>{" + h + "}/"; var x = new XRHand { pos = Act("Vector3", p + "devicePosition"), rot = Act("Quaternion", p + "deviceRotation"), grip = Act("Axis", p + "{Grip}"), trig = Act("Axis", p + "{Trigger}"), a = Act("Button", p + "{PrimaryButton}"), b = Act("Button", p + "{SecondaryButton}"), stick = Act("Vector2", p + "{Primary2DAxis}"), press = Act("Button", p + "{Primary2DAxisClick}") };
            x.haptic = new InputAction(type: InputActionType.PassThrough, binding: p + "{Haptic}"); x.haptic.Enable(); return x;
        }
        /// <summary>A headset is switched on and ready.</summary>
        public static bool HeadsetActive()
        {
            var s = UnityEngine.XR.Management.XRGeneralSettings.Instance; if (!s || !s.Manager || s.Manager.activeLoader == null) return false; if (Application.platform == RuntimePlatform.Android) return true;
            var l = new List<UnityEngine.XR.XRDisplaySubsystem>(); SubsystemManager.GetSubsystems(l); foreach (var d in l) if (d.running) return true; return false;
        }
        /// <summary>A headset was found but is still starting up.</summary>
        public static bool HeadsetComing() { var s = UnityEngine.XR.Management.XRGeneralSettings.Instance; return s && s.Manager && s.Manager.activeLoader != null; }
        public static void Init(Camera cam, Mode m)
        {
            mode = m; away = false; walk = Vector2.zero; if (m != Mode.XR) return;
            xl = MakeHand("LeftHand"); xr = MakeHand("RightHand"); hp = Act("Vector3", "<XRHMD>/centerEyePosition"); hr = Act("Quaternion", "<XRHMD>/centerEyeRotation"); menuA = Act("Button", "<XRController>{LeftHand}/{MenuButton}", "<XRController>{LeftHand}/menu");
            tpd = cam.gameObject.AddComponent<TrackedPoseDriver>(); tpd.positionInput = new InputActionProperty(hp); tpd.rotationInput = new InputActionProperty(hr); tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition; tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender; tpd.ignoreTrackingState = true;
            var subs = new List<UnityEngine.XR.XRInputSubsystem>(); SubsystemManager.GetSubsystems(subs); foreach (var s in subs) s.TrySetTrackingOriginMode(UnityEngine.XR.TrackingOriginModeFlags.Floor);
        }
        static HandIn Read(XRHand x, HandIn old)
        {
            var q = x.rot.ReadValue<Quaternion>(); var h = new HandIn { pos = x.pos.ReadValue<Vector3>(), rot = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < .5f ? old.rot : q * GripFix, grip = x.grip.ReadValue<float>(), trig = x.trig.ReadValue<float>(), a = x.a.IsPressed(), b = x.b.IsPressed(), stick = x.stick.ReadValue<Vector2>() };
            if (h.pos == Vector3.zero) { h.pos = old.pos; h.rot = old.rot; } return h;
        }
        public static void Tick(Camera cam, float dt)
        {
            if (mode == Mode.XR)
            {
                // hands that still move are certainly ours, whatever the headset says
                Vector3 nl = xl.pos.ReadValue<Vector3>(), nr = xr.pos.ReadValue<Vector3>(); if (nl != wasL || nr != wasR) { wasL = nl; wasR = nr; aliveAt = Time.unscaledTime; } away = !Focused() && Time.unscaledTime - aliveAt > .15f; if (away) { L = Calm(L); R = Calm(R); } else { L = Read(xl, L); R = Read(xr, R); } var p = hp.ReadValue<Vector3>(); if (p != Vector3.zero) headPos = p; var q = hr.ReadValue<Quaternion>(); if (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > .5f) headRot = q; menu = !away && menuA.IsPressed(); film = !away && (Save.D.leftHanded ? xr : xl).press.IsPressed();
            }
            else if (mode == Mode.Desktop) Desk(cam, dt);
            else Bot.Drive(dt);
            menuDown = menu && !menuWas; menuWas = menu; filmDown = film && !filmWas; filmWas = film;
        }
        public static void Buzz(int hand, float amp, float time)
        {
            if (mode != Mode.XR || !Save.D.haptics) return; var x = hand == 0 ? xl : xr;
            UnityEngine.XR.OpenXR.Input.OpenXRInput.SendHapticImpulse(x.haptic, Mathf.Clamp01(amp), Mathf.Max(.02f, time), hand == 0 ? UnityEngine.InputSystem.XR.XRController.leftHand : UnityEngine.InputSystem.XR.XRController.rightHand);
        }

        // ---------- keyboard and mouse: lets you try the game in the editor without a headset
        static float yaw, pitch, swingL = -1, swingR = -1, slam = -1, grabT; public static bool locked; static bool hadPanel;
        static void Desk(Camera cam, float dt)
        {
            var kb = Keyboard.current; var ms = Mouse.current; if (kb == null || ms == null) return;
            if (ms.leftButton.wasPressedThisFrame && Application.isFocused && !locked && !UI.PanelOpen) { locked = true; Cursor.lockState = CursorLockMode.Locked; }
            if (kb.escapeKey.wasPressedThisFrame || UI.PanelOpen) { locked = false; Cursor.lockState = CursorLockMode.None; } else if (hadPanel && Application.isFocused) { locked = true; Cursor.lockState = CursorLockMode.Locked; } hadPanel = UI.PanelOpen;
            if (locked) { var d = ms.delta.ReadValue(); yaw += d.x * .12f; pitch = Mathf.Clamp(pitch - d.y * .12f, -85, 85); }
            click = ms.leftButton.wasPressedThisFrame; swapBack = kb.rKey.wasPressedThisFrame;
            headRot = Quaternion.Euler(pitch, yaw, 0); headPos = new Vector3(0, 1.2f, 0);
            Vector2 mv = Vector2.zero; if (kb.wKey.isPressed) mv.y++; if (kb.sKey.isPressed) mv.y--; if (kb.dKey.isPressed) mv.x++; if (kb.aKey.isPressed) mv.x--; walk = mv;
            R.a = kb.spaceKey.isPressed; menu = kb.tabKey.isPressed || kb.escapeKey.isPressed; film = kb.vKey.isPressed; carry = kb.gKey.isPressed; L.b = false; L.a = kb.qKey.isPressed; R.b = kb.hKey.isPressed;
            if (locked && ms.leftButton.wasPressedThisFrame && swingR < 0) swingR = 0; if (locked && ms.rightButton.wasPressedThisFrame && swingL < 0) swingL = 0;
            R.grip = kb.leftShiftKey.isPressed ? 0 : 1; L.grip = R.grip; R.trig = kb.eKey.isPressed ? 1 : 0; L.trig = kb.fKey.isPressed ? 1 : 0;
            SwingPose(ref R, 1, ref swingR, dt); SwingPose(ref L, -1, ref swingL, dt);
            if (kb.gKey.isPressed) { grabT += dt; R.pos = headPos + headRot * new Vector3(.06f, -.12f, .55f); R.rot = headRot; R.grip = grabT < .12f ? 0 : 1; } else grabT = 0;
            if (kb.cKey.wasPressedThisFrame && slam < 0) slam = 0; if (slam >= 0) { slam += dt; var q = Quaternion.Euler(0, yaw, 0); float y = slam < .25f ? .25f : slam < .40f ? Mathf.Lerp(.25f, -.85f, (slam - .25f) / .15f) : -.7f; L.pos = headPos + q * new Vector3(-.16f, y, .32f); R.pos = headPos + q * new Vector3(.16f, y, .32f); L.rot = R.rot = q * Quaternion.Euler(30, 0, 0); L.grip = R.grip = 0; if (slam > .6f) slam = -1; }
        }
        public static void SwingPose(ref HandIn h, float side, ref float t, float dt)
        {
            Vector3 rest = new Vector3(.24f * side, -.26f, .34f), up = new Vector3(.42f * side, .12f, .16f), end = new Vector3(-.16f * side, -.24f, .62f); Vector3 p = rest; Quaternion q = Quaternion.Euler(-6, 0, 0);
            if (t >= 0)
            {
                t += dt; float a = Mathf.Clamp01(t / .10f), b = Mathf.Clamp01((t - .10f) / .13f), c = Mathf.Clamp01((t - .23f) / .16f); p = Vector3.Lerp(Vector3.Lerp(rest, up, a), end, b * b * (3 - 2 * b)); p += Vector3.forward * (.12f * U.Bump(b)); p = Vector3.Lerp(p, rest, c * c); q = Quaternion.Slerp(Quaternion.Slerp(q, Quaternion.Euler(-60, 20 * side, 0), a), Quaternion.Euler(40, -35 * side, 0), b); q = Quaternion.Slerp(q, Quaternion.Euler(-6, 0, 0), c); if (t > .40f) t = -1;
            }
            h.pos = headPos + headRot * p; h.rot = headRot * q;
        }
    }
}
