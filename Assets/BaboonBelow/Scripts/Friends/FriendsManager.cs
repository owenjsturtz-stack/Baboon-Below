using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Friends: who is around, requests, invites and privacy. Everything is remembered on this headset. Messages travel
    /// over the same Wi-Fi, or through the game itself while you play together from different places.
    /// </summary>
    public static partial class FriendsManager
    {
        public sealed class Seen
        {
            public KnownPlayer person = new KnownPlayer();
            public int players = 1;
            public int floor;
            public int join;
            public string room = "";
            public bool host;
            public float time;
            public IPEndPoint address;
        }

        sealed class Letter
        {
            public string uid, kind, id;
            public int tries;
            public float next;
        }

        public static readonly List<Seen> seen = new List<Seen>();
        static readonly List<Letter> outbox = new List<Letter>();
        static readonly Queue<string> known = new Queue<string>();
        static readonly HashSet<string> invited = new HashSet<string>();
        public static int changes;
        public static bool allowPc;
        public static KnownPlayer inviter;
        static string inviteIp;
        static float inviteTill;
        static UdpClient mail, listener;
        static float next, nextHi, askAt, openAt;
        static AndroidJavaObject mlock;
        static int count;
        const string MyTag = "BB2";
        static FriendData Data => SaveSystem.Data.friends;
        /// <summary>Private test mode on a PC: nobody on the Wi-Fi sees this game.</summary>
        public static bool Hidden => ControllerInput.mode == ControllerInput.Mode.Desktop && !allowPc;
        public static bool Invited => inviter != null && Time.unscaledTime < inviteTill;

        static KnownPlayer FindIn(List<KnownPlayer> knownPlayers, string uid) => string.IsNullOrEmpty(uid) ? null
            : knownPlayers.Find(person => person.uid == uid);
        public static bool IsFriend(string uid) => FindIn(Data.list, uid) != null;
        public static bool Asked(string uid) => FindIn(Data.asked, uid) != null;
        public static Seen Online(string uid) => seen.Find(s => s.person.uid == uid);
        public static string Hash(string text)
        {
            ulong h = 14695981039346656037UL;
            foreach (char letter in "baboon" + text)
            {
                h ^= letter;
                h *= 1099511628211UL;
            }

            return "#" + h.ToString("x16");
        }

        /// <summary>Names come from other people, so nothing in them may change how texts look.</summary>
        public static string Clean(string text)
        {
            var output = new StringBuilder();
            foreach (char letter in text ?? "")
            {
                if ((char.IsLetterOrDigit(letter) || letter == ' ' || letter == '-' || letter == '_') && output.Length < 14)
                    output.Append(letter);
            }

            var r = output.ToString().Trim();
            return r == "" || CodeWords.IsBadWord(r) ? "Baboon" : r;
        }

        /// <summary>Somebody who plays with us right now, maybe from the other end of the world.</summary>
        static Player With(string uid) => MultiplayerManager.Online && !string.IsNullOrEmpty(uid)
            ? Player.All.Find(player => !player.local && player.uid == uid) : null;
        public static bool Around(string uid) => Online(uid) != null || With(uid) != null;
        static bool IsValidId(string text)
        {
            if (text == null || text.Length != 12)
                return false;
            foreach (char letter in text)
            {
                if (!Uri.IsHexDigit(letter))
                    return false;
            }

            return true;
        }

        // ---------- what others may know about you
        static string Card(bool veil)
        {
            var data = SaveSystem.Data;
            return (veil ? Hash(data.uid) : data.uid) + "|" + (veil ? "" : Clean(data.name)) + "|" + data.level + "|" + data.fur + "|"
                + data.hat + "|" + data.bestFloor + "|" + data.wins + "|" + data.worn[0] + "|" + data.worn[1] + "|" + data.worn[2] + "|"
                + data.worn[3];
        }

        static int ParseNumber(string text, int a, int b) => int.TryParse(text, out int v) ? Mathf.Clamp(v, a, b) : a;
        static KnownPlayer ReadCard(string[] parts, int i)
        {
            string uid = parts[i];
            string name = parts[i + 1];
            if (uid.StartsWith("#"))
            {
                var friend = Data.list.Find(person => Hash(person.uid) == uid);
                if (friend == null)
                    return null;
                uid = friend.uid;
                name = friend.name;
            }

            if (!IsValidId(uid) || uid == SaveSystem.Data.uid)
                return null;
            var knownPlayer = new KnownPlayer
            {
                uid = uid,
                name = Clean(name),
                level = ParseNumber(parts[i + 2], 1, 255),
                fur = ParseNumber(parts[i + 3], 0, Cosmetics.Furs.Length - 1),
                hat = ParseNumber(parts[i + 4], 0, Cosmetics.Hats.Length - 1),
                bestFloor = ParseNumber(parts[i + 5], 0, 999),
                wins = ParseNumber(parts[i + 6], 0, 9999),
                seen = DateTime.UtcNow.Ticks
            };
            for (int k = 0; k < 4; k++)
                knownPlayer.worn[k] = ParseNumber(parts[i + 7 + k], 0, int.MaxValue);
            return knownPlayer;
        }

        static void Refresh(List<KnownPlayer> knownPlayers, KnownPlayer knownPlayer)
        {
            for (int i = 0; i < knownPlayers.Count; i++)
            {
                if (knownPlayers[i].uid == knownPlayer.uid)
                {
                    if (knownPlayer.net == "")
                        knownPlayer.net = knownPlayers[i].net;
                    knownPlayers[i] = knownPlayer;
                    SaveSystem.Dirty();
                }
            }
        }

    }
}
