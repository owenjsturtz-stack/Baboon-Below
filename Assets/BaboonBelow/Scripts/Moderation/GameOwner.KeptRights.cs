using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The owner stays the owner, also when the game was deleted and installed again. A locked copy of the owner's key lies online, and only
    /// the Meta account that locked it can open it. Nobody has to type anything.
    /// </summary>
    public static partial class GameOwner
    {
        const string KeptKey = "keep";
        const string KeptStart = "BK1|";
        const int MostKept = 6;
        const float KeepPause = 60;
        const float SecretPatience = 20;
        static bool keeping, isKept, looked, leaving;
        static float keepAt;

        static string Locker => "owner keep|" + BanList.Device;

        static void ForgetKept()
        {
            keeping = isKept = looked = leaving = false;
            keepAt = 0;
        }

        /// <summary>The owner is online: makes sure that the locked copy for this account exists.</summary>
        static void KeepRights(float now)
        {
            if (!IsThisDevice || isKept || keeping || leaving || now < keepAt || !OnlineLobby.Allowed || !MetaProfile.Exists
                || MetaProfile.Secret == null)
                return;
            keepAt = now + KeepPause;
            GameManager.Instance.StartCoroutine(Keep_());
        }

        static IEnumerator Keep_()
        {
            keeping = true;
            string code = SavedCode();
            string[] shelf = null;
            string shelfLock = null;
            yield return OnlineLobby.Take(Board, (values, line) =>
            {
                shelf = values;
                shelfLock = line;
            }, KeptKey);
            if (shelf != null && IsThisDevice && code.Length == CodeLength)
            {
                if (KeptCode(shelf[0]) == code)
                {
                    isKept = true;
                }
                else
                {
                    var lines = LinesOfOthers(shelf[0]);
                    lines.Add(BanList.Device + ":" + SignatureCheck.Lock(MetaProfile.Secret, Locker, code));
                    if (lines.Count > MostKept)
                        lines.RemoveRange(0, lines.Count - MostKept);
                    yield return Write(vaultKey, lines, shelfLock, ok => isKept = ok);
                }
            }

            keeping = false;
            if (isKept && !SaveSystem.Data.ownerKept)
            {
                SaveSystem.Data.ownerKept = true;
                SaveSystem.Dirty();
            }

            if (GameManager.testing)
                TestSettings.Log("OWNER rights are kept online: " + isKept);
        }

        static IEnumerator Write(byte[] key, List<string> lines, string shelfLock, Action<bool> done)
        {
            string session = BanList.session;
            if (session == null)
            {
                string vault = null;
                yield return OnlineLobby.Take("vault", value => vault = value);
                session = string.IsNullOrEmpty(vault) || key == null ? null : SignatureCheck.Unlock(key, "vault", vault);
            }

            long answer = 0;
            if (session != null)
                yield return OnlineLobby.Store(session, Board, KeptKey, KeptStart + string.Join(";", lines), shelfLock, x => answer = x);
            done(answer >= 200 && answer < 300);
        }

        static string[] Lines_(string text) => text != null && text.StartsWith(KeptStart, StringComparison.Ordinal)
            ? text.Substring(KeptStart.Length).Split(';') : new string[0];

        /// <summary>The code out of the copies, if one of them belongs to this account. Otherwise null.</summary>
        static string KeptCode(string text)
        {
            foreach (string line in Lines_(text))
            {
                if (IsMine(line))
                    return SignatureCheck.Unlock(MetaProfile.Secret, Locker, line.Substring(BanList.Device.Length + 1));
            }

            return null;
        }

        static List<string> LinesOfOthers(string text)
        {
            var lines = new List<string>();
            foreach (string line in Lines_(text))
            {
                if (line != "" && !IsMine(line))
                    lines.Add(line);
            }

            return lines;
        }

        static bool IsMine(string line) => line.StartsWith(BanList.Device + ":", StringComparison.Ordinal);

        static string SavedCode()
        {
            try
            {
                return System.IO.File.Exists(Home) ? Norm(System.IO.File.ReadAllText(Home)) : "";
            }
            catch (Exception error)
            {
                Debug.Log("Owner file: " + error.Message);
                return "";
            }
        }

        // ---------- being recognized again
        /// <summary>The list of the moderators says that this account is the owner's, but this installation is new.</summary>
        internal static void RecognizeOnce()
        {
            if (!looked && !IsThisDevice && !leaving && MetaProfile.Exists)
                Recognize(null);
        }

        /// <summary>Asks online whether the Meta account on this headset is the owner.</summary>
        public static void Recognize(Action<bool> done)
        {
            looked = true;
            GameManager.Instance.StartCoroutine(Recognize_(done));
        }

        static IEnumerator Recognize_(Action<bool> done)
        {
            float till = Time.unscaledTime + SecretPatience;
            while (MetaProfile.Exists && MetaProfile.Secret == null && Time.unscaledTime < till)
                yield return null;
            string[] shelf = null;
            if (MetaProfile.Secret != null && !IsThisDevice)
                yield return OnlineLobby.Take(Board, (values, line) => shelf = values, KeptKey);
            string code = shelf == null ? null : KeptCode(shelf[0]);
            if (GameManager.testing)
                TestSettings.Log("OWNER asked online who I am: " + (code != null ? "the owner" : shelf == null ? "no answer" : "nobody special"));
            if (code == null || IsThisDevice)
                done?.Invoke(IsThisDevice);
            else
                TryCode(code, done);
        }

        // ---------- logging out
        /// <summary>The copy online has to go first. Otherwise the game would recognize this account again.</summary>
        static IEnumerator LogOut_()
        {
            leaving = true;
            var key = vaultKey;
            string[] shelf = null;
            string shelfLock = null;
            bool gone = false;
            yield return OnlineLobby.Take(Board, (values, line) =>
            {
                shelf = values;
                shelfLock = line;
            }, KeptKey);
            if (shelf != null)
            {
                var others = LinesOfOthers(shelf[0]);
                if (others.Count == Array.FindAll(Lines_(shelf[0]), line => line != "").Length)
                    gone = true;
                else
                    yield return Write(key, others, shelfLock, ok => gone = ok);
            }

            leaving = false;
            if (!gone)
            {
                GameMenus.Toast("THAT DID NOT WORK", OnlineLobby.Allowed ? "I need the internet to log you out. Please try again"
                    : "Turn on online play first", 4, new Color(1, .75f, .5f));
                SoundPlayer.PlayUi("deny");
                yield break;
            }

            SaveSystem.Data.ownerKept = isKept = false;
            SaveSystem.Dirty();
            Leave();
        }
    }
}
