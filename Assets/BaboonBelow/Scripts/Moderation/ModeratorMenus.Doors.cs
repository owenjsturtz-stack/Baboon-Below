using UnityEngine;

namespace BB
{
    /// <summary>The stone hand next to every door, and the question of the owner whether you want to help.</summary>
    public static partial class ModeratorMenus
    {
        static bool feeling;

        /// <summary>Somebody puts their hand on the plate next to a moderator's door. It knows whose room this is.</summary>
        public static void TouchPlate(int room)
        {
            if (feeling)
                return;
            if (!OnlineLobby.Allowed)
            {
                SoundPlayer.PlayUi("deny");
                GameMenus.Toast("ONLINE PLAY IS OFF", "Allow it at the Code Machine first", 3.5f, badColor);
                return;
            }

            feeling = true;
            Moderators.Recognize(room, mine =>
            {
                feeling = false;
                if (mine)
                    return;
                SoundPlayer.PlayUi("deny");
                GameMenus.Toast("THE DOOR STAYS CLOSED", Moderators.Claimed(room) ? "This room belongs to " + Moderators.Sign(room)
                    : "Nobody has this room yet. The owner chooses who gets it", 3.5f, badColor);
            });
        }

        /// <summary>The owner asks whether I want to be a moderator.</summary>
        internal static void ShowOffer()
        {
            SoundPlayer.PlayUi("golden", .6f);
            var parent = Panel("DO YOU WANT TO HELP?", .88f, .52f);
            if (!OnlineLobby.Allowed)
            {
                GameMenus.Label(parent, "The owner wants to make you a moderator.\nFor that, online play must be on.\n"
                    + "Allow it at the Code Machine, then ask the owner again.", .30f, new Vector2(0, .045f), GameMenus.Cream, .80f);
                ButtonAt(parent, 0, -.165f, .34f, .08f, "OKAY", GameMenus.Wood, () => Answer(true), .34f);
                return;
            }

            GameMenus.Label(parent, "The owner wants to make you a moderator.\nYou can send mean players home and ban them,\n"
                + "and you get your own room in the castle.", .30f, new Vector2(0, .045f), GameMenus.Cream, .80f);
            ButtonAt(parent, -.20f, -.165f, .34f, .08f, "YES, I WILL HELP", GameMenus.Green, () => Answer(true), .32f);
            ButtonAt(parent, .20f, -.165f, .34f, .08f, "NO, THANK YOU", GameMenus.Wood, () => Answer(false), .32f);
        }

        static void Answer(bool yes)
        {
            GameMenus.Close();
            Moderators.AnswerOffer(yes);
        }

        /// <summary>The owner gave me this room. From here on it is the same way a room was always claimed.</summary>
        internal static void TakeRoom(int room, string key)
        {
            door = room;
            wait = true;
            GameMenus.Toast("ONE MOMENT", "Your room is getting ready", 3, iceColor);
            Moderators.TryCode(room, key, Tried);
        }
    }
}
