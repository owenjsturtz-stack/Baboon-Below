using UnityEngine;

namespace BB
{
    /// <summary>A new moderator gets their room, and the sign with their name.</summary>
    public static partial class ModeratorMenus
    {
        static void Tried(string why)
        {
            wait = false;
            if (why != null)
            {
                SoundPlayer.PlayUi("deny");
                GameMenus.Toast("THAT DID NOT WORK", why, 4, badColor);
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
            var parent = namePanel = Panel("THE NAME ON MY DOOR", .86f, .70f);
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
                    if (namePanel)
                        Named(why);
                    else
                        GameMenus.Toast("NO", why, 3, badColor);
                    return;
                }

                if (namePanel)
                    GameMenus.Close();
                SoundPlayer.PlayUi("golden", .5f);
                GameMenus.Toast("SIGN CHANGED", "Your door now says " + text, 3, iceColor);
            });
        }

    }
}
