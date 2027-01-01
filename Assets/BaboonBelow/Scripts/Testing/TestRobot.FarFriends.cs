using System;

namespace BB
{
    /// <summary>
    /// Test steps for friends who are somewhere else in the world: "pal ask", "pal accept", "pal number", "pal online", "pal offline", "pal open",
    /// "pal hidden", "pal join", "pal invite", "pal answer", "pal privacy 2", "pal status", "pal forget". They need the switch -bb-notes, which turns
    /// off the search on the Wi-Fi.
    /// </summary>
    public static partial class TestRobot
    {
        static KnownPlayer Pal => SaveSystem.Data.friends.list.Count > 0 ? SaveSystem.Data.friends.list[0] : null;

        static FriendsManager.Note LookAtPal()
        {
            FriendsManager.BoardInUse();
            return Pal == null ? null : FriendsManager.Far(Pal.uid);
        }

        static bool StepPal(string step, string[] words, ref Func<bool> ok, ref float max)
        {
            if (step != "pal")
                return false;
            var friends = SaveSystem.Data.friends;
            max = 60;
            switch (words[1])
            {
                case "ask":
                    FriendsManager.AskFriend(FriendsManager.FindKnown(Player.All.Find(player => !player.local)));
                    ok = () => Pal != null;
                    break;
                case "accept":
                    ok = () =>
                    {
                        if (friends.wants.Count > 0)
                            FriendsManager.Accept(friends.wants[0]);
                        return Pal != null;
                    };
                    break;
                case "forget":
                    OnlineLobby.ForgetMe();
                    ok = () => SaveSystem.Data.online == "";
                    break;
                case "number":
                    ok = () => Pal != null && Pal.net != "";
                    break;
                case "online":
                    ok = () => LookAtPal() != null;
                    break;
                case "offline":
                    max = 400;
                    ok = () => LookAtPal() == null;
                    break;
                case "open":
                    ok = () => LookAtPal() is { CanJoin: true };
                    break;
                case "hidden":
                    ok = () => LookAtPal() is { code: "" };
                    break;
                case "join":
                    FriendsManager.JoinFar(Pal);
                    break;
                case "invite":
                    FriendsManager.Invite(Pal);
                    break;
                case "answer":
                    ok = () =>
                    {
                        FriendsManager.BoardInUse();
                        if (!FriendsManager.Invited)
                            return false;
                        FriendsManager.Answer(true);
                        return true;
                    };
                    break;
                case "privacy":
                    friends.joinMe = int.Parse(words[2]);
                    break;
                case "status":
                    var note = LookAtPal();
                    TestSettings.Log("PAL " + (Pal == null ? "nobody" : Pal.name + ": " + FriendsManager.Status(Pal) + ", code "
                        + (note == null ? "no note" : note.code == "" ? "hidden" : note.code)));
                    break;
            }

            return true;
        }
    }
}
