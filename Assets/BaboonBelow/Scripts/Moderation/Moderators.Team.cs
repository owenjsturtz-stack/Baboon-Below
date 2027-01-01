using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>What the owner and the moderators can change.</summary>
    public static partial class Moderators
    {
        /// <summary>Never the owner, never another moderator, never yourself.</summary>
        public static bool MayTouch(Player player) => IsThisDevice && player != null && !player.local && !player.owner && player.staff < 0
            && !Guard(BanList.Mark(player.uid));
        /// <summary>Sends somebody home for ten minutes. The host does it, after checking who asks.</summary>
        public static void Home(Player player)
        {
            if (MayTouch(player) && MultiplayerManager.Online)
                MultiplayerManager.SendToAll(NewMessage(Everyone, Sub.Home).Byte(player.id));
        }

        /// <summary>Bans somebody for some seconds, or forever with 0.</summary>
        public static void Ban(string uid, string name, long secs, int why)
        {
            if (!IsThisDevice || note[Mine] == null || string.IsNullOrEmpty(uid) || uid == SaveSystem.Data.uid
                || Player.All.Exists(player => player.uid == uid && (player.owner || player.staff >= 0)))
                return;
            string first = BanList.Mark(uid);
            if (Guard(first))
                return;
            if (!devs.TryGetValue(uid, out var d) || Guard(d))
                d = "";
            long time = BanList.CurrentTime;
            var otherEntry = BanList.list.Find(entry => entry.playerMark == first);
            if (otherEntry != null)
                time = Math.Max(time, otherEntry.since + 1);
            mine.RemoveAll(entry => entry.playerMark == first);
            mine.Insert(0, new BanList.Entry { playerMark = first, headsetMark = d, sealedName = FriendsManager.Clean(name),
                until = secs <= 0 ? 0 : BanList.CurrentTime + secs, since = time, reason = Mathf.Clamp(why, 0, BanList.Reasons.Length - 1),
                byRoom = Mine, plain = true });
            if (mine.Count > Most)
                mine.RemoveRange(Most, mine.Count - Most);
            Change();
        }

        /// <summary>Takes one of my own bans back.</summary>
        public static void Lift(BanList.Entry entry)
        {
            if (IsThisDevice && entry != null && note[Mine] != null
                && mine.RemoveAll(otherEntry => otherEntry.playerMark == entry.playerMark) > 0)
                Change();
        }

        /// <summary>Changes the sign above my own door.</summary>
        public static void Rename(string text, Action<string> done)
        {
            string problem = !IsThisDevice ? "This is not your room" : string.IsNullOrWhiteSpace(text) ? "Write a name first"
                : CodeWords.IsBadWord(text) ? "Please choose a different name" : note[Mine] == null ? "One moment, please try again" : null;
            if (problem == null)
            {
                mySign = FriendsManager.Clean(text);
                Change();
            }

            done?.Invoke(problem);
        }

        /// <summary>Gives the room up on this headset. The code is used, so coming back needs a new one from the owner.</summary>
        public static void LogOut()
        {
            if (!IsThisDevice)
                return;
            LeaveTeam();
            GameMenus.Toast("LOGGED OUT", "This headset has no moderator powers any more", 4, new Color(1, .75f, .5f));
        }

        static void LeaveTeam()
        {
            Mine = -1;
            myKeys = null;
            Forget();
            mine.Clear();
            devs.Clear();
            dirty = false;
            state = "";
            changes++;
            if (MultiplayerManager.Online)
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Claim).Byte(0).Short(0).Byte(SaveSystem.Data.badge));
        }

        static void Change()
        {
            dirty = true;
            storeAt = 0;
            changes++;
            BanList.changes++;
        }

        /// <summary>My own list, out of what I signed myself.</summary>
        static void Fill()
        {
            if (!IsThisDevice || note[Mine] == null || myKeys == null || note[Mine].publicKey != myKeys.publicKey)
                return;
            var roomNote = note[Mine];
            mySign = roomNote.sign;
            mine.Clear();
            foreach (var entry in roomNote.bans)
                mine.Add(new BanList.Entry { playerMark = entry.playerMark, headsetMark = entry.headsetMark,
                    sealedName = FriendsManager.Clean(SignatureCheck.Unlock(myKeys.secretBox, "n" + entry.playerMark,
                    entry.sealedName) ?? "Baboon"), until = entry.until, since = entry.since, reason = entry.reason, byRoom = Mine,
                    plain = true });
            Tidy();
        }

        /// <summary>What is over, or what the owner has decided differently, leaves my list.</summary>
        internal static void Tidy()
        {
            if (mine.Count > 0 && mine.RemoveAll(entry => !Counts(entry)) > 0)
                changes++;
        }

        /// <summary>Signs what changed, shows it to everybody here and puts it on the shelf.</summary>
        static void Work(float now)
        {
            if (dirty && writing == null && note[Mine] != null)
            {
                dirty = false;
                var keys = myKeys;
                var roomNote = new Note
                {
                    room = keys.room,
                    generation = keys.generation,
                    stamp = Math.Max(BanList.CurrentTime, note[Mine].stamp + 1),
                    sign = mySign,
                    publicKey = keys.publicKey,
                    mark = keys.mark,
                    device = keys.device,
                    cert = keys.cert
                };
                foreach (var entry in mine)
                {
                    if (entry.IsActive)
                        roomNote.bans.Add(new BanList.Entry { playerMark = entry.playerMark, headsetMark = entry.headsetMark,
                            sealedName = SignatureCheck.Lock(keys.secretBox, "n" + entry.playerMark, entry.sealedName), until = entry.until,
                            since = entry.since, reason = entry.reason, byRoom = Mine });
                }

                writing = Task.Run(() =>
                {
                    Seal(roomNote, keys.seed);
                    return roomNote;
                });
            }

            if (note[Mine] == null || storing || writing != null || dirty)
                return;
            if (note[Mine].stamp > kept && now > storeAt)
            {
                if (!OnlineLobby.Allowed)
                {
                    state = "Only on this headset. Turn on online play first";
                }
                else
                {
                    storeAt = now + 25;
                    GameManager.Instance.StartCoroutine(Store_());
                }
            }
        }

        static IEnumerator Store_()
        {
            storing = true;
            Tell("Saving online...");
            var roomNote = note[Mine];
            long c = 0;
            yield return OnlineLobby.Store(myKeys.token, slot[roomNote.room].shelf, "room", roomNote.whole, null, x => c = x);
            storing = false;
            if (!IsThisDevice)
                yield break;
            if (c >= 200 && c < 300)
            {
                kept = roomNote.stamp;
                Tell("Saved online. Every game knows it");
            }
            else
            {
                Tell(c == 0 ? "No internet. I will try again" : "Online saving did not work (" + c + "). I will try again");
                if (c == 401 || c == 403 || c == 404)
                    lookAt = 0;
            }

            if (GameManager.testing)
                TestSettings.Log("STAFF note online " + c);
        }

        static void Tell(string text)
        {
            if (state != text)
            {
                state = text;
                changes++;
            }
        }

        /// <summary>Shows or hides my badge and tells the others. For the owner and for moderators.</summary>
        public static void Badge(bool on)
        {
            SaveSystem.Data.badge = on;
            SaveSystem.Dirty();
            changes++;
            if (MultiplayerManager.Online && !MultiplayerManager.joining)
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Badge).Byte(on));
        }

    }
}
