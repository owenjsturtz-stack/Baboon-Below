using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The pause menu with settings and help.</summary>
    public static partial class GameMenus
    {
        // ---------- panels
        public static Transform Open(string title, float width, float height, Action<float> tick = null, float dist = .62f)
        {
            Close();
            var movement = PlayerMovement.Instance;
            var eye = movement.camT.position;
            var forward = movement.Flat;
            panel = new GameObject("panel").transform;
            panel.SetParent(root, false);
            panel.position = eye + forward * dist + Vector3.down * .06f;
            panel.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(6, 0, 0);
            Plank(panel, new Vector3(0, 0, .035f), width + .06f, height + .06f, .04f, Frame, false);
            Plank(panel, new Vector3(0, 0, .018f), width, height, .02f, Panel, true);
            if (!string.IsNullOrEmpty(title))
            {
                var label = Text(panel, title, .62f, new Color(1, .86f, .42f), width * .96f);
                label.transform.localPosition = new Vector3(0, height * .5f - .045f, -.002f);
            }

            panelTick = tick;
            return panel;
        }

        public static void Close()
        {
            if (panel)
                Helpers.Kill(panel.gameObject);
            panel = null;
            panelTick = null;
            Time.timeScale = GameManager.baseScale;
        }

        static PushButton SettingRow(Transform parent, float y, string name, Func<string> val, Action<int> change, float x = 0,
            float width = .46f)
        {
            Label(parent, name, .27f, new Vector2(x - width * .5f + .09f, y), Cream, .20f, TextAlignmentOptions.Left).rectTransform.pivot =
                new Vector2(.5f, .5f);
            new PushButton(parent, new Vector3(x + width * .5f - .185f, y, -.012f), .046f, .046f, "-", Grey, () =>
            {
                change(-1);
                SaveSystem.Dirty();
            }, .40f);
            var label = Label(parent, val(), .25f, new Vector2(x + width * .5f - .105f, y), Color.white, .11f);
            var button = new PushButton(parent, new Vector3(x + width * .5f - .026f, y, -.012f), .046f, .046f, "+", Grey, () =>
            {
                change(1);
                SaveSystem.Dirty();
            }, .40f);
            rows.Add((label, val));
            return button;
        }

        static void Rows(float deltaTime)
        {
            foreach (var row in rows)
            {
                if (row.t)
                {
                    var line = row.v();
                    if (row.t.text != line)
                        row.t.text = line;
                }
            }
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100) + "%";
        static string OnOff(bool b) => b ? "On" : "Off";
        static float Step(float value, int direction, float s, float a, float b) =>
            Mathf.Clamp(Mathf.Round((value + direction * s) / s) * s, a, b);
        /// <summary>The pause menu: map, boons, settings, leaving.</summary>
        public static void Pause()
        {
            if (panel)
            {
                Close();
                return;
            }

            rows.Clear();
            bool run = DungeonRun.phase == RunPhase.Dungeon || DungeonRun.phase == RunPhase.End;
            var parent = Open(run ? "FLOOR " + (DungeonRun.floor + 1) + "  -  " + World.biome.name : "BABOON BELOW", 1.02f, .74f, Rows,
                .60f);
            if (!MultiplayerManager.Online)
                Time.timeScale = 0;
            var settings = SaveSystem.Data;
            SoundPlayer.PlayUi("click");
            float x = .245f;
            float y = .262f;
            float dy = .049f;
            Label(parent, "SETTINGS", .34f, new Vector2(x, y), new Color(.7f, .9f, 1));
            y -= .055f;
            SettingRow(parent, y, "Music", () => Percent(settings.music),
                direction => settings.music = Step(settings.music, direction, .1f, 0, 1), x);
            y -= dy;
            SettingRow(parent, y, "Sounds", () => Percent(settings.sfx),
                direction => settings.sfx = Step(settings.sfx, direction, .1f, 0, 1), x);
            y -= dy;
            PushButton turning = null;
            turning = new PushButton(parent, new Vector3(x, y, -.012f), .46f, .043f, "Joystick Turning: " + JoystickTurningSetting.Text,
                JoystickTurningSetting.On ? Green : Grey, () =>
            {
                JoystickTurningSetting.On = !JoystickTurningSetting.On;
                turning.label.text = "Joystick Turning: " + JoystickTurningSetting.Text;
                turning.Color_(JoystickTurningSetting.On ? Green : Grey);
                SaveSystem.Dirty();
            }, .27f);
            y -= dy;
            SettingRow(parent, y, "Turning style", () => JoystickTurningSetting.On ? JoystickTurningSetting.Style : "-",
                direction =>
            {
                if (JoystickTurningSetting.On)
                    JoystickTurningSetting.NextStyle(direction);
            }, x);
            y -= dy;
            SettingRow(parent, y, "Turn with", () => settings.leftHanded ? "Left stick" : "Right stick",
                direction => settings.leftHanded = !settings.leftHanded, x);
            y -= dy;
            SettingRow(parent, y, "Comfort blinkers", () => Percent(settings.vignette),
                direction => settings.vignette = Step(settings.vignette, direction, .25f, 0, 1), x);
            y -= dy;
            SettingRow(parent, y, "Weapon angle", () => Mathf.RoundToInt(settings.weaponPitch) + "",
                direction => settings.weaponPitch = Step(settings.weaponPitch, direction, 5, 0, 80), x);
            y -= dy;
            SettingRow(parent, y, "Health display", () => settings.hud ? "In view" : "On wrist", direction => settings.hud = !settings.hud,
                x);
            y -= dy;
            SettingRow(parent, y, "Vibration", () => OnOff(settings.haptics), direction => settings.haptics = !settings.haptics, x);
            y -= dy;
            SettingRow(parent, y, "Weapon grip", () => settings.toggle ? "Tap" : "Hold", direction => settings.toggle = !settings.toggle,
                x);
            PushButton back = new PushButton(parent, new Vector3(-.36f, -.305f, -.012f), .24f, .075f, "KEEP PLAYING", Green, Close, .32f);
            if (run)
            {
                bool sure = false;
                PushButton button = null;
                button = new PushButton(parent, new Vector3(-.125f, -.305f, -.012f), .20f, .075f,
                    MultiplayerManager.role == MultiplayerManager.Role.Client ? "LEAVE GAME" : "GIVE UP RUN", Red, () =>
                {
                    if (!sure)
                    {
                        sure = true;
                        button.label.text = "REALLY?";
                        return;
                    }

                    Close();
                    if (MultiplayerManager.role == MultiplayerManager.Role.Client)
                        OnlineLobby.Alone("You left the game");
                    else
                        MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunEnd).Byte(0).Byte(1));
                }, .30f);
            }
            else if (MultiplayerManager.Online)
            {
                new PushButton(parent, new Vector3(-.125f, -.305f, -.012f), .20f, .075f, MultiplayerManager.IsHost ? "CLOSE GAME"
                    : "LEAVE GAME", Red, () =>
                {
                    Close();
                    OnlineLobby.Alone(MultiplayerManager.IsHost ? "You closed your game" : "You left the game");
                }, .28f);
            }
            else if (Application.platform != RuntimePlatform.Android || ControllerInput.mode == ControllerInput.Mode.XR)
            {
                new PushButton(parent, new Vector3(-.125f, -.305f, -.012f), .20f, .075f, "QUIT GAME", Red, Quit, .30f);
            }

            if (DungeonRun.phase == RunPhase.Dungeon && !MultiplayerManager.Online && DungeonRun.floor > 0)
                new PushButton(parent, new Vector3(-.10f, -.215f, -.012f), .22f, .075f, "CONTINUE LATER\n<size=70%>Go home, keep the run",
                    Blue, () =>
                {
                    Close();
                    DungeonRun.ToCamp();
                }, .25f);
            {
                int width = FriendsManager.Waiting;
                new PushButton(parent, new Vector3(-.36f, -.215f, -.012f), .24f, .075f, width > 0 ? "FRIENDS (" + width + ")"
                    : "PLAY TOGETHER", width > 0 ? Gold : Blue, FriendsPanel, .32f);
            }

            CodeSign(parent, .74f);
            if (ControllerInput.mode == ControllerInput.Mode.Desktop)
                new PushButton(parent, new Vector3(.245f, -.318f, -.012f), .40f, .062f, "SWITCH TO VR", Purple,
                    () => GameManager.ToVr(true), .28f);
            new PushButton(parent, new Vector3(0, -.445f, -.012f), .36f, .062f, CameraTablet.Out ? "PUT THE CAMERA AWAY"
                : "TAKE OUT THE CAMERA", Purple, () =>
            {
                Close();
                CameraTablet.Toggle();
            }, .28f);
            // left side: what you are carrying
            var output = new System.Text.StringBuilder();
            if (run)
            {
                output.Append("<color=#FFD36B>Left hand:</color> ").Append(RunInventory.weapons[0].Name)
                    .Append("\n<color=#FFD36B>Right hand:</color> ").Append(RunInventory.weapons[1].Name)
                    .Append(RunInventory.back.kind == WeaponKind.Fist ? "" : "\n<color=#FFD36B>On your back:</color> "
                    + RunInventory.back.Name).Append("\n");
                int count = 0;
                foreach (int i in RunInventory.order)
                {
                    if (RunInventory.boon[i] <= 0)
                        continue;
                    if (count++ >= 13)
                    {
                        output.Append("\n...");
                        break;
                    }

                    output.Append("\n<color=#").Append(ColorUtility.ToHtmlStringRGB(BoonType.FamCol[(int)BoonType.All[i].family]))
                        .Append(">").Append(BoonType.All[i].name).Append(RunInventory.boon[i] > 1 ? " " + Roman(RunInventory.boon[i])
                        : "").Append("</color>");
                }

                if (count == 0)
                    output.Append("\nNo boons yet. Clear rooms to find some!");
            }
            else
            {
                output.Append(Help);
            }

            var tx = Label(parent, output.ToString(), run ? .235f : .225f, new Vector2(run ? -.375f : -.245f, .285f), Cream,
                run ? .24f : .47f, TextAlignmentOptions.TopLeft);
            tx.rectTransform.pivot = new Vector2(.5f, 1);
            tx.lineSpacing = -8;
            if (run && World.rooms.Count > 0)
            {
                var group = new GameObject("map").transform;
                group.SetParent(parent, false);
                group.localPosition = new Vector3(-.12f, .06f, -.004f);
                HUD.MapInto(group, .030f, 5, false);
            }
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

        static void Quit()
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
