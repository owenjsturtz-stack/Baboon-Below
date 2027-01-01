using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Networking.Transport.Relay;
using UnityEngine;

namespace BB
{
    /// <summary>Finding and joining a game, with a code or at random.</summary>
    public static partial class OnlineLobby
    {
        static IEnumerator Enter(string code, Mode mode, int j, bool again = false)
        {
            busy = true;
            refused = null;
            statusText = "Looking for " + code + "...";
            Ping();
            yield return Home(j);
            if (j != currentJob)
                yield break;
            var near = Twin(code);
            if (near != null)
            {
                MultiplayerManager.Join(near.address.Address.ToString(), code);
                yield return Wait(j);
                if (j != currentJob || IsGuest)
                    yield break;
                if (refused != null)
                {
                    Fail(refused);
                    yield break;
                }
            }

            var reply = new Reply();
            yield return SignIn(reply);
            if (j != currentJob)
                yield break;
            if (!reply.Ok && mode == Mode.Public)
            {
                Fail(reply.Why);
                yield break;
            }

            // a second look, because somebody else may have opened the game while we knocked on a dead door
            for (int k = 0; k < 2 && reply.Ok; k++)
            {
                var games = new List<Game>();
                yield return Find("S1", LobbyKey(code), games, reply);
                if (j != currentJob)
                    yield break;
                if (games.Count == 0)
                    break;
                for (int i = 0; i < Mathf.Min(3, games.Count); i++)
                {
                    yield return Into(games[i], code, j);
                    if (j != currentJob || IsGuest)
                        yield break;
                    if (refused != null && !again)
                    {
                        Fail(refused);
                        yield break;
                    }

                    refused = null;
                }
            }

            if (mode == Mode.Public && !again)
            {
                Fail(reply.Ok ? "That game is gone. Pick another one" : reply.Why);
                LookNow();
                yield break;
            }

            yield return Open(code, mode, j);
        }

        static IEnumerator Quick(int j)
        {
            busy = true;
            statusText = "Looking for a public game...";
            Ping();
            yield return Home(j);
            var reply = new Reply();
            yield return SignIn(reply);
            if (j != currentJob)
                yield break;
            if (!reply.Ok)
            {
                Fail(reply.Why);
                yield break;
            }

            var games = new List<Game>();
            yield return Find("S2", PublicListName, games, reply);
            if (j != currentJob)
                yield break;
            if (!reply.Ok)
            {
                Fail(reply.Why);
                yield break;
            }

            games.RemoveAll(game => game.players >= GameConstants.MaxPlayers);
            games.Sort((a, b) => a.floor == 0 != (b.floor == 0) ? a.floor == 0 ? -1 : 1 : b.players != a.players ? b.players - a.players
                : a.born.CompareTo(b.born));
            for (int i = 0; i < Mathf.Min(4, games.Count); i++)
            {
                refused = null;
                yield return Into(games[i], games[i].code, j);
                if (j != currentJob || IsGuest)
                    yield break;
            }

            refused = null;
            yield return Open(CodeWords.Random(), Mode.Public, j);
            if (j == currentJob)
                otherVersion = true;
        }

        /// <summary>A headset on this Wi-Fi that has the same code open.</summary>
        static FriendsManager.Seen Twin(string code) => FriendsManager.seen.Find(s => s.host && s.room == LobbyKey(code)
            && s.players < GameConstants.MaxPlayers);
        /// <summary>Asks the lobby for the way to a game and goes there.</summary>
        static IEnumerator Into(Game game, string c, int j)
        {
            if (game.players >= GameConstants.MaxPlayers)
            {
                refused = "That game is full";
                yield break;
            }

            var reply = new Reply();
            yield return Call("POST", LobbyUrl + game.id + "/join", "{}", reply);
            if (reply.Ok)
                Run_(Forget(game.id));
            if (j != currentJob)
                yield break;
            if (!reply.Ok)
            {
                if (reply.code == 403)
                    refused = "That game is full";
                yield break;
            }

            into = From<Entry>(reply.text).data.r.value;
            yield return Call("POST", RelayUrl + "join", "{\"joinCode\":\"" + into + "\"}", reply);
            if (j != currentJob)
                yield break;
            if (!reply.Ok)
            {
                dead[game.id] = CurrentTime + 45;
                yield break;
            }

            RelayServerData relayServerData;
            try
            {
                relayServerData = RelayRoute(From<Answer>(reply.text).data.allocation, true);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                yield break;
            }

            MultiplayerManager.Join(relayServerData, c);
            yield return Wait(j);
            if (j == currentJob && !IsGuest && refused == null)
                dead[game.id] = CurrentTime + 45;
        }

