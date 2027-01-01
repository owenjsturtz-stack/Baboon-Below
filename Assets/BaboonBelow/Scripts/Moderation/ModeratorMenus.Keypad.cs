using UnityEngine;

namespace BB
{
    /// <summary>The keypad at the doors and the sign with the moderator's name.</summary>
    public static partial class ModeratorMenus
    {
        /// <summary>Opens the keypad of a door.</summary>
        public static void Keypad(int room)
        {
            typed = "";
            wait = false;
            door = room;
            if (!OnlineLobby.Allowed)
            {
                var panel = Panel("ROOM " + (room + 1), .86f, .42f);
                GameMenus.Label(panel, "Online play is off.\nAllow it at the Code Machine first.", .36f, new Vector2(0, .03f),
                    GameMenus.Cream, .80f);
                ButtonAt(panel, 0, -.14f, .26f, .07f, "CLOSE", GameMenus.Wood, GameMenus.Close);
                return;
            }

            var parent = keypad = Panel("CODE FOR ROOM " + (room + 1), .86f, .66f);
            shown = GameMenus.Label(parent, "", .50f, new Vector2(0, .205f), Color.white);
            note = GameMenus.Label(parent, "", .27f, new Vector2(0, .142f), GameMenus.Cream, .82f);
            const string key = GameOwner.CodeLetters;
            for (int i = 0; i < key.Length; i++)
            {
                char letter = key[i];
                ButtonAt(parent, (i % 8 - 3.5f) * .094f, .075f - i / 8 * .082f, .086f, .074f, letter.ToString(), GameMenus.Grey, () =>
                {
                    if (typed.Length < CodeLen && !wait)
                        typed += letter;
                    Typed();
                }, .38f);
            }

            ButtonAt(parent, -.305f, -.275f, .20f, .078f, "DELETE", GameMenus.Red, () =>
            {
                if (typed.Length > 0 && !wait)
                    typed = typed.Substring(0, typed.Length - 1);
                Typed();
            });
            ButtonAt(parent, 0, -.275f, .36f, .078f, "OPEN THE DOOR", GameMenus.Green, () =>
            {
                wait = true;
                Typed();
                Moderators.TryCode(door, typed, Tried);
            }, .30f).isAllowed = () => typed.Length == CodeLen && !wait;
            ButtonAt(parent, .305f, -.275f, .20f, .078f, "CLOSE", GameMenus.Wood, GameMenus.Close);
            if (OnPc)
                ButtonAt(parent, .36f, .285f, .11f, .055f, "PASTE", GameMenus.Blue, () =>
                {
                    if (!wait)
                        typed = Clip(GUIUtility.systemCopyBuffer);
                    Typed();
                }, .24f);
            Typed();
        }

        static string Clip(string text)
        {
            var o = "";
            foreach (char letter in (text ?? "").ToUpperInvariant())
            {
                if (GameOwner.CodeLetters.IndexOf(letter) >= 0 && o.Length < CodeLen)
                    o += letter;
            }

            return o;
        }

        static void Typed(string why = null)
        {
            if (!shown)
                return;
            string line = "";
            for (int i = 0; i < CodeLen; i++)
                line += (i > 0 && i % 4 == 0 ? " - " : "") + (i >= typed.Length ? "<color=#8F8778>_</color>" : i < typed.Length - 4
                    ? "<color=#8FC4FF>*</color>" : typed[i].ToString());
            shown.text = line;
            note.text = wait ? "Checking..." : why ?? "12 letters and numbers. The owner gives you the code";
            note.color = why == null || wait ? GameMenus.Cream : badColor;
        }

