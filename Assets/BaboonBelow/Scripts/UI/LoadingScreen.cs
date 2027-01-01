using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The sign you see while a place is being built: its name, a tip and three hopping bananas.
    /// It floats in front of you wherever you look, so nobody thinks the game is stuck.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        static LoadingScreen Instance;
        TextMeshPro title, tipText, code;
        readonly Transform[] bananas = new Transform[3];
        float yaw, size, want;
        bool placed;
        public static bool IsShowing => Instance && Instance.want > 0;

        public static void Show(string name, string text, Color tint)
        {
            if (!GameManager.Instance || PlayerMovement.Instance == null)
                return;
            if (!Instance)
            {
                Instance = new GameObject("loading sign").AddComponent<LoadingScreen>();
                Instance.transform.SetParent(GameManager.Instance.transform, false);
                Instance.Make();
            }

            Instance.title.text = name;
            Instance.title.color = tint;
            Instance.tipText.text = text;
            Instance.code.text = OnlineLobby.mode == OnlineLobby.Mode.Alone || OnlineLobby.code == "" ? ""
                : "<size=70%><color=#FFF0CC>CODE  </color></size>" + OnlineLobby.code + "<size=70%><color=#BFFFB0>   " + OnlineLobby.Count
                + "</color></size>";
            if (Instance.want <= 0)
                Instance.placed = false;
            Instance.want = 1;
            Instance.gameObject.SetActive(true);
            Instance.LateUpdate();
        }

        public static void Hide()
        {
            if (Instance)
                Instance.want = 0;
        }

        void Make()
        {
            title = GameMenus.Text(transform, "", 2.3f, Color.white, 0, TextAlignmentOptions.Center, true);
            title.transform.localPosition = new Vector3(0, .22f, 0);
            tipText = GameMenus.Text(transform, "", .80f, GameMenus.Cream, 1.8f, TextAlignmentOptions.Center, true);
            tipText.transform.localPosition = new Vector3(0, -.21f, 0);
            code = GameMenus.Text(transform, "", 1.1f, new Color(1, .86f, .42f), 0, TextAlignmentOptions.Center, true);
            code.transform.localPosition = new Vector3(0, -.50f, 0);
            for (int i = 0; i < 3; i++)
                bananas[i] = HUD.Icon(transform, 3, .11f, new Color(1, .85f, .25f), 111);
        }

        void LateUpdate()
        {
            if (PlayerMovement.Instance == null || !PlayerMovement.Instance.camT)
                return;
            var c = PlayerMovement.Instance.camT;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, .05f);
            float now = Time.unscaledTime;
            size = Mathf.MoveTowards(size, want, deltaTime * 6);
            if (want <= 0 && size <= 0)
            {
                gameObject.SetActive(false);
                return;
            }

            var front = c.rotation * Vector3.forward;
            float y = front.Flat().sqrMagnitude > .05f ? Helpers.YawOf(front) : yaw;
            if (!placed)
            {
                yaw = y;
                placed = true;
            }

            float distance = Mathf.DeltaAngle(yaw, y);
            if (Mathf.Abs(distance) > 14)
                yaw += Mathf.Sign(distance) * (Mathf.Abs(distance) - 14) * Helpers.Damp(6, deltaTime);
            var q = Quaternion.Euler(0, yaw, 0);
            transform.SetPositionAndRotation(c.position + q * new Vector3(0, 0, 1.7f), q);
            transform.localScale = Vector3.one * Mathf.Max(.001f, size);
            for (int i = 0; i < 3; i++)
                bananas[i].localPosition = new Vector3((i - 1) * .15f, .01f + .055f * Mathf.Max(0, Mathf.Sin(now * 5.5f - i * .8f)), 0);
        }
    }
}