        /// <summary>We only looked something up in there. Being on the lobby's list is not needed for playing.</summary>
        static IEnumerator Forget(string id)
        {
            yield return Call("DELETE", LobbyUrl + id + "/players/" + myPlayerId, null, new Reply());
        }

        static IEnumerator Wait(int j)
        {
            while (MultiplayerManager.joining && j == currentJob)
                yield return null;
        }

        static IEnumerator Open(string c, Mode m, int j)
        {
            yield return Home(j);
            if (j != currentJob)
                yield break;
            bool lan = MultiplayerManager.Host(!FriendsManager.Hidden);
            mode = m;
            code = c;
            host = true;
            internet = false;
            statusText = "Opening the game...";
            FriendsManager.Soon();
            Ping();
            var reply = new Reply();
            yield return Link(j, reply);
            if (j != currentJob)
                yield break;
            busy = false;
            checkAt = CurrentTime + 1.5f;
            checks = 0;
            if (!internet)
            {
                if (!lan || m == Mode.Public)
                {
                    string why = reply.Why;
                    Alone(why);
                    statusText = why;
                    Ping();
                    yield break;
                }

                statusText = Allowed ? "No internet: only players on this Wi-Fi can join" : "Only players on this Wi-Fi can join";
                retryAt = Allowed ? CurrentTime + 20 : 0;
            }
            else
            {
                statusText = "";
            }

            SoundPlayer.PlayUi("cheer", .5f);
            GameMenus.Toast(m == Mode.Public ? "PUBLIC GAME OPEN" : "GAME OPEN", "The code is  " + c, 5, new Color(.6f, 1, .7f));
            Ping();
        }

        /// <summary>
        /// Two people may have typed the same code at the same moment, or our headset slept while the others went on without us.
        /// So whoever waits alone in the castle looks around now and then, and goes to a game with the same code that is older or already has players.
        /// Somebody who wanted any public game goes to every older one.
        /// </summary>
        static IEnumerator Check(int j)
        {
            string c = code;
            var m = mode;
            var near = Twin(c);
            if (near != null && (near.players > 1 || string.CompareOrdinal(near.person.uid, SaveSystem.Data.uid) < 0))
            {
                Move(c, m);
                yield break;
            }

            if (!internet)
                yield break;
            var reply = new Reply();
            var games = new List<Game>();
            if (otherVersion && m == Mode.Public)
            {
                yield return Find("S2", PublicListName, games, reply);
                if (j != currentJob || !Lonely)
                    yield break;
                var game = games.Find(otherGame => otherGame.players < GameConstants.MaxPlayers && Older(otherGame));
                if (game != null)
                    Move(game.code, m);
                yield break;
            }

            yield return Find("S1", LobbyKey(c), games, reply);
            if (GameManager.testing)
                TestSettings.Log("DO check: " + games.Count + " others, code " + reply.code + ", mine born " + born.ToString("mm:ss.fff")
                    + string.Join("",
                    games.ConvertAll(otherGame => ", other born " + otherGame.born.ToString("mm:ss.fff") + " players " + otherGame.players
                    + " older " + Older(otherGame))));
            if (j != currentJob || !Lonely)
                yield break;
            if (games.Exists(otherGame => otherGame.players < GameConstants.MaxPlayers && (otherGame.players > 1 || Older(otherGame))))
                Move(c, m);
        }

