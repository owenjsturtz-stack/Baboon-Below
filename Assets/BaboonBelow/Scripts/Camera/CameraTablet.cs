using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The camera you hold in your hands: a wooden frame with a live picture and buttons for everything it can do.
    /// Hold it by the ropes. When you let go it stays in the air, or flies along with you when FOLLOW ME is on.
    /// </summary>
    public static partial class CameraTablet
    {
        /// <summary>Stands in UI.holding for the hand that carries the camera.</summary>
        public const int Carried = -3;
        const float Size = .85f;
        const float HandleX = .272f;
        const float HandleHalf = .080f;
        const float GrabReach = .085f;
        const float FarAway = 20;
        // places on the model, in metres, seen from the front: x to the right, y up, z away from you
        const float ScreenW = .288f;
        const float ScreenH = .162f;
        const float ButtonZ = -.0080f;
        static readonly Vector3 screenAt = new Vector3(-.062f, .020f, -.0092f);
        static readonly Vector3 frontLens = new Vector3(0, .163f, -.045f);
        static readonly Vector3 backLens = new Vector3(0, .004f, .095f);
        static Transform root, screen, recDot;
        static Material screenMat;
        static TextMeshPro recText, countText, note, fovText, smoothText, distanceText, distanceName;
        static readonly List<PushButton> buttons = new List<PushButton>();
        static PushButton[] views;
        static PushButton flip, follow, shape, timer, video, minus, plus;
        static int hand = -1;
        static Vector3 holdPos;
        static Quaternion holdRot;
        static float pop, probeAt, noteUntil, flash, hintAt;
        static bool waiting, tallWas;
        static Texture frozen;
        static float frozenUntil;
        static CameraSettings Set => SaveSystem.Data.camera;
        public static Transform Root => root;
        public static bool Out => root && root.gameObject.activeSelf;
        /// <summary>The hand that holds the camera, or -1.</summary>
        public static int HeldBy => Out ? hand : -1;
        public static bool InMyHand => HeldBy >= 0;

        public static void Init()
        {
            root = null;
            buttons.Clear();
            hand = -1;
            waiting = false;
            frozen = null;
            flash = 0;
            hintAt = Time.unscaledTime + 14;
            SaveSystem.Data.camera ??= new CameraSettings();
            Set.Repair();
        }

        // ---------- taking it out and putting it away
        public static void Toggle()
        {
            if (Out)
                PutAway();
            else
                TakeOut();
        }

        public static void TakeOut()
        {
            if (DungeonRun.phase == RunPhase.Loading || Player.LocalPlayer == null)
                return;
            if (!root)
                Build();
            hand = -1;
            waiting = false;
            pop = 0;
            root.gameObject.SetActive(true);
            InFront(.50f, 0);
            Refresh();
            SoundPlayer.PlayUi("rune", .4f, 1.3f);
            if (!Set.used)
            {
                Set.used = true;
                SaveSystem.Dirty();
            }

            Tell(ControllerInput.mode == ControllerInput.Mode.Desktop ? "Click the buttons. V puts it away"
                : "Hold it by the ropes. Trigger = photo", 8);
        }

        public static void PutAway()
        {
            if (!Out)
                return;
            LetGo();
            root.gameObject.SetActive(false);
            waiting = false;
            SoundPlayer.PlayUi("click", .5f);
            if (CameraRecorder.Recording)
                GameMenus.Toast("STILL FILMING", "Take the camera out again to stop", 3, new Color(1, .55f, .45f));
        }

        /// <summary>Puts the camera in front of you, turned to your eyes, and never into a wall.</summary>
        static void InFront(float far, float aside)
        {
            var movement = PlayerMovement.Instance;
            var eye = movement.camT.position;
            var direction = Quaternion.Euler(0, aside, 0) * movement.Flat;
            if (Physics.SphereCast(eye, .10f, direction, out var hit, far, GameConstants.Sight, QueryTriggerInteraction.Ignore))
                far = Mathf.Max(.28f, hit.distance);
            root.position = eye + direction * far + Vector3.down * .10f;
            root.rotation = Quaternion.LookRotation(root.position - eye);
            CameraController.Jump();
        }

        // ---------- hands
        /// <summary>Asked for each free hand. True when the hand is at one of the ropes, so that squeezing does not draw a weapon.</summary>
        public static bool Hand(int i, TrackedHand hand)
        {
            if (!Out || GameMenus.PanelOpen || GameMenus.holding[i] != 0 || hand.climb || Player.LocalPlayer.drawn[i]
                || !Near(hand.position))
                return false;
            if (hand.gripDown)
                Take(i, hand);
            return true;
        }

        static bool Near(Vector3 point)
        {
            var local = root.InverseTransformPoint(point);
            if (ControllerInput.mode == ControllerInput.Mode.Desktop)
                return ControllerInput.carry && local.magnitude * Size < .45f;
            for (int s = -1; s <= 1; s += 2)
            {
                if ((Helpers.SegClosest(new Vector3(HandleX * s, -HandleHalf, 0), new Vector3(HandleX * s, HandleHalf, 0), local)
                    - local).magnitude * Size < GrabReach)
                    return true;
            }

            // the back can be held too, there are no buttons
            return local.z > .02f && local.z < .12f && Mathf.Abs(local.x) < .25f && Mathf.Abs(local.y) < .17f;
        }

        /// <summary>Arms that swing past while you run must not press anything by accident.</summary>
        public static bool Calm(TrackedHand trackedHand)
        {
            var mine = InMyHand ? PlayerMovement.Instance.hands[hand].velocity : Vector3.zero;
            return (trackedHand.velocity - mine).sqrMagnitude < 4 && (InMyHand || PlayerMovement.Instance.velocity.sqrMagnitude < 1);
        }

        /// <summary>A thumb can press the stick in by accident while the hand runs or fights. That must not call the camera.</summary>
        static bool Swinging => ControllerInput.mode == ControllerInput.Mode.XR
            && PlayerMovement.Instance.hands[SaveSystem.Data.leftHanded ? 1 : 0].localVel.sqrMagnitude > 2.25f;

        static void Take(int i, TrackedHand trackedHand)
        {
            if (hand >= 0)
                GameMenus.holding[hand] = 0;
            hand = i;
            GameMenus.holding[i] = Carried;
            var inverse = Quaternion.Inverse(trackedHand.rotation);
            holdRot = inverse * root.rotation;
            holdPos = inverse * (root.position - trackedHand.position);
            SoundPlayer.Play("grab", trackedHand.position, .6f);
            ControllerInput.Buzz(i, .5f, .05f);
        }

        static void LetGo()
        {
            if (hand >= 0 && GameMenus.holding[hand] == Carried)
                GameMenus.holding[hand] = 0;
            hand = -1;
        }

        // ---------- each frame
        /// <summary>Before the bodies move: buttons, timers and the stick that calls the camera.</summary>
        public static void Tick(float deltaTime)
        {
            if (ControllerInput.filmDown && !GameMenus.PanelOpen && DungeonRun.phase != RunPhase.Loading && !Swinging)
                Toggle();
            Hint();
            CameraPhotos.Tick();
            CameraRecorder.Tick();
            // a new floor is being built: the camera waits and comes back with you
            if (DungeonRun.phase == RunPhase.Loading)
            {
                if (Out)
                {
                    LetGo();
                    root.gameObject.SetActive(false);
                    waiting = true;
                }

                return;
            }

            if (waiting && !HUD.IsBlack)
            {
                waiting = false;
                root.gameObject.SetActive(true);
                InFront(.70f, -32);
            }

            if (hand >= 0 && GameMenus.holding[hand] != Carried)
                hand = -1;
            if (!Out)
                return;
            if (hand >= 0)
            {
                var trackedHand = PlayerMovement.Instance.hands[hand];
                if (!trackedHand.grip || Player.LocalPlayer.down)
                    LetGo();
                else if (trackedHand.trigDown)
                    CameraPhotos.Press();
            }

            pop = Mathf.MoveTowards(pop, 1, deltaTime * 4);
            root.localScale = Vector3.one * (Size * Mathf.Max(.02f, Helpers.OutBack(pop)));
            Refresh();
            if (Time.time > probeAt)
            {
                probeAt = Time.time + .15f;
                Atmosphere.Probe(root.position, AssetLoader.Char("Camera"));
            }
        }

        /// <summary>After the hands have moved, so that the camera sits still in them.</summary>
        public static void Late(float deltaTime)
        {
            if (!Out)
                return;
            var head = PlayerMovement.Instance.head;
            if (hand >= 0)
            {
                var trackedHand = PlayerMovement.Instance.hands[hand];
                root.SetPositionAndRotation(trackedHand.position + trackedHand.rotation * holdPos, trackedHand.rotation * holdRot);
                return;
            }

            if (Set.follow && Set.View == CameraView.Selfie)
            {
                FlyAlong(head, deltaTime);
                return;
            }

            if ((root.position - head).sqrMagnitude > FarAway * FarAway)
            {
                InFront(.70f, -32);
                Tell("I came along with you");
            }
        }

        static void FlyAlong(Vector3 head, float deltaTime)
        {
            var side = (root.position - head).Flat();
            side = side.sqrMagnitude < .01f ? PlayerMovement.Instance.Flat : side.normalized;
            var from = head + Vector3.up * .05f;
            var target = head + side * (Set.followDistance * CameraSettings.MetresPerStep) + Vector3.up * .16f;
            var way = target - from;
            float far = way.magnitude;
            if (Physics.SphereCast(from, .15f, way / far, out var hit, far, GameConstants.Sight, QueryTriggerInteraction.Ignore))
                target = from + way / far * Mathf.Max(.30f, hit.distance);
            root.position = Vector3.Lerp(root.position, target, Helpers.Damp(1 / (.2f + Set.Smooth * .005f), deltaTime));
            var look = root.position - from;
            if (look.sqrMagnitude > .001f)
                root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(look), Helpers.Damp(9, deltaTime));
        }

        /// <summary>Where one of the two lenses is and where it looks. The small one in the baboon's mouth looks at you, the big one away from you.</summary>
        public static void Lens(bool back, out Vector3 place, out Quaternion turn)
        {
            float size = Size;
            place = root.position + root.rotation * ((back ? backLens : frontLens) * size);
            turn = back ? root.rotation : root.rotation * Quaternion.Euler(0, 180, 0);
        }

        /// <summary>People who never used the camera hear about it a few times in the castle.</summary>
        static void Hint()
        {
            if (Set.used || Set.hints >= 3 || DungeonRun.phase != RunPhase.Camp || Time.unscaledTime < hintAt || GameMenus.PanelOpen
                || GameManager.testing)
                return;
            hintAt = Time.unscaledTime + 100000;
            Set.hints++;
            SaveSystem.Dirty();
            GameMenus.Toast("NEW: A CAMERA!", ControllerInput.mode == ControllerInput.Mode.Desktop ? "Press V to take it out"
                : SaveSystem.Data.leftHanded ? "Press the right stick in to take it out" : "Press the left stick in to take it out", 6,
                new Color(1, .84f, .36f));
        }

        // ---------- what the tablet shows
        /// <summary>A short line under the picture.</summary>
        public static void Tell(string line, float seconds = 4)
        {
            if (!note)
                return;
            note.text = line;
            noteUntil = Time.unscaledTime + seconds;
        }

        public static bool Frozen => frozen && Out && Time.unscaledTime < frozenUntil;

        /// <summary>Shows a finished photo for a moment instead of the live picture.</summary>
        public static void Freeze(Texture texture, float seconds)
        {
            frozen = texture;
            frozenUntil = Time.unscaledTime + seconds;
            flash = 1;
        }

        // numbers are asked for in every frame, so they are only written once
        static readonly string[] numbers = new string[101];
    }
}
