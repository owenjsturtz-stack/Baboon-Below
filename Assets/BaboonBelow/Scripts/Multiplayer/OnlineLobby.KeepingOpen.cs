using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Keeps the own game open and on the list.</summary>
    public static partial class OnlineLobby
    {
        // ---------- called by the connection
        /// <summary>The host let us in and told us the code.</summary>
        public static void Inside(string c, int m)
        {
            c = Norm(c);
            if (CodeWords.IsBadWord(c))
                c = "";
            busy = host = false;
            internet = false;
            lobby = "";
            code = c;
            if (GameMenus.PanelOpen)
                GameMenus.Close();
            Time.timeScale = GameManager.baseScale;
            mode = c == "" ? Mode.Code : (Mode)Mathf.Clamp(m, 1, 2);
            statusText = "";
            Ping();
            foreach (var player in Player.All)
            {
                if (!player.local && FriendsManager.Blocked(player.uid))
                {
                    GameMenus.Toast(player.name.ToUpper() + " IS IN THIS GAME", "You blocked them. You can leave at any time", 6,
                        new Color(1, .7f, .5f));
                    break;
                }
            }
        }

        /// <summary>The host said no. Returns true while we are still looking and can try something else.</summary>
        public static bool Refused(string why)
        {
            if (!busy)
            {
                currentJob++;
                LeaveOnlineGame();
                statusText = why;
                return false;
            }

            refused = why;
            return true;
        }

        /// <summary>
        /// The connection is gone. While looking for a game that only means: try the next one. If the host left in the middle,
        /// everybody who stays meets again in the same code: the first one opens it, the others follow.
        /// </summary>
        public static bool Gone(bool was, int id)
        {
            if (busy && !was)
                return true;
            if (!was || mode == Mode.Alone || code == "")
            {
                if (!busy)
                {
                    currentJob++;
                    LeaveOnlineGame();
                }

                return false;
            }

            string c = code;
            var m = mode;
            int j = ++currentJob;
            foreach (var s in FriendsManager.seen)
            {
                if (s.room == LobbyKey(c))
                {
                    s.host = false;
                    s.room = "";
                }
            }

            LeaveOnlineGame();
            busy = true;
            GameManager.LeftGame("The host left");
            statusText = "The host left. Staying in " + c + "...";
            Ping();
            Run_(Meet(c, m, j, Mathf.Max(0, id - 1) * 2.2f + UnityEngine.Random.Range(0, .3f)));
            return true;
        }

        static IEnumerator Meet(string code, Mode mode, int j, float after)
        {
            yield return new WaitForSecondsRealtime(after);
            if (j == currentJob)
                yield return Enter(code, mode, j, true);
        }

        // ---------- keeping an open game on the list
        static bool Full => Player.All.Count >= GameConstants.MaxPlayers;

        static string Told() => Player.All.Count + "/" + (DungeonRun.phase == RunPhase.Dungeon ? DungeonRun.floor + 1 : 0);
        static string Live() => "\"n\":" + JsonValue(Player.All.Count.ToString(), "public") + ",\"w\":"
            + JsonValue((DungeonRun.phase == RunPhase.Dungeon ? DungeonRun.floor + 1 : 0).ToString(), "public");
        public static void Tick()
        {
            if (mode != Mode.Alone && !busy && MultiplayerManager.role == MultiplayerManager.Role.Solo)
            {
                currentJob++;
                LeaveOnlineGame();
            }

            if (!host || busy || talking > 0 || MultiplayerManager.role != MultiplayerManager.Role.Host)
                return;
            float time = CurrentTime;
            if (time > checkAt)
            {
                checkAt = time + (++checks < 3 ? 3 : otherVersion ? 12 : 25);
                if (Lonely)
                    Run_(Check(currentJob));
            }

            if (!internet)
            {
                if (retryAt > 0 && time > retryAt)
                {
                    retryAt = time + 25;
                    Run_(Again());
                }

                return;
            }

            if (MultiplayerManager.RelayLost)
            {
                internet = false;
                retryAt = time + 20;
                Run_(Again());
                return;
            }

            if (time > beatAt)
            {
                beatAt = time + 10;
                Run_(Beat(currentJob));
            }
            else if (time > tellAt && told != Told())
            {
                tellAt = time + 2.5f;
                Run_(Tell(currentJob));
            }
        }

        static IEnumerator Again()
        {
            int j = currentJob;
            var reply = new Reply();
            yield return Link(j, reply);
            if (j == currentJob && internet)
            {
                statusText = "";
                checkAt = CurrentTime + 1.5f;
                checks = 0;
                Ping();
            }
        }

        static IEnumerator Beat(int j)
        {
            var reply = new Reply();
            yield return Call("POST", LobbyUrl + lobby + "/heartbeat", "{}", reply);
            if (j == currentJob && reply.code == 404)
            {
                lobby = "";
                internet = false;
                retryAt = CurrentTime + 25;
                Run_(Again());
            }
        }

        static IEnumerator Tell(int j)
        {
            string key = Told();
            var reply = new Reply();
            yield return Call("POST", LobbyUrl + lobby, "{\"isLocked\":" + (Full ? "true" : "false") + ",\"data\":{" + Live() + "}}",
                reply);
            if (j == currentJob && reply.Ok)
                told = key;
        }

        // ---------- the list of public games
        /// <summary>Keeps the list fresh while somebody looks at it.</summary>
        public static void Look()
        {
            if (asking || CurrentTime < lookAt || FriendsManager.Hidden || !Allowed)
                return;
            lookAt = CurrentTime + 6;
            Run_(List());
        }

        public static void LookNow()
        {
            lookAt = 0;
        }

        static IEnumerator List()
        {
            asking = true;
            var reply = new Reply();
            yield return SignIn(reply);
            if (reply.Ok)
            {
                var l = new List<Game>();
                yield return Find("S2", PublicListName, l, reply);
                if (reply.Ok)
                {
                    l.RemoveAll(game => game.players >= GameConstants.MaxPlayers || game.id == lobby);
                    l.Sort((a, b) => b.players != a.players ? b.players - a.players : a.born.CompareTo(b.born));
                    games.Clear();
                    games.AddRange(l);
                }
            }

            looked = true;
            if (!reply.Ok && !busy)
                statusText = reply.Why;
            else if (statusText == NoNet)
                statusText = "";
            asking = false;
            Ping();
        }

        sealed class Reply
        {
            public long code;
            public string text = "";
            public bool Ok => code >= 200 && code < 300;
            public string Why => code == 0 ? NoNet : code == -2 ? "You are banned from online games" : code < 0
                ? "Online play is switched off. You can change that under PRIVACY" : code == 429 ? "Too many tries. Wait a moment"
                : "The online service does not answer right now";
        }

    }
}
