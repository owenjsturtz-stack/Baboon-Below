using UnityEngine;

namespace BB
{
    /// <summary>The board with the five rooms.</summary>
    public static partial class ModeratorMenus
    {
        // ---------- boards in the world
        sealed class Room
        {
            public Transform root, face;
            public int room;
            public int key = -1;
            public bool sure;
        }

        /// <summary>The board inside a moderator's room: change the sign, badge, open the menu, log out.</summary>
        public static void RoomBoard(Transform parent, int room, Vector3 position, float yaw)
        {
            var board = GameMenus.Board(parent, position, yaw, .76f, .60f, "", 4, false);
            rooms.Add(new Room { root = board, room = room });
        }

        static PushButton Remember(PushButton button)
        {
            press.RemoveAll(pushButton => !pushButton.transform);
            press.Add(button);
            return button;
        }

        static void DrawRoom(Room m)
        {
            if (m.face)
            {
                m.face.gameObject.SetActive(false);
                Helpers.Kill(m.face.gameObject);
            }

            var f = m.face = new GameObject("face").transform;
            f.SetParent(m.root, false);
            int r = m.room;
            int count = r + 1;
            if (Moderators.Mine == r && !GameOwner.IsThisDevice)
            {
                GameMenus.Label(f, "MY ROOM", .70f, new Vector2(0, .235f), iceColor);
                Remember(ButtonAt(f, 0, .125f, .66f, .085f, "CHANGE MY SIGN", GameMenus.Blue, NameSign, .36f));
                Remember(ButtonAt(f, 0, .025f, .66f, .085f, "MY BADGE  " + (SaveSystem.Data.badge ? "ON" : "OFF"),
                    SaveSystem.Data.badge ? GameMenus.Green : GameMenus.Grey, () =>
                {
                    Moderators.Badge(!SaveSystem.Data.badge);
                    m.key = -1;
                }, .36f));
                Remember(ButtonAt(f, 0, -.075f, .66f, .085f, "OPEN MY MENU", GameMenus.Purple, () => Open(), .36f));
                Remember(ButtonAt(f, 0, -.205f, .66f, .085f, m.sure ? "REALLY? YOU NEED YOUR CODE TO COME BACK" : "LOG OUT", GameMenus.Red,
                    () =>
                {
                    if (!m.sure)
                    {
                        m.sure = true;
                        m.key = -1;
                        return;
                    }

                    m.sure = false;
                    m.key = -1;
                    Close();
                    Moderators.LogOut();
                    GameMenus.Toast("LOGGED OUT", "Type the code at the door to come back", 3.5f, iceColor);
                }, .32f));
            }
            else
            {
                m.sure = false;
                GameMenus.Label(f, "ROOM " + count, .80f, new Vector2(0, .17f), iceColor);
                GameMenus.Label(f, Moderators.Claimed(r) ? "This room belongs to\n" + Moderators.Sign(r) : "Nobody has this room yet", .50f,
                    new Vector2(0, -.03f), GameMenus.Cream, .70f);
            }
        }

        /// <summary>The owner's list of all moderators in the golden room. Every row has a button that takes the powers away.</summary>
        public static void Board(Transform room)
        {
            var board = GameMenus.Board(room, new Vector3(World.OwnerRoomMinX + .22f, 1.12f, 17.55f), 90, 1.30f, .78f, "", 4, false);
            boardKey = -1;
            GameMenus.Label(board, "MY MODERATORS", .72f, new Vector2(0, .318f), new Color(1, .84f, .36f));
            for (int i = 0; i < Moderators.Rooms; i++)
            {
                int k = i;
                rows[i] = ButtonAt(board, -.15f, .205f - i * .105f, .88f, .090f, "ROOM " + (i + 1), GameMenus.Grey, () =>
                {
                }, .40f);
                unmod[i] = Remember(ButtonAt(board, .455f, .205f - i * .105f, .27f, .090f, "UNMOD", GameMenus.Red, () => Ask(k), .40f));
                unmod[i].isAllowed = () => GameOwner.IsThisDevice && Moderators.Claimed(k);
            }

            GameMenus.Label(board, "Free rooms show the code you can give away", .30f, new Vector2(0, -.335f), GameMenus.Cream, 1.2f);
        }

