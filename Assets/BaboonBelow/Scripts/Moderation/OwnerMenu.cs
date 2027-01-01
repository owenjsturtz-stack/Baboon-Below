using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The owner's menu: a board in your left hand that you press with your right hand. Nobody else can open it.</summary>
    public static partial class OwnerMenu
    {
        const float Width = .43f;
        const float Height = .50f;
        static Transform hold, face;
        static string page = "home";
        static string shownKey = "";
        static Player selectedPlayer;
        static GameOwner.Seen gone;
        static BanList.Entry entry;
        static int reason, first;
        static bool sure, was;
        static float keyAt;
        static TextMeshPro foot;
        public static bool IsOpen => face;
        /// <summary>The hand that holds the board does not press it.</summary>
        public static Transform Held => hold;

        static readonly Color frame = new Color(.95f, .70f, .16f);
        static readonly Color back = new Color(.13f, .08f, .17f);
        static readonly Color gold = new Color(1, .84f, .36f);
        public static void Close()
        {
            if (hold)
                Helpers.Kill(hold.gameObject);
            else if (face && GameMenus.panel && face.IsChildOf(GameMenus.panel))
                GameMenus.Close();
            hold = face = null;
            page = "home";
            sure = false;
            shownKey = "";
        }

        public static void Open(string part = "home")
        {
            if (!GameOwner.IsThisDevice)
                return;
            Close();
            page = part;
            first = 0;
            sure = false;
            Transform parent;
            if (ControllerInput.mode == ControllerInput.Mode.Desktop || flat)
            {
                parent = GameMenus.Open("", Width + .06f, Height + .06f, null, .58f);
            }
            else
            {
                hold = new GameObject("owner menu").transform;
                hold.SetParent(GameManager.Instance.transform, false);
                parent = hold;
                GameMenus.Slab(hold, new Vector3(0, -Height * .5f - .055f, .012f), .030f, .13f, frame, .024f);
            }

            GameMenus.Slab(parent, new Vector3(0, 0, .022f), Width + .03f, Height + .03f, frame, .022f);
            GameMenus.Slab(parent, new Vector3(0, 0, .010f), Width, Height, back, .020f);
            face = new GameObject("face").transform;
            face.SetParent(parent, false);
            if (hold)
                Place(1);
            SoundPlayer.PlayUi("rune", .5f, 1.2f);
            Draw();
        }

        static void Place(float progress)
        {
            var hand = PlayerMovement.Instance.hands[0];
            var eye = PlayerMovement.Instance.camT.position;
            var point = hand.position + Vector3.up * (Height * .5f + .115f) + (hand.position - eye).Flat().normalized * .02f;
            var r = Quaternion.LookRotation(point - eye);
            hold.position = point;
            hold.rotation = progress >= 1 ? r : Quaternion.Slerp(hold.rotation, r, progress);
        }

        public static void Tick(float deltaTime)
        {
            bool x = ControllerInput.Left.buttonA;
            if (x && !was && GameOwner.IsThisDevice && DungeonRun.phase != RunPhase.Loading && (!GameMenus.PanelOpen || IsOpen && !hold))
            {
                if (IsOpen)
                {
                    Close();
                    SoundPlayer.PlayUi("click", .5f);
                }
                else
                {
                    Open();
                }
            }

            was = x;
            if (!IsOpen)
                return;
            if (!GameOwner.IsThisDevice || DungeonRun.phase == RunPhase.Loading)
            {
                Close();
                return;
            }

            if (hold)
            {
                Place(Helpers.Damp(18, deltaTime));
                if (hold.gameObject.activeSelf == GameMenus.PanelOpen)
                    hold.gameObject.SetActive(!GameMenus.PanelOpen);
            }

            if (selectedPlayer != null && Player.Get(selectedPlayer.id) != selectedPlayer)
            {
                gone = GameOwner.playersMet.Find(seen => seen.uid == selectedPlayer.uid);
                selectedPlayer = null;
                if (page == "player" || page == "ban" && gone == null)
                    page = "players";
            }

            if (Time.unscaledTime < keyAt)
                return;
            keyAt = Time.unscaledTime + .1f;
            string key = ContentKey();
            if (key != shownKey)
                Draw();
            if (foot && page == "bans")
            {
                string line = BanList.state;
                if (foot.text != line)
                    foot.text = line;
            }
        }

        static string ContentKey()
        {
            string key = page + first + sure + reason + "/" + GameOwner.changes + "/" + BanList.changes + "/" + Moderators.changes + "/"
                + (int)MultiplayerManager.role + GameOwner.moon;
            foreach (var player in Player.All)
                key += "," + player.id + player.name + player.knows;
            return key;
        }

        // ---------- drawing
        static void Clear()
        {
            for (int i = face.childCount - 1; i >= 0; i--)
            {
                var model = face.GetChild(i).gameObject;
                model.SetActive(false);
                Helpers.Kill(model);
            }

            foot = null;
        }

        static PushButton NewButton(float col, float row, string text, Color color, Action action, bool wide = false, float size = .27f) =>
            new PushButton(face, new Vector3(wide ? 0 : (col - .5f) * .203f, Height * .5f - .105f - row * .064f, -.012f),
            wide ? .396f : .193f, .056f, text, color, () =>
        {
            action();
            shownKey = "";
            keyAt = 0;
        }, size);
        static PushButton Switch(float col, float row, string text, Func<bool> on, Action action) => NewButton(col, row,
            text + (on() ? "  ON" : "  OFF"), on() ? GameMenus.Green : GameMenus.Grey, action, false, .25f);
        static TextMeshPro NewText(string text, float row, Color color, float size = .24f) => GameMenus.Label(face, text, size,
            new Vector2(0, Height * .5f - .105f - row * .064f), color, Width * .92f);
        static void OpenPage(string part)
        {
            page = part;
            first = 0;
            sure = false;
        }

        static int pick;
        /// <summary>The list of all moderators, each with a button that takes the powers away.</summary>
        static void Mods()
        {
            Head("MODERATORS");
            for (int i = 0; i < Moderators.Rooms; i++)
            {
                int k = i;
                bool claimed = Moderators.Claimed(i);
                NewButton(0, i, claimed ? Moderators.Sign(i) : "ROOM " + (i + 1) + ": free", claimed ? GameMenus.Blue : GameMenus.Grey,
                    () =>
                {
                }, false, .24f);
                if (claimed)
                    NewButton(1, i, "UNMOD", GameMenus.Red, () =>
                    {
                        pick = k;
                        OpenPage("unmod");
                    });
            }

            Back("home");
            Shut();
        }

        static void Unmod()
        {
            if (!Moderators.Claimed(pick))
            {
                OpenPage("mods");
                Mods();
                return;
            }

            Head("UNMOD " + Moderators.Sign(pick).ToUpper() + "?");
            NewButton(0, .5f, "UNMOD AND UNDO THEIR BANS", GameMenus.Red, () =>
            {
                OpenPage("mods");
                ModeratorMenus.Unmod(pick, true);
            }, true, .24f);
            NewButton(0, 1.6f, "UNMOD, KEEP THEIR BANS", GameMenus.Red, () =>
            {
                OpenPage("mods");
                ModeratorMenus.Unmod(pick, false);
            }, true, .24f);
            NewButton(0, 3.0f, "NO", GameMenus.Green, () => OpenPage("mods"), true);
            Shut();
        }

        static void Back(string part) => NewButton(0, 5.55f, "BACK", GameMenus.Wood, () => OpenPage(part));
        static void Shut(float col = 1) => NewButton(col, 5.55f, "CLOSE", GameMenus.Wood, Close);
        static void Head(string text)
        {
            var label = GameMenus.Label(face, text, .44f, new Vector2(0, Height * .5f - .038f), gold, 0);
            CodeMachineScreen.FitText(label, Width * .94f);
        }

        static readonly (string s, long t)[] times = { ("1 HOUR", 3600), ("1 DAY", 86400), ("1 WEEK", 604800), ("FOREVER", 0) };
        /// <summary>Only for the test robot.</summary>
        internal static bool flat;
    }
}
