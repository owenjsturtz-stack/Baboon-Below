using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The owner's five moderators. The owner signs a roster with five rooms, and whoever gets a room from the owner looks after
    /// it. A moderator can send players home, ban them and take their own bans back, nothing else. The owner is out of their reach:
    /// every headset checks that for itself, so not even a changed game can ban the owner. (How it travels is in Roster.cs.)
    /// </summary>
    public static partial class Moderators
    {
        public const int Rooms = 5;
        public const int CodeLength = 12;
        const int Everyone = 255;
        /// <summary>The room I look after, 0 to 4, or -1.</summary>
        public static int Mine = -1;
        public static bool IsThisDevice => Mine >= 0;

        /// <summary>Goes up whenever a name, a room or a right changes, so signs and boards know when to look again.</summary>
        public static int changes;
        static float tryTill;
        /// <summary>A code is being checked right now.</summary>
        public static bool Trying => Time.unscaledTime < tryTill;

        public static bool Claimed(int row) => slot[row].state == 2 || note[row] != null;
        /// <summary>What stands above a door: the name its moderator chose, or ROOM 1 to ROOM 5 while nobody has it.</summary>
        public static string Sign(int row) => note[row] != null && note[row].sign != "" ? note[row].sign : "ROOM " + (row + 1);
        /// <summary>Who may walk into a room: its own moderator and the owner.</summary>
        public static bool MayEnter(int row) => GameOwner.IsThisDevice || Mine == row;
        public static bool MayEnter(Player player, int row) => player.local ? MayEnter(row) : player.owner || player.staff == row;
        // ---------- getting a room
        /// <summary>The secrets of a moderator. They never leave this headset.</summary>
        sealed class Keys
        {
            public int room, generation;
            public byte[] seed, secretBox;
            public string token = "";
            public string publicKey = "";
            public string mark = "";
            public string device = "";
            public string cert = "";
            public bool sure;
        }

        static Keys myKeys;
        static int wrong;
        static float waitTill;
        static string MyFile => System.IO.Path.Combine(SaveSystem.Folder, "mod.txt");

        public static string Norm(string text)
        {
            var output = new StringBuilder();
            foreach (char letter in (text ?? "").ToUpperInvariant())
            {
                if (GameOwner.CodeLetters.IndexOf(letter) >= 0 && output.Length < CodeLength)
                    output.Append(letter);
            }

            return output.ToString();
        }

        static byte[][] Derive(string code) => GameOwner.Derive(code, "Baboon Below room 1|");
        static string Vault(int row, int g) => "vault|" + (row + 1) + "|" + g;
        static string Label(int row, RoomSlot slot) => "code|" + (row + 1) + "|" + slot.generation + "|" + slot.shelf;
        /// <summary>Claims a room with the key that the owner handed over. The answer is null when it worked, or a short reason for the player.</summary>
        public static void TryCode(int room, string code, Action<string> done)
        {
            string norm = Norm(code);
            float width = waitTill - Time.unscaledTime;
            string problem = room < 0 || room >= Rooms ? "There is no such room" : GameOwner.IsThisDevice
                ? "You are the owner. Every door opens for you" : IsThisDevice ? "You already have room " + (Mine + 1) : Trying
                ? "One moment, I am still checking" : width > 0 ? "Too many wrong codes. Wait " + Mathf.CeilToInt(width) + " seconds"
                : norm.Length != CodeLength ? "A code has " + CodeLength + " letters and numbers" : !OnlineLobby.Allowed
                ? "Allow online play at the Code Machine first" : BanList.Mine != null ? BanList.Short(BanList.Mine) : null;
            if (problem != null || !GameManager.Instance)
            {
                done?.Invoke(problem ?? "Not now");
                return;
            }

            tryTill = Time.unscaledTime + 60;
            changes++;
            GameManager.Instance.StartCoroutine(Try_(room, norm, done));
        }

        static IEnumerator Try_(int row, string code, Action<string> done)
        {
            string problem = "The online service does not answer right now";
            yield return Claim_(row, code, other => problem = other);
            tryTill = 0;
            changes++;
            if (GameManager.testing)
                TestSettings.Log("STAFF code at door " + (row + 1) + ": " + (problem ?? "it is mine"));
            done?.Invoke(problem);
        }

        // ---------- what a moderator can do
        /// <summary>The bans I made myself. The names in here can be read.</summary>
        public static readonly List<BanList.Entry> mine = new List<BanList.Entry>();
        public static string state = "";
        static bool dirty;
        static string mySign = "";
        static Task<Note> writing;
        static long kept;
        static bool storing;
        static float storeAt;
        static readonly Dictionary<string, string> devs = new Dictionary<string, string>();
        // ---------- only for the owner
        static readonly RoomSlot[] want = new RoomSlot[Rooms];
        static readonly List<string> wish = new List<string>();
        static Task<string> signing;
        static string signText;
        static long saved = long.MaxValue;
        static bool busy, making, blank;
        static float lookAt, tryAt, makeAt;
        static readonly byte[][] boxes = new byte[Rooms][];
        static readonly string[] codes = new string[Rooms];
        static readonly string[] codeOf = new string[Rooms];
        static readonly List<string> trash = new List<string>();
        static bool removing;
        static Task<(int, byte[])> opening;
    }
}
