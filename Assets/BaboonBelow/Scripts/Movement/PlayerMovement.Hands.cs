using UnityEngine;

namespace BB
{
    /// <summary>How the hands push, hold and climb.</summary>
    public sealed partial class PlayerMovement
    {
        // the way the body went in the last frames (x, y, z) and how long each frame was (w)
        readonly Vector4[] lastMoves = new Vector4[64];
        int moveCount;
        float touchedAt = -9;

        /// <summary>The real hand in the world. Arms are exactly as long as in real life, for everybody.</summary>
        Vector3 Reach(TrackedHand hand)
        {
            var real = root.TransformPoint((hand.index == 0 ? ControllerInput.Left : ControllerInput.Right).position);
            return head + Vector3.ClampMagnitude(real - head, MovementFeel.LongestReach);
        }

        void ReadHands(float deltaTime)
        {
            foreach (var hand in hands)
            {
                hand.Read(hand.index == 0 ? ControllerInput.Left : ControllerInput.Right, deltaTime, root.rotation, velocity);
                hand.wasTouching = hand.touch;
                if (hand.Jumped)
                    PlaceAnew(hand);
                HandCollision.PushOut(hand, handProbe);
            }
        }

        /// <summary>
        /// A hand that cannot go on moves the body instead. The answer is how far the hands push the body in this frame.
        /// Two hands share the work, so each of them counts half.
        /// </summary>
        Vector3 PushOfHands(float deltaTime, bool handsSlide, bool walking, out bool touching, out bool climbing)
        {
            var push = Vector3.zero;
            touching = climbing = false;
            float realHead = root.TransformPoint(ControllerInput.headPos).y;
            foreach (var hand in hands)
            {
                if (IsMissing(hand))
                    continue;
                hand.realPosition = Reach(hand);
                if (hand.realPosition.y > realHead + .02f)
                    hand.highAt = Time.time;
                if (Climb(hand))
                {
                    push += hand.grabAt - hand.realPosition;
                    hand.touch = touching = climbing = true;
                    continue;
                }

                var pull = hand.touch && !walking ? PullOfSurface(hand, deltaTime) : Vector3.zero;
                hand.touch = HandCollision.Sweep(hand, hand.realPosition + pull, handsSlide ? 1 : MovementFeel.SlipOneHand, out var end);
                if (GameMenus.CarriesHeavy(hand.index))
                    hand.touch = false;
                if (!hand.touch)
                    continue;
                if (!hand.wasTouching)
                    TellTouch(hand);
                // the place where the hand touched first stays the same until it lets go
                push += (hand.wasTouching && !handsSlide ? hand.position : end) - hand.realPosition;
                touching = true;
            }

            if (touching)
                touchedAt = Time.time;
            if ((hands[0].touch || hands[0].wasTouching) && (hands[1].touch || hands[1].wasTouching))
                push *= .5f;
            // a controller that lost its tracking must not throw you across the room
            return Vector3.ClampMagnitude(push, Settling ? SettleSpeed * deltaTime : FastestPush * deltaTime + .02f);
        }

        /// <summary>
        /// A touching hand is pulled a little towards the floor, so that it does not lose it between two frames.
        /// Walls hold only a hand that moves: you can run up a wall with quick pushes, but nobody can just hang there.
        /// </summary>
        static Vector3 PullOfSurface(TrackedHand hand, float deltaTime)
        {
            var towards = hand.Speed > MovementFeel.WallNeedsSpeed ? (Vector3.down - hand.normal).normalized : Vector3.down;
            return towards * Mathf.Max(MovementFeel.StickSpeed * deltaTime, .001f);
        }

        /// <summary>Vines and ledges: hold the grip button and the hand stays there.</summary>
        bool Climb(TrackedHand hand)
        {
            if (hand.climb && (!hand.grip || !hand.hitCol || !hand.hitCol.enabled))
                hand.climb = false;
            if (hand.climb || !hand.gripDown || frozen)
                return hand.climb;
            if (Physics.OverlapSphereNonAlloc(hand.position, .13f, overlaps, 1 << GameConstants.Climb) == 0)
                return false;
            hand.climb = true;
            hand.grabAt = hand.position;
            hand.hitCol = overlaps[0];
            hand.touchAt = Time.time;
            ControllerInput.Buzz(hand.index, .5f, .04f);
            SoundPlayer.Play("grab", hand.position, .6f);
            return true;
        }

