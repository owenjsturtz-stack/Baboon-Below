using System;
using System.Collections;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>Sends banned players home and shares the list between the players.</summary>
    public static partial class BanList
    {
        static bool HostBanned
        {
            get
            {
                if (MultiplayerManager.role != MultiplayerManager.Role.Client || MultiplayerManager.joining || GameOwner.IsThisDevice)
                    return false;
                var player = Player.Get(0);
                return player != null && !player.local && FindBan(player.uid) != null;
            }
        }

        public static void Enforce()
        {
            var entry = Mine;
            if (entry != null)
            {
                if (MultiplayerManager.Online || OnlineLobby.busy || OnlineLobby.mode != OnlineLobby.Mode.Alone)
                    OnlineLobby.Alone("You are banned from online games");
                OnlineLobby.ShowStatus(Short(entry));
                if (shown != entry.since)
                {
                    shown = entry.since;
                    tell = true;
                }

                return;
            }

            if (MultiplayerManager.role == MultiplayerManager.Role.Host)
            {
                foreach (var player in Player.All.ToArray())
                {
                    if (!player.local)
                    {
                        var otherEntry = FindBan(player.uid);
                        if (otherEntry != null)
                            MultiplayerManager.Kick(player.id, Short(otherEntry));
                    }
                }
            }
            else if (HostBanned && leaveAt < 0)
            {
                leaveAt = Time.unscaledTime + 6;
            }
        }

        /// <summary>True when this player is banned. Says so, and looks whether the owner has changed their mind.</summary>
        public static bool Stop()
        {
            var entry = Mine;
            if (entry == null)
                return false;
            OnlineLobby.ShowStatus(Short(entry));
            Tell(entry);
            if (GameManager.Instance && OnlineLobby.Allowed)
                GameManager.Instance.StartCoroutine(Again());
            return true;
        }

        static IEnumerator Again()
        {
            var was = Mine;
            lookedAt = -9999;
            yield return OnlineLobby.Refresh();
            if (was != null && Mine == null)
            {
                GameMenus.Close();
                OnlineLobby.ShowStatus("");
                GameMenus.Toast("YOU ARE NOT BANNED ANY MORE", "Have fun and be nice!", 5, new Color(.6f, 1, .7f));
                SoundPlayer.PlayUi("cheer", .6f);
            }
        }

        static void Tell(Entry entry)
        {
            if (!PlayerMovement.Instance.camT)
                return;
            var parent = GameMenus.Open("YOU ARE BANNED", .78f, .46f, null, .66f);
            SoundPlayer.PlayUi("deny");
            var label = GameMenus.Label(parent,
                (entry.byRoom < 0 ? "The owner of the game" : "A moderator") + " banned you from online games\n<color=#FFD36B>"
                + Until(entry) + "</color>\nReason: <color=#FFD36B>" + Reasons[Mathf.Clamp(entry.reason, 0, Reasons.Length - 1)]
                + "</color>\n\n<size=85%>You can still play alone.</size>", .34f, new Vector2(0, .03f), GameMenus.Cream, .72f);
            label.lineSpacing = 6;
            new PushButton(parent, new Vector3(0, -.165f, -.012f), .24f, .08f, "OKAY", GameMenus.Wood, GameMenus.Close, .34f);
        }

        internal static bool Fresh => Time.unscaledTime - lookedAt < 180;

        /// <summary>Gets the list from the internet. Only Party calls this, when it has a way to talk.</summary>
        internal static IEnumerator Look()
        {
            lookedAt = Time.unscaledTime;
            string[] values = null;
            yield return OnlineLobby.Take(GameOwner.Board, (parts, line) => values = parts, "bans", "mods");
            if (values == null)
            {
                lookedAt = Time.unscaledTime - 120;
                yield break;
            }

            if (Split(values[0], out var text, out var signature))
            {
                Offer(text, signature, -1);
                float till = Time.unscaledTime + 3;
                while (check != null && Time.unscaledTime < till)
                    yield return null;
            }

            yield return Moderators.Look(values[1]);
        }

        /// <summary>Looks online now, even if that was only a moment ago.</summary>
        internal static IEnumerator Renew()
        {
            lookedAt = -9999;
            yield return OnlineLobby.Refresh();
        }

        /// <summary>Somebody joined: make sure we know about the newest bans.</summary>
        internal static void Soon()
        {
            if (!Fresh && OnlineLobby.Allowed && GameManager.Instance)
                GameManager.Instance.StartCoroutine(OnlineLobby.Refresh());
        }

        public static string Name(Entry entry) => entry.byRoom >= 0 || entry.plain ? Moderators.Name(entry) : GameOwner.vaultKey == null
            ? "?" : SignatureCheck.Unlock(GameOwner.vaultKey, "n" + entry.playerMark, entry.sealedName) ?? "?";
        /// <summary>Bans somebody for some seconds, or forever with 0.</summary>
        public static void Ban(string uid, string name, long secs, int why)
        {
            if (!GameOwner.IsThisDevice || string.IsNullOrEmpty(uid) || uid == SaveSystem.Data.uid)
                return;
            string first = Mark(uid);
            AddToQueue(new Entry { playerMark = first, headsetMark = GameOwner.DeviceOf(uid),
                sealedName = SignatureCheck.Lock(GameOwner.vaultKey, "n" + first, FriendsManager.Clean(name)),
                until = secs <= 0 ? 0 : CurrentTime + secs, since = CurrentTime, reason = why });
        }

        public static void Lift(Entry entry)
        {
            if (GameOwner.IsThisDevice)
                AddToQueue(new Entry { playerMark = entry.playerMark, headsetMark = entry.headsetMark, sealedName = NameForOwner(entry),
                    until = entry.until, since = Math.Max(CurrentTime, entry.since + 1), reason = entry.reason, lifted = true });
        }

        static string NameForOwner(Entry entry) => entry.byRoom < 0 ? entry.sealedName
            : SignatureCheck.Lock(GameOwner.vaultKey, "n" + entry.playerMark, Name(entry));
        /// <summary>A moderator has to go, but this ban of theirs stays: the owner takes it over.</summary>
        internal static void Adopt(Entry entry)
        {
            if (GameOwner.IsThisDevice)
                AddToQueue(new Entry { playerMark = entry.playerMark, headsetMark = entry.headsetMark, sealedName = NameForOwner(entry),
                    until = entry.until, since = entry.since, reason = entry.reason });
        }

        /// <summary>Opens the owner's way onto the shelf, once per start.</summary>
        internal static IEnumerator OpenShelf()
        {
            if (session != null)
                yield break;
            string value = null;
            yield return OnlineLobby.Take("vault", other => value = other);
            session = string.IsNullOrEmpty(value) ? null : SignatureCheck.Unlock(GameOwner.vaultKey, "vault", value);
        }

        static void AddToQueue(Entry entry)
        {
            pending.RemoveAll(otherEntry => otherEntry.playerMark == entry.playerMark);
            pending.Add(entry);
            tryAt = 0;
            changes++;
        }

        internal static void Tick()
        {
            if (check != null && check.IsCompleted)
            {
                bool ok = !check.IsFaulted && check.Result;
                check = null;
                if (GameManager.testing && !ok)
                    TestSettings.Log("BANS false list from " + offer.from + " thrown away");
                if (ok && StampOf(offer.t) > stamp)
                    UseList(offer.t, offer.g, offer.from);
                if (more)
                {
                    more = false;
                    Offer(next.t, next.g, next.from);
                }
            }

            if (tell && DungeonRun.phase == RunPhase.Camp && !LoadingScreen.IsShowing && !GameMenus.PanelOpen)
            {
                tell = false;
                var entry = Mine;
                if (entry != null)
                    Tell(entry);
            }

            // a banned host goes home by themself, and the others stay together with the same code. Only if they stay, we go
            float now = Time.unscaledTime;
            if (leaveAt > 0 && now > leaveAt)
            {
                leaveAt = -1;
                if (HostBanned)
                    OnlineLobby.Alone("The host of this game is banned");
            }

            if (GameOwner.IsThisDevice)
            {
                if (signing == null && (pending.Count > 0 || resign))
                {
                    var entries = Merge(list, pending);
                    long seconds = Math.Max(CurrentTime, Math.Max(stamp, above) + 1);
                    signText = Compose(entries, seconds);
                    while (signText.Length > MaxTextLength && entries.Count > 1)
                    {
                        entries.RemoveRange(entries.Count - 1 - entries.Count / 20, 1 + entries.Count / 20);
                        signText = Compose(entries, seconds);
                    }

                    pending.Clear();
                    resign = false;
                    var bytes = Encoding.UTF8.GetBytes(Head + signText);
                    var key = GameOwner.Seed;
                    signing = Task.Run(() => Convert.ToBase64String(SignatureCheck.Sign(key, bytes)));
                }

                if (signing != null && signing.IsCompleted)
                {
                    var q = signing;
                    signing = null;
                    if (!q.IsFaulted)
                    {
                        todo = true;
                        tryAt = 0;
                        state = OnlineLobby.Allowed ? "Saving online..." : "Only on this headset. Turn on online play first";
                        UseList(signText, q.Result, -1);
                    }
                }

                if (todo && !busy && signing == null && pending.Count == 0 && check == null && OnlineLobby.Allowed && now > tryAt)
                {
                    tryAt = now + 25;
                    GameManager.Instance.StartCoroutine(Sync());
                }
            }

            if (now - lookedAt > 600 && OnlineLobby.Allowed && MultiplayerManager.Online && !MultiplayerManager.joining && !busy)
            {
                lookedAt = now;
                GameManager.Instance.StartCoroutine(OnlineLobby.Refresh());
            }
        }

        /// <summary>Puts the list online. If my other headset changed it in the meantime, both changes count.</summary>
        static IEnumerator Sync()
        {
            busy = true;
            try
            {
                state = "Saving online...";
                changes++;
                string value = null;
                yield return OnlineLobby.Take("bans", other => value = other);
                if (value == null)
                {
                    state = "No internet. I will try again";
                    changes++;
                    yield break;
                }

                if (Split(value, out var text, out var signature) && StampOf(text) != stamp)
                {
                    var source = DecodeSignature(signature);
                    var bytes = Encoding.UTF8.GetBytes(Head + text);
                    var key = GameOwner.Open;
                    var run = Task.Run(() => source != null && SignatureCheck.Check(key, bytes, source));
                    while (!run.IsCompleted)
                        yield return null;
                    if (!run.IsFaulted && run.Result)
                    {
                        bool add = false;
                        foreach (var entry in Parse(text))
                        {
                            var otherEntry = list.Find(x => x.playerMark == entry.playerMark);
                            if (otherEntry == null && (entry.IsActive || CurrentTime - Math.Max(entry.since, entry.until) < 86400 * 80)
                                || otherEntry != null && entry.since > otherEntry.since)
                            {
                                pending.Add(entry);
                                add = true;
                            }
                        }

                        if (add || StampOf(text) >= stamp)
                        {
                            above = StampOf(text);
                            resign = true;
                            tryAt = 0;
                            yield break;
                        }
                    }
                }

                yield return OpenShelf();
                if (session == null)
                {
                    state = "The online list does not open. I will try again";
                    changes++;
                    yield break;
                }

                string sent = Whole;
                long c = 0;
                yield return OnlineLobby.Store(session, "bans", sent, x => c = x);
                if (c is >= 200 and < 300)
                {
                    if (sent == Whole)
                    {
                        todo = false;
                        Keep();
                        state = "Saved online. Every game knows it";
                    }
                }
                else
                {
                    state = c == 0 ? "No internet. I will try again" : "Online saving did not work (" + c + "). I will try again";
                    if (c == 401 || c == 403)
                        session = null;
                }

                changes++;
                if (GameManager.testing)
                    TestSettings.Log("BANS online " + c);
            }
            finally
            {
                busy = false;
            }
        }
    }
}
