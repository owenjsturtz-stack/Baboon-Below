using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The pages for finding friends, requests and privacy.</summary>
    public static partial class FriendsBoard
    {
        static void Find(Transform board)
        {
            GameMenus.Label(board, typed == "" ? "<color=#8F8778>type a name...</color>" : Nice(typed) + "_", .42f,
                new Vector2(-.34f, .165f), Color.white);
            Keys(board, -.34f, .075f, letter =>
            {
                if (typed.Length < 12)
                    typed += letter;
                page = 0;
            }, () =>
            {
                if (typed.Length > 0)
                    typed = typed.Substring(0, typed.Length - 1);
                page = 0;
            });
            var search = FriendsManager.Search(typed);
            GameMenus.Label(board, typed == "" ? "PLAYERS AROUND YOU" : "FOUND " + search.Count, .27f, new Vector2(.32f, .185f), gold);
            if (search.Count == 0)
            {
                GameMenus.Label(board,
                    typed == "" ? "Nobody else is playing on\nthis Wi-Fi right now.\n\nPlay with somebody and they\nshow up here too."
                    : "Nobody with that name.\nPlay with them first, then\nthey show up here.", .27f, new Vector2(.32f, .0f),
                    GameMenus.Cream, .58f);
                return;
            }

            const int per = 5;
            page = Mathf.Clamp(page, 0, (search.Count - 1) / per);
            for (int i = 0; i < per && page * per + i < search.Count; i++)
            {
                var(friend, here) = search[page * per + i];
                float y = .125f - i * .095f;
                Name(board, friend, .04f, y, here ? "here now" : FriendsManager.Around(friend.uid) ? "playing with you"
                    : "you played together", here || FriendsManager.Around(friend.uid));
                bool fr = FriendsManager.IsFriend(friend.uid);
                bool asked = FriendsManager.Asked(friend.uid);
                var button = BigButton(board, .455f, y, .14f, .074f, fr ? "FRIEND" : asked ? "ASKED" : "ADD", fr ? GameMenus.Gold : asked
                    ? GameMenus.Wood : GameMenus.Green, () => FriendsManager.AskFriend(friend), .23f);
                button.isAllowed = () => !fr && !asked;
                BigButton(board, .585f, y, .105f, .074f, "MORE", GameMenus.Wood, () => View(friend), .21f);
            }

            Pages(board, search.Count, per, .32f);
        }

        static void Requests(Transform board)
        {
            var friendData = SaveSystem.Data.friends;
            GameMenus.Label(board, "THEY ASKED YOU", .28f, new Vector2(-.32f, .180f), gold);
            GameMenus.Label(board, "YOU ASKED THEM", .28f, new Vector2(.34f, .180f), gold);
            if (friendData.wants.Count == 0)
                GameMenus.Label(board, "No requests right now", .27f, new Vector2(-.32f, .05f), GameMenus.Cream);
            if (friendData.asked.Count == 0)
                GameMenus.Label(board, "Nobody is waiting", .27f, new Vector2(.34f, .05f), GameMenus.Cream);
            for (int i = 0; i < Mathf.Min(5, friendData.wants.Count); i++)
            {
                var friend = friendData.wants[i];
                float y = .110f - i * .098f;
                Name(board, friend, -.62f, y, FriendsManager.Around(friend.uid) ? "here now" : "not here now",
                    FriendsManager.Around(friend.uid));
                BigButton(board, -.235f, y, .105f, .076f, "YES", GameMenus.Green, () => FriendsManager.Accept(friend), .28f);
                BigButton(board, -.12f, y, .105f, .076f, "NO", GameMenus.Red, () => FriendsManager.Decline(friend), .28f);
                BigButton(board, -.005f, y, .105f, .076f, "MORE", GameMenus.Wood, () => View(friend), .21f);
            }

            for (int i = 0; i < Mathf.Min(5, friendData.asked.Count); i++)
            {
                var friend = friendData.asked[i];
                float y = .110f - i * .098f;
                Name(board, friend, .08f, y, FriendsManager.Around(friend.uid) ? "waiting for an answer" : "gets it when you meet", false);
                BigButton(board, .54f, y, .19f, .076f, "CANCEL", GameMenus.Red, () => FriendsManager.Cancel(friend), .26f);
            }
        }

        static void Privacy(Transform board)
        {
            var friendData = SaveSystem.Data.friends;
            if (newName != null)
            {
                GameMenus.Label(board, "Your new name", .30f, new Vector2(0, .185f), gold);
                GameMenus.Label(board, Nice(newName) + "_", .60f, new Vector2(0, .115f), Color.white);
                Keys(board, 0, .02f, letter =>
                {
                    if (newName.Length < 12)
                        newName += letter;
                }, () =>
                {
                    if (newName.Length > 0)
                        newName = newName.Substring(0, newName.Length - 1);
                });
                BigButton(board, .48f, -.13f, .24f, .09f, "SAVE", GameMenus.Green, () =>
                {
                    if (newName.Length < 2)
                        return;
                    if (CodeWords.IsBadWord(newName))
                    {
                        GameMenus.Toast("PLEASE CHOOSE A DIFFERENT NAME", "", 2.5f, new Color(1, .7f, .5f));
                        newName = "";
                        return;
                    }

                    SaveSystem.Data.name = Nice(newName);
                    newName = null;
                    SaveSystem.Dirty();
                    Player.LocalPlayer.SetInfo(SaveSystem.Data.name, SaveSystem.Data.fur, SaveSystem.Data.hat);
                    Player.LocalPlayer.SendInfo();
                    FriendsManager.Soon();
                }, .32f);
                BigButton(board, .48f, -.24f, .24f, .09f, "BACK", GameMenus.Wood, () => newName = null, .30f);
                return;
            }

            string[] who = { "EVERYONE", "FRIENDS ONLY", "NOBODY" };
            string[] join = { "EVERYONE ON THIS WI-FI", "FRIENDS ONLY", "ONLY WITH INVITE OR CODE" };
            void Row(int i, string first, string value, Color color, Action action)
            {
                float y = .160f - i * .088f;
                var label = GameMenus.Label(board, first, .32f, new Vector2(-.60f, y), GameMenus.Cream, 0, TextAlignmentOptions.Left);
                label.rectTransform.pivot = new Vector2(0, .5f);
                BigButton(board, .30f, y, .58f, .078f, value, color, () =>
                {
                    action();
                    SaveSystem.Dirty();
                    FriendsManager.changes++;
                    FriendsManager.Soon();
                }, .28f);
            }

            Row(0, "My name", SaveSystem.Data.name + "   <size=75%>(change)", GameMenus.Wood, () => newName = "");
            Row(1, "Who can see me", who[friendData.seeMe], friendData.seeMe == 0 ? GameMenus.Green : friendData.seeMe == 1 ? GameMenus.Blue
                : GameMenus.Red, () => friendData.seeMe = (friendData.seeMe + 1) % 3);
            Row(2, "Who can join my games", join[friendData.joinMe], friendData.joinMe == 0 ? GameMenus.Green : friendData.joinMe == 1
                ? GameMenus.Blue : GameMenus.Red, () => friendData.joinMe = (friendData.joinMe + 1) % 3);
            Row(3, "Friend requests", friendData.requests ? "ON" : "OFF", friendData.requests ? GameMenus.Green : GameMenus.Red,
                () => friendData.requests = !friendData.requests);
            Row(4, "Invites", friendData.invites ? "ON" : "OFF", friendData.invites ? GameMenus.Green : GameMenus.Red,
                () => friendData.invites = !friendData.invites);
            Row(5, "Online play", OnlineLobby.Allowed ? "ON" : "ONLY THIS WI-FI", OnlineLobby.Allowed ? GameMenus.Green : GameMenus.Red,
                () =>
            {
                if (OnlineLobby.Allowed)
                {
                    if (MultiplayerManager.Online || OnlineLobby.busy)
                    {
                        GameMenus.Toast("LEAVE THE GAME FIRST", "", 2, new Color(1, .7f, .5f));
                        return;
                    }

                    OnlineLobby.Allow(false);
                }
                else
                {
                    OnlineLobby.Allow(true);
                    GameMenus.Toast("ONLINE PLAY IS ON", "For players aged 13 and older. Never use your real name", 4,
                        new Color(1, .85f, .4f));
                }
            });
            if (SaveSystem.Data.online != "" && OnlineLobby.mode == OnlineLobby.Mode.Alone)
                BigButton(board, friendData.blocked.Count > 0 ? .33f : 0, -.365f, .60f, .066f, "DELETE MY ONLINE NUMBER", GameMenus.Wood,
                    OnlineLobby.ForgetMe, .23f);
            if (friendData.blocked.Count > 0)
            {
                var friend = friendData.blocked[0];
                BigButton(board, SaveSystem.Data.online != "" && OnlineLobby.mode == OnlineLobby.Mode.Alone ? -.31f : 0, -.365f, .60f,
                    .066f, "UNBLOCK " + friend.name + (friendData.blocked.Count > 1 ? "  (" + (friendData.blocked.Count - 1) + " more)"
                    : ""), GameMenus.Wood, () => FriendsManager.Unblock(friend), .23f);
            }
        }
    }
}