        void TellTouch(TrackedHand hand)
        {
            hand.touchAt = Time.time;
            hand.downSpeed = -hand.velocity.y;
            onPalm?.Invoke(hand, Mathf.Max(0, -Vector3.Dot(hand.velocity, hand.normal)));
        }

        /// <summary>At the end of the frame every hand goes where it can really be now.</summary>
        void PlaceHands(bool handsSlide)
        {
            bool both = (hands[0].touch || hands[0].wasTouching) && (hands[1].touch || hands[1].wasTouching);
            float slip = handsSlide ? 1 : both ? MovementFeel.SlipTwoHands : MovementFeel.SlipOneHand;
            foreach (var hand in hands)
            {
                if (IsMissing(hand))
                    continue;
                hand.realPosition = Reach(hand);
                if (hand.climb)
                {
                    hand.position = hand.grabAt;
                    continue;
                }

                if (HandCollision.Sweep(hand, hand.realPosition, slip, out var end) && !GameMenus.CarriesHeavy(hand.index))
                    hand.touch = true;
                hand.position = end;
                HandCollision.LetGoWhenFar(hand, head);
            }
        }

        void StoreSpeed(Vector3 move, float deltaTime) => lastMoves[moveCount++ & 63] = new Vector4(move.x, move.y, move.z, deltaTime);

        void ForgetSpeed()
        {
            for (int i = 0; i < lastMoves.Length; i++)
                lastMoves[i] = Vector4.zero;
        }

        /// <summary>
        /// How fast you fly on when the hand lets go now: the average speed of the last moment, made a bit stronger.
        /// Flying counts too. That is why quick touches keep your speed, and running gets faster with every push.
        /// </summary>
        Vector3 SpeedOfPush()
        {
            var way = Vector3.zero;
            float time = 0;
            for (int i = 1; i <= lastMoves.Length && time < MovementFeel.AverageTime; i++)
            {
                var move = lastMoves[moveCount - i & 63];
                if (move.w <= 0)
                    break;
                way += (Vector3)move;
                time += move.w;
            }

            var speed = way / Mathf.Max(time, MovementFeel.AverageTime);
            if (speed.magnitude < MovementFeel.WeakestThrow)
                return Vector3.zero;
            float strength = launchMul * speedMul * (Webbed ? .42f : 1);
            return Vector3.ClampMagnitude(speed * (MovementFeel.Push * strength), MovementFeel.TopSpeed * strength);
        }

        /// <summary>Fast hands tear the spider web sooner.</summary>
        void ShakeOffWeb(float deltaTime)
        {
            if (!Webbed)
                return;
            foreach (var hand in hands)
            {
                if (hand.Speed > 2.6f)
                    webUntil -= deltaTime * 1.6f;
            }
        }

        /// <summary>Your hands come back from the headset's menu. They start where they are now, so nothing counts as a swing or a push.</summary>
        public void Wake()
        {
            foreach (var hand in hands)
            {
                hand.Forget();
                hand.realPosition = hand.position = Reach(hand);
                if (hand.climb)
                    hand.grabAt = hand.realPosition;
                else if (Physics.CheckSphere(hand.position, HandR, GameConstants.HandMask))
                    hand.position = Chest;
            }
        }

        /// <summary>While the game is paused you can still look around and use your hands on the menu.</summary>
        public void Still(float deltaTime)
        {
            MoveTestCamera();
            headRot = root.rotation * ControllerInput.headRot;
            foreach (var hand in hands)
            {
                var input = hand.index == 0 ? ControllerInput.Left : ControllerInput.Right;
                hand.Read(input, Mathf.Max(deltaTime, .001f), root.rotation, Vector3.zero);
                hand.realPosition = root.TransformPoint(input.position);
                if (!hand.climb)
                    hand.position = hand.realPosition;
            }
        }
    }
}
