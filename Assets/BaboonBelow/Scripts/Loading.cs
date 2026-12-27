using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The sign you see while a place is being built: its name, a tip and three hopping bananas.
    /// It floats in front of you wherever you look, so nobody thinks the game is stuck.
    /// </summary>
    public sealed class Loading : MonoBehaviour
    {
        static Loading I; TextMeshPro title, tip, code; readonly Transform[] hop = new Transform[3]; float yaw, size, want; bool placed;
        public static bool On => I && I.want > 0;
        public static void Show(string name, string text, Color c)
        {
            if (!Main.I || Rig.I == null) return; if (!I) { I = new GameObject("loading sign").AddComponent<Loading>(); I.transform.SetParent(Main.I.transform, false); I.Make(); }
            I.title.text = name; I.title.color = c; I.tip.text = text; I.code.text = Party.mode == Party.Mode.Alone || Party.code == "" ? "" : "<size=70%><color=#FFF0CC>CODE  </color></size>" + Party.code + "<size=70%><color=#BFFFB0>   " + Party.Count + "</color></size>"; if (I.want <= 0) I.placed = false; I.want = 1; I.gameObject.SetActive(true); I.LateUpdate();
        }
        public static void Hide() { if (I) I.want = 0; }
        void Make()
        {
            title = UI.Text(transform, "", 2.3f, Color.white, 0, TextAlignmentOptions.Center, true); title.transform.localPosition = new Vector3(0, .22f, 0);
            tip = UI.Text(transform, "", .80f, UI.Cream, 1.8f, TextAlignmentOptions.Center, true); tip.transform.localPosition = new Vector3(0, -.21f, 0); code = UI.Text(transform, "", 1.1f, new Color(1, .86f, .42f), 0, TextAlignmentOptions.Center, true); code.transform.localPosition = new Vector3(0, -.50f, 0); for (int i = 0; i < 3; i++) hop[i] = HUD.Icon(transform, 3, .11f, new Color(1, .85f, .25f), 111);
        }
        void LateUpdate()
        {
            if (Rig.I == null || !Rig.I.camT) return; var c = Rig.I.camT; float dt = Mathf.Min(Time.unscaledDeltaTime, .05f), t = Time.unscaledTime; size = Mathf.MoveTowards(size, want, dt * 6); if (want <= 0 && size <= 0) { gameObject.SetActive(false); return; }
            var f = c.rotation * Vector3.forward; float y = f.Flat().sqrMagnitude > .05f ? U.YawOf(f) : yaw; if (!placed) { yaw = y; placed = true; } float d = Mathf.DeltaAngle(yaw, y); if (Mathf.Abs(d) > 14) yaw += Mathf.Sign(d) * (Mathf.Abs(d) - 14) * U.Damp(6, dt);
            var q = Quaternion.Euler(0, yaw, 0); transform.SetPositionAndRotation(c.position + q * new Vector3(0, 0, 1.7f), q); transform.localScale = Vector3.one * Mathf.Max(.001f, size); for (int i = 0; i < 3; i++) hop[i].localPosition = new Vector3((i - 1) * .15f, .01f + .055f * Mathf.Max(0, Mathf.Sin(t * 5.5f - i * .8f)), 0);
        }
    }
}
