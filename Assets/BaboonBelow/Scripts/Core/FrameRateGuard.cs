using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BB
{
    /// <summary>Keeps the headset picture smooth. When frames come late for a while, the picture gets a little less sharp. It remembers what fits this headset.</summary>
    public static class FrameRateGuard
    {
        static readonly float[] size = { 1, .92f, .84f, .76f };
        static readonly List<UnityEngine.XR.XRDisplaySubsystem> screens = new List<UnityEngine.XR.XRDisplaySubsystem>();
        static float timeSum;
        static float wait = 6;
        static float full = -1;
        static int frames;
        public static void Apply()
        {
            if (Application.isEditor)
                return;
            var universalRenderPipelineAsset = UniversalRenderPipeline.asset;
            if (universalRenderPipelineAsset == null)
                return;
            if (full < 0)
                full = universalRenderPipelineAsset.renderScale;
            SaveSystem.Data.res = Mathf.Clamp(SaveSystem.Data.res, 0, size.Length - 1);
            universalRenderPipelineAsset.renderScale = full * size[SaveSystem.Data.res];
        }

        public static void Tick(float deltaTime)
        {
            if (deltaTime > .25f || DungeonRun.phase == RunPhase.Loading || !Application.isFocused || ControllerInput.away)
            {
                wait = 3;
                timeSum = 0;
                frames = 0;
                return;
            }

            if (wait > 0)
            {
                wait -= deltaTime;
                return;
            }

            timeSum += deltaTime;
            frames++;
            if (timeSum < 5)
                return;
            float hz = 72;
            SubsystemManager.GetSubsystems(screens);
            foreach (var screen in screens)
            {
                if (screen.TryGetDisplayRefreshRate(out float radius) && radius > 30)
                    hz = radius;
            }

            float fps = frames / timeSum;
            timeSum = 0;
            frames = 0;
            if (fps > hz * .92f || SaveSystem.Data.res >= size.Length - 1)
                return;
            SaveSystem.Data.res++;
            SaveSystem.Dirty();
            Apply();
            wait = 4;
            Debug.Log("Picture size " + size[SaveSystem.Data.res] + " to stay smooth, frames per second were " + fps.ToString("0"));
        }
    }
}
