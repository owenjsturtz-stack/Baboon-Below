using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>Loads and saves the papers of the moderators online.</summary>
    public static partial class Moderators
    {
        static void Inbox()
        {
            if (check != null)
            {
                if (!check.IsCompleted)
                    return;
                bool ok = !check.IsFaulted && check.Result;
                check = null;
                var paper = open;
                if (GameManager.testing && !ok)
                    TestSettings.Log("STAFF false paper " + paper.kind + " from " + paper.from + " thrown away");
                if (ok)
                {
                    if (paper.kind == 0)
                        UseRoster(paper.t, paper.g, paper.from, paper.all);
                    else
                        UseNote(paper.q, paper.from, paper.all);
                    if (paper.from >= 0)
                    {
                        var otherPlayer = Player.Get(paper.from);
                        if (otherPlayer != null)
                            otherPlayer.card.again = true;
                    }
                }
            }

            while (check == null && inbox.Count > 0)
            {
                open = inbox[0];
                inbox.RemoveAt(0);
                check = Check(open);
            }
        }

        static Task<bool> Check(Paper paper)
        {
            var decodeSignature = BanList.DecodeSignature(paper.g);
            if (decodeSignature == null)
                return null;
            if (paper.kind == 0)
            {
                if (StampOf(paper.t) <= stamp && !(GameOwner.IsThisDevice && paper.from == -1 && paper.t != text))
                    return null;
                var bytes = Encoding.UTF8.GetBytes(HeadR + paper.t);
                var o = GameOwner.Open;
                return Task.Run(() => SignatureCheck.Check(o, bytes, decodeSignature));
            }

            var note = ReadNote(paper.t);
            if (note == null || note.room != paper.kind - 1 || !News(note, paper.from))
                return null;
            paper.q = note;
            note.whole = paper.t + "\n" + paper.g;
            note.open = slot[note.room].open;
            bool free = slot[note.room].state == 1;
            byte[] c = Cert(note);
            byte[] m = Encoding.UTF8.GetBytes(HeadN + paper.t);
            return Task.Run(() => (!free || SignatureCheck.Check(SignatureCheck.UnHex(note.open), c, SignatureCheck.UnHex(note.cert)))
                && SignatureCheck.Check(SignatureCheck.UnHex(note.publicKey), m, decodeSignature));
        }

        static bool Fits(Note note)
        {
            var s = slot[note.room];
            return note.generation == s.generation
                && (s.state == 2 ? note.publicKey == s.publicKey : s.state == 1 && (note.open == "" || note.open == s.open));
        }

        /// <summary>From the moderator of today, and newer than what we have? While a code is still fresh, only the shelf itself may name somebody else.</summary>
        static bool News(Note roomNote, int from)
        {
            if (!Fits(roomNote) || roomNote.stamp > Math.Max(BanList.CurrentTime, stamp) + 172800)
                return false;
            var o = note[roomNote.room];
            return o == null
                || (o.publicKey == roomNote.publicKey ? roomNote.stamp > o.stamp : from == -1 && slot[roomNote.room].state == 1);
        }

        static void UseRoster(string t, string g, int from, bool all = false)
        {
            if (!ReadRoster(t, out long seconds, out var messages, out var slots))
                return;
            // the owner has two headsets: whatever the other one did counts too, whichever of them was later
            if (GameOwner.IsThisDevice)
            {
                bool old = seconds <= stamp;
                var roomSlots = old ? slots : slot;
                var y = old ? slot : slots;
                for (int i = 0; i < Rooms; i++)
                {
                    if (Beats(roomSlots[i], y[i]) && !Beats(want[i], roomSlots[i]))
                        want[i] = roomSlots[i];
                }

                // a full list has let its oldest marks go. Wishing for them again would never end
                var known = old ? safe : messages;
                foreach (var key in old ? messages : safe)
                {
                    if (known.Count < MaxSafe && !known.Contains(key) && !wish.Contains(key))
                        wish.Add(key);
                }
            }

            if (seconds <= stamp)
                return;
            stamp = seconds;
            text = t;
            signature = g;
            safe = messages;
            slot = slots;
            blank = false;
            for (int i = 0; i < Rooms; i++)
            {
                if (note[i] != null && !Fits(note[i]))
                    note[i] = null;
            }

            changes++;
            BanList.changes++;
            if (GameManager.testing)
                TestSettings.Log("STAFF roster from " + from + ", " + Array.FindAll(slots, roomSlot => roomSlot.state == 2).Length
                    + " rooms taken, " + messages.Count + " safe marks");
            if (IsThisDevice
                && (slot[Mine].generation > myKeys.generation || slot[Mine].generation == myKeys.generation && slot[Mine].state == 2
                && slot[Mine].publicKey != myKeys.publicKey))
                Lost();
            if (from != -2)
            {
                Keep();
                if (!all)
                    Pass(0, from);
            }

            Rights();
            Tidy();
            BanList.Enforce();
        }

        static void UseNote(Note roomNote, int from, bool all = false)
        {
            if (!News(roomNote, from))
                return;
            note[roomNote.room] = roomNote;
            changes++;
            BanList.changes++;
            if (GameManager.testing)
                TestSettings.Log("STAFF room " + (roomNote.room + 1) + " says '" + roomNote.sign + "' with "
                    + roomNote.bans.FindAll(entry => entry.IsActive).Count + " bans, from " + from);
            if (from != -2)
            {
                Keep();
                if (!all && from != -4)
                    Pass(roomNote.room + 1, from);
            }

            if (Mine == roomNote.room && myKeys.publicKey != roomNote.publicKey)
                Lost();
            else if (Mine == roomNote.room && from != -3)
                Fill();
            if (GameOwner.IsThisDevice && from >= 0 && slot[roomNote.room].state == 1)
                lookAt = 0;
            Rights();
            BanList.Enforce();
        }

        static void Lost()
        {
            LeaveTeam();
            GameMenus.Toast("YOUR ROOM WAS TAKEN BACK", "You are not a moderator any more", 5, new Color(1, .75f, .5f));
            SoundPlayer.PlayUi("deny");
        }

        // ---------- our own memory, and the shelves online
        static string File_ => System.IO.Path.Combine(SaveSystem.Folder, "mods.txt");

        static void Keep()
        {
            try
            {
                var output = new StringBuilder(Whole);
                foreach (var roomNote in note)
                {
                    if (roomNote != null)
                        output.Append('\n').Append(roomNote.whole);
                }

                System.IO.Directory.CreateDirectory(SaveSystem.Folder);
                System.IO.File.WriteAllText(File_, output.ToString());
            }
            catch (Exception error)
            {
                Debug.Log("Moderator list: " + error.Message);
            }
        }

        public static void Load()
        {
            slot = Blank();
            safe = new List<string>();
            stamp = 0;
            text = signature = state = mySign = "";
            saved = kept = long.MaxValue;
            check = null;
            signing = null;
            writing = null;
            opening = null;
            busy = making = blank = dirty = storing = removing = false;
            lookAt = tryAt = makeAt = storeAt = tryTill = waitTill = slowAt = heardAt = 0;
            helloAt = -1;
            wrong = crowd = 0;
            wasOwner = false;
            inbox.Clear();
            mine.Clear();
            devs.Clear();
            home.Clear();
            wish.Clear();
            trash.Clear();
            proofs.Clear();
            tests.Clear();
            for (int i = 0; i < Rooms; i++)
            {
                note[i] = null;
                want[i] = null;
                boxes[i] = null;
                codes[i] = codeOf[i] = null;
                openAt[i] = 0;
                onShelf[i] = "";
            }

            ForgetKeptRoom();
            LoadMe();
            changes++;
            try
            {
                if (System.IO.File.Exists(File_))
                {
                    var parts = System.IO.File.ReadAllText(File_).Split('\n');
                    if (parts.Length > 1)
                        Offer(0, parts[0] + "\n" + parts[1], -2);
                    for (int i = 2; i + 1 < parts.Length; i += 2)
                    {
                        var roomNote = ReadNote(parts[i]);
                        if (roomNote != null)
                            Offer(roomNote.room + 1, parts[i] + "\n" + parts[i + 1], -2);
                    }
                }
            }
            catch (Exception error)
            {
                Debug.Log("Moderator list: " + error.Message);
            }
        }

        /// <summary>The roster just came from the internet. Looks onto the shelves of the rooms too, all at once, and waits until everything is checked.</summary>
        internal static IEnumerator Look(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                blank = stamp == 0;
                saved = 0;
            }
            else
            {
                saved = StampOf(value);
                Offer(0, value, -1);
                yield return Quiet(4);
            }

            float now = Time.unscaledTime;
            int left = 0;
            for (int i = 0; i < Rooms; i++)
            {
                if (slot[i].state == 0 || !Claimed(i) && !GameOwner.IsThisDevice && now < openAt[i])
                    continue;
                openAt[i] = now + 1200;
                left++;
                GameManager.Instance.StartCoroutine(Shelf(i, () => left--));
            }

            while (left > 0 && Time.unscaledTime < now + 6)
                yield return null;
            yield return Quiet(4);
            RecognizeMe();
            if (GameOwner.IsThisDevice)
            {
                for (int i = 0; i < Rooms; i++)
                {
                    var s = slot[i];
                    var roomNote = note[i];
                    if (s.state != 1 || roomNote == null || onShelf[i] != roomNote.publicKey)
                        continue;
                    want[i] = new RoomSlot
                    {
                        generation = s.generation, state = 2, shelf = s.shelf, open = s.open, vault = s.vault, code = s.code,
                        publicKey = roomNote.publicKey, mark = roomNote.mark, device = roomNote.device
                    };
                    if (GameManager.testing)
                        TestSettings.Log("STAFF room " + (i + 1) + " was claimed, I write it down");
                }
            }
        }

        static IEnumerator Shelf(int i, Action done)
        {
            var s = slot[i];
            string[] values = null;
            yield return OnlineLobby.Take(s.shelf, (parts, line) => values = parts, "room");
            if (values != null && slot[i].shelf == s.shelf)
            {
                var note = BanList.Split(values[0], out var text, out _) ? ReadNote(text) : null;
                onShelf[i] = note?.publicKey ?? "";
                if (i == Mine)
                    kept = note != null && note.publicKey == myKeys.publicKey ? note.stamp : 0;
                if (note != null)
                    Offer(i + 1, values[0], -1);
            }

            done();
        }

        // ---------- handing the newest papers to each other
        enum Sub : byte
        {
            Claim,
            Ask,
            Proof,
            Sure,
            Dev,
            Have,
            Want,
            Paper,
            Home,
            Badge,
            Invite,
            Yes,
            No,
            Room
        }

    }
}
