using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The friends board in the castle. The pause menu shows the same thing.</summary>
    public static partial class FriendsBoard
    {
        static int tab, page;
        static string typed = "";
        static string newName;
        static KnownPlayer view;
        public static NpcBaboon model;
        static bool sure, report;
        static readonly Color gold = new Color(1, .85f, .45f);
        static readonly Color green = new Color(.6f, 1, .7f);
        static readonly Color grey = new Color(.72f, .68f, .62f);
        static PushButton BigButton(Transform board, float x, float y, float width, float height, string text, Color color, Action action,
            float size = .28f) => new PushButton(board, new Vector3(x, y, -.014f), width, height, text, color, action, size);
        public static string ContentKey()
        {
            string key = tab + "/" + page + "/" + typed + "/" + newName + "/" + (view != null ? view.uid : "") + sure + report + "/"
                + FriendsManager.changes + "/" + MultiplayerManager.role + MultiplayerManager.joining + Player.All.Count
                + (tab == 0 ? CodeMachineScreen.ContentKey() : "");
            return key;
        }

        public static bool Viewing => view != null;

        /// <summary>Opens one page of the board. Only the test robot uses it.</summary>
        public static void Test(int t, string text = "", KnownPlayer who = null, bool rep = false)
        {
            tab = t;
            page = 0;
            typed = text;
            view = who;
            report = rep;
        }

        public static void View(KnownPlayer friend)
        {
            view = friend;
            sure = report = false;
            model?.Set(friend.fur, friend.hat, friend.worn);
        }

        public static void Reset()
        {
            tab = page = 0;
            typed = "";
            newName = null;
            view = null;
            sure = report = false;
            model = null;
        }

        public static void Clear(Transform board)
        {
            for (int i = board.childCount - 1; i >= 0; i--)
            {
                var child = board.GetChild(i);
                if (child.name == "text" && child.localPosition.y > .3f || child.name == "slab" || child.name == "leg"
                    || child.name == "board")
                    continue;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(child.gameObject);
                else
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                if (child)
                    child.gameObject.SetActive(false);
            }
        }

        public static void Draw(Transform board)
        {
            Clear(board);
            int width = SaveSystem.Data.friends.wants.Count;
            string[] t = { "PLAY", "FRIENDS", "FIND", width > 0 ? "REQUESTS (" + width + ")" : "REQUESTS", "PRIVACY" };
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                BigButton(board, -.504f + i * .252f, .258f, .242f, .072f, t[i], tab == i ? GameMenus.Gold : i == 3 && width > 0
                    ? GameMenus.Red : GameMenus.Wood, () =>
                {
                    tab = k;
                    page = 0;
                    view = null;
                    newName = null;
                    sure = report = false;
                }, .245f);
            }

            if (FriendsManager.Invited)
            {
                var knownPlayer = FriendsManager.inviter;
                GameMenus.Label(board, knownPlayer.name + " invites you to play!", .34f, new Vector2(-.20f, .175f), gold);
                BigButton(board, .30f, .175f, .20f, .07f, "JOIN", GameMenus.Green, () => FriendsManager.Answer(true), .32f);
                BigButton(board, .52f, .175f, .20f, .07f, "NOT NOW", GameMenus.Red, () => FriendsManager.Answer(false), .26f);
            }

            if (view != null)
            {
                if (report)
                    Report(board);
                else
                    Profile(board);
                return;
            }

            switch (tab)
            {
                case 0:
                    Play(board);
                    break;
                case 1:
                    Friends(board);
                    break;
                case 2:
                    Find(board);
                    break;
                case 3:
                    Requests(board);
                    break;
                default:
                    Privacy(board);
                    break;
            }
        }

        /// <summary>The same page as on the Code Machine.</summary>
        static void Play(Transform bb)
        {
            var board = new GameObject("play").transform;
            board.SetParent(bb, false);
            board.localPosition = new Vector3(0, FriendsManager.Invited ? -.085f : -.005f, 0);
            board.localScale = Vector3.one * (FriendsManager.Invited ? .82f : .97f);
            CodeMachineScreen.Draw(board, View);
        }

        /// <summary>Somebody stands in front of the board.</summary>
        public static void Near()
        {
            if (tab == 0 && view == null)
                CodeMachineScreen.Near();
        }

        static void Name(Transform board, KnownPlayer friend, float x, float y, string sub, bool here)
        {
            var label = GameMenus.Label(board,
                (here ? "<color=#8BE36B>" : "<color=#C9B99A>") + friend.name + "</color>  <size=75%><color=#FFD98A>level " + friend.level
                + "</color></size>\n<size=68%><color=#B8AE9E>" + sub + "</color></size>", .32f, new Vector2(x, y), Color.white, 0,
                TextAlignmentOptions.Left);
            label.rectTransform.pivot = new Vector2(0, .5f);
            label.lineSpacing = -12;
        }

        static void Pages(Transform board, int count, int per, float x = 0)
        {
            if (count <= per)
                return;
            int last = (count - 1) / per;
            var bigButton = BigButton(board, x - .13f, -.365f, .12f, .066f, "<", GameMenus.Wood, () => page--, .36f);
            bigButton.isAllowed = () => page > 0;
            var pushButton = BigButton(board, x + .13f, -.365f, .12f, .066f, ">", GameMenus.Wood, () => page++, .36f);
            pushButton.isAllowed = () => page < last;
            GameMenus.Label(board, page + 1 + "/" + (last + 1), .25f, new Vector2(x, -.365f), GameMenus.Cream);
        }

        static void Friends(Transform board)
        {
            var knownPlayers = new List<KnownPlayer>(SaveSystem.Data.friends.list);
            knownPlayers.Sort((person, knownPlayer) =>
            {
                int compareTo = (FriendsManager.Online(knownPlayer.uid) != null).CompareTo(FriendsManager.Online(person.uid) != null);
                return compareTo != 0 ? compareTo : string.Compare(person.name, knownPlayer.name, StringComparison.OrdinalIgnoreCase);
            });
            float top = FriendsManager.Invited ? .09f : .165f;
            int per = FriendsManager.Invited ? 4 : 5;
            if (knownPlayers.Count == 0)
            {
                GameMenus.Label(board,
                    "No friends yet.\nPlay together, then press FIND and add them.\nPlayers on your Wi-Fi show up there too.", .32f,
                    new Vector2(0, -.03f), GameMenus.Cream, 1.1f);
                return;
            }

            page = Mathf.Clamp(page, 0, (knownPlayers.Count - 1) / per);
            for (int i = 0; i < per && page * per + i < knownPlayers.Count; i++)
            {
                var friend = knownPlayers[page * per + i];
                float y = top - i * .098f;
                var seen = FriendsManager.Online(friend.uid);
                Name(board, friend, -.60f, y, FriendsManager.Status(friend), FriendsManager.Around(friend.uid));
                if (seen != null && seen.host && MultiplayerManager.role == MultiplayerManager.Role.Solo)
                    BigButton(board, .24f, y, .22f, .078f, "JOIN", GameMenus.Blue, () => OnlineLobby.Visit(seen.address.Address.ToString()),
                        .30f);
                else if (seen != null && MultiplayerManager.role != MultiplayerManager.Role.Client)
                    BigButton(board, .24f, y, .22f, .078f, "INVITE", GameMenus.Green, () => FriendsManager.Invite(friend), .30f);
                BigButton(board, .49f, y, .22f, .078f, "PROFILE", GameMenus.Wood, () => View(friend), .27f);
            }

            Pages(board, knownPlayers.Count, per);
        }

        static void Profile(Transform board)
        {
            var friend = SaveSystem.Data.friends.list.Find(person => person.uid == view.uid) ?? view;
            GameMenus.Label(board, friend.name, .80f, new Vector2(0, .165f), Color.white);
            GameMenus.Label(board, "Level " + friend.level + "   " + PlayerLevel.Title(friend.level), .38f, new Vector2(0, .095f), gold);
            GameMenus.Label(board, FriendsManager.Status(friend), .28f, new Vector2(0, .045f), FriendsManager.Around(friend.uid) ? green
                : grey);
            string signature = "";
            foreach (int v in friend.worn)
            {
                if (v != 0)
                {
                    var number = ArmorPiece.FromNumber(v);
                    signature += (signature == "" ? "" : ",  ") + "<color=#" + ColorUtility.ToHtmlStringRGB(number.Tint) + ">"
                        + number.Type.name + "</color>";
                }
            }

            GameMenus.Label(board, "Best floor " + friend.bestFloor + "      Wins " + friend.wins + "\n<size=85%>"
                + (signature == "" ? "Wears no armor yet" : "Wears " + signature), .32f, new Vector2(0, -.055f), GameMenus.Cream, 1.16f);
            if (FriendsManager.IsFriend(friend.uid))
            {
                var bigButton = BigButton(board, -.21f, -.20f, .36f, .09f, "INVITE", GameMenus.Green, () => FriendsManager.Invite(friend),
                    .32f);
                bigButton.isAllowed = () => FriendsManager.Online(friend.uid) != null
                    && MultiplayerManager.role != MultiplayerManager.Role.Client;
                BigButton(board, .21f, -.20f, .36f, .09f, sure ? "REALLY REMOVE?" : "REMOVE FRIEND", GameMenus.Red, () =>
                {
                    if (!sure)
                    {
                        sure = true;
                        return;
                    }

                    FriendsManager.Remove(friend);
                    view = null;
                    sure = false;
                }, .27f);
            }
            else
            {
                bool asked = FriendsManager.Asked(friend.uid);
                bool blocked = FriendsManager.Blocked(friend.uid);
                var pushButton = BigButton(board, 0, -.20f, .36f, .09f, blocked ? "BLOCKED" : asked ? "ASKED" : "ADD FRIEND",
                    asked || blocked ? GameMenus.Wood : GameMenus.Green, () => FriendsManager.AskFriend(friend), .30f);
                pushButton.isAllowed = () => !FriendsManager.Asked(friend.uid) && !FriendsManager.Blocked(friend.uid);
            }

            BigButton(board, -.42f, -.33f, .30f, .08f, "BACK", GameMenus.Wood, () =>
            {
                view = null;
                sure = false;
            }, .30f);
            if (FriendsManager.Blocked(friend.uid))
                BigButton(board, 0, -.33f, .30f, .08f, "UNBLOCK", GameMenus.Blue, () => FriendsManager.Unblock(friend), .29f);
            else
                BigButton(board, 0, -.33f, .30f, .08f, "BLOCK", GameMenus.Red, () =>
                {
                    FriendsManager.Block(friend);
                    view = null;
                }, .30f);
            BigButton(board, .42f, -.33f, .30f, .08f, "REPORT", GameMenus.Red, () =>
            {
                report = true;
                sure = false;
            }, .30f);
        }

        /// <summary>What to do about somebody who is mean. The report itself goes through the headset's own menu, which sends it to the makers of the game.</summary>
        static void Report(Transform board)
        {
            var friend = view;
            bool done = FriendsManager.Blocked(friend.uid);
            GameMenus.Label(board, "REPORT " + friend.name.ToUpper(), .66f, new Vector2(0, .165f), new Color(1, .75f, .5f));
            var label = GameMenus.Label(board,
                "<color=#FFD98A>1.</color>  Press BLOCK. " + friend.name
                + " can't join your games, invite you or send you requests any more.\n<color=#FFD98A>2.</color>  Press the Meta button on your right controller and choose <color=#FFD98A>Report Abuse</color>. Write down the name " + friend.name + " and what happened.\n<size=80%><color=#B8AE9E>You see Report Abuse if you got the game from Meta's store.</color></size>", .33f, new Vector2(0, .105f), GameMenus.Cream, 1.08f, TextAlignmentOptions.TopLeft);
            label.rectTransform.pivot = new Vector2(.5f, 1);
            label.lineSpacing = 8;
            BigButton(board, -.21f, -.33f, .36f, .08f, "BACK", GameMenus.Wood, () =>
            {
                report = false;
                if (done)
                    view = null;
            }, .30f);
            var button = BigButton(board, .21f, -.33f, .36f, .08f, done ? "BLOCKED" : "BLOCK", done ? GameMenus.Wood : GameMenus.Red,
                () => FriendsManager.Block(friend), .30f);
            button.isAllowed = () => !FriendsManager.Blocked(friend.uid);
        }

        static void Keys(Transform board, float x, float y, Action<char> hit, Action action)
        {
            const string key = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            for (int i = 0; i < 28; i++)
            {
                float px = x + (i % 7 - 3) * .083f;
                float py = y - i / 7 * .083f;
                if (i < 26)
                {
                    char letter = key[i];
                    BigButton(board, px, py, .076f, .075f, letter.ToString(), GameMenus.Grey, () => hit(letter), .36f);
                }
                else if (i == 26)
                {
                    BigButton(board, px + .041f, py, .158f, .075f, "DELETE", GameMenus.Red, action, .24f);
                }
            }
        }

        static string Nice(string text) => text.Length == 0 ? "" : char.ToUpper(text[0]) + text.Substring(1).ToLower();
    }
}
