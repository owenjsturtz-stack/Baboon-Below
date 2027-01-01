using System;
using System.Collections;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// A moderator stays a moderator, also when the game was deleted and installed again. A locked copy of the room's key lies on the shelf of
    /// the room, and only the Meta account that locked it can open it.
    /// </summary>
    public static partial class Moderators
    {
        const string KeptKey = "keep";
        const string NothingKept = "-";
        const float KeepPause = 60;
        const float SecretPatience = 20;
        static bool keepingRoom, roomIsKept;
        static float keepRoomAt;
        static readonly bool[] askedFor = new bool[Rooms];

        static string Locker(int row, int generation) => "room keep|" + (row + 1) + "|" + generation;

        static void ForgetKeptRoom()
        {
            keepingRoom = roomIsKept = false;
            keepRoomAt = 0;
            Array.Clear(askedFor, 0, Rooms);
            given = received = null;
        }

        /// <summary>I am a moderator and online: makes sure that the locked copy for this account exists.</summary>
        static void KeepRoom(float now)
        {
            if (roomIsKept || keepingRoom || now < keepRoomAt || myKeys == null || !myKeys.sure || !OnlineLobby.Allowed || stamp == 0
                || !MetaProfile.Exists || MetaProfile.Secret == null)
                return;
            keepRoomAt = now + KeepPause;
            GameManager.Instance.StartCoroutine(KeepRoom_());
        }

        static IEnumerator KeepRoom_()
        {
            keepingRoom = true;
            var keys = myKeys;
            string shelf = slot[keys.room].shelf;
            string name = Locker(keys.room, keys.generation);
            string[] values = null;
            bool ok = false;
            yield return OnlineLobby.Take(shelf, (parts, line) => values = parts, KeptKey);
            if (values != null)
            {
                ok = SignatureCheck.Unlock(MetaProfile.Secret, name, values[0]) == AsText(keys);
                if (!ok && myKeys == keys)
                    yield return OnlineLobby.Store(keys.token, shelf, KeptKey, SignatureCheck.Lock(MetaProfile.Secret, name, AsText(keys)), null,
                        answer => ok = answer >= 200 && answer < 300);
            }

            keepingRoom = false;
            if (myKeys != keys)
                yield break;
            roomIsKept = ok;
            if (ok && !SaveSystem.Data.roomKept)
            {
                SaveSystem.Data.roomKept = true;
                SaveSystem.Dirty();
            }

            if (GameManager.testing)
                TestSettings.Log("STAFF my room is kept online: " + ok);
        }

        // ---------- being recognized again
        static bool IsMyRoom(int row) => BelongsTo(row, BanList.Device);

        static bool BelongsTo(int row, string device) => device != "" && slot[row].state != 0 && Claimed(row)
            && (slot[row].state == 2 ? slot[row].device : note[row].device) == device;

        /// <summary>The papers just came in. Do they give this account a right that this installation does not know about?</summary>
        static void RecognizeMe()
        {
            if (!MetaProfile.Exists || GameOwner.IsThisDevice || pretend)
                return;
            if (safe.Contains(BanList.Device))
            {
                GameOwner.RecognizeOnce();
                return;
            }

            for (int i = 0; i < Rooms && !IsThisDevice; i++)
            {
                if (!askedFor[i] && IsMyRoom(i))
                    GameManager.Instance.StartCoroutine(TakeBack(i, null));
            }
        }

        /// <summary>Somebody puts a hand on the plate next to a door: does this room belong to their Meta account?</summary>
        public static void Recognize(int row, Action<bool> done)
        {
            if (IsThisDevice || !IsMyRoom(row) || !MetaProfile.Exists)
                done(Mine == row);
            else
                GameManager.Instance.StartCoroutine(TakeBack(row, done));
        }

        static IEnumerator TakeBack(int row, Action<bool> done)
        {
            askedFor[row] = true;
            float till = Time.unscaledTime + SecretPatience;
            while (MetaProfile.Secret == null && Time.unscaledTime < till)
                yield return null;
            var room = slot[row];
            string[] values = null;
            if (MetaProfile.Secret != null)
                yield return OnlineLobby.Take(room.shelf, (parts, line) => values = parts, KeptKey);
            var keys = values == null ? null : FromText(SignatureCheck.Unlock(MetaProfile.Secret, Locker(row, room.generation), values[0]));
            bool ok = keys != null && keys.sure && keys.room == row && keys.generation == slot[row].generation && keys.publicKey == RoomKey(row)
                && !IsThisDevice && !GameOwner.IsThisDevice;
            if (GameManager.testing)
                TestSettings.Log("STAFF is room " + (row + 1) + " mine? " + (ok ? "yes, I have it back" : "no"));
            if (ok)
            {
                myKeys = keys;
                Mine = row;
                roomIsKept = true;
                SaveSystem.Data.roomKept = true;
                SaveSystem.Dirty();
                KeepMe();
                Fill();
                kept = note[row]?.stamp ?? long.MaxValue;
                helloAt = Time.unscaledTime;
                state = "Saved online. Every game knows it";
                changes++;
                GameMenus.Toast("WELCOME BACK!", "You are a moderator. Room " + (row + 1) + " is yours", 5, new Color(.7f, .86f, 1));
                SoundPlayer.PlayUi("levelup", .6f);
            }

            done?.Invoke(ok);
        }

        // ---------- logging out
        /// <summary>The copy online has to go first. Otherwise the game would recognize this account again.</summary>
        static IEnumerator LogOut_()
        {
            long answer = 0;
            var keys = myKeys;
            yield return OnlineLobby.Store(keys.token, slot[keys.room].shelf, KeptKey, NothingKept, null, x => answer = x);
            if (myKeys != keys)
                yield break;
            bool gone = answer >= 200 && answer < 300 || answer == 401 || answer == 404;
            if (!gone)
            {
                GameMenus.Toast("THAT DID NOT WORK", "I need the internet to log you out. Please try again", 4, new Color(1, .75f, .5f));
                SoundPlayer.PlayUi("deny");
                yield break;
            }

            LeaveForGood();
        }

        static void LeaveForGood()
        {
            SaveSystem.Data.roomKept = roomIsKept = false;
            SaveSystem.Dirty();
            LeaveTeam();
            GameMenus.Toast("LOGGED OUT", "You are not a moderator any more. Only the owner can give you a room again", 4.5f,
                new Color(1, .75f, .5f));
        }
    }
}
