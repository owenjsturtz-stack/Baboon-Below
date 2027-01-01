using System;
using System.Text;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The settings board with its sliders and switches, and the planks that hang below it.</summary>
    public static partial class GameMenus
    {
        const float BoardWide = .90f;
        const float BoardHigh = .66f;

        /// <summary>Opens a page of the menu. The game stands still while you are alone.</summary>
        static Transform Page(string title)
        {
            var board = Open(title, BoardWide, BoardHigh, null, .62f);
            board.position += Vector3.up * .09f;
            if (!MultiplayerManager.Online)
                Time.timeScale = 0;
            BoardControls.Lantern(board, new Vector3(-BoardWide * .5f - .145f, .345f, .02f));
            return board;
        }

        /// <summary>The first page of the menu.</summary>
        public static void Settings()
        {
            var settings = SaveSystem.Data;
            var board = Page("SETTINGS");
            string Hundred(float value) => Mathf.RoundToInt(value * 100).ToString();
            BoardControls.Slider(board, .172f, "MUSIC", () => settings.music, value => settings.music = value, () => Hundred(settings.music));
            BoardControls.Slider(board, .092f, "SOUNDS", () => settings.sfx, value => settings.sfx = value, () => Hundred(settings.sfx));
            BoardControls.Switch(board, .010f, "JOYSTICK TURNING", () => JoystickTurningSetting.On, on => JoystickTurningSetting.On = on);
            BoardControls.Switch(board, -.070f, "VIBRATION", () => settings.haptics, on => settings.haptics = on);
            BoardControls.Switch(board, -.150f, "HEALTH ON WRIST", () => !settings.healthInView, on => settings.healthInView = !on);
            new PushButton(board, new Vector3(-.205f, -.262f, -.014f), .42f, .092f, MainMenu.IsOpen ? "DONE" : "KEEP PLAYING", Green, Close, .56f);
            LeaveButton(board);
            bool run = DungeonRun.phase == RunPhase.Dungeon || DungeonRun.phase == RunPhase.End;
            int notes = FriendsManager.Waiting;
            HangingPlanks(board, (run ? "MY RUN" : "HOW TO PLAY", run ? RunPage : (Action)HelpPage), (notes > 0 ? "FRIENDS (" + notes + ")" : "FRIENDS", FriendsPanel),
                (CameraTablet.Out ? "CAMERA AWAY" : "CAMERA", () =>
                {
                    Close();
                    CameraTablet.Toggle();
                }), ("MORE", MorePage));
            if (OnlineLobby.mode != OnlineLobby.Mode.Alone)
                CodeSign(board, .86f);
        }

        /// <summary>Small planks on ropes under the board.</summary>
        static void HangingPlanks(Transform board, params (string text, Action action)[] planks)
        {
            const float Wide = .245f;
            float left = -(planks.Length - 1) * (Wide + .014f) * .5f;
            for (int i = 0; i < planks.Length; i++)
            {
                float x = left + i * (Wide + .014f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var rope = Helpers.NewObject("rope", board, MeshShapes.Cube, AssetLoader.Painted(new Color(.62f, .50f, .34f))).transform;
                    rope.localPosition = new Vector3(x + s * .095f, -.452f, .012f);
                    rope.localScale = new Vector3(.007f, .085f, .007f);
                }

                new PushButton(board, new Vector3(x, -.515f, .004f), Wide, .070f, planks[i].text, Wood, planks[i].action, .36f);
            }
        }

        static void LeaveButton(Transform board)
        {
            var place = new Vector3(.245f, -.262f, -.014f);
            bool run = DungeonRun.phase == RunPhase.Dungeon || DungeonRun.phase == RunPhase.End;
            if (run && MultiplayerManager.role != MultiplayerManager.Role.Client)
            {
                new PushButton(board, place, .32f, .092f, "LEAVE", Red, LeavePage, .56f);
                return;
            }

            if (MultiplayerManager.Online)
            {
                AskTwice(board, place, new Vector2(.32f, .092f), MultiplayerManager.IsHost ? "CLOSE GAME" : "LEAVE GAME",
                    () => OnlineLobby.Alone(MultiplayerManager.IsHost ? "You closed your game" : "You left the game"));
                return;
            }

            if (Application.platform != RuntimePlatform.Android || ControllerInput.mode == ControllerInput.Mode.XR)
                AskTwice(board, place, new Vector2(.32f, .092f), "QUIT", Quit);
        }

        /// <summary>A red button that wants to be pushed two times, so that nobody leaves by mistake.</summary>
        static void AskTwice(Transform board, Vector3 place, Vector2 size, string text, Action action)
        {
            bool sure = false;
            PushButton button = null;
            button = new PushButton(board, place, size.x, size.y, text, Red, () =>
            {
                if (!sure)
                {
                    sure = true;
                    button.label.text = "REALLY?";
                    return;
                }

                Close();
                action();
            }, .56f);
        }

        /// <summary>How to end a run: for now, or for good.</summary>
        static void LeavePage()
        {
            var board = Page("LEAVE THE DUNGEON?");
            bool keep = !MultiplayerManager.Online && DungeonRun.floor > 0 && DungeonRun.phase == RunPhase.Dungeon;
            if (keep)
            {
                new PushButton(board, new Vector3(0, .125f, -.014f), .66f, .125f, "CONTINUE LATER\n<size=62%>Go home and keep this run", Blue, () =>
                {
                    Close();
                    DungeonRun.ToCamp();
                }, .56f);
            }

            AskTwice(board, new Vector3(0, keep ? -.030f : .06f, -.014f), new Vector2(.66f, .105f), "GIVE UP THIS RUN",
                () => MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunEnd).Byte(0).Byte(1)));
            new PushButton(board, new Vector3(0, -.22f, -.014f), .66f, .105f, "KEEP PLAYING", Green, Close, .56f);
        }

        /// <summary>Settings that you change once and then forget.</summary>
        static void MorePage()
        {
            var settings = SaveSystem.Data;
            var board = Page("MORE SETTINGS");
            BoardControls.Choice(board, .180f, "TURNING STYLE", () => JoystickTurningSetting.On ? JoystickTurningSetting.Style.ToUpperInvariant() : "TURNING IS OFF", () =>
            {
                if (JoystickTurningSetting.On)
                    JoystickTurningSetting.NextStyle(1);
            });
            BoardControls.Choice(board, .106f, "TURN WITH", () => settings.leftHanded ? "LEFT STICK" : "RIGHT STICK", () => settings.leftHanded = !settings.leftHanded);
            BoardControls.Choice(board, .032f, "WEAPON GRIP", () => settings.toggle ? "TAP" : "HOLD", () => settings.toggle = !settings.toggle);
            BoardControls.Slider(board, -.042f, "WEAPON ANGLE", () => settings.weaponPitch / 80, value => settings.weaponPitch = Mathf.Round(value * 80),
                () => Mathf.RoundToInt(settings.weaponPitch).ToString(), 16);
            BoardControls.Slider(board, -.116f, "COMFORT BLINKERS", () => settings.vignette, value => settings.vignette = value, () => Mathf.RoundToInt(settings.vignette * 100).ToString(), 4);
            BoardControls.Switch(board, -.190f, "NUMBERS AND BARS", () => settings.hitNumbers, on => settings.hitNumbers = on);
            BackButton(board);
            if (ControllerInput.mode == ControllerInput.Mode.Desktop)
                new PushButton(board, new Vector3(.22f, -.278f, -.014f), .34f, .072f, "SWITCH TO VR", Purple, () => GameManager.ToVr(true), .44f);
        }

        static void BackButton(Transform board) => new PushButton(board, new Vector3(-.22f, -.278f, -.014f), .34f, .072f, "BACK", Green, Settings, .44f);

        static void HelpPage()
        {
            var board = Page("HOW TO PLAY");
            Lines(board, Help, .245f, new Vector2(0, .240f), .85f);
            BackButton(board);
        }

        static void Lines(Transform board, string text, float size, Vector2 top, float wide)
        {
            var label = Label(board, text, size, top, Cream, wide, TextAlignmentOptions.TopLeft);
            label.rectTransform.pivot = new Vector2(.5f, 1);
            label.lineSpacing = -8;
        }

        /// <summary>What you carry and where you are.</summary>
        static void RunPage()
        {
            var board = Page("FLOOR " + (DungeonRun.floor + 1) + "  -  " + World.biome.name);
            var output = new StringBuilder();
            output.Append("<color=#FFD36B>Left hand:</color> ").Append(RunInventory.weapons[0].Name).Append("\n<color=#FFD36B>Right hand:</color> ").Append(RunInventory.weapons[1].Name);
            if (RunInventory.back.kind != WeaponKind.Fist)
                output.Append("\n<color=#FFD36B>On your back:</color> ").Append(RunInventory.back.Name);
            output.Append("\n");
            int count = 0;
            foreach (int i in RunInventory.order)
            {
                int level = RunInventory.boon[i];
                if (level <= 0)
                    continue;
                if (count++ >= 11)
                {
                    output.Append("\n...");
                    break;
                }

                output.Append("\n<color=#").Append(ColorUtility.ToHtmlStringRGB(BoonType.FamCol[(int)BoonType.All[i].family])).Append(">").Append(BoonType.All[i].name)
                    .Append(level > 1 ? " " + Roman(level) : "").Append("</color>");
            }

            if (count == 0)
                output.Append("\nNo boons yet. Clear rooms to find some!");
            Lines(board, output.ToString(), .29f, new Vector2(-.215f, .235f), .41f);
            BackButton(board);
            new PushButton(board, new Vector3(.22f, -.278f, -.014f), .34f, .072f, "KEEP PLAYING", Green, Close, .44f);
            if (World.rooms.Count == 0)
                return;
            var map = new GameObject("map").transform;
            map.SetParent(board, false);
            map.localPosition = new Vector3(.20f, .02f, -.004f);
            HUD.MapInto(map, .034f, 5, false);
        }
    }
}