        static void Tried(string why)
        {
            wait = false;
            if (why != null)
            {
                SoundPlayer.PlayUi("deny");
                if (keypad)
                    Typed(why);
                else
                    GameMenus.Toast("NO", why, 3, badColor);
                return;
            }

            typed = "";
            SoundPlayer.Jingle("j_clear");
            VisualEffects.Burst(VisualEffects.T.Star, PlayerMovement.Instance.head + PlayerMovement.Instance.Flat * 1.1f, 26, 2.6f, .28f, 1,
                iceColor);
            int count = door + 1;
            GameMenus.Toast("ROOM " + count + " IS YOURS!", "You are a moderator now", 5, iceColor);
            var parent = Panel("ROOM " + count + " IS YOURS!", .80f, .44f);
            GameMenus.Label(parent,
                "Choose the name on the sign above your door.\n" + (ControllerInput.mode == ControllerInput.Mode.Desktop ? "Press Q"
                : "Press X on your left controller") + " for your menu.", .28f, new Vector2(0, .05f), GameMenus.Cream, .74f);
            ButtonAt(parent, -.19f, -.13f, .34f, .08f, "CHOOSE THE NAME", GameMenus.Green, NameSign);
            ButtonAt(parent, .19f, -.13f, .34f, .08f, "LATER", GameMenus.Wood, GameMenus.Close);
        }

        // ---------- the letters for the sign above my door
        /// <summary>Opens the letters for the sign above my own door.</summary>
        public static void NameSign()
        {
            if (!Moderators.IsThisDevice)
                return;
            Close();
            typed = Moderators.Sign(Moderators.Mine);
            if (typed == "ROOM " + (Moderators.Mine + 1))
                typed = "";
            wait = false;
            var parent = keypad = Panel("THE NAME ON MY DOOR", .86f, .70f);
            shown = GameMenus.Label(parent, "", .50f, new Vector2(0, .222f), Color.white, .80f);
            note = GameMenus.Label(parent, "", .25f, new Vector2(0, .160f), GameMenus.Cream, .82f);
            const string key = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            for (int i = 0; i < key.Length; i++)
            {
                char letter = key[i];
                ButtonAt(parent, (i % 9 - 4) * .090f, .095f - i / 9 * .078f, .082f, .070f, letter.ToString(), GameMenus.Grey,
                    () => Letter(letter), .38f);
            }

            ButtonAt(parent, -.215f, -.225f, .39f, .070f, "SPACE", GameMenus.Grey, () => Letter(' '));
            ButtonAt(parent, .215f, -.225f, .39f, .070f, "DELETE", GameMenus.Red, () =>
            {
                if (typed.Length > 0 && !wait)
                    typed = typed.Substring(0, typed.Length - 1);
                Named();
            });
            ButtonAt(parent, -.215f, -.305f, .39f, .070f, "SAVE", GameMenus.Green, Save_).isAllowed = () => typed.Trim().Length > 0
                && !wait;
            ButtonAt(parent, .215f, -.305f, .39f, .070f, "CANCEL", GameMenus.Wood, GameMenus.Close);
            Named();
        }

        static void Letter(char letter)
        {
            if (typed.Length < NameLen && !wait && (letter != ' ' || typed.Length > 0))
                typed += letter;
            Named();
        }

        static void Named(string why = null)
        {
            if (!shown)
                return;
            shown.text = typed + (typed.Length < NameLen ? "<color=#8F8778>_</color>" : "");
            note.text = wait ? "Saving..." : why ?? "At most " + NameLen + " letters and numbers";
            note.color = why == null || wait ? GameMenus.Cream : badColor;
        }

        static void Save_()
        {
            string text = typed.Trim();
            if (text == "")
                return;
            if (CodeWords.IsBadWord(text) || FriendsManager.Clean(text) != text)
            {
                SoundPlayer.PlayUi("deny");
                Named("Please choose a nicer name");
                return;
            }

            wait = true;
            Named();
            Moderators.Rename(text, why =>
            {
                wait = false;
                if (why != null)
                {
                    SoundPlayer.PlayUi("deny");
                    if (keypad)
                        Named(why);
                    else
                        GameMenus.Toast("NO", why, 3, badColor);
                    return;
                }

                if (keypad)
                    GameMenus.Close();
                SoundPlayer.PlayUi("golden", .5f);
                GameMenus.Toast("SIGN CHANGED", "Your door now says " + text, 3, iceColor);
            });
        }

    }
}
