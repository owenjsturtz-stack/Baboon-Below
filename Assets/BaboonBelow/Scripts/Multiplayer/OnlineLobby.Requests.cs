using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Networking.Transport.Relay;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>Talks with Unity's online service.</summary>
    public static partial class OnlineLobby
    {
        [Serializable]
        class Val
        {
            public string value = "";
        }

        [Serializable]
        class Bag
        {
            public Val code = new Val();
            public Val n = new Val();
            public Val w = new Val();
            public Val r = new Val();
        }

        [Serializable]
        class Entry
        {
            public string id = "";
            public string hostId = "";
            public string created = "";
            public Bag data = new Bag();
        }

        [Serializable]
        class Found
        {
            public Entry[] results = new Entry[0];
        }

        [Serializable]
        class Session
        {
            public string idToken = "";
            public string sessionToken = "";
            public string userId = "";
            public int expiresIn;
        }

        [Serializable]
        class End
        {
            public string connectionType = "";
            public string host = "";
            public int port;
        }

        [Serializable]
        class Alloc
        {
            public string allocationId = "";
            public string allocationIdBytes = "";
            public string connectionData = "";
            public string hostConnectionData = "";
            public string key = "";
            public End[] serverEndpoints = new End[0];
        }

        [Serializable]
        class Data
        {
            public Alloc allocation = new Alloc();
            public string joinCode = "";
        }

        [Serializable]
        class Answer
        {
            public Data data = new Data();
        }

        static T From<T>(string text)
            where T : new()
        {
            try
            {
                return JsonUtility.FromJson<T>(text) ?? new T();
            }
            catch
            {
                return new T();
            }
        }

        static string JsonValue(string value, string who, string index = null) => "{\"value\":\"" + value + "\",\"visibility\":\"" + who
            + "\"" + (index == null ? "" : ",\"index\":\"" + index + "\"") + "}";
        static DateTime Date(string text) => DateTime.TryParse(text, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var date)
            ? date : DateTime.MaxValue;
        static int ParseNumber(string text, int a, int b) => int.TryParse(text, out int v) ? Mathf.Clamp(v, a, b) : a;
        /// <summary>The number of this game at Unity's services. The build writes it into a small file, because everything that names the owner is left out of the game.</summary>
        static string Project
        {
            get
            {
                if (project == "")
                {
                    var textAsset = Resources.Load<TextAsset>("online");
                    project = textAsset ? textAsset.text.Trim() : Application.cloudProjectId ?? "";
                }

                return project;
            }
        }

        static UnityWebRequest SendRequest(string verb, string url, string body, bool known, int secs)
        {
            if (TestSettings.offline)
                url = "http://127.0.0.1:9/";
            var request = new UnityWebRequest(url, verb) { downloadHandler = new DownloadHandlerBuffer(), timeout = secs };
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            if (known)
                request.SetRequestHeader("Authorization", "Bearer " + token);
            else
                request.SetRequestHeader("ProjectId", Project);
            return request;
        }

        static IEnumerator Call(string verb, string url, string body, Reply reply, bool known = true)
        {
            if (known && CurrentTime > tokenTill)
            {
                var s = new Reply();
                yield return SignIn(s);
                if (!s.Ok)
                {
                    reply.code = s.code;
                    reply.text = s.text;
                    yield break;
                }
            }

            for (int i = 0; i < 2; i++)
            {
                using (var request = SendRequest(verb, url, body, known, 8))
                {
                    yield return request.SendWebRequest();
                    reply.code = request.result == UnityWebRequest.Result.ConnectionError ? 0 : request.responseCode;
                    reply.text = request.downloadHandler.text ?? "";
                    if (reply.Ok)
                        BanList.Clock(request.GetResponseHeader("Date"));
                }

                if (GameManager.testing)
                    TestSettings.Log("WEB " + verb + " " + url.Replace(Auth, "auth/").Replace(RelayUrl, "relay/").Replace(LobbyUrl,
                        "lobby/").Replace(Cloud + Project + "/players/" + GameOwner.Board, "shelf").Replace(Cloud + Project + "/players/",
                        "room/") + " " + reply.code + (reply.Ok ? "" : " " + reply.text));
                if (reply.code == 401 && known && !signing && i == 0)
                {
                    token = "";
                    var s = new Reply();
                    yield return SignIn(s);
                    if (!s.Ok)
                        yield break;
                    continue;
                }

                if (reply.code != 429 && reply.code < 500)
                    yield break;
                yield return new WaitForSecondsRealtime(1.6f);
            }
        }

        /// <summary>Every headset gets a number from Unity, without any name or account. Without a number there is no online play.</summary>
        static IEnumerator SignIn(Reply reply)
        {
            while (signing)
                yield return null;
            signing = true;
            try
            {
                yield return SignIn_(reply);
            }
            finally
            {
                signing = false;
            }
        }

        static IEnumerator SignIn_(Reply reply)
        {
            if (!Allowed)
            {
                reply.code = -1;
                yield break;
            }

            if (token != "" && CurrentTime < tokenTill)
            {
                if (!BanList.Fresh)
                    yield return BanList.Look();
                reply.code = BanList.Mine != null ? -2 : 200;
                yield break;
            }

            if (Project == "")
            {
                reply.code = 404;
                yield break;
            }

            reply.code = 401;
            if (!string.IsNullOrEmpty(SaveSystem.Data.online))
                yield return Call("POST", Auth + "authentication/session-token", "{\"sessionToken\":\"" + SaveSystem.Data.online + "\"}",
                    reply, false);
            if (!reply.Ok && (reply.code == 401 || reply.code == 403 || reply.code == 404 || reply.code == 400))
                yield return Call("POST", Auth + "authentication/anonymous", "{}", reply, false);
            if (!reply.Ok)
                yield break;
            var session = From<Session>(reply.text);
            token = session.idToken;
            myPlayerId = session.userId;
            tokenTill = CurrentTime + Mathf.Max(60, session.expiresIn - 300);
            if (session.sessionToken != "" && session.sessionToken != SaveSystem.Data.online)
            {
                SaveSystem.Data.online = session.sessionToken;
                SaveSystem.Dirty();
            }

            if (token == "")
            {
                reply.code = 404;
                yield break;
            }

            if (!BanList.Fresh)
                yield return BanList.Look();
            if (BanList.Mine != null)
            {
                reply.code = -2;
                yield break;
            }

            // games of ours that are still on the list from last time, for example because the headset was switched off
            if (!swept)
            {
                swept = true;
                var h = new Reply();
                yield return Call("GET", LobbyUrl + "hosted", null, h);
                if (h.Ok)
                {
                    foreach (var id in ParseLobbyIds(h.text))
                    {
                        if (id != lobby)
                            yield return Call("DELETE", LobbyUrl + id, null, new Reply());
                    }
                }
            }
        }

        [Serializable]
        class Hosted
        {
            public string[] lobbyIds = new string[0];
        }

        static string[] ParseLobbyIds(string text)
        {
            var hosted = From<Hosted>(text);
            if (hosted.lobbyIds != null && hosted.lobbyIds.Length > 0)
                return hosted.lobbyIds;
            return text.StartsWith("[") ? From<Hosted>("{\"lobbyIds\":" + text + "}").lobbyIds ?? new string[0] : new string[0];
        }

        /// <summary>Searches the list. The service allows one search a second.</summary>
        static IEnumerator Find(string index, string value, List<Game> into, Reply reply)
        {
            while (CurrentTime < findAt)
                yield return null;
            findAt = CurrentTime + 1.1f;
            yield return Call("POST", LobbyUrl + "query",
                "{\"count\":50,\"filter\":[{\"field\":\"" + index + "\",\"op\":\"EQ\",\"value\":\"" + value + "\"}]}", reply);
            if (!reply.Ok)
                yield break;
            foreach (var entry in From<Found>(reply.text).results)
            {
                if (entry.hostId == myPlayerId || dead.TryGetValue(entry.id, out float until) && CurrentTime < until)
                    continue;
                string norm = Norm(entry.data.code.value);
                into.Add(new Game { id = entry.id, host = entry.hostId, code = CodeWords.IsBadWord(norm) ? "" : norm,
                    players = ParseNumber(entry.data.n.value, 1, 9), floor = ParseNumber(entry.data.w.value, 0, 999),
                    born = Date(entry.created) });
            }

            if (index == "S2")
                into.RemoveAll(game => game.code == "");
            into.Sort((a, b) => a.born != b.born ? a.born.CompareTo(b.born) : string.CompareOrdinal(a.id, b.id));
        }

        /// <summary>The address of the relay, with an encrypted connection.</summary>
        static RelayServerData RelayRoute(Alloc alloc, bool guest)
        {
            End e = null;
            foreach (var serverEndpoint in alloc.serverEndpoints)
            {
                if (serverEndpoint.connectionType == "dtls")
                    e = serverEndpoint;
            }

            if (e == null)
                throw new Exception("The relay offers no encrypted connection");
            var bytes = Convert.FromBase64String(alloc.connectionData);
            return new RelayServerData(e.host, (ushort)e.port, Convert.FromBase64String(alloc.allocationIdBytes), bytes,
                guest ? Convert.FromBase64String(alloc.hostConnectionData) : bytes, Convert.FromBase64String(alloc.key), true);
        }

        /// <summary>The relay should be close to the players. The clock tells roughly where on earth we are.</summary>
        static string Region()
        {
            double totalHours = (DateTime.Now - DateTime.UtcNow).TotalHours;
            return totalHours < -6.5 ? "us-west1" : totalHours < -5.5 ? "us-central1" : totalHours < -3.5 ? "us-east1" : totalHours < -1.5
                ? "southamerica-east1" : totalHours < 3.4 ? "europe-west4" : totalHours < 6.7 ? "asia-south1" : totalHours < 8.5
                ? "asia-southeast1" : totalHours < 9.4 ? "asia-northeast1" : "australia-southeast1";
        }

        /// <summary>Deletes the number that Unity's services know this headset by. The next online game gets a new one.</summary>
        public static void ForgetMe()
        {
            if (MultiplayerManager.Online || busy)
                return;
            FriendsManager.PauseNotes();
            busy = true;
            statusText = "One moment...";
            Ping();
            Run_(Forget_());
        }

        static IEnumerator Forget_()
        {
            var reply = new Reply();
            if (string.IsNullOrEmpty(SaveSystem.Data.online))
            {
                reply.code = 200;
            }
            else
            {
                yield return SignIn(reply);
                if (reply.Ok)
                {
                    yield return FriendsManager.EmptyNote();
                    using (var request = SendRequest("DELETE", Auth + "users/" + myPlayerId, null, true, 8))
                    {
                        request.SetRequestHeader("ProjectId", Project);
                        yield return request.SendWebRequest();
                        reply.code = request.result == UnityWebRequest.Result.ConnectionError ? 0 : request.responseCode;
                    }
                }
            }

            if (reply.Ok)
            {
                SaveSystem.Data.online = "";
                token = "";
                swept = false;
                SaveSystem.Write();
            }

            busy = false;
            statusText = "";
            GameMenus.Toast(reply.Ok ? "YOUR ONLINE NUMBER IS DELETED" : reply.Why.ToUpper(),
                reply.Ok ? "You get a new one when you play online again" : "", 4, reply.Ok ? new Color(.6f, 1, .7f)
                : new Color(1, .7f, .5f));
            Ping();
        }
    }
}
