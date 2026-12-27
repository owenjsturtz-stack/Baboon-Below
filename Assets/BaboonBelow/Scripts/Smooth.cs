using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BB
{
    /// <summary>Keeps the headset picture smooth. When frames come late for a while, the picture gets a little less sharp. It remembers what fits this headset.</summary>
    public static class Smooth
    {
        static readonly float[] size = { 1, .92f, .84f, .76f }; static readonly List<UnityEngine.XR.XRDisplaySubsystem> screens = new List<UnityEngine.XR.XRDisplaySubsystem>(); static float sum, wait = 6, full = -1; static int n;
        public static void Set()
        {
            if (Application.isEditor) return; var a = UniversalRenderPipeline.asset; if (a == null) return; if (full < 0) full = a.renderScale; Save.D.res = Mathf.Clamp(Save.D.res, 0, size.Length - 1); a.renderScale = full * size[Save.D.res];
        }
        public static void Tick(float dt)
        {
            if (dt > .25f || Run.phase == Phase.Loading || !Application.isFocused || Inp.away) { wait = 3; sum = 0; n = 0; return; } if (wait > 0) { wait -= dt; return; } sum += dt; n++; if (sum < 5) return;
            float hz = 72; SubsystemManager.GetSubsystems(screens); foreach (var s in screens) if (s.TryGetDisplayRefreshRate(out float r) && r > 30) hz = r; float fps = n / sum; sum = 0; n = 0; if (fps > hz * .92f || Save.D.res >= size.Length - 1) return; Save.D.res++; Save.Dirty(); Set(); wait = 4; Debug.Log("Picture size " + size[Save.D.res] + " to stay smooth, frames per second were " + fps.ToString("0"));
        }
    }
}
