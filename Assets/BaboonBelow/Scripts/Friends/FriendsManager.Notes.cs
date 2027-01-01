using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Friends anywhere in the world. Every headset keeps a small note on its shelf at Unity: when it was written, how many play there, and one
    /// line for every friend with the code of the game, which only this friend can read. Friends look at each other's notes now and then.
    /// Without online play, or without friends, nothing is written and nothing is read.
    /// </summary>
    public static partial class FriendsManager
    {
        /// <summary>What the note of a friend said when we looked the last time.</summary>
        public sealed class Note
        {
            public long written;
            public int players = 1;
            public int floor;
            public string code = "";
            public int invite;
            public float readAt = -1000;
            /// <summary>The friend is playing right now.</summary>
            public bool Fresh => written > 0 && BanList.CurrentTime - written < LongestSilence;
            public bool CanJoin => Fresh && code != "" && players < GameConstants.MaxPlayers;
        }

        const string NoteKey = "here";
        const string NoteStart = "BH1";
        /// <summary>Seconds. A note that is older than this belongs to somebody who stopped playing.</summary>
        const int LongestSilence = 330;
        const float RewriteAfter = 240;
        const float TimeBetweenChecks = 2;
        const float PauseAfterWriting = 8;
        const float PauseAfterProblem = 60;
        const float LookAtBoard = 15;
        const float LookInCastle = 45;
        const float LookInRun = 120;
        const float InviteTime = 90;
        const float TimeBetweenGreetings = 20;
        const int MostLines = 30;
        const int FriendsToWatch = 8;
        static readonly Dictionary<string, Note> notes = new Dictionary<string, Note>();
        static readonly Dictionary<string, (int number, float till)> farInvites = new Dictionary<string, (int, float)>();
        static readonly HashSet<string> heardInvites = new HashSet<string>();
        static string noteState = "";
        static string inviteCode = "";
        static float noteAt, nextCheck, nextLook, nextGreeting, boardTill;
        static bool writingNote, readingNote, notesPaused;

        /// <summary>The note of a friend who is playing somewhere else in the world right now, or null.</summary>
        public static Note Far(string uid) => notes.TryGetValue(uid, out var note) && note.Fresh && With(uid) == null ? note : null;
        public static bool IsOnline(string uid) => Around(uid) || Far(uid) != null;
        /// <summary>Two test robots on one PC share their Wi-Fi. With this switch they only find each other through notes.</summary>
        static bool OnlyNotes => TestSettings.extra.ContainsKey("-bb-notes");
        static bool NotesOn => OnlineLobby.Allowed && !notesPaused && (!Hidden || OnlyNotes);

        /// <summary>Somebody is looking at the friends board, so the news should be fresh.</summary>
        public static void BoardInUse() => boardTill = Time.unscaledTime + 3;

        /// <summary>Takes everything out of our note, for a player who deletes their number.</summary>
        public static IEnumerator EmptyNote() => OnlineLobby.LeaveNote(NoteKey, "-", _ => { });

        /// <summary>The player deleted their number. Nothing is written again until they go online themselves.</summary>
        public static void PauseNotes()
        {
            notesPaused = true;
            noteState = "";
            notes.Clear();
        }

        static void TickNotes(float now)
        {
            if (OnlineLobby.mode != OnlineLobby.Mode.Alone)
                notesPaused = false;
            if (now < nextCheck || Player.LocalPlayer == null)
                return;
            nextCheck = now + TimeBetweenChecks;
            if (!NotesOn)
                return;
            if (!writingNote)
            {
                string state = NoteState(now);
                if (state != noteState || state != "" && now - noteAt > RewriteAfter)
                    GameManager.Instance.StartCoroutine(WriteNote(state));
            }

            if (readingNote || now < nextLook)
                return;
            var friend = NextFriend(now);
            if (friend != null)
                GameManager.Instance.StartCoroutine(ReadNoteOf(friend));
        }

        /// <summary>Everything the note depends on. It is only written again when something in here changes. Empty: nobody should see us.</summary>
        static string NoteState(float now)
        {
            if (Data.seeMe > 1)
                return "";
            var text = new StringBuilder();
            foreach (var friend in Data.list)
            {
                if (friend.net == "")
                    continue;
                text.Append(friend.uid);
                if (farInvites.TryGetValue(friend.uid, out var invite))
                {
                    if (now > invite.till)
                        farInvites.Remove(friend.uid);
                    else
                        text.Append('!').Append(invite.number);
                }
            }

            if (text.Length == 0)
                return "";
            return text.Append('|').Append(Player.All.Count).Append('|').Append(FloorForNote).Append('|').Append(OnlineLobby.mode).Append('|')
                .Append(OnlineLobby.code).Append('|').Append(Data.joinMe).ToString();
        }

        static int FloorForNote => DungeonRun.phase == RunPhase.Dungeon ? DungeonRun.floor + 1 : 0;

        static IEnumerator WriteNote(string state)
        {
            writingNote = true;
            string problem = null;
            yield return OnlineLobby.Ready(why => problem = why);
            bool good = false;
            if (problem == null)
            {
                // after signing in we know what time it really is, even when the clock of the headset is wrong
                long time = state == "" ? 0 : BanList.CurrentTime;
                string text = NoteStart + "|" + time + "|" + Player.All.Count + "|" + FloorForNote + "|" + (state == "" ? "" : NoteLines(time));
                yield return OnlineLobby.LeaveNote(NoteKey, text, answer => good = answer);
            }

            writingNote = false;
            nextCheck = Time.unscaledTime + (good ? PauseAfterWriting : PauseAfterProblem);
            if (!good)
                yield break;
            noteState = state;
            noteAt = Time.unscaledTime;
        }

        /// <summary>One line for every friend. The mark says for whom it is, and the code in it is scrambled for this friend.</summary>
        static string NoteLines(long time)
        {
            var text = new StringBuilder();
            bool open = OnlineLobby.mode == OnlineLobby.Mode.Public || Data.joinMe < 2;
            int lines = 0;
            foreach (var friend in Data.list)
            {
                if (friend.net == "" || ++lines > MostLines)
                    continue;
                bool invites = farInvites.TryGetValue(friend.uid, out var invite);
                string code = OnlineLobby.mode != OnlineLobby.Mode.Alone && (open || invites) ? OnlineLobby.code : "";
                text.Append(Mark(friend.uid, SaveSystem.Data.uid)).Append(':').Append(Scramble(code, friend.uid, SaveSystem.Data.uid, time))
                    .Append(':').Append(invites && code != "" ? invite.number : 0).Append(';');
            }

            return text.ToString();
        }

        static string Mark(string reader, string writer) => Hash(reader + ">" + writer).Substring(1, 10);

        /// <summary>Scrambles the code, so that strangers who find the note can not read it. Turning it back needs the numbers of both friends.</summary>
        static string Scramble(string code, string reader, string writer, long time)
        {
            string key = Hash("note" + writer + reader + time) + Hash(time + reader + writer + "note");
            var text = new StringBuilder();
            for (int i = 0; i < code.Length && i < 24; i++)
                text.Append(((code[i] ^ key[1 + i % 16] ^ key[18 + i % 16]) & 127).ToString("x2"));
            return text.ToString();
        }

        static string Unscramble(string text, string reader, string writer, long time)
        {
            string key = Hash("note" + writer + reader + time) + Hash(time + reader + writer + "note");
            var code = new StringBuilder();
            for (int i = 0; i * 2 + 1 < text.Length && i < 24; i++)
            {
                if (!int.TryParse(text.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out int letter))
                    return "";
                code.Append((char)((letter ^ key[1 + i % 16] ^ key[18 + i % 16]) & 127));
            }

            return OnlineLobby.Norm(code.ToString());
        }

        /// <summary>The friend whose note we have not read for the longest time, if it is time to look again.</summary>
        static KnownPlayer NextFriend(float now)
        {
            bool atBoard = now < boardTill;
            float oldest = now - (atBoard ? LookAtBoard : DungeonRun.phase == RunPhase.Camp ? LookInCastle : LookInRun);
            KnownPlayer next = null;
            int count = 0;
            foreach (var friend in Data.list)
            {
                if (friend.net == "" || With(friend.uid) != null)
                    continue;
                if (++count > FriendsToWatch && !atBoard)
                    break;
                float readAt = notes.TryGetValue(friend.uid, out var note) ? note.readAt : -1000;
                if (readAt >= oldest)
                    continue;
                oldest = readAt;
                next = friend;
            }

            return next;
        }

        static IEnumerator ReadNoteOf(KnownPlayer friend)
        {
            readingNote = true;
            string[] answer = null;
            yield return OnlineLobby.Take(friend.net, (values, wl) => answer = values, NoteKey);
            readingNote = false;
            float now = Time.unscaledTime;
            nextLook = now + (answer == null ? PauseAfterProblem : 0);
            if (!IsFriend(friend.uid))
                yield break;
            if (!notes.TryGetValue(friend.uid, out var note))
                notes[friend.uid] = note = new Note();
            note.readAt = now;
            if (answer == null)
                yield break;
            string before = note.Fresh + note.code + note.players + "/" + note.floor;
            bool wasHere = note.Fresh;
            Understand(note, answer[0], friend.uid);
            if (before != note.Fresh + note.code + note.players + "/" + note.floor)
                changes++;
            if (!note.Fresh)
                yield break;
            friend.seen = System.DateTime.UtcNow.Ticks;
            if (note.invite != 0 && note.code != "" && note.code != OnlineLobby.code && heardInvites.Add(friend.uid + note.invite))
                HearInvite(friend, note.code);
            else if (!wasHere && Online(friend.uid) == null && now > nextGreeting && DungeonRun.phase == RunPhase.Camp)
                Greet(friend, now);
        }

        /// <summary>Notes come from other people, so every part of them is checked.</summary>
        static void Understand(Note note, string text, string writer)
        {
            note.written = 0;
            note.code = "";
            note.invite = 0;
            var parts = (text ?? "").Split('|');
            if (parts.Length < 5 || parts[0] != NoteStart || !long.TryParse(parts[1], out long time))
                return;
            note.written = time > BanList.CurrentTime + 60 ? 0 : time;
            note.players = ParseNumber(parts[2], 1, GameConstants.MaxPlayers);
            note.floor = ParseNumber(parts[3], 0, 999);
            string mark = Mark(SaveSystem.Data.uid, writer);
            foreach (string line in parts[4].Split(';'))
            {
                var pieces = line.Split(':');
                if (pieces.Length != 3 || pieces[0] != mark)
                    continue;
                note.code = Unscramble(pieces[1], SaveSystem.Data.uid, writer, time);
                note.invite = ParseNumber(pieces[2], 0, 99999);
            }
        }

        static void HearInvite(KnownPlayer friend, string code)
        {
            if (!Data.invites)
                return;
            inviter = friend;
            inviteCode = code;
            inviteTill = Time.unscaledTime + 75;
            changes++;
            GameMenus.Toast(friend.name.ToUpper() + " INVITES YOU!", DungeonRun.phase == RunPhase.Camp ? "Press JOIN on the friends board"
                : "Open the menu to join", 6, new Color(1, .85f, .4f));
            SoundPlayer.PlayUi("friend");
        }

        static void Greet(KnownPlayer friend, float now)
        {
            nextGreeting = now + TimeBetweenGreetings;
            GameMenus.Toast(friend.name.ToUpper() + " IS ONLINE", "Look at the friends board", 3, new Color(.6f, 1, .7f));
            SoundPlayer.PlayUi("friend", .5f);
        }

        /// <summary>The invite waits in our note until the friend looks at it.</summary>
        static void InviteFar(KnownPlayer person)
        {
            farInvites[person.uid] = (Random.Range(1, 99999), Time.unscaledTime + InviteTime);
            nextCheck = 0;
        }

        /// <summary>Goes to the game of a friend who is somewhere else in the world.</summary>
        public static void JoinFar(KnownPlayer person)
        {
            GameMenus.Close();
            GameMenus.Toast("JOINING " + person.name.ToUpper() + "...", "", 2, Color.white);
            GameManager.Instance.StartCoroutine(JoinFar_(person));
        }

        /// <summary>Reads the note once more first, because the friend may have gone to another game in the meantime.</summary>
        static IEnumerator JoinFar_(KnownPlayer person)
        {
            while (readingNote)
                yield return null;
            yield return ReadNoteOf(person);
            var note = Far(person.uid);
            if (note != null && note.CanJoin)
                OnlineLobby.JoinByCode(note.code);
            else
                GameMenus.Toast(person.name.ToUpper() + (note == null ? " IS NOT ONLINE ANY MORE" : " IS NOT IN A GAME RIGHT NOW"),
                    note == null ? "" : "Send an invite instead", 3.5f, new Color(1, .75f, .5f));
        }

        /// <summary>Numbers from Unity only have letters, digits and lines in them.</summary>
        static bool IsNumber(string text)
        {
            if (text == null || text.Length < 8 || text.Length > 64)
                return false;
            foreach (char letter in text)
            {
                if (letter > 127 || !char.IsLetterOrDigit(letter) && letter != '-' && letter != '_')
                    return false;
            }

            return true;
        }

        static void ForgetNotes()
        {
            notes.Clear();
            farInvites.Clear();
            heardInvites.Clear();
            noteState = inviteCode = "";
            nextCheck = nextLook = nextGreeting = noteAt = 0;
            writingNote = readingNote = notesPaused = false;
        }
    }
}
