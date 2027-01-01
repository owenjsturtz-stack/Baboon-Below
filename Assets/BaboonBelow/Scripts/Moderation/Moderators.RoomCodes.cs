using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>New codes for the five rooms, and removing a moderator.</summary>
    public static partial class Moderators
    {
        static string Secret(int row)
        {
            var s = slot[row];
            if (codeOf[row] != s.code)
            {
                codeOf[row] = s.code;
                codes[row] = GameOwner.vaultKey == null || s.code == "" ? null
                    : SignatureCheck.Unlock(GameOwner.vaultKey, Label(row, s), s.code);
                boxes[row] = null;
            }

            return codes[row];
        }

        /// <summary>The code of a room nobody has claimed yet. Empty for everybody but the owner, and for a moment after a room was taken away.</summary>
        public static string Code(int row)
        {
            if (!GameOwner.IsThisDevice || Claimed(row) || slot[row].state != 1)
                return "";
            var code = Secret(row);
            return code == null || code.Length != CodeLength ? "" : code.Substring(0, 4) + "-" + code.Substring(4, 4) + "-"
                + code.Substring(8);
        }

        /// <summary>Takes a room away from its moderator and makes a new code for it. It counts at once for everybody in this game, for all others as soon as they look online.</summary>
        public static void Remove(int row, bool undoBans, Action<string> done)
        {
            string problem = !GameOwner.IsThisDevice ? "Only the owner can do that" : row < 0 || row >= Rooms ? "There is no such room"
                : stamp == 0 ? "I have not seen the moderators yet. Turn on online play" : removing ? "One moment, please" : null;
            if (problem != null)
            {
                done?.Invoke(problem);
                return;
            }

            GameManager.Instance.StartCoroutine(Remove_(row, undoBans, done));
        }

        static IEnumerator Remove_(int row, bool undo, Action<string> done)
        {
            removing = true;
            Tell("One moment...");
            var s = slot[row];
            string code = Secret(row);
            string tk = null;
            // the moderator may have banned somebody a moment ago
            if (!undo && OnlineLobby.Allowed && Claimed(row) && !Player.All.Exists(player => player.staff == row))
            {
                string[] values = null;
                yield return OnlineLobby.Take(s.shelf, (parts, line) => values = parts, "room");
                if (values != null && values[0].StartsWith("BR1|"))
                {
                    Offer(row + 1, values[0], -1);
                    yield return Quiet(5);
                }
            }

            if (code != null)
            {
                var run = Task.Run(() => Derive(code));
                while (!run.IsCompleted)
                    yield return null;
                if (!run.IsFaulted)
                {
                    boxes[row] = run.Result[1];
                    tk = SignatureCheck.Unlock(boxes[row], Vault(row, s.generation), s.vault);
                }
            }

            if (!undo && note[row] != null)
            {
                foreach (var entry in note[row].bans)
                {
                    if (Counts(entry))
                        BanList.Adopt(entry);
                }
            }

            want[row] = new RoomSlot { generation = slot[row].generation + 1 };
            int g = want[row].generation;
            float till = Time.unscaledTime + 10;
            while (GameOwner.IsThisDevice && slot[row].generation < g && Time.unscaledTime < till)
                yield return null;
            removing = false;
            bool ok = slot[row].generation >= g;
            if (ok && tk != null)
                trash.Add(tk);
            makeAt = tryAt = 0;
            Tell(ok ? OnlineLobby.Allowed ? "Making a new code..." : "The new code comes when online play is on"
                : "That did not work. Please try again");
            if (GameManager.testing)
                TestSettings.Log("STAFF room " + (row + 1) + " taken away: " + ok);
            done?.Invoke(ok ? null : "That did not work. Please try again");
        }

        static bool Beats(RoomSlot roomSlot, RoomSlot b) => roomSlot != null
            && (roomSlot.generation > b.generation || roomSlot.generation == b.generation && roomSlot.state > b.state);
        static bool Wanted
        {
            get
            {
                for (int i = 0; i < Rooms; i++)
                {
                    if (Beats(want[i], slot[i]))
                        return true;
                }

                foreach (var message in wish)
                {
                    if (!safe.Contains(message))
                        return true;
                }

                return false;
            }
        }

        /// <summary>What the owner's game takes care of: its own marks, new claims, new codes, and that the newest roster lies online.</summary>
        static void Duty(float now)
        {
            if (OnlineLobby.Allowed && now > lookAt && !busy)
            {
                bool open = stamp == 0;
                for (int i = 0; i < Rooms; i++)
                    open |= slot[i].state == 1;
                lookAt = now + (open ? 90 : 300);
                GameManager.Instance.StartCoroutine(BanList.Renew());
            }

            if (stamp == 0 && !blank)
                return;
            string first = BanList.Mark(SaveSystem.Data.uid);
            string device = BanList.Device;
            if (first != "" && !safe.Contains(first) && !wish.Contains(first))
                wish.Add(first);
            if (device != "" && !safe.Contains(device) && !wish.Contains(device))
                wish.Add(device);
            // this headset was banned before the owner logged in here
            foreach (var entry in BanList.list)
            {
                if (entry.IsActive && (entry.playerMark == first || device != "" && entry.headsetMark == device))
                {
                    BanList.Lift(entry);
                    break;
                }
            }

            if (signing == null && Wanted)
            {
                var slots = new RoomSlot[Rooms];
                for (int i = 0; i < Rooms; i++)
                {
                    slots[i] = Beats(want[i], slot[i]) ? want[i] : slot[i];
                    want[i] = null;
                }

                var messages = new List<string>(safe);
                foreach (var other in wish)
                {
                    if (!messages.Contains(other))
                        messages.Add(other);
                }

                wish.Clear();
                if (messages.Count > MaxSafe)
                    messages.RemoveRange(0, messages.Count - MaxSafe);
                signText = Compose(slots, messages, Math.Max(BanList.CurrentTime, Math.Max(stamp, saved == long.MaxValue ? 0 : saved) + 1));
                var bytes = Encoding.UTF8.GetBytes(HeadR + signText);
                var key = GameOwner.Seed;
                signing = Task.Run(() => Convert.ToBase64String(SignatureCheck.Sign(key, bytes)));
            }

            for (int i = 0; i < Rooms; i++)
            {
                if (boxes[i] == null && opening == null && note[i] != null && note[i].bans.Count > 0 && Secret(i) != null)
                {
                    string code = codes[i];
                    int count = i;
                    opening = Task.Run(() => (count, Derive(code)[1]));
                }
            }

            if (!OnlineLobby.Allowed)
            {
                if (stamp > saved || saved == long.MaxValue)
                    state = "Turn on online play, so that every game hears about it";
                return;
            }

            if (busy || signing != null || Wanted)
                return;
            if (stamp > saved && now > tryAt)
            {
                tryAt = now + 25;
                GameManager.Instance.StartCoroutine(Upload());
                return;
            }

            if (!making && now > makeAt)
            {
                for (int i = 0; i < Rooms; i++)
                {
                    if (slot[i].state == 0)
                    {
                        makeAt = now + 30;
                        GameManager.Instance.StartCoroutine(NewCode(i));
                        return;
                    }
                }
            }

            if (stamp == saved && trash.Count > 0)
            {
                string text = trash[0];
                trash.RemoveAt(0);
                GameManager.Instance.StartCoroutine(OnlineLobby.Drop(text));
            }
        }

        /// <summary>Puts the roster online. If my other headset changed it in the meantime, both changes count.</summary>
        static IEnumerator Upload()
        {
            busy = true;
            try
            {
                Tell("Saving online...");
                string[] values = null;
                string wl = null;
                yield return OnlineLobby.Take(GameOwner.Board, (parts, line) =>
                {
                    values = parts;
                    wl = line;
                }, "mods");
                if (values == null)
                {
                    Tell("No internet. I will try again");
                    yield break;
                }

                saved = StampOf(values[0]);
                if (values[0] != "" && values[0] != Whole)
                {
                    Offer(0, values[0], -1);
                    yield return Quiet(8);
                    if (Wanted || StampOf(values[0]) >= stamp)
                    {
                        tryAt = 0;
                        yield break;
                    }
                }

                yield return BanList.OpenShelf();
                if (BanList.session == null)
                {
                    Tell("The online list does not open. I will try again");
                    yield break;
                }

                long seconds = stamp;
                long c = 0;
                yield return OnlineLobby.Store(BanList.session, GameOwner.Board, "mods", Whole, wl, x => c = x);
                if (c >= 200 && c < 300)
                {
                    saved = seconds;
                    Tell("Saved online. Every game knows it");
                }
                else if (c == 409)
                {
                    tryAt = Time.unscaledTime + 1;
                }
                else
                {
                    Tell(c == 0 ? "No internet. I will try again" : "Online saving did not work (" + c + "). I will try again");
                    if (c == 401 || c == 403)
                        BanList.session = null;
                }

                if (GameManager.testing)
                    TestSettings.Log("STAFF roster online " + c);
            }
            finally
            {
                busy = false;
            }
        }

        /// <summary>A free room gets its own place online and a code that only the owner can read.</summary>
        static IEnumerator NewCode(int i)
        {
            making = true;
            try
            {
                int g = slot[i].generation;
                string id = null;
                string tk = null;
                yield return OnlineLobby.NewShelf((other, y) =>
                {
                    id = other;
                    tk = y;
                });
                if (id == null)
                {
                    Tell("No internet. The new code comes later");
                    yield break;
                }

                var fresh = SignatureCheck.Fresh();
                var output = new StringBuilder();
                for (int k = 0; k < CodeLength; k++)
                    output.Append(GameOwner.CodeLetters[fresh[k] & 31]);
                string c = output.ToString();
                var run = Task.Run(() => Derive(c));
                while (!run.IsCompleted)
                    yield return null;
                if (run.IsFaulted || !GameOwner.IsThisDevice || slot[i].generation != g || slot[i].state != 0)
                    yield break;
                var roomSlot = new RoomSlot
                {
                    generation = g,
                    state = 1,
                    shelf = id,
                    open = SignatureCheck.ToHex(run.Result[2]),
                    vault = SignatureCheck.Lock(run.Result[1], Vault(i, g), tk)
                };
                roomSlot.code = SignatureCheck.Lock(GameOwner.vaultKey, Label(i, roomSlot), c);
                want[i] = roomSlot;
                if (GameManager.testing)
                    TestSettings.Log("STAFF room " + (i + 1) + " has a new code");
            }
            finally
            {
                making = false;
            }
        }
    }
}
