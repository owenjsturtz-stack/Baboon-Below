using UnityEngine;

namespace BB
{
    /// <summary>
    /// Test steps for boards: "finger PLAY_ALONE" pushes the button with these words with a real finger movement, "slide MUSIC 0.3" puts the
    /// finger on that slider, "flip VIBRATION" pushes that switch, and "point SETTINGS" points at it from where I stand and pulls the trigger.
    /// </summary>
    public static partial class TestRobot
    {
        static PushButton fingerGoal;
        static float goalAt, goalSlide;
        static bool pointing;

        static string windPicture;

        /// <summary>"wind NAME" takes one picture when a monster shows that it is going to hit, and one while it hits.</summary>
        static void WatchForWarning()
        {
            if (string.IsNullOrEmpty(windPicture))
                return;
            foreach (var enemy in Enemy.All)
            {
                bool hits = windPicture.EndsWith("_act");
                if (enemy.state != (hits ? EnemyState.Act : EnemyState.Wind) || enemy.StateTime < (hits ? .08f : .42f))
                    continue;
                TestSettings.Shot(windPicture);
                windPicture = hits ? null : windPicture + "_act";
                return;
            }
        }

        static PushButton FindButton(string words)
        {
            words = words.Replace('_', ' ');
            foreach (var button in GameMenus.btns)
            {
                if (button.Shown && button.label.text.StartsWith(words, System.StringComparison.OrdinalIgnoreCase))
                    return button;
            }

            return null;
        }

        /// <summary>The slider or the switch on the same height as its name.</summary>
        static PushButton FindRow(string name)
        {
            foreach (var label in Object.FindObjectsByType<TMPro.TextMeshPro>())
            {
                if (label.text != name.Replace('_', ' '))
                    continue;
                foreach (var button in GameMenus.btns)
                {
                    if (button.Shown && button.label.text != label.text && Mathf.Abs(button.transform.localPosition.y - label.transform.localPosition.y) < .01f)
                        return button;
                }
            }

            return null;
        }

        static void StartFinger(string how, string words, float value)
        {
            fingerGoal = how == "slide" || how == "flip" ? FindRow(words) : FindButton(words);
            goalAt = Time.unscaledTime;
            goalSlide = how == "slide" ? value : -1;
            pointing = how == "point";
            TestSettings.Log("FINGER " + how + " " + words + (fingerGoal == null ? ": NOT FOUND" : ""));
        }

        /// <summary>Moves the right hand to the button and through it. Called after the robot moved its hands.</summary>
        static bool MoveFinger()
        {
            if (fingerGoal == null)
                return false;
            float time = Time.unscaledTime - goalAt;
            if (!fingerGoal.Shown || time > .9f)
            {
                fingerGoal = null;
                ControllerInput.Right.trig = 0;
                return false;
            }

            var movement = PlayerMovement.Instance;
            var into = fingerGoal.transform.forward;
            var place = fingerGoal.transform.position;
            if (pointing)
            {
                var from = movement.head + Quaternion.Euler(0, yaw, 0) * new Vector3(.2f, -.15f, .25f);
                ControllerInput.Right.position = ToLocal(from);
                ControllerInput.Right.rotation = ToLocal(Quaternion.LookRotation(place - from));
                ControllerInput.Right.trig = time > .4f ? 1 : 0;
                ControllerInput.Right.grip = 0;
                return true;
            }

            float near = Mathf.SmoothStep(.24f, goalSlide >= 0 ? -.005f : -.03f, time / .5f);
            if (goalSlide >= 0)
                place += fingerGoal.transform.right * ((Mathf.Lerp(.5f, goalSlide, (time - .5f) / .25f) - .5f) * fingerGoal.width);
            // the fingertip is a little in front of the hand
            ControllerInput.Right.position = ToLocal(place - into * (near + .075f));
            ControllerInput.Right.rotation = ToLocal(Quaternion.LookRotation(into));
            ControllerInput.Right.grip = 0;
            return true;
        }
    }
}
