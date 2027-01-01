using System;
using System.Collections;
using UnityEngine;

namespace BB
{
    /// <summary>The small notes that friends leave for each other. Everybody writes only on their own shelf.</summary>
    public static partial class OnlineLobby
    {
        /// <summary>The number of this headset at Unity. Empty until the first time online.</summary>
        public static string MyNumber => Allowed ? myPlayerId : "";

        /// <summary>Puts a note on our own shelf. Whoever knows our number can read it, but nobody else can change it.</summary>
        internal static IEnumerator LeaveNote(string key, string text, Action<bool> done)
        {
            var reply = new Reply();
            yield return SignIn(reply);
            if (reply.Ok)
                yield return Call("POST", ShelfUrl(myPlayerId), JsonUtility.ToJson(new Item { key = key, value = text }), reply);
            done(reply.Ok);
        }
    }
}
