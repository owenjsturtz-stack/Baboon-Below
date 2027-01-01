using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Finds out whether a headset is there and starts VR.</summary>
    public sealed partial class GameManager     {
        /// <summary>Keyboard and mouse only work while testing: in the Unity editor, in test builds, or with the private test file next to the game.</summary>
        public static bool PrivateTest
        {
            get
            {
                if (Application.isEditor)
                    return true;
                if (Application.platform == RuntimePlatform.Android)
                    return false;
                if (Debug.isDebugBuild)
                    return true;
                foreach (var first in Environment.GetCommandLineArgs())
                {
                    if (first == "-private-test")
                        return true;
                }

                try
                {
                    return System.IO.File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),
                        "PRIVATE TEST MODE.txt"));
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>Asks the PC for a headset again. True when one is running.</summary>
        static bool WakeHeadset()
        {
            var xRGeneralSettings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            if (!xRGeneralSettings || !xRGeneralSettings.Manager)
                return false;
            try
            {
                if (xRGeneralSettings.Manager.activeLoader == null)
                    xRGeneralSettings.Manager.InitializeLoaderSync();
                if (xRGeneralSettings.Manager.activeLoader != null && !ControllerInput.HeadsetActive()
                    || Application.platform == RuntimePlatform.Android)
                    xRGeneralSettings.Manager.StartSubsystems();
            }
            catch (Exception error)
            {
                Debug.Log("No headset: " + error.Message);
            }

            return ControllerInput.HeadsetActive();
        }

        /// <summary>No headset and no private test mode: wait here until somebody puts one on.</summary>
        static IEnumerator NeedHeadset()
        {
            var c = PlayerMovement.Instance.camT;
            c.localPosition = Vector3.up * 1.2f;
            var row = new GameObject("no headset").transform;
            row.SetParent(Instance.transform, false);
            TMPro.TextMeshPro T(string text, float size, float y, Color tint)
            {
                var label = GameMenus.Text(row, text, size, tint, 3.4f);
                label.transform.position = c.position + new Vector3(0, y, 2);
                return label;
            }

            var a = T("PUT ON YOUR HEADSET", 2.6f, .25f, new Color(1, .84f, .35f));
            T("Baboon Below is made for VR.\nTurn on your headset and connect it to this PC.\nThe game starts by itself.", 1.15f, -.12f,
                Color.white);
            float next = Time.unscaledTime + 1;
            while (!ControllerInput.HeadsetActive())
            {
                if (Time.unscaledTime > next)
                {
                    next = Time.unscaledTime + 5;
                    if (WakeHeadset())
                        break;
                }

                a.color = new Color(1, .84f, .35f, .7f + .3f * Mathf.Sin(Time.unscaledTime * 3));
                yield return null;
            }

            Helpers.Kill(row.gameObject);
        }

        /// <summary>Playing on the PC and a headset wakes up: carry on in VR, right where you are.</summary>
        public static bool ToVr(bool ask)
        {
            if (ControllerInput.mode != ControllerInput.Mode.Desktop || Player.LocalPlayer == null)
                return false;
            if (!(ask ? WakeHeadset() : ControllerInput.HeadsetActive()))
            {
                if (ask)
                    GameMenus.Toast("NO HEADSET FOUND", "Turn it on and connect it to this PC first", 3, new Color(1, .6f, .45f));
                return false;
            }

            var forward = PlayerMovement.Instance.Feet;
            float yaw = PlayerMovement.Instance.Yaw;
            Cursor.lockState = CursorLockMode.None;
            ControllerInput.Init(PlayerMovement.Instance.camera, ControllerInput.Mode.XR);
            HUD.PcOff();
            Headset();
            GameMenus.Close();
            Instance.StartCoroutine(Settle(forward, yaw));
            GameMenus.Toast("HEADSET FOUND", "Now playing in VR", 3, new Color(.6f, 1, .7f));
            return true;
        }

        static IEnumerator Settle(Vector3 forward, float yaw)
        {
            yield return null;
            yield return null;
            PlayerMovement.Instance.Teleport(forward, yaw);
            yield return new WaitForSecondsRealtime(1);
            Headset();
        }

        static void Headset()
        {
            FrameRateGuard.Apply();
            var xRDisplaySubsystems = new List<UnityEngine.XR.XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(xRDisplaySubsystems);
            foreach (var xRDisplaySubsystem in xRDisplaySubsystems)
            {
                try
                {
                    xRDisplaySubsystem.foveatedRenderingLevel = 1;
                    xRDisplaySubsystem.foveatedRenderingFlags = UnityEngine.XR.XRDisplaySubsystem.FoveatedRenderingFlags.None;
                }
                catch (Exception error)
                {
                    Debug.Log("No foveation: " + error.Message);
                }
            }
        }

    }
}
