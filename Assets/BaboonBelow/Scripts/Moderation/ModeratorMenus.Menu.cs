using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The small menu of the moderators.</summary>
    public static partial class ModeratorMenus
    {
        public static bool IsOpen => face;
        /// <summary>The hand that holds the board does not press it.</summary>
        public static Transform Held => hold;
        static bool MayUse => Moderators.IsThisDevice && !GameOwner.IsThisDevice;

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
            if (!MayUse)
                return;
            Close();
            page = part;
            first = 0;
            Transform parent;
            if (ControllerInput.mode == ControllerInput.Mode.Desktop || OwnerMenu.flat)
            {
                parent = GameMenus.Open("", Width + .06f, Height + .06f, null, .58f);
            }
            else
            {
                hold = new GameObject("moderator menu").transform;
                hold.SetParent(GameManager.Instance.transform, false);
                parent = hold;
                GameMenus.Slab(hold, new Vector3(0, -Height * .5f - .055f, .012f), .030f, .13f, silver, .024f);
            }

            GameMenus.Slab(parent, new Vector3(0, 0, .022f), Width + .03f, Height + .03f, silver, .022f);
            GameMenus.Slab(parent, new Vector3(0, 0, .010f), Width, Height, blue, .020f);
            face = new GameObject("face").transform;
            face.SetParent(parent, false);
            if (hold)
                Place(1);
            SoundPlayer.PlayUi("rune", .5f, 1.4f);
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
            if (x && !was && MayUse && DungeonRun.phase != RunPhase.Loading && (!GameMenus.PanelOpen || IsOpen && !hold))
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
            World_();
            if (!IsOpen)
                return;
            if (!MayUse || DungeonRun.phase == RunPhase.Loading)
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
                selectedPlayer = null;
                if (page == "player" || page == "ban")
                {
                    page = "players";
                    shownKey = "";
                }
            }

            if (Time.unscaledTime < keyAt)
                return;
            keyAt = Time.unscaledTime + .1f;
            if (ContentKey() != shownKey)
                Draw();
            if (foot && foot.text != Moderators.state)
                foot.text = Moderators.state;
        }

        static string ContentKey()
        {
            string key = page + first + sure + reason + "/" + Moderators.changes + "/" + BanList.changes + "/" + (int)DungeonRun.phase;
            foreach (var player in Player.All)
                key += "," + player.id + player.name + player.knows + player.owner + player.staff;
            return key;
        }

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
        static TextMeshPro NewText(string text, float row, Color color, float size = .24f) => GameMenus.Label(face, text, size,
            new Vector2(0, Height * .5f - .105f - row * .064f), color, Width * .92f);
        static void OpenPage(string part)
        {
            page = part;
            first = 0;
            sure = false;
        }

        static void Back(string part) => NewButton(0, 5.55f, "BACK", GameMenus.Wood, () => OpenPage(part));
        static void Shut() => NewButton(1, 5.55f, "CLOSE", GameMenus.Wood, Close);
        static void Head(string text)
        {
            var label = GameMenus.Label(face, text, .44f, new Vector2(0, Height * .5f - .038f), iceColor, 0);
            CodeMachineScreen.FitText(label, Width * .94f);
        }

        static void Draw()
        {
            shownKey = ContentKey();
            Clear();
            switch (page)
            {
                case "players":
                    Players();
                    break;
                case "player":
                    PlayerPage();
                    break;
                case "ban":
                    BanPage();
                    break;
                case "bans":
                    MyBans();
                    break;
                case "entry":
                    Lift();
                    break;
                default:
                {
                    Head("MODERATOR");
                    NewButton(0, 0, "PLAYERS", GameMenus.Blue, () => OpenPage("players"), true);
                    NewButton(0, 1, "MY BANS", GameMenus.Red, () => OpenPage("bans"), true);
                    if (DungeonRun.phase == RunPhase.Camp)
                        NewButton(0, 2, "MY ROOM", GameMenus.Purple, () =>
                        {
                            Close();
                            ModeratorHallway.HopIntoRoom(Moderators.Mine);
                        }, true);
                    NewButton(0, 3, "CLOSE", GameMenus.Wood, Close, true);
                    if (!MultiplayerManager.Online)
                        NewText("To meet players, open a game\nat the Code Machine", 4.4f, GameMenus.Cream, .215f);
                    break;
                }
            }
        }

        static void Players()
        {
            Head("PLAYERS");
            var players = new List<Player>();
            foreach (var otherPlayer in Player.All)
            {
                if (!otherPlayer.local)
                    players.Add(otherPlayer);
            }

            if (players.Count == 0)
                NewText("Nobody else is here right now", .5f, GameMenus.Cream);
            first = first < players.Count ? first : 0;
            for (int i = first; i < players.Count && i < first + 6; i++)
            {
                var player = players[i];
                bool ok = Moderators.MayTouch(player);
                var button = NewButton(0, (i - first) * .9f,
                    player.name + "  <size=75%>" + (player.owner ? "OWNER" : player.staff >= 0 ? "MODERATOR" : "level " + player.level),
                    ok ? GameMenus.Blue : GameMenus.Grey, () =>
                {
                    selectedPlayer = player;
                    OpenPage("player");
                }, true);
                button.isAllowed = () => Moderators.MayTouch(player);
            }

            Back("home");
            if (players.Count > 6)
                NewButton(1, 5.55f, "MORE", GameMenus.Wood, () => first = first + 6 >= players.Count ? 0 : first + 6);
            else
                Shut();
        }

        static void PlayerPage()
        {
            if (selectedPlayer == null || !Moderators.MayTouch(selectedPlayer))
            {
                OpenPage("players");
                Players();
                return;
            }

            var player = selectedPlayer;
            Head(player.name.ToUpper());
            var button = NewButton(0, .5f, player.id == 0 ? "IS THE HOST" : sure ? "REALLY?" : "SEND HOME", GameMenus.Red, () =>
            {
                if (!sure)
                {
                    sure = true;
                    return;
                }

                sure = false;
                Moderators.Home(player);
                OpenPage("players");
            }, true);
            button.isAllowed = () => player.id != 0 && Moderators.MayTouch(player);
            NewButton(0, 2, "BAN...", GameMenus.Red, () =>
            {
                reason = 0;
                OpenPage("ban");
            }, true).isAllowed = () => Moderators.MayTouch(player);
            foot = NewText(Moderators.state, 4.3f, iceColor, .22f);
            Back("players");
            Shut();
        }

        static void BanPage()
        {
            if (selectedPlayer == null || !Moderators.MayTouch(selectedPlayer))
            {
                OpenPage("players");
                Players();
                return;
            }

            var player = selectedPlayer;
            Head("BAN " + player.name.ToUpper() + "?");
            NewButton(0, 0, "REASON: " + BanList.Reasons[reason].ToUpper(), GameMenus.Purple,
                () => reason = (reason + 1) % BanList.Reasons.Length, true);
            for (int i = 0; i < 4; i++)
            {
                var time = times[i];
                NewButton(i % 2, 1 + i / 2, time.s, GameMenus.Red, () =>
                {
                    if (!Moderators.MayTouch(player))
                        return;
                    Moderators.Ban(player.uid, player.name, time.t, reason);
                    SoundPlayer.PlayUi("thunder", .6f);
                    GameMenus.Toast("BANNED!", player.name + "  -  " + time.s.ToLower(), 3.5f, badColor);
                    OpenPage("players");
                });
            }

            NewButton(0, 3, "JUST KIDDING", GameMenus.Green, () => OpenPage("player"), true);
            NewText("Banned players can still play alone.\nYou can take a ban back under MY BANS.", 4.25f, GameMenus.Cream, .215f);
            Shut();
        }

        static void MyBans()
        {
            Head("MY BANS");
            var entries = Moderators.mine.FindAll(e => e.IsActive);
            if (entries.Count == 0)
                NewText("You have not banned anybody.", .5f, GameMenus.Cream);
            first = first < entries.Count ? first : 0;
            for (int i = first; i < entries.Count && i < first + 4; i++)
            {
                var e = entries[i];
                NewButton(0, i - first, BanList.Name(e) + "  <size=75%>" + BanList.Until(e), GameMenus.Red, () =>
                {
                    entry = e;
                    OpenPage("entry");
                }, true);
            }

            foot = NewText(Moderators.state, 4.4f, iceColor, .22f);
            Back("home");
            if (entries.Count > 4)
                NewButton(1, 5.55f, "MORE", GameMenus.Wood, () => first = first + 4 >= entries.Count ? 0 : first + 4);
            else
                Shut();
        }

        static void Lift()
        {
            var e = entry;
            if (e == null || !Moderators.mine.Contains(e))
            {
                OpenPage("bans");
                MyBans();
                return;
            }

            Head(BanList.Name(e).ToUpper());
            NewText("Banned " + BanList.Until(e) + "\nfor " + BanList.Reasons[Mathf.Clamp(e.reason, 0, BanList.Reasons.Length - 1)], .5f,
                GameMenus.Cream, .30f);
            NewButton(0, 2, "TAKE THE BAN BACK", GameMenus.Green, () =>
            {
                GameMenus.Toast("UNBANNED", BanList.Name(e) + " may play online again", 3, new Color(.6f, 1, .7f));
                Moderators.Lift(e);
                entry = null;
                OpenPage("bans");
            }, true);
            Back("bans");
            Shut();
        }

    }
}