        static void Ask(int row)
        {
            if (!GameOwner.IsThisDevice || !Moderators.Claimed(row))
                return;
            var parent = Panel("UNMOD " + Moderators.Sign(row).ToUpper() + "?", .84f, .52f);
            parent.position += Vector3.up * .24f;
            GameMenus.Label(parent, "Moderator of room " + (row + 1) + ". The room gets a new code.", .28f, new Vector2(0, .115f),
                GameMenus.Cream, .78f);
            ButtonAt(parent, 0, .035f, .72f, .08f, "UNMOD AND UNDO THEIR BANS", GameMenus.Red, () => Unmod(row, true), .32f);
            ButtonAt(parent, 0, -.060f, .72f, .08f, "UNMOD, KEEP THEIR BANS", GameMenus.Red, () => Unmod(row, false), .32f);
            ButtonAt(parent, 0, -.175f, .72f, .08f, "NO", GameMenus.Green, GameMenus.Close, .36f);
        }

        /// <summary>Takes the powers away, from the board or from the owner's menu.</summary>
        public static void Unmod(int row, bool undo)
        {
            GameMenus.Close();
            string name = Moderators.Sign(row);
            Moderators.Remove(row, undo, problem =>
            {
                boardKey = -1;
                if (problem != null)
                {
                    SoundPlayer.PlayUi("deny");
                    GameMenus.Toast("THAT DID NOT WORK", problem, 3.5f, badColor);
                    return;
                }

                SoundPlayer.PlayUi("thunder", .6f);
                GameMenus.Toast("UNMODDED", name + " is not a moderator any more. Room " + (row + 1) + " has a new code", 4,
                    new Color(1, .84f, .36f));
            });
        }

        static string Dashed(string code)
        {
            string text = "";
            for (int i = 0; i < code.Length; i++)
                text += (i > 0 && i % 4 == 0 && code[i] != '-' && code.IndexOf('-') < 0 ? "-" : "") + code[i];
            return text;
        }

        static void Rows()
        {
            for (int i = 0; i < Moderators.Rooms; i++)
            {
                var button = rows[i];
                if (button == null || !button.transform)
                    return;
                bool claimed = Moderators.Claimed(i);
                string code = GameOwner.IsThisDevice && !claimed ? Dashed(Moderators.Code(i)) : "";
                button.label.text = "ROOM " + (i + 1) + "   " + (claimed ? Moderators.Sign(i) : code == "" ? "free"
                    : "free   <color=#FFD36B>" + code + "</color>");
                button.Color_(claimed ? GameMenus.Blue : GameMenus.Grey);
            }
        }

        /// <summary>Boards look again only when something changed. On the PC, E presses the button you look at.</summary>
        static void World_()
        {
            int k = Moderators.changes * 64 + (Moderators.Mine + 1) * 8 + (GameOwner.IsThisDevice ? 4 : 0)
                + (SaveSystem.Data.badge ? 2 : 0);
            for (int i = rooms.Count - 1; i >= 0; i--)
            {
                var room = rooms[i];
                if (!room.root)
                {
                    rooms.RemoveAt(i);
                    continue;
                }

                if (room.key != k)
                {
                    room.key = k;
                    DrawRoom(room);
                }
            }

            if (boardKey != k)
            {
                boardKey = k;
                Rows();
            }

            bool e = ControllerInput.Right.trig > .5f;
            if (ControllerInput.mode == ControllerInput.Mode.Desktop && e && !wasE && !GameMenus.PanelOpen)
            {
                for (int i = press.Count - 1; i >= 0; i--)
                {
                    var button = press[i];
                    if (!button.Shown)
                    {
                        if (!button.transform)
                            press.RemoveAt(i);
                        continue;
                    }

                    if (button.hover > .5f && (button.transform.position - PlayerMovement.Instance.head).sqrMagnitude < 5)
                    {
                        button.Press(-1);
                        break;
                    }
                }
            }

            wasE = e;
        }
    }
}
