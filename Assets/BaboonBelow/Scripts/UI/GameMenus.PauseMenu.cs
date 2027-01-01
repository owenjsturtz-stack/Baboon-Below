using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Opens and closes the wooden board in front of you. The pages are in GameMenus.Settings.cs.</summary>
    public static partial class GameMenus
    {
        // ---------- panels
        public static Transform Open(string title, float width, float height, Action<float> tick = null, float dist = .62f)
        {
            Close();
            foreach (var toast in toasts)
                toast.waits = true;
            var movement = PlayerMovement.Instance;
            var eye = movement.camT.position;
            var forward = movement.Flat;
            // the picture on a PC screen is narrower than the one in a headset
            if (ControllerInput.mode == ControllerInput.Mode.Desktop)
                dist *= 1.22f;
            panel = new GameObject("panel").transform;
            panel.SetParent(root, false);
            panel.position = eye + forward * dist + Vector3.down * .06f;
            panel.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(6, 0, 0);
            WoodenBoard(panel, width, height);
            if (!string.IsNullOrEmpty(title))
                PushButton.Carve(panel, title, new Vector2(width * .92f, .10f), .78f, Cream).transform.localPosition = new Vector3(0, height * .5f - .050f, -.004f);

            panelTick = tick;
            return panel;
        }

        /// <summary>Planks between two posts. The size is the free space inside of the frame.</summary>
        static void WoodenBoard(Transform parent, float width, float height)
        {
            BoardControls.Thing(parent, "board_big", new Vector3(0, 0, .021f), new Vector3((width + .03f) / 1.77f, (height + .03f) / 1.20f, .5f), .82f).name = "slab";
            // no light shines through the gaps between the planks
            var back = Helpers.NewObject("slab", parent, MeshShapes.Cube, AssetLoader.Painted(new Color(.13f, .09f, .07f))).transform;
            back.localPosition = new Vector3(0, 0, .040f);
            back.localScale = new Vector3(width + .06f, height + .06f, .006f);
        }

        /// <summary>The small wooden tablet in the hand of the owner or of a moderator. The rim shows who it belongs to.</summary>
        public static void Tablet(Transform parent, float width, float height, Color rim, bool handle)
        {
            if (handle)
                Plank(parent, new Vector3(0, -height * .5f - .055f, .012f), .030f, .13f, .024f, rim, false);
            Plank(parent, new Vector3(0, 0, .022f), width + .03f, height + .03f, .022f, rim, false);
            Plank(parent, new Vector3(0, 0, .010f), width, height, .020f, Panel, true);
        }

        /// <summary>The wooden sign behind the buttons of a dungeon room. It stands on two legs, or hangs on something else.</summary>
        public static void Sign(Transform buttons, float width, float height, float middle = 0, bool legs = true)
        {
            var sign = new GameObject("sign").transform;
            sign.SetParent(buttons, false);
            sign.localPosition = new Vector3(0, middle, .016f);
            WoodenBoard(sign, width, height);
            // you can walk around it, so it has planks on the back too
            Plank(sign, new Vector3(0, 0, .054f), width + .07f, height + .07f, .022f, Frame, true);
            float under = buttons.position.y + middle - height * .5f;
            if (!legs || under < .05f)
                return;
            for (int side = -1; side <= 1; side += 2)
                Plank(sign, new Vector3(side * width * .42f, -height * .5f - under * .5f, .06f), .06f, under, .06f, Frame, false);
        }

        public static void Close()
        {
            if (panel)
                Helpers.Kill(panel.gameObject);
            panel = null;
            panelTick = null;
            Time.timeScale = GameManager.baseScale;
        }

        /// <summary>The menu button: opens the board with the settings, or closes what is open.</summary>
        public static void Pause()
        {
            if (panel)
            {
                Close();
                return;
            }

            SoundPlayer.PlayUi("click");
            Settings();
        }

        /// <summary>A small sign on top of the menu with the code of this game.</summary>
        static void CodeSign(Transform parent, float height)
        {
            var group = new GameObject("code").transform;
            group.SetParent(parent, false);
            group.localPosition = new Vector3(0, height * .5f + .085f, 0);
            Plank(group, new Vector3(0, 0, .035f), .80f, .115f, .04f, Frame, false);
            Plank(group, new Vector3(0, 0, .018f), .76f, .085f, .02f, Panel, true);
            var label = Text(group, "", .62f, new Color(1, .86f, .42f));
            label.transform.localPosition = new Vector3(0, 0, -.002f);
            string was = "?";
            Add(new Interactable { transform = group, radius = .01f, tick = deltaTime =>
            {
                bool on = OnlineLobby.mode != OnlineLobby.Mode.Alone && OnlineLobby.code != "";
                string line = on ? "<size=70%><color=#FFF0CC>CODE  </color></size>" + OnlineLobby.code + "<size=70%><color=#BFFFB0>   "
                    + Player.All.Count + " of 4</color></size>" : OnlineLobby.Sign;
                if (line == was)
                    return;
                was = line;
                label.text = line;
                label.fontSize = .62f;
                CodeMachineScreen.FitText(label, .70f);
            } });
        }

        /// <summary>The friends board, wherever you are.</summary>
        public static void FriendsPanel()
        {
            Close();
            var parent = Open("PLAY TOGETHER", 1.36f, .90f, null, .78f);
            if (!MultiplayerManager.Online)
                Time.timeScale = 0;
            var group = new GameObject("friends").transform;
            group.SetParent(parent, false);
            group.localPosition = new Vector3(0, .01f, 0);
            string key = "";
            FriendsBoard.Reset();
            new PushButton(parent, new Vector3(.58f, .40f, -.012f), .16f, .07f, "CLOSE", Red, Close, .30f);
            Add(new Interactable { transform = group, radius = .01f, tick = deltaTime =>
            {
                FriendsBoard.Near();
                string contentKey = FriendsBoard.ContentKey();
                if (contentKey == key)
                    return;
                key = contentKey;
                FriendsBoard.Draw(group);
            } });
        }

        public static string Help => ControllerInput.mode == ControllerInput.Mode.Desktop ? HelpPc : HelpVr;

        /// <summary>Saves and ends the game.</summary>
        public static void Quit()
        {
            SaveSystem.Write();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        public static string Roman(int count) => count switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            4 => "IV",
            5 => "V",
            6 => "VI",
            _ => count.ToString()};
    }
}
