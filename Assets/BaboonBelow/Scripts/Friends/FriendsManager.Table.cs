using System.Collections.Generic;

namespace BB
{
    /// <summary>Who could sit at the round table in the castle.</summary>
    public static partial class FriendsManager
    {
        /// <summary>Friends who are playing right now, but not in my game. Makes a new list every time, so ask only now and then.</summary>
        public static List<KnownPlayer> PlayingElsewhere() => Data.list.FindAll(friend => IsOnline(friend.uid) && With(friend.uid) == null);
    }
}
