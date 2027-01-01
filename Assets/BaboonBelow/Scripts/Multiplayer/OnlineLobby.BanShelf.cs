using System;
using System.Collections;

namespace BB
{
    /// <summary>The online shelf where the ban list is kept.</summary>
    public static partial class OnlineLobby
    {
        const string Cloud = "https://cloud-save.services.api.unity.com/v1/data/projects/";
        static string into = "";
        [Serializable]
        class Item
        {
            public string key = "";
            public string value = "";
        }

        [Serializable]
        class Items
        {
            public Item[] results = new Item[0];
        }

        static string Shelf => Cloud + Project + "/players/" + GameOwner.Board + "/public/items";

        /// <summary>How we are connected with the host. The owner signs it too, so a signature is useless in any other game.</summary>
        internal static string RouteText(bool far) => far ? "r:" + (MultiplayerManager.IsHost ? relay : into) : "lan";
        internal static void ShowStatus(string text)
        {
            statusText = text;
            Ping();
        }

        /// <summary>Reads something that the owner put online for everybody. Null means: no answer.</summary>
        internal static IEnumerator Take(string key, Action<string> got)
        {
            var reply = new Reply();
            yield return Call("GET", Shelf + "?keys=" + key, null, reply);
            if (!reply.Ok)
            {
                got(reply.code == 404 ? "" : null);
                yield break;
            }

            var items = From<Items>(reply.text).results;
            got(items != null && items.Length > 0 ? items[0].value : "");
        }

        /// <summary>Writes it. Only somebody with the owner's key for the shelf can do that.</summary>
        internal static IEnumerator Store(string session, string key, string value, Action<long> done)
        {
            yield return Store(session, GameOwner.Board, key, value, null, done);
        }

        /// <summary>Signs in if needed and gets the newest ban list.</summary>
        internal static IEnumerator Refresh()
        {
            yield return SignIn(new Reply());
        }
    }
}
