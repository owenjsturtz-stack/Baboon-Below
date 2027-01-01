using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>What the Code Machine shows: single player, public games and your own code. The friends board and the menu show the same page.</summary>
    public static class CodeMachineScreen
    {
        static int page, first, then;
        static string typed = "";
        static float seenAt;
        static readonly Color gold = new Color(1, .85f, .45f);
        static readonly Color green = new Color(.6f, 1, .7f);
        static readonly Color warn = new Color(1, .72f, .5f);
        static readonly Color grey = new Color(.72f, .68f, .62f);
        /// <summary>The machine has a taller screen than the friends board, so everything gets more room and bigger letters there.</summary>
        static float K = 1;
        static float F = 1;
        static PushButton BigButton(Transform board, float x, float y, float width, float height, string text, Color color, Action action,
            float size = .28f) => new PushButton(board, new Vector3(x, y * K, -.014f), width, height * K, text, color, action, size * F);
        static TextMeshPro NewText(Transform board, string text, float size, Vector2 at, Color color, float width = 0,
            TextAlignmentOptions textAlignmentOptions = TextAlignmentOptions.Center) => GameMenus.Label(board, text, size * F,
            new Vector2(at.x, at.y * K), color, width, textAlignmentOptions);
        public static void Reset()
        {
            page = first = 0;
            typed = "";
        }

        /// <summary>Opens one page. Only the test robot uses it.</summary>
        public static void Test(int p, string text = "")
        {
            page = p;
            first = 0;
            typed = text;
        }

        /// <summary>When this changes, the screen has to be drawn again.</summary>
        public static string ContentKey() => page + "/" + first + "/" + typed + "/" + OnlineLobby.changes + "/" + OnlineLobby.busy
            + OnlineLobby.internet + (int)OnlineLobby.mode + "/" + (int)MultiplayerManager.role + MultiplayerManager.joining
            + Player.All.Count + "/" + FriendsManager.changes;
        /// <summary>Somebody stands in front of a screen: keep the list of games fresh.</summary>
        public static void Near()
        {
            seenAt = Time.unscaledTime;
            if (page == 1 && !OnlineLobby.busy && !MultiplayerManager.Online)
                OnlineLobby.Look();
        }

        /// <summary>Nobody looks any more: the next visitor starts at the first page.</summary>
        public static void Tick()
        {
            if (page != 0 && Time.unscaledTime - seenAt > 12)
                Reset();
        }

        /// <summary>Writes something as big as it fits.</summary>
        public static TextMeshPro FitText(TextMeshPro label, float max)
        {
            float width = label.preferredWidth;
            if (width > max)
                label.fontSize *= max / width;
            return label;
        }

        public static void Draw(Transform board, Action<KnownPlayer> look, float k = 1, float forward = 1)
        {
            K = k;
            F = forward;
            if (OnlineLobby.busy || MultiplayerManager.joining)
                Busy(board);
            else if (MultiplayerManager.Online)
                Inside(board, look);
            else if (page == 1)
                Public(board);
            else if (page == 2)
                OwnCodePage(board);
            else if (page == 3)
                AskAboutOnline(board);
            else
                Home(board);
        }

        static void OpenPage(int p, bool ask)
        {
            page = ask ? 3 : p;
            then = p;
            first = 0;
            typed = "";
            Near();
        }

        static void Home(Transform board)
        {
            NewText(board, "HOW DO YOU WANT TO PLAY?", .46f, new Vector2(0, .168f), gold);
            void Card(float x, string first, string text, Color color, Action action, bool ok = true)
            {
                var button = BigButton(board, x, .015f, .40f, .235f, first + "\n<size=60%>" + text, color, action, .42f);
                button.isAllowed = () => ok;
                button.label.lineSpacing = 6;
            }

            Card(-.42f, "SINGLE PLAYER", "Just you.\nNobody can join.", GameMenus.Gold, () =>
            {
                OnlineLobby.Alone();
                SoundPlayer.PlayUi("cheer", .5f);
                GameMenus.Toast("SINGLE PLAYER", "Nobody can join. Go through the gate to start!", 3.5f, new Color(1, .85f, .35f));
            });
            Card(0, "PUBLIC GAME", FriendsManager.Hidden ? "Only with a headset.\nThis is the private test mode."
                : "Play with anyone.\nYou get a random code.", GameMenus.Green, () => OpenPage(1, !OnlineLobby.Allowed),
                !FriendsManager.Hidden);
            Card(.42f, "MY OWN CODE", "Pick a secret word. Friends\ntype the same one.", GameMenus.Blue,
                () => OpenPage(2, !OnlineLobby.Asked));
            NewText(board, OnlineLobby.statusText != "" ? OnlineLobby.statusText : "You are playing alone right now", .34f,
                new Vector2(0, -.150f), OnlineLobby.statusText != "" ? warn : GameMenus.Cream, 1.2f);
            NewText(board, "GAMES ON YOUR WI-FI", .32f, new Vector2(0, -.215f), gold);
            var seens = FriendsManager.seen.FindAll(s => s.host && s.join < 2 && (s.join == 0 || FriendsManager.IsFriend(s.person.uid)));
            if (seens.Count == 0)
                NewText(board, "Nobody has an open game right now", .31f, new Vector2(0, -.280f), grey);
            for (int i = 0; i < Mathf.Min(3, seens.Count); i++)
            {
                var g = seens[i];
                BigButton(board, seens.Count == 1 ? 0 : seens.Count == 2 ? -.21f + i * .42f : -.42f + i * .42f, -.295f, .40f, .082f,
                    "JOIN " + g.person.name + "  " + g.players + "/4", GameMenus.Blue,
                    () => OnlineLobby.Visit(g.address.Address.ToString()), .27f);
            }
        }

        /// <summary>Comes up once, before the game talks to the internet for the first time.</summary>
        static void AskAboutOnline(Transform board)
        {
            NewText(board, "PLAYING ONLINE", .56f, new Vector2(0, .150f), gold);
            var label = NewText(board,
                "To find other players, the game talks to servers of the company Unity. They see your internet address and a random number, never who you are.\nOther players see your player name <color=#FFD98A>" + SaveSystem.Data.name + "</color>, so never use your real name.\n<color=#FFD98A>Online play is for players aged 13 and older.</color>", .365f, new Vector2(0, .092f), GameMenus.Cream, 1.16f, TextAlignmentOptions.Top);
            label.rectTransform.pivot = new Vector2(.5f, 1);
            label.lineSpacing = 8;
            BigButton(board, -.36f, -.290f, .48f, .115f, "YES, PLAY ONLINE", GameMenus.Green, () =>
            {
                OnlineLobby.Allow(true);
                page = then;
                Near();
            }, .34f);
            BigButton(board, .11f, -.290f, .40f, .115f, "ONLY THIS WI-FI", GameMenus.Blue, () =>
            {
                OnlineLobby.Allow(false);
                page = 2;
                Near();
            }, .30f);
            BigButton(board, .47f, -.290f, .26f, .115f, "BACK", GameMenus.Wood, () => page = 0, .30f);
        }

        static void Public(Transform board)
        {
            const float x = -.36f;
            BigButton(board, x, .105f, .52f, .15f, "JOIN ANY GAME", GameMenus.Green, OnlineLobby.JoinAnyPublicGame, .42f);
            BigButton(board, x, -.050f, .52f, .12f, "OPEN A NEW ONE", GameMenus.Blue, OnlineLobby.OpenPublicGame, .36f);
            NewText(board, "A new game gets a random code.\nUp to 4 baboons play together.", .30f, new Vector2(x, -.175f), GameMenus.Cream,
                .60f);
            BigButton(board, x, -.310f, .30f, .085f, "BACK", GameMenus.Wood, () => page = 0, .30f);
            var l = OnlineLobby.games;
            NewText(board, l.Count == 0 ? "PUBLIC GAMES" : "PUBLIC GAMES  (" + l.Count + ")", .40f, new Vector2(.30f, .170f), gold);
            if (l.Count == 0)
            {
                NewText(board, OnlineLobby.statusText != "" ? OnlineLobby.statusText : !OnlineLobby.looked ? "Looking..."
                    : "No open games right now.\nOpen one! Others see it\nin this list.", .38f, new Vector2(.30f, -.02f),
                    OnlineLobby.statusText != "" ? warn : GameMenus.Cream, .60f);
                return;
            }

            const int per = 5;
            first = Mathf.Clamp(first, 0, (l.Count - 1) / per);
            for (int i = 0; i < per && first * per + i < l.Count; i++)
            {
                var game = l[first * per + i];
                float y = .100f - i * .088f;
                var label = NewText(board, game.code + "\n<size=62%><color=#FFD98A>" + game.players + "/4 players, "
                    + (game.floor > 0 ? "floor " + game.floor : "in the castle") + "</color></size>", .38f, new Vector2(-.03f, y),
                    Color.white, 0, TextAlignmentOptions.Left);
                label.rectTransform.pivot = new Vector2(0, .5f);
                label.lineSpacing = -14;
                BigButton(board, .545f, y, .17f, .076f, "JOIN", GameMenus.Green, () => OnlineLobby.Join(game), .32f);
            }

            if (l.Count > per)
            {
                int last = (l.Count - 1) / per;
                var bigButton = BigButton(board, .17f, -.345f, .12f, .066f, "<", GameMenus.Wood, () => first--, .36f);
                bigButton.isAllowed = () => first > 0;
                var pushButton = BigButton(board, .43f, -.345f, .12f, .066f, ">", GameMenus.Wood, () => first++, .36f);
                pushButton.isAllowed = () => first < last;
                NewText(board, first + 1 + "/" + (last + 1), .26f, new Vector2(.30f, -.345f), GameMenus.Cream);
            }
        }

        static void OwnCodePage(Transform board)
        {
            NewText(board, typed == "" ? "<color=#8F8778><size=60%>type your code...</size></color>"
                : typed + (typed.Length < OnlineLobby.MaxCodeLength ? "<color=#8F8778>_</color>" : ""), .92f, new Vector2(-.19f, .160f),
                Color.white);
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int r = 0; r < 4; r++)
            {
                for (int i = 0; i < rows[r].Length; i++)
                {
                    char letter = rows[r][i];
                    BigButton(board, -.5635f + i * .083f + (r == 2 ? .0415f : 0), .055f - r * .083f, .076f, .075f, letter.ToString(),
                        r == 0 ? GameMenus.Wood : GameMenus.Grey, () =>
                    {
                        if (typed.Length < OnlineLobby.MaxCodeLength)
                            typed += letter;
                    }, .38f);
                }
            }

            BigButton(board, .1005f, .055f - 3 * .083f, .242f, .075f, "DELETE", GameMenus.Red, () =>
            {
                if (typed.Length > 0)
                    typed = typed.Substring(0, typed.Length - 1);
            }, .28f);
            string old = OnlineLobby.Norm(SaveSystem.Data.myCode);
            var bigButton = BigButton(board, .455f, .010f, .32f, .165f, "GO!", GameMenus.Green, () => OnlineLobby.JoinByCode(typed), .62f);
            bigButton.isAllowed = () => typed.Length >= OnlineLobby.MinCodeLength;
            var pushButton = BigButton(board, .455f, -.120f, .32f, .080f, old == "" ? "NO LAST CODE" : "LAST: " + old, GameMenus.Gold,
                () => typed = old, .27f);
            pushButton.isAllowed = () => old != "";
            BigButton(board, .455f, -.215f, .32f, .080f, "BACK", GameMenus.Wood, () => page = 0, .30f);
            NewText(board, OnlineLobby.statusText != "" ? OnlineLobby.statusText
                : (OnlineLobby.Allowed
                ? "Everyone who types the same code plays together, on any Wi-Fi in the world.\nPick one that strangers can't guess. "
                : "Everyone on this Wi-Fi who types the same code plays together.\n") + OnlineLobby.MinCodeLength + " to "
                + OnlineLobby.MaxCodeLength + " letters or numbers.", .29f, new Vector2(0, -.320f), OnlineLobby.statusText != "" ? warn
                : GameMenus.Cream, 1.22f);
        }

        static void Busy(Transform board)
        {
            NewText(board, OnlineLobby.statusText != "" ? OnlineLobby.statusText : "Joining...", .60f, new Vector2(0, .05f), Color.white,
                1.2f);
            BigButton(board, 0, -.20f, .36f, .10f, "CANCEL", GameMenus.Red, () =>
            {
                page = 0;
                OnlineLobby.Alone("Cancelled");
            }, .34f);
        }

        static void Inside(Transform board, Action<KnownPlayer> look)
        {
            bool open = OnlineLobby.mode == OnlineLobby.Mode.Public;
            bool host = MultiplayerManager.role == MultiplayerManager.Role.Host;
            NewText(board, (OnlineLobby.code == "" ? "SAME WI-FI" : open ? "PUBLIC GAME" : "PRIVATE GAME") + "     <color=#FFFFFF>"
                + Player.All.Count + " of 4 players</color>", .34f, new Vector2(0, .175f), open ? green : gold);
            FitText(NewText(board, OnlineLobby.code == "" ? "NO CODE" : OnlineLobby.code, 1.75f, new Vector2(0, .068f),
                new Color(1, .85f, .35f)), 1.16f);
            var label = NewText(board, OnlineLobby.code == "" ? "" : open
                ? "Anyone can join. Friends can also type this code into their Code Machine."
                : "Tell your friends this code. They type it into their Code Machine" + (OnlineLobby.Allowed ? ", on any Wi-Fi." : "."),
                .28f, new Vector2(-.33f, -.045f), GameMenus.Cream, .56f, TextAlignmentOptions.Top);
            label.rectTransform.pivot = new Vector2(.5f, 1);
            string text = OnlineLobby.statusText != "" ? OnlineLobby.statusText : host && !OnlineLobby.internet && OnlineLobby.Allowed
                && OnlineLobby.code != "" ? "Connecting to the internet..." : !host ? "The host starts the run" : "";
            if (text != "")
                NewText(board, text, .25f, new Vector2(-.33f, -.205f), host ? warn : green, .58f);
            BigButton(board, -.33f, -.310f, .36f, .095f, "LEAVE", GameMenus.Red, () =>
            {
                page = 0;
                OnlineLobby.Alone(host ? "You closed your game" : "You left the game");
            }, .34f);
            float y = -.045f;
            foreach (var player in Player.All)
            {
                var a = NewText(board, player.name + (player == Player.LocalPlayer ? "  (you)" : "") + "\n<size=68%><color=#FFD98A>level "
                    + player.level + (player.id == 0 ? ",  host" : "") + "</color></size>", .34f, new Vector2(.05f, y), Color.white, 0,
                    TextAlignmentOptions.Left);
                a.rectTransform.pivot = new Vector2(0, .5f);
                a.lineSpacing = -12;
                var friend = player.local ? null : FriendsManager.FindKnown(player);
                if (friend != null)
                    BigButton(board, .540f, y, .18f, .072f, "PROFILE", GameMenus.Wood, () => look(friend), .25f);
                y -= .088f;
            }
        }
    }
}
