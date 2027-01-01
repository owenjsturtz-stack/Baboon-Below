using System;
using System.Collections.Generic;

namespace BB
{
    /// <summary>Friends, requests and blocked players in the save file.</summary>
    [Serializable]
    public class FriendData
    {
        public List<KnownPlayer> list = new List<KnownPlayer>();
        public List<KnownPlayer> asked = new List<KnownPlayer>();
        public List<KnownPlayer> wants = new List<KnownPlayer>();
        public List<KnownPlayer> blocked = new List<KnownPlayer>();
        public List<KnownPlayer> recent = new List<KnownPlayer>();
        public int seeMe, joinMe;
        public bool requests = true;
        public bool invites = true;
    }
}
