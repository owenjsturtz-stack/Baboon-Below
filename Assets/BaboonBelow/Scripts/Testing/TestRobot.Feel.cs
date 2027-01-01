using System;
using System.Collections;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Measures how running feels, on an empty test floor: "feel run 5", "feel slide 5", "feel jump 5", "feel wall 5".
    /// The number is how fast the robot moves its hands, in metres per second.
    /// </summary>
    public static partial class TestRobot
    {
        static bool feelDone;

        static bool StepFeel(string step, string[] words, ref Func<bool> ok, ref float max)
        {
            if (step != "feel")
                return false;
            feelDone = false;
            float speed = float.Parse(words[2], System.Globalization.CultureInfo.InvariantCulture);
            GameManager.Instance.StartCoroutine(words[1] switch
            {
                "run" => FeelRun(speed),
                "slide" => FeelPush(speed, new Vector3(0, -.18f, -1), "slide"),
                "jump" => FeelPush(speed, Vector3.down, "jump"),
                _ => FeelWall(speed),
            });
            ok = () => feelDone;
            max = 20;
            return true;
        }

        static GameObject TestBox(Vector3 center, Vector3 size)
        {
            var box = new GameObject("test floor") { layer = GameConstants.World };
            box.transform.position = center;
            box.AddComponent<BoxCollider>().size = size;
            return box;
        }

        static void StartFeel(Vector3 at)
        {
            TestSettings.onTestFloor = true;
            yaw = pitch = 0;
            leftHandGoal = new Vector3(-.22f, -.3f, .2f);
            rightHandGoal = new Vector3(.22f, -.3f, .2f);
            PlayerMovement.Instance.Teleport(at, 0);
        }

        /// <summary>While the robot is on the test floor, only the measuring course moves its hands.</summary>
        static bool DriveOnTestFloor()
        {
            if (!TestSettings.onTestFloor)
                return false;
            ControllerInput.headRot = ToLocal(Quaternion.identity);
            ControllerInput.Left.position = ToLocal(FromHead(leftHandGoal));
            ControllerInput.Right.position = ToLocal(FromHead(rightHandGoal));
            ControllerInput.Left.grip = ControllerInput.Right.grip = ControllerInput.Left.trig = ControllerInput.Right.trig = 0;
            return true;
        }

        static void SetHands(Vector3 left, Vector3 right)
        {
            leftHandGoal = left;
            rightHandGoal = right;
        }

        /// <summary>One hand pushes back along the floor while the other one comes forward, and so on.</summary>
        static IEnumerator FeelRun(float speed)
        {
            var floor = TestBox(new Vector3(0, 199.5f, 0), new Vector3(20, 1, 400));
            StartFeel(new Vector3(0, 200, -150));
            yield return new WaitForSeconds(.6f);
            var movement = PlayerMovement.Instance;
            const float stroke = .8f;
            float phase = 0, top = 0, startZ = movement.head.z, sum = 0;
            int frames = 0;
            for (float time = 0; time < 5; time += Time.deltaTime)
            {
                phase += Time.deltaTime * speed / stroke;
                SetHands(Stroke(-.22f, phase, stroke), Stroke(.22f, phase + 1, stroke));
                yield return null;
                top = Mathf.Max(top, movement.velocity.Flat().magnitude);
                if (time > 2)
                {
                    sum += movement.velocity.Flat().magnitude;
                    frames++;
                }
            }

            TestSettings.Log($"[feel] running with hands at {speed:0.0} m/s: {(movement.head.z - startZ) / 5:0.0} m/s over the ground, top {top:0.0} m/s");
            EndFeel(floor);
        }

        /// <summary>A hand on its way: pushing from 0 to 1, coming back through the air from 1 to 2.</summary>
        static Vector3 Stroke(float side, float phase, float length)
        {
            float t = Mathf.Repeat(phase, 2);
            return t < 1
                ? new Vector3(side, -.70f, Mathf.Lerp(length * .5f, -length * .5f, t))
                : new Vector3(side, -.70f + .3f * Mathf.Sin((t - 1) * Mathf.PI), Mathf.Lerp(-length * .5f, length * .5f, t - 1));
        }

        /// <summary>Both hands push once in one direction, then they stay away from the floor.</summary>
        static IEnumerator FeelPush(float speed, Vector3 direction, string what)
        {
            var floor = TestBox(new Vector3(0, 199.5f, 0), new Vector3(20, 1, 400));
            StartFeel(new Vector3(0, 200, 0));
            yield return new WaitForSeconds(.6f);
            var movement = PlayerMovement.Instance;
            var from = what == "jump" ? new Vector3(0, -.60f, .1f) : new Vector3(0, -.62f, .4f);
            var side = Vector3.right * .22f;
            for (float way = 0; way < (what == "jump" ? .45f : .8f); way += speed * Time.deltaTime)
            {
                var hands = from + direction.normalized * way;
                SetHands(hands - side, hands + side);
                yield return null;
            }

            SetHands(new Vector3(-.3f, -.1f, .2f), new Vector3(.3f, -.1f, .2f));
            var start = movement.Feet;
            float top = 0, fastest = movement.velocity.magnitude;
            for (float time = 0; time < 5 && (time < .3f || movement.velocity.Flat().magnitude > .05f || !movement.grounded); time += Time.deltaTime)
            {
                top = Mathf.Max(top, movement.Feet.y - 200);
                yield return null;
            }

            TestSettings.Log($"[feel] {what} with hands at {speed:0.0} m/s: flies off with {fastest:0.0} m/s, {top:0.00} m high, comes to rest after {(movement.Feet - start).Flat().magnitude:0.0} m");
            EndFeel(floor);
        }

        /// <summary>Running up a straight wall: the hands press lightly against it and push down in circles, one after the other.</summary>
        static IEnumerator FeelWall(float speed)
        {
            const float wallZ = 1, stroke = .6f;
            var floor = TestBox(new Vector3(0, 199.5f, 0), new Vector3(40, 1, 40));
            var wall = TestBox(new Vector3(0, 220, wallZ + .5f), new Vector3(20, 40, 1));
            StartFeel(new Vector3(0, 200, wallZ - .45f));
            yield return new WaitForSeconds(.6f);
            var movement = PlayerMovement.Instance;
            float phase = 0, top = 0;
            for (float time = 0; time < 4; time += Time.deltaTime)
            {
                phase += Time.deltaTime * speed / stroke;
                float reach = wallZ - movement.head.z;
                SetHands(WallStroke(-.22f, phase, stroke, reach), WallStroke(.22f, phase + 1, stroke, reach));
                yield return null;
                top = Mathf.Max(top, movement.Feet.y - 200);
            }

            // now the hands rest on the wall: nobody may hang there
            float before = movement.Feet.y;
            for (float time = 0; time < 1; time += Time.deltaTime)
            {
                float reach = wallZ - movement.head.z;
                SetHands(new Vector3(-.22f, 0, Mathf.Min(reach - .05f, .75f)), new Vector3(.22f, 0, Mathf.Min(reach - .05f, .75f)));
                yield return null;
            }

            TestSettings.Log($"[feel] both hands resting on the wall for 1 second: sinks {before - movement.Feet.y:0.0} m");
            TestSettings.Log($"[feel] running up a wall with hands at {speed:0.0} m/s: {top:0.0} m high after 4 seconds");
            EndFeel(floor);
            UnityEngine.Object.Destroy(wall);
        }

        static Vector3 WallStroke(float side, float phase, float length, float reach)
        {
            float t = Mathf.Repeat(phase, 2);
            return t < 1
                ? new Vector3(side, Mathf.Lerp(.2f, .2f - length, t), Mathf.Min(reach - .05f + .06f * t, .75f))
                : new Vector3(side, Mathf.Lerp(.2f - length, .2f, t - 1), Mathf.Min(reach - .05f - .2f * Mathf.Sin((t - 1) * Mathf.PI), .75f));
        }

        static void EndFeel(GameObject floor)
        {
            UnityEngine.Object.Destroy(floor);
            TestSettings.onTestFloor = false;
            PlayerMovement.Instance.Teleport(Vector3.zero, 0);
            feelDone = true;
        }
    }
}
