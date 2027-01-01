using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;

namespace BB
{
    /// <summary>
    /// Tests "Joystick Turning" with a pretend headset and pretend controllers, so the whole way from the stick to the turning body is checked.
    /// Steps: "joy start", "joy setting on/off", "joy style 0/1/2", "joy push -1..1", "joy check DEGREES", "joy head DEGREES", "joy saved on/off", "joy end".
    /// </summary>
    public static partial class TestRobot
    {
        [InputControlLayout(displayName = "Test Touch Controller", commonUsages = new[] { "LeftHand", "RightHand" })]
        sealed class TestController : XRController
        {
            [InputControl(usage = "Primary2DAxis")]
            public Vector2Control thumbstick { get; private set; }

            protected override void FinishSetup()
            {
                base.FinishSetup();
                thumbstick = GetChildControl<Vector2Control>("thumbstick");
            }
        }

        static XRHMD testHeadset;
        static readonly TestController[] testControllers = new TestController[2];
        static float yawBefore;

        static bool StepTurning(string step, string[] words, ref Func<bool> ok, ref float max)
        {
            if (step != "joy")
                return false;
            string value = words.Length > 2 ? words[2] : "0";
            switch (words.Length > 1 ? words[1] : "")
            {
                case "start":
                    StartTestHeadset();
                    break;
                case "end":
                    StopTestHeadset();
                    break;
                case "setting":
                    JoystickTurningSetting.On = value == "on";
                    SaveSystem.Dirty();
                    break;
                case "style":
                    SaveSystem.Data.turn = int.Parse(value);
                    break;
                case "push":
                    yawBefore = PlayerMovement.Instance.root.eulerAngles.y;
                    foreach (var controller in testControllers)
                        InputSystem.QueueDeltaStateEvent(controller.thumbstick, new Vector2(TestSettings.Number(value), 0));
                    break;
                case "head":
                    yawBefore = PlayerMovement.Instance.root.eulerAngles.y;
                    InputSystem.QueueDeltaStateEvent(testHeadset.centerEyeRotation, Quaternion.Euler(0, TestSettings.Number(value), 0));
                    break;
                case "check":
                    ReportTurn("the body turned", Mathf.DeltaAngle(yawBefore, PlayerMovement.Instance.root.eulerAngles.y), TestSettings.Number(value), 14);
                    break;
                case "look":
                    ReportTurn("the head turned", Mathf.DeltaAngle(yawBefore, Helpers.YawOf(PlayerMovement.Instance.Flat)), TestSettings.Number(value), 3);
                    break;
                case "saved":
                    ReportSaved(value == "on");
                    break;
            }

            return true;
        }

        static void ReportTurn(string what, float degrees, float wanted, float margin) =>
            TestSettings.Log($"[joystick] stick at {ControllerInput.Right.stick.x:0.0}, setting {JoystickTurningSetting.Text}, style {JoystickTurningSetting.Style}: {what} {degrees:0.0} degrees, wanted {wanted:0} "
                + (Mathf.Abs(Mathf.DeltaAngle(degrees, wanted)) <= (wanted == 0 ? .01f : margin) ? "OK" : "ERROR"));

        static void ReportSaved(bool wanted) =>
            TestSettings.Log($"[joystick] the save file says {JoystickTurningSetting.Text} " + (JoystickTurningSetting.On == wanted ? "OK" : "ERROR"));

        static void StartTestHeadset()
        {
            ControllerInput.pretendWorn = true;
            InputSystem.RegisterLayout<TestController>();
            testHeadset = InputSystem.AddDevice<XRHMD>();
            for (int i = 0; i < 2; i++)
            {
                testControllers[i] = InputSystem.AddDevice<TestController>("Test controller " + i);
                InputSystem.SetDeviceUsage(testControllers[i], i == 0 ? CommonUsages.LeftHand : CommonUsages.RightHand);
                InputSystem.QueueDeltaStateEvent(testControllers[i].devicePosition, new Vector3(i == 0 ? -.2f : .2f, 1.4f, .3f));
                InputSystem.QueueDeltaStateEvent(testControllers[i].deviceRotation, Quaternion.identity);
            }

            InputSystem.QueueDeltaStateEvent(testHeadset.centerEyePosition, new Vector3(0, 1.6f, 0));
            InputSystem.QueueDeltaStateEvent(testHeadset.centerEyeRotation, Quaternion.identity);
            ControllerInput.Init(PlayerMovement.Instance.camera, ControllerInput.Mode.XR);
        }

        static void StopTestHeadset()
        {
            ControllerInput.pretendWorn = false;
            foreach (var controller in testControllers)
                InputSystem.RemoveDevice(controller);
            InputSystem.RemoveDevice(testHeadset);
            UnityEngine.Object.Destroy(PlayerMovement.Instance.camera.GetComponent<TrackedPoseDriver>());
            ControllerInput.Init(PlayerMovement.Instance.camera, ControllerInput.Mode.Bot);
        }
    }
}
