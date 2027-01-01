using UnityEngine;

namespace BB
{
    /// <summary>
    /// Test steps for controllers that come and go: "hands gone SEC" as if the headset had lost them, "hands low SEC" as if somebody stands
    /// there with hanging arms, far below the floor of the game. Writes down how high the head went, because nobody may fly because of that.
    /// </summary>
    public static partial class TestRobot
    {
        static float loseUntil, watchUntil, highest, lowest;
        static bool low;
        /// <summary>Metres per second. No real arm is faster, so the arms of a running robot are not either.</summary>
        const float FastestArm = 14;
        static Vector3 leftWas, rightWas;

        static void StartLosingHands(string how, float seconds)
        {
            low = how == "low";
            loseUntil = Time.time + seconds;
            watchUntil = loseUntil + 1.5f;
            highest = -99;
            lowest = 99;
        }

        static void MoveLikeArms()
        {
            float step = leftWas == Vector3.zero ? 9 : FastestArm * Time.deltaTime;
            leftWas = ControllerInput.Left.position = Vector3.MoveTowards(leftWas, ControllerInput.Left.position, step);
            rightWas = ControllerInput.Right.position = Vector3.MoveTowards(rightWas, ControllerInput.Right.position, step);
        }

        /// <summary>Called after the robot moved its hands.</summary>
        public static void LoseHands()
        {
            if (TestSettings.paws)
                MoveLikeArms();
            WatchForWarning();
            if (MoveFinger())
                return;
            if (Time.time >= watchUntil)
                return;
            var movement = PlayerMovement.Instance;
            float high = movement.head.y - World.GroundY(movement.head);
            highest = Mathf.Max(highest, high);
            lowest = Mathf.Min(lowest, high);
            if (Time.time + .05f >= watchUntil)
            {
                TestSettings.Log("HANDS " + (low ? "low" : "gone") + ": the head was between " + lowest.ToString("0.00") + " and " + highest.ToString("0.00") + " m");
                watchUntil = -9;
            }

            if (Time.time >= loseUntil)
                return;
            if (!low)
            {
                ControllerInput.Left = ControllerInput.Right = default;
                return;
            }

            ControllerInput.Left.position = ControllerInput.headPos + new Vector3(-.24f, -.86f, .05f);
            ControllerInput.Right.position = ControllerInput.headPos + new Vector3(.24f, -.86f, .05f);
            ControllerInput.Left.grip = ControllerInput.Right.grip = 0;
        }
    }
}
