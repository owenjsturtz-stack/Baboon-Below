namespace BB
{
    /// <summary>The one thing you want to do with a friend who is playing right now: go there, or ask them to come.</summary>
    public static partial class FriendsBoard
    {
        /// <summary>"JOIN", "INVITE", "PLAYING" when neither is possible, or nothing when the friend is not there.</summary>
        public static string MeetWord(KnownPlayer friend)
        {
            if (friend == null)
                return "";
            var seen = FriendsManager.Online(friend.uid);
            var far = seen == null ? FriendsManager.Far(friend.uid) : null;
            if (seen == null && far == null)
                return "";
            bool alone = MultiplayerManager.role == MultiplayerManager.Role.Solo;
            if (alone && (seen != null && seen.host || far != null && far.CanJoin))
                return "JOIN";
            return MultiplayerManager.role != MultiplayerManager.Role.Client ? "INVITE" : "PLAYING";
        }

        public static void Meet(KnownPlayer friend)
        {
            switch (MeetWord(friend))
            {
                case "JOIN":
                    var seen = FriendsManager.Online(friend.uid);
                    if (seen != null)
                        OnlineLobby.Visit(seen.address.Address.ToString());
                    else
                        FriendsManager.JoinFar(friend);
                    break;
                case "INVITE":
                    FriendsManager.Invite(friend);
                    break;
            }
        }
    }
}
