using UnityEngine;

namespace BB
{
    /// <summary>
    /// Running on your hands. A hand that touches something holds on to it, so moving the hand pushes or pulls your body.
    /// Let go while you push and you fly on with that speed. There is no jump button and no walking with a stick.
    /// This file: what happens in every frame. More: .Hands (pushing, climbing), .Body (walls, floor), .Safety (falling out).
    /// The numbers are in MovementFeel.cs, turning with the stick is in JoystickTurningSetting.cs.
    /// </summary>
    public sealed partial class PlayerMovement
    {
        public static PlayerMovement Instance;
        public const float HandR = .055f;
        public const float BodyR = .15f;
        public const float StandH = .64f;
        public const float Gravity = MovementFeel.Gravity;

        public Transform root;
        public Camera camera;
        public Transform camT;
        public readonly TrackedHand[] hands = { new TrackedHand(0), new TrackedHand(1) };
        public Vector3 velocity, head;
        public Quaternion headRot = Quaternion.identity;
        /// <summary>grounded: the body lies or stands on something. anchored: a hand holds the body.</summary>
        public bool grounded, anchored;
        public float airTime, groundTime;
        public float bodyH = StandH;
        /// <summary>Until this moment the hands hold nothing, because something has just thrown the player.</summary>
        public float freeUntil;
        // boons and curses change these three
        public float launchMul = 1, speedMul = 1, gravMul = 1;
        public float webUntil = -1;
        public bool frozen;
        public float landSpeed;
        public System.Action<float> onLand;
        public System.Action<TrackedHand, float> onPalm;

        bool started;

        public PlayerMovement(Transform parent)
        {
            Instance = this;
            root = new GameObject("Player rig").transform;
            root.SetParent(parent, false);
            camT = new GameObject("Camera").transform;
            camT.SetParent(root, false);
            camera = camT.gameObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 140;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = 78;
            camera.allowHDR = false;
            camera.cullingMask = ~(1 << GameConstants.Film | 1 << GameConstants.Window);
            camT.gameObject.AddComponent<AudioListener>();
            MakeProbes(parent);
        }

        public Vector3 Feet => head + Vector3.down * bodyH;
        public Vector3 Chest => head + Vector3.down * .24f + Flat * -.05f;
        public float Yaw => Helpers.YawOf(Flat);
        /// <summary>Sticky spider web: weak pushes until it wears off or you shake it off.</summary>
        public bool Webbed => Time.time < webUntil;

        /// <summary>Where you look, without up and down.</summary>
        public Vector3 Flat
        {
            get
            {
                var front = (headRot * Vector3.forward).Flat();
                if (front.sqrMagnitude < .02f)
                    front = (headRot * Vector3.up).Flat() * (headRot * Vector3.forward).y * -1;
                return front.sqrMagnitude < 1e-4f ? Vector3.forward : front.normalized;
            }
        }

        public void Teleport(Vector3 feet, float yaw)
        {
            root.rotation = Quaternion.Euler(0, yaw - (Quaternion.Inverse(root.rotation) * Quaternion.LookRotation(Flat)).eulerAngles.y, 0);
            bodyH = StandH;
            root.position += feet + Vector3.up * (StandH + .02f) - root.TransformPoint(ControllerInput.headPos);
            head = root.TransformPoint(ControllerInput.headPos);
            velocity = Vector3.zero;
            safe = feet;
            Settle();
            foreach (var hand in hands)
            {
                hand.climb = false;
                hand.realPosition = hand.position = Reach(hand);
                if (Physics.CheckSphere(hand.position, HandR, GameConstants.HandMask))
                    hand.position = Chest;
            }

            started = true;
            airTime = 0;
            MoveTestCamera();
        }

        /// <summary>Throws the player through the air.</summary>
        public void Launch(Vector3 speed, bool add = false)
        {
            velocity = add ? velocity + speed : speed;
            freeUntil = Time.time + .18f;
            foreach (var hand in hands)
                hand.touch = false;
            grounded = false;
        }

