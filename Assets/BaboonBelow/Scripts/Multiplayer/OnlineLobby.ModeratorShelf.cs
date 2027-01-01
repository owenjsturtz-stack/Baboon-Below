using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>The online shelf with the papers of the moderators.</summary>
    public static partial class OnlineLobby
    {
        [Serializable]
        class Laid
        {
            public string key = "";
            public string value = "";
            public string writeLock = "";
        }

        [Serializable]
        class Rack
        {
            public Laid[] results = new Laid[0];
        }

        static string ShelfUrl(string shelf) => Cloud + Project + "/players/" + shelf + "/public/items";
        /// <summary>Signs in. The answer is null when that worked, otherwise the reason.</summary>
        internal static IEnumerator Ready(Action<string> why)
        {
            var reply = new Reply();
            yield return SignIn(reply);
            why(reply.Ok ? null : reply.Why);
        }

        /// <summary>Reads what lies on somebody's shelf, one text for every key. Null means: no answer. The second thing is the lock of the last key: a change with an old lock is refused.</summary>
        internal static IEnumerator Take(string shelf, Action<string[], string> got, params string[] keys)
        {
            if (string.IsNullOrEmpty(shelf))
            {
                got(null, null);
                yield break;
            }

            var reply = new Reply();
            yield return Call("GET", ShelfUrl(shelf) + "?keys=" + string.Join("&keys=", keys), null, reply);
            if (!reply.Ok && reply.code != 404)
            {
                got(null, null);
                yield break;
            }

            var laids = reply.Ok ? From<Rack>(reply.text).results : null;
            var values = new string[keys.Length];
            string wl = null;
            for (int i = 0; i < values.Length; i++)
            {
                Laid laid = null;
                if (laids != null)
                {
                    foreach (var q in laids)
                    {
                        if (q.key == keys[i])
                            laid = q;
                    }
                }

                values[i] = laid?.value ?? "";
                wl = laid?.writeLock;
            }

            got(values, string.IsNullOrEmpty(wl) ? null : wl);
        }

        /// <summary>Signs in as the owner of a shelf, next to our own number.</summary>
        static IEnumerator Visit_(string session, Action<Session, long> got)
        {
            var reply = new Reply();
            yield return Call("POST", Auth + "authentication/session-token", "{\"sessionToken\":\"" + session + "\"}", reply, false);
            var s = reply.Ok ? From<Session>(reply.text) : null;
            if (s != null && s.idToken == "")
                s = null;
            got(s, reply.Ok ? 404 : reply.code);
        }

        /// <summary>Writes something onto a shelf. With a lock it only works while nobody else has changed it (409).</summary>
        internal static IEnumerator Store(string session, string shelf, string key, string value, string wl, Action<long> done)
        {
            Session s = null;
            long c = 0;
            yield return Visit_(session, (x, y) =>
            {
                s = x;
                c = y;
            });
            if (s == null)
            {
                done(c);
                yield break;
            }

            string body = wl == null ? JsonUtility.ToJson(new Item { key = key, value = value })
                : JsonUtility.ToJson(new Laid { key = key, value = value, writeLock = wl });
            using (var request = SendRequest("POST", ShelfUrl(shelf), body, true, 12))
            {
                request.SetRequestHeader("Authorization", "Bearer " + s.idToken);
                yield return request.SendWebRequest();
                done(request.result == UnityWebRequest.Result.ConnectionError ? 0 : request.responseCode);
            }
        }

        /// <summary>A new empty shelf. Answers with its number and the way back in.</summary>
        internal static IEnumerator NewShelf(Action<string, string> got)
        {
            var reply = new Reply();
            yield return Call("POST", Auth + "authentication/anonymous", "{}", reply, false);
            var session = From<Session>(reply.text);
            if (!reply.Ok || session.idToken == "" || session.sessionToken == "")
            {
                got(null, null);
                yield break;
            }

            long c = 0;
            yield return Store(session.sessionToken, session.userId, "room", "BR0", null, x => c = x);
            got(c >= 200 && c < 300 ? session.userId : null, session.sessionToken);
        }

        /// <summary>Nobody needs this shelf any more. Everything on it gets deleted.</summary>
        internal static IEnumerator Drop(string session)
        {
            Session s = null;
            yield return Visit_(session, (x, y) => s = x);
            if (s == null)
                yield break;
            using (var request = SendRequest("DELETE", Auth + "users/" + s.userId, null, true, 8))
            {
                request.SetRequestHeader("ProjectId", Project);
                request.SetRequestHeader("Authorization", "Bearer " + s.idToken);
                yield return request.SendWebRequest();
                if (GameManager.testing)
                    TestSettings.Log("WEB old shelf deleted " + request.responseCode);
            }
        }
    }
}
