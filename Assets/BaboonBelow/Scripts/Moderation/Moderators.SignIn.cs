using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>How a moderator gets a room with a one-time code.</summary>
    public static partial class Moderators
    {
        /// <summary>A code counts once. The first claim that lies on the room's shelf wins, and the service only lets one of two people write it.</summary>
        static IEnumerator Claim_(int row, string code, Action<string> say)
        {
            var run = Task.Run(() => Derive(code));
            string problem = null;
            yield return OnlineLobby.Ready(other => problem = other);
            if (problem != null)
            {
                say(problem);
                yield break;
            }

            string[] values = null;
            string wl = null;
            yield return OnlineLobby.Take(GameOwner.Board, (parts, line) => values = parts, "mods");
            if (values == null)
            {
                say(OnlineLobby.NoNet);
                yield break;
            }

            Offer(0, values[0], -1);
            yield return Quiet(8);
            while (!run.IsCompleted)
                yield return null;
            if (run.IsFaulted || stamp == 0)
            {
                say("The moderator rooms are not open yet");
                yield break;
            }

            byte[] bytes = run.Result[0];
            byte[] cb = run.Result[1];
            string open = SignatureCheck.ToHex(run.Result[2]);
            int j = Array.FindIndex(slot, roomSlot => roomSlot.open == open);
            if (j < 0)
            {
                if (++wrong >= 5)
                    waitTill = Time.unscaledTime + Mathf.Min(300, 30 * (wrong - 4));
                say("That code is wrong");
                yield break;
            }

            if (j != row)
            {
                say("That code belongs to room " + (j + 1));
                yield break;
            }

            wrong = 0;
            // was somebody here before me?
            var s = slot[row];
            string unlock = SignatureCheck.Unlock(cb, Vault(row, s.generation), s.vault);
            if (unlock == null)
            {
                say("This room does not open right now. Ask the owner");
                yield break;
            }

            values = null;
            yield return OnlineLobby.Take(s.shelf, (parts, line) =>
            {
                values = parts;
                wl = line;
            }, "room");
            if (values == null)
            {
                say(OnlineLobby.NoNet);
                yield break;
            }

            if (values[0].StartsWith("BR1|"))
            {
                Offer(row + 1, values[0], -1);
                yield return Quiet(8);
            }

            if (slot[row].generation != s.generation)
            {
                say("The owner just changed this room. Ask for the new code");
                yield break;
            }

            var keys = myKeys != null && !myKeys.sure && myKeys.room == row && myKeys.generation == s.generation ? myKeys : null;
            if (Claimed(row) && (keys == null || keys.publicKey != RoomKey(row)))
            {
                say("This code was already used");
                yield break;
            }

            bool back = Claimed(row);
            if (!back)
            {
                keys ??= new Keys
                {
                    room = row,
                    generation = s.generation,
                    secretBox = cb,
                    token = unlock,
                    seed = Fresh32(),
                    mark = BanList.Mark(SaveSystem.Data.uid),
                    device = BanList.Device
                };
                var roomNote = new Note
                {
                    room = row,
                    generation = s.generation,
                    stamp = Math.Max(BanList.CurrentTime, 1),
                    sign = FriendsManager.Clean(SaveSystem.Data.name),
                    mark = keys.mark,
                    device = keys.device
                };
                var task = Task.Run(() =>
                {
                    keys.publicKey = roomNote.publicKey = SignatureCheck.ToHex(SignatureCheck.Public(keys.seed));
                    keys.cert = roomNote.cert = SignatureCheck.ToHex(SignatureCheck.Sign(bytes, Cert(roomNote)));
                    Seal(roomNote, keys.seed);
                });
                while (!task.IsCompleted)
                    yield return null;
                if (task.IsFaulted)
                {
                    say("That did not work. Please try again");
                    yield break;
                }

                // if the answer gets lost on the way, the same code still works on this headset
                myKeys = keys;
                KeepMe();
                long a = 0;
                yield return OnlineLobby.Store(unlock, s.shelf, "room", roomNote.whole, wl, x => a = x);
                if (a == 409)
                {
                    myKeys = null;
                    Forget();
                    say("This code was already used");
                    yield break;
                }

                if (a < 200 || a >= 300)
                {
                    say(a == 0 ? OnlineLobby.NoNet : "The online service does not answer right now");
                    yield break;
                }

                values = null;
                yield return OnlineLobby.Take(s.shelf, (parts, line) => values = parts, "room");
                if (values == null)
                {
                    say(OnlineLobby.NoNet);
                    yield break;
                }

                if (values[0] != roomNote.whole)
                {
                    say("This code was already used");
                    yield break;
                }

                UseNote(roomNote, -4);
            }

            myKeys = keys;
            keys.sure = true;
            Mine = row;
            KeepMe();
            if (SaveSystem.Data.friends.blocked.RemoveAll(person => IsOwner(person.uid)) > 0)
                SaveSystem.Dirty();
            Fill();
            if (note[row] != null)
            {
                kept = note[row].stamp;
                Pass(row + 1, -3);
            }

            helloAt = Time.unscaledTime;
            state = "Saved online. Every game knows it";
            changes++;
            say(null);
        }

        static byte[] Fresh32()
        {
            var bytes = new byte[32];
            Buffer.BlockCopy(SignatureCheck.Fresh(), 0, bytes, 0, 16);
            Buffer.BlockCopy(SignatureCheck.Fresh(), 0, bytes, 16, 16);
            return bytes;
        }

        static void KeepMe()
        {
            try
            {
                System.IO.Directory.CreateDirectory(SaveSystem.Folder);
                System.IO.File.WriteAllText(MyFile,
                    string.Join("\n", myKeys.room, myKeys.generation, SignatureCheck.ToHex(myKeys.seed),
                    SignatureCheck.ToHex(myKeys.secretBox), myKeys.token, myKeys.publicKey, myKeys.mark, myKeys.device, myKeys.cert,
                    myKeys.sure ? "mine" : "trying"));
            }
            catch (Exception error)
            {
                Debug.Log("Moderator file: " + error.Message);
            }
        }

        static void Forget()
        {
            try
            {
                if (System.IO.File.Exists(MyFile))
                    System.IO.File.Delete(MyFile);
            }
            catch (Exception error)
            {
                Debug.Log("Moderator file: " + error.Message);
            }
        }

        static void LoadMe()
        {
            myKeys = null;
            Mine = -1;
            try
            {
                if (!System.IO.File.Exists(MyFile))
                    return;
                var parts = System.IO.File.ReadAllText(MyFile).Split('\n');
                if (parts.Length < 10)
                    return;
                myKeys = new Keys
                {
                    room = Mathf.Clamp(int.Parse(parts[0]), 0, Rooms - 1),
                    generation = int.Parse(parts[1]),
                    seed = SignatureCheck.UnHex(parts[2]),
                    secretBox = SignatureCheck.UnHex(parts[3]),
                    token = parts[4],
                    publicKey = parts[5],
                    mark = parts[6],
                    device = parts[7],
                    cert = parts[8],
                    sure = parts[9].Trim() == "mine"
                };
                if (myKeys.seed?.Length != 32 || myKeys.secretBox == null)
                    myKeys = null;
                else if (myKeys.sure)
                    Mine = myKeys.room;
            }
            catch (Exception error)
            {
                myKeys = null;
                Debug.Log("Moderator file: " + error.Message);
            }
        }

    }
}