        /// <summary>Everything that happens in one frame.</summary>
        public void Tick(float deltaTime)
        {
            deltaTime = Mathf.Clamp(deltaTime, 1e-4f, .05f);
            MoveTestCamera();
            if (!started)
                Teleport(root.position, 0);
            TurnWithStick(deltaTime);
            headRot = root.rotation * ControllerInput.headRot;
            var headStep = StepOfRealHead();
            ReadHands(deltaTime);
            ShakeOffWeb(deltaTime);

            // only the test mode on the PC walks with keys, because it has no real hands
            var walk = WalkWithKeys();
            bool walking = walk.sqrMagnitude > .1f;
            bool thrown = Time.time < freeUntil;
            bool handsSlide = walking || thrown || frozen;

            var push = PushOfHands(deltaTime, handsSlide, walking, out bool touching, out bool climbing);
            bool holding = touching && !handsSlide || climbing;
            bool flying = GameOwner.Fly && !frozen && Fly(climbing, ref holding, deltaTime);
            anchored = holding;
            if (walking && !climbing && !flying)
                ClimbOverLedge(walk);
            if (!holding)
                FallOrSlide(walk, walking, flying, deltaTime);

            float fallSpeed = -velocity.y, upSpeed = velocity.y;
            bool hadHold = grounded || wasHolding;
            wasHolding = holding;
            SquashBody(headStep.y, deltaTime);
            var before = head + headStep;
            var after = MoveBody(head, headStep + (holding ? push : velocity * deltaTime), walking && (grounded || airTime < .1f));
            root.position += after - before;
            head = after;
            FeelFloor(holding, hadHold, fallSpeed, upSpeed, deltaTime);

            RememberSafePlace(deltaTime, climbing);
            StoreSpeed(Settling ? Vector3.zero : after - before, deltaTime);
            if (holding)
                velocity = SpeedOfPush();
            PlaceHands(handsSlide);
            ComeBackWhenLost(deltaTime);
        }

        bool wasHolding;

        /// <summary>How far the real head moved in the room. The body follows it, but not through walls.</summary>
        Vector3 StepOfRealHead()
        {
            var realHead = root.TransformPoint(ControllerInput.headPos);
            var step = realHead - head;
            if (step.sqrMagnitude <= 1)
                return step;
            // a jump of more than a metre is the headset finding its place again, not a real step
            root.position += head - realHead;
            return Vector3.zero;
        }

        void TurnWithStick(float deltaTime)
        {
            float degrees = frozen ? 0 : JoystickTurningSetting.DegreesNow(deltaTime);
            if (degrees == 0)
                return;
            root.RotateAround(root.TransformPoint(ControllerInput.headPos), Vector3.up, degrees);
            foreach (var hand in hands)
            {
                if (!hand.climb)
                    hand.position = head + Quaternion.Euler(0, degrees, 0) * (hand.position - head);
            }
        }

        /// <summary>Without a headset the camera follows the mouse or the test robot.</summary>
        void MoveTestCamera()
        {
            if (ControllerInput.mode == ControllerInput.Mode.XR)
                return;
            camT.localPosition = ControllerInput.headPos;
            camT.localRotation = ControllerInput.headRot;
        }

        /// <summary>Only the owner can fly. Returns true while the button is held.</summary>
        bool Fly(bool climbing, ref bool holding, float deltaTime)
        {
            if (!ControllerInput.Right.buttonA)
                return false;
            holding = climbing;
            grounded = false;
            freeUntil = Time.time + .05f;
            velocity = Vector3.MoveTowards(velocity, headRot * Vector3.forward * (GameOwner.fast ? 13 : 8.5f), 38 * deltaTime);
            return true;
        }

        /// <summary>The keys of the PC test mode as a speed.</summary>
        Vector3 WalkWithKeys()
        {
            if (frozen || ControllerInput.mode == ControllerInput.Mode.XR)
                return Vector3.zero;
            var keys = Vector3.ClampMagnitude(new Vector3(ControllerInput.walk.x, 0, ControllerInput.walk.y), 1);
            if (keys.magnitude < .18f)
                return Vector3.zero;
            walkedAt = Time.time;
            return Quaternion.Euler(0, Yaw, 0) * keys * (3.3f * speedMul * GameOwner.Fast * (Webbed ? .4f : 1));
        }

        float walkedAt = -9;
    }
}