        static bool Older(Game game) => game.born < born || game.born == born && string.CompareOrdinal(game.id, lobby) < 0;
        static bool Lonely => host && !busy && mode != Mode.Alone && Player.All.Count == 1 && DungeonRun.phase == RunPhase.Camp;

        static void Move(string code, Mode mode)
        {
            int j = ++currentJob;
            LeaveOnlineGame();
            MultiplayerManager.Stop();
            busy = true;
            Ping();
            Run_(Enter(code, mode, j, true));
        }

        /// <summary>Opens the door to the internet and writes the game on the list.</summary>
        static IEnumerator Link(int j, Reply reply)
        {
            talking++;
            try
            {
                yield return SignIn(reply);
                if (j != currentJob || !reply.Ok)
                    yield break;
                if (relay == "" || !MultiplayerManager.RelayUp)
                {
                    relay = "";
                    yield return Call("POST", RelayUrl + "allocate",
                        "{\"maxConnections\":" + (GameConstants.MaxPlayers - 1) + ",\"region\":\"" + Region() + "\"}", reply);
                    if (j == currentJob && !reply.Ok && reply.code != 0)
                        yield return Call("POST", RelayUrl + "allocate", "{\"maxConnections\":" + (GameConstants.MaxPlayers - 1) + "}",
                            reply);
                    if (j != currentJob || !reply.Ok)
                        yield break;
                    var alloc = From<Answer>(reply.text).data.allocation;
                    RelayServerData relayServerData;
                    try
                    {
                        relayServerData = RelayRoute(alloc, false);
                    }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        reply.code = 0;
                        yield break;
                    }

                    if (!MultiplayerManager.Relay(relayServerData))
                    {
                        reply.code = 0;
                        yield break;
                    }

                    yield return Call("POST", RelayUrl + "joincode", "{\"allocationId\":\"" + alloc.allocationId + "\"}", reply);
                    if (j != currentJob || !reply.Ok)
                        yield break;
                    relay = From<Answer>(reply.text).data.joinCode;
                }

                if (lobby != "")
                {
                    yield return Call("POST", LobbyUrl + lobby, "{\"data\":{\"r\":" + JsonValue(relay, "member") + "}}", reply);
                    if (j != currentJob)
                        yield break;
                    if (reply.code == 404 || reply.code == 403)
                        lobby = "";
                    else if (!reply.Ok)
                        yield break;
                }

                if (lobby == "")
                {
                    told = Told();
                    yield return Call("POST", LobbyUrl + "create",
                        "{\"name\":\"Baboon Below\",\"maxPlayers\":30,\"isLocked\":" + (Full ? "true" : "false") + ",\"data\":{\"c\":"
                        + JsonValue(LobbyKey(code), "public", "S1") + ",\"k\":"
                        + JsonValue(mode == Mode.Public ? PublicListName : "code " + GameConstants.Version, "public", "S2")
                        + (mode == Mode.Public ? ",\"code\":" + JsonValue(code, "public") : "") + ",\"r\":" + JsonValue(relay, "member")
                        + "," + Live() + "}}", reply);
                    if (j != currentJob)
                    {
                        if (reply.Ok)
                            Run_(Cross(From<Entry>(reply.text).id));
                        yield break;
                    }

                    if (reply.Ok)
                    {
                        var entry = From<Entry>(reply.text);
                        lobby = entry.id;
                        born = Date(entry.created);
                    }
                }

                if (reply.Ok)
                {
                    internet = true;
                    beatAt = CurrentTime + 10;
                    tellAt = CurrentTime + 2;
                    Ping();
                }
            }
            finally
            {
                talking--;
            }
        }

        static void Fail(string why)
        {
            busy = false;
            mode = Mode.Alone;
            code = "";
            host = internet = false;
            statusText = why;
            GameMenus.Toast(why.ToUpper(), "", 3.5f, new Color(1, .7f, .5f));
            Ping();
        }

    }
}
