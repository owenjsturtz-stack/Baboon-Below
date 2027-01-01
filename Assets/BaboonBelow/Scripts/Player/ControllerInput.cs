using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace BB
{
    /// <summary>One place for all controls: headset, keyboard and mouse, or the automatic test player.</summary>
    public static class ControllerInput
    {
        public enum Mode
        {
            XR,
            Desktop,
            Bot
        }

        public static Mode mode = Mode.Desktop;
        /// <summary>Walking with the keys. Only for the test mode on a PC and for test robots.</summary>
        public static Vector2 walk;
        public static HandInput Left, Right;
        public static Vector3 headPos = new Vector3(0, 1.2f, 0);
        public static Quaternion headRot = Quaternion.identity;
        public static bool menu, menuDown, click, swapBack;
        static bool menuWas;
        /// <summary>Calls the film camera: the stick that does not turn you is pressed in, V on the keyboard.</summary>
        public static bool film, filmDown;
        static bool filmWas;
        /// <summary>PC only: G holds things in front of you.</summary>
        public static bool carry;
        /// <summary>The headset's own menu is in front of the game, or nobody wears the headset. Your hands belong to that menu now, so the game hides them and does not listen.</summary>
        public static bool away;
        static Vector3 wasL, wasR;
        static float aliveAt;
        /// <summary>Test robots pretend that somebody wears the headset.</summary>
        public static bool pretendWorn;
        static bool Focused()
        {
            if (pretendWorn)
                return true;
            try
            {
                return UnityEngine.XR.OpenXR.OpenXRUtility.IsSessionFocused;
            }
            catch
            {
                return true;
            }
        }

        static HandInput Calm(HandInput handInput)
        {
            handInput.trig = 0;
            handInput.buttonA = handInput.buttonB = false;
            handInput.stick = Vector2.zero;
            return handInput;
        }

        /// <summary>From how the headset reports a held controller to "fingers forward, thumb up".</summary>
        public static readonly Quaternion GripFix = Quaternion.Euler(60, 0, 0);
        class XRHand
        {
            public InputAction position, rotation, grip, trig, buttonA, buttonB, stick, press, haptic;
        }

        static XRHand leftController, rightController;
        static InputAction headPositionAction, headRotationAction, menuA;
        static TrackedPoseDriver headDriver;
        static InputAction NewAction(string type, params string[] b)
        {
            var inputAction = new InputAction(type: type == "Button" ? InputActionType.Button : InputActionType.PassThrough,
                expectedControlType: type);
            foreach (var text in b)
                inputAction.AddBinding(text);
            inputAction.Enable();
            return inputAction;
        }

        static XRHand MakeHand(string h)
        {
            string part = "<XRController>{" + h + "}/";
            var xRHand = new XRHand
            {
                position = NewAction("Vector3", part + "devicePosition"),
                rotation = NewAction("Quaternion", part + "deviceRotation"),
                grip = NewAction("Axis", part + "{Grip}"),
                trig = NewAction("Axis", part + "{Trigger}"),
                buttonA = NewAction("Button", part + "{PrimaryButton}"),
                buttonB = NewAction("Button", part + "{SecondaryButton}"),
                stick = NewAction("Vector2", part + "{Primary2DAxis}"),
                press = NewAction("Button", part + "{Primary2DAxisClick}")
            };
            xRHand.haptic = new InputAction(type: InputActionType.PassThrough, binding: part + "{Haptic}");
            xRHand.haptic.Enable();
            return xRHand;
        }

        /// <summary>A headset is switched on and ready.</summary>
        public static bool HeadsetActive()
        {
            var xRGeneralSettings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            if (!xRGeneralSettings || !xRGeneralSettings.Manager || xRGeneralSettings.Manager.activeLoader == null)
                return false;
            if (Application.platform == RuntimePlatform.Android)
                return true;
            var xRDisplaySubsystems = new List<UnityEngine.XR.XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(xRDisplaySubsystems);
            foreach (var xRDisplaySubsystem in xRDisplaySubsystems)
            {
                if (xRDisplaySubsystem.running)
                    return true;
            }

            return false;
        }

        /// <summary>A headset was found but is still starting up.</summary>
        public static bool HeadsetComing()
        {
            var xRGeneralSettings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            return xRGeneralSettings && xRGeneralSettings.Manager && xRGeneralSettings.Manager.activeLoader != null;
        }

        public static void Init(Camera camera, Mode m)
        {
            mode = m;
            away = false;
            walk = Vector2.zero;
            if (m != Mode.XR)
                return;
            leftController = MakeHand("LeftHand");
            rightController = MakeHand("RightHand");
            headPositionAction = NewAction("Vector3", "<XRHMD>/centerEyePosition");
            headRotationAction = NewAction("Quaternion", "<XRHMD>/centerEyeRotation");
            menuA = NewAction("Button", "<XRController>{LeftHand}/{MenuButton}", "<XRController>{LeftHand}/menu");
            headDriver = camera.gameObject.AddComponent<TrackedPoseDriver>();
            headDriver.positionInput = new InputActionProperty(headPositionAction);
            headDriver.rotationInput = new InputActionProperty(headRotationAction);
            headDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            headDriver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            headDriver.ignoreTrackingState = true;
            var subs = new List<UnityEngine.XR.XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subs);
            foreach (var sub in subs)
                sub.TrySetTrackingOriginMode(UnityEngine.XR.TrackingOriginModeFlags.Floor);
        }

        static HandInput Read(XRHand xRHand, HandInput old)
        {
            var quaternion = xRHand.rotation.ReadValue<Quaternion>();
            var handInput = new HandInput
            {
                position = xRHand.position.ReadValue<Vector3>(),
                rotation = quaternion.x * quaternion.x + quaternion.y * quaternion.y + quaternion.z * quaternion.z
                + quaternion.w * quaternion.w < .5f ? old.rotation : quaternion * GripFix,
                grip = xRHand.grip.ReadValue<float>(),
                trig = xRHand.trig.ReadValue<float>(),
                buttonA = xRHand.buttonA.IsPressed(),
                buttonB = xRHand.buttonB.IsPressed(),
                stick = xRHand.stick.ReadValue<Vector2>(),
                found = old.found
            };
            if (handInput.position == Vector3.zero)
            {
                handInput.position = old.position;
                handInput.rotation = old.rotation;
            }

            return handInput;
        }

        public static void Tick(Camera camera, float deltaTime)
        {
            if (mode == Mode.XR)
            {
                // hands that still move are certainly ours, whatever the headset says
                Vector3 nl = leftController.position.ReadValue<Vector3>();
                Vector3 nr = rightController.position.ReadValue<Vector3>();
                if (nl != wasL || nr != wasR)
                {
                    wasL = nl;
                    wasR = nr;
                    aliveAt = Time.unscaledTime;
                }

                away = !Focused() && Time.unscaledTime - aliveAt > .15f;
                if (away)
                {
                    Left = Calm(Left);
                    Right = Calm(Right);
                }
                else
                {
                    Left = Read(leftController, Left);
                    Right = Read(rightController, Right);
                }

                var point = headPositionAction.ReadValue<Vector3>();
                if (point != Vector3.zero)
                    headPos = point;
                var rotation = headRotationAction.ReadValue<Quaternion>();
                if (rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w > .5f)
                    headRot = rotation;
                menu = !away && menuA.IsPressed();
                film = !away && (SaveSystem.Data.leftHanded ? rightController : leftController).press.IsPressed();
            }
            else if (mode == Mode.Desktop)
            {
                Desk(camera, deltaTime);
            }
            else
            {
                TestRobot.Drive(deltaTime);
                TestRobot.LoseHands();
            }

            Left.found |= Left.position != Vector3.zero;
            Right.found |= Right.position != Vector3.zero;

            menuDown = menu && !menuWas;
            menuWas = menu;
            filmDown = film && !filmWas;
            filmWas = film;
        }

        public static void Buzz(int hand, float amp, float time)
        {
            if (mode != Mode.XR || !SaveSystem.Data.haptics)
                return;
            var xRHand = hand == 0 ? leftController : rightController;
            UnityEngine.XR.OpenXR.Input.OpenXRInput.SendHapticImpulse(xRHand.haptic, Mathf.Clamp01(amp), Mathf.Max(.02f, time),
                hand == 0 ? UnityEngine.InputSystem.XR.XRController.leftHand : UnityEngine.InputSystem.XR.XRController.rightHand);
        }

        // ---------- keyboard and mouse: lets you try the game in the editor without a headset
        static float yaw;
        static float pitch;
        static float swingL = -1;
        static float swingR = -1;
        static float slam = -1;
        static float grabT;
        public static bool locked;
        static bool hadPanel;
        static void Desk(Camera camera, float deltaTime)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null)
                return;
            if (mouse.leftButton.wasPressedThisFrame && Application.isFocused && !locked && !GameMenus.PanelOpen)
            {
                locked = true;
                Cursor.lockState = CursorLockMode.Locked;
            }

            if (keyboard.escapeKey.wasPressedThisFrame || GameMenus.PanelOpen)
            {
                locked = false;
                Cursor.lockState = CursorLockMode.None;
            }
            else if (hadPanel && Application.isFocused)
            {
                locked = true;
                Cursor.lockState = CursorLockMode.Locked;
            }

            hadPanel = GameMenus.PanelOpen;
            if (locked)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * .12f;
                pitch = Mathf.Clamp(pitch - d.y * .12f, -85, 85);
            }

            click = mouse.leftButton.wasPressedThisFrame;
            swapBack = keyboard.rKey.wasPressedThisFrame;
            headRot = Quaternion.Euler(pitch, yaw, 0);
            headPos = new Vector3(0, 1.2f, 0);
            Vector2 mv = Vector2.zero;
            if (keyboard.wKey.isPressed)
                mv.y++;
            if (keyboard.sKey.isPressed)
                mv.y--;
            if (keyboard.dKey.isPressed)
                mv.x++;
            if (keyboard.aKey.isPressed)
                mv.x--;
            walk = mv;
            Right.buttonA = keyboard.spaceKey.isPressed;
            menu = keyboard.tabKey.isPressed || keyboard.escapeKey.isPressed;
            film = keyboard.vKey.isPressed;
            carry = keyboard.gKey.isPressed;
            Left.buttonB = false;
            Left.buttonA = keyboard.qKey.isPressed;
            Right.buttonB = keyboard.hKey.isPressed;
            if (locked && mouse.leftButton.wasPressedThisFrame && swingR < 0)
                swingR = 0;
            if (locked && mouse.rightButton.wasPressedThisFrame && swingL < 0)
                swingL = 0;
            Right.grip = keyboard.leftShiftKey.isPressed ? 0 : 1;
            Left.grip = Right.grip;
            Right.trig = keyboard.eKey.isPressed ? 1 : 0;
            Left.trig = keyboard.fKey.isPressed ? 1 : 0;
            SwingPose(ref Right, 1, ref swingR, deltaTime);
            SwingPose(ref Left, -1, ref swingL, deltaTime);
            if (keyboard.gKey.isPressed)
            {
                grabT += deltaTime;
                Right.position = headPos + headRot * new Vector3(.06f, -.12f, .55f);
                Right.rotation = headRot;
                Right.grip = grabT < .12f ? 0 : 1;
            }
            else
            {
                grabT = 0;
            }

            if (keyboard.cKey.wasPressedThisFrame && slam < 0)
                slam = 0;
            if (slam >= 0)
            {
                slam += deltaTime;
                var q = Quaternion.Euler(0, yaw, 0);
                float y = slam < .25f ? .25f : slam < .40f ? Mathf.Lerp(.25f, -.85f, (slam - .25f) / .15f) : -.7f;
                Left.position = headPos + q * new Vector3(-.16f, y, .32f);
                Right.position = headPos + q * new Vector3(.16f, y, .32f);
                Left.rotation = Right.rotation = q * Quaternion.Euler(30, 0, 0);
                Left.grip = Right.grip = 0;
                if (slam > .6f)
                    slam = -1;
            }
        }

        public static void SwingPose(ref HandInput handInput, float side, ref float t, float deltaTime)
        {
            Vector3 rest = new Vector3(.24f * side, -.26f, .34f);
            Vector3 up = new Vector3(.42f * side, .12f, .16f);
            Vector3 end = new Vector3(-.16f * side, -.24f, .62f);
            Vector3 point = rest;
            Quaternion q = Quaternion.Euler(-6, 0, 0);
            if (t >= 0)
            {
                t += deltaTime;
                float amount = Mathf.Clamp01(t / .10f);
                float b = Mathf.Clamp01((t - .10f) / .13f);
                float c = Mathf.Clamp01((t - .23f) / .16f);
                point = Vector3.Lerp(Vector3.Lerp(rest, up, amount), end, b * b * (3 - 2 * b));
                point += Vector3.forward * (.12f * Helpers.Bump(b));
                point = Vector3.Lerp(point, rest, c * c);
                q = Quaternion.Slerp(Quaternion.Slerp(q, Quaternion.Euler(-60, 20 * side, 0), amount), Quaternion.Euler(40, -35 * side, 0),
                    b);
                q = Quaternion.Slerp(q, Quaternion.Euler(-6, 0, 0), c);
                if (t > .40f)
                    t = -1;
            }

            handInput.position = headPos + headRot * point;
            handInput.rotation = headRot * q;
        }
    }
}
