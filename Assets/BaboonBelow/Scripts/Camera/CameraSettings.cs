using System;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Everything a player can change on the film camera. It is part of the save file, so the game remembers it.
    /// The ranges and steps are the ones players know from the camera in Gorilla Tag.
    /// </summary>
    [Serializable]
    public sealed class CameraSettings
    {
        public const int FovMin = 50;
        public const int FovMax = 100;
        public const int SmoothMin = 0;
        public const int SmoothMax = 100;
        public const int Step = 10;
        public const int DistanceMin = 1;
        public const int DistanceMax = 5;
        public const int FollowMin = 1;
        public const int FollowMax = 10;
        /// <summary>One step of distance on the camera is this many metres in the world.</summary>
        public const float MetresPerStep = .75f;
        static readonly int[] timers = { 0, 3, 10 };
        public int view = (int)CameraView.Selfie;
        // one number for each view, in the order of CameraView
        public int[] fov = { 70, 90, 70 };
        public int[] smooth = { 20, 30, 50 };
        public int distance = 2;
        public int followDistance = 2;
        public int timer;
        /// <summary>Selfie: use the big lens on the back. Third person: look at your face instead of your back.</summary>
        public bool selfieBack, thirdFront;
        /// <summary>Selfie: the camera flies along with you when you let go of it.</summary>
        public bool follow;
        /// <summary>An upright picture for phones.</summary>
        public bool tall;
        /// <summary>PC only: the game window shows the film instead of what your eyes see.</summary>
        public bool window;
        /// <summary>How often the game has told you about the camera. It stops when you have used it once.</summary>
        public int hints;
        public bool used;
        public CameraView View => (CameraView)view;
        public int Fov => fov[view];
        /// <summary>0 = sticks to every little movement, 100 = very calm.</summary>
        public int Smooth => smooth[view];
        public int TimerSeconds => timers[timer];

        public void ChangeFov(int direction) => fov[view] = Mathf.Clamp(fov[view] + direction * Step, FovMin, FovMax);
        public void ChangeSmooth(int direction) => smooth[view] = Mathf.Clamp(smooth[view] + direction * Step, SmoothMin, SmoothMax);
        public void NextTimer() => timer = (timer + 1) % timers.Length;
        /// <summary>The distance button means something else in each view. First person has none.</summary>
        public bool HasDistance => View == CameraView.ThirdPerson || View == CameraView.Selfie && follow;
        public int Distance => View == CameraView.ThirdPerson ? distance : followDistance;

        public void ChangeDistance(int direction)
        {
            if (View == CameraView.ThirdPerson)
                distance = Mathf.Clamp(distance + direction, DistanceMin, DistanceMax);
            else if (View == CameraView.Selfie)
                followDistance = Mathf.Clamp(followDistance + direction, FollowMin, FollowMax);
        }

        /// <summary>A damaged or old save file must never break the camera.</summary>
        public void Repair()
        {
            var fresh = new CameraSettings();
            if (fov == null || fov.Length != fresh.fov.Length)
                fov = fresh.fov;
            if (smooth == null || smooth.Length != fresh.smooth.Length)
                smooth = fresh.smooth;
            for (int i = 0; i < fov.Length; i++)
            {
                fov[i] = Mathf.Clamp(fov[i], FovMin, FovMax);
                smooth[i] = Mathf.Clamp(smooth[i], SmoothMin, SmoothMax);
            }

            view = Mathf.Clamp(view, 0, fov.Length - 1);
            distance = Mathf.Clamp(distance, DistanceMin, DistanceMax);
            followDistance = Mathf.Clamp(followDistance, FollowMin, FollowMax);
            timer = Mathf.Clamp(timer, 0, timers.Length - 1);
        }
    }
}
