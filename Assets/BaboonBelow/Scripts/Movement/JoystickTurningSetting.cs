using UnityEngine;

namespace BB
{
    /// <summary>
    /// The setting "Joystick Turning". It is OFF until the player switches it on in the settings menu, and it is saved.
    /// While it is off the sticks do not turn anybody, not in steps and not smoothly. Turning your own head and body always works.
    /// </summary>
    public static class JoystickTurningSetting
    {
        // the ways to turn, as they are stored in the save file
        const int Smooth = 0, StepsOf45 = 1, StepsOf30 = 2;
        const float SmoothDegreesPerSecond = 130;
        // somebody who keeps holding the stick turns again after this time
        const float RepeatAfter = .45f;

        static bool stickCameBack = true;
        static float heldFor;

        public static bool On
        {
            get => SaveSystem.Data.joystickTurning;
            set
            {
                SaveSystem.Data.joystickTurning = value;
                stickCameBack = false;
                heldFor = 0;
            }
        }

        public static string Text => On ? "ON" : "OFF";

        public static string Style => SaveSystem.Data.turn switch
        {
            Smooth => "Smooth",
            StepsOf30 => "Steps of 30",
            _ => "Steps of 45",
        };

        public static void NextStyle(int direction) => SaveSystem.Data.turn = (Mathf.Clamp(SaveSystem.Data.turn, 0, 2) + direction + 3) % 3;

        /// <summary>How many degrees the stick turns the player in this frame. Always 0 while the setting is off.</summary>
        public static float DegreesNow(float deltaTime)
        {
            if (!On || ControllerInput.mode != ControllerInput.Mode.XR)
                return 0;
            var hand = SaveSystem.Data.leftHanded ? ControllerInput.Left : ControllerInput.Right;
            return Degrees(hand.stick.x, deltaTime);
        }

        /// <summary>The same for any position of the stick, from -1 (left) to 1 (right).</summary>
        public static float Degrees(float stick, float deltaTime)
        {
            if (!On)
                return 0;
            if (SaveSystem.Data.turn == Smooth)
                return Mathf.Abs(stick) > .2f ? stick * SmoothDegreesPerSecond * deltaTime : 0;
            if (Mathf.Abs(stick) < .4f)
            {
                stickCameBack = true;
                heldFor = 0;
                return 0;
            }

            heldFor += deltaTime;
            if (!stickCameBack && heldFor < RepeatAfter)
                return 0;
            stickCameBack = false;
            heldFor = 0;
            return Mathf.Sign(stick) * (SaveSystem.Data.turn == StepsOf30 ? 30 : 45);
        }
    }
}
