using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Every shared game has a code, and everybody with the same code plays together. Games on your own Wi-Fi are found
    /// directly. For everybody else, Unity's Lobby service knows which game belongs to a code, and Unity's Relay passes
    /// the messages on. As long as you play alone, nothing goes to the internet.
    /// </summary>
    public static partial class OnlineLobby
    {
        public enum Mode
        {
            Alone,
            Public,
            Code
        }

        /// <summary>A public game on the list.</summary>
        public sealed class Game
        {
            public string id, code, host;
            public int players, floor;
            public DateTime born;
        }

        public const int MinCodeLength = 3;
        public const int MaxCodeLength = 10;
        public static Mode mode;
        public static string code = "";
        public static string statusText = "";
        public static bool busy, internet;
        public static int changes;
        public static readonly List<Game> games = new List<Game>();
        public static bool looked;
        public static string project = "";
        /// <summary>The player said yes to online play. Before that, nothing goes to the internet.</summary>
        public static bool Allowed => SaveSystem.Data.net == 1;
        public static bool Asked => SaveSystem.Data.net != 0;

        public static void Allow(bool yes)
        {
            SaveSystem.Data.net = yes ? 1 : 2;
            SaveSystem.Dirty();
            // a new installation finds out whether this Meta account is the owner or a moderator
            if (yes && MetaProfile.Exists && GameManager.Instance)
            {
                GameOwner.RecognizeOnce();
                GameManager.Instance.StartCoroutine(BanList.Renew());
            }
            statusText = "";
            Ping();
        }

        static int currentJob, talking, checks;
        static bool host, asking, signing, otherVersion;
        static string lobby = "";
        static string relay = "";
        static string token = "";
        static string myPlayerId = "";
        static string refused;
        static string told = "";
        static float tokenTill, beatAt, tellAt, lookAt, retryAt, checkAt;
        static DateTime born;
        static readonly Dictionary<string, float> dead = new Dictionary<string, float>();
        static bool swept;
        const string Auth = "https://player-auth.services.api.unity.com/v1/";
        const string RelayUrl = "https://relay-allocations.services.api.unity.com/v1/";
        const string LobbyUrl = "https://lobby.services.api.unity.com/v1/";
        static float CurrentTime => Time.realtimeSinceStartup;
        static string PublicListName => "public " + GameConstants.Version;

        static string LobbyKey(string code) => FriendsManager.Hash("code " + GameConstants.Version + " " + code);
        static void Ping() => changes++;
        // ---------- what the player can do
        /// <summary>Letters and numbers only, so a code is easy to say and to type.</summary>
        public static string Norm(string text)
        {
            var output = new StringBuilder();
            foreach (char letter in (text ?? "").ToUpperInvariant())
            {
                if ((letter >= 'A' && letter <= 'Z' || letter >= '0' && letter <= '9') && output.Length < MaxCodeLength)
                    output.Append(letter);
            }

            return output.ToString();
        }

        /// <summary>What the signs say.</summary>
        public static string Sign => mode == Mode.Alone || code == "" ? busy ? "ONE MOMENT..." : "SINGLE PLAYER" : code;
        public static string Count => mode == Mode.Alone || code == "" ? "" : Player.All.Count + "/" + GameConstants.MaxPlayers;

        /// <summary>Single player: nobody can join.</summary>
        public static void Alone(string why = "You are playing alone now")
        {
            bool was = MultiplayerManager.Online;
            currentJob++;
            LeaveOnlineGame();
            if (was)
            {
                MultiplayerManager.Stop();
                GameManager.LeftGame(why);
            }

            busy = false;
            statusText = "";
            Ping();
        }

        /// <summary>Goes to the game with this code. If there is none yet, you open it.</summary>
        public static void JoinByCode(string c)
        {
            c = Norm(c);
            if (MultiplayerManager.Online && c == code || BanList.Stop())
                return;
            if (c.Length < MinCodeLength)
            {
                statusText = "A code needs at least " + MinCodeLength + " letters or numbers";
                Ping();
                return;
            }

            if (CodeWords.IsBadWord(c))
            {
                statusText = "Please choose a different code";
                Ping();
                return;
            }

            SaveSystem.Data.myCode = c;
            SaveSystem.Dirty();
            Begin("You left the game");
            Run_(Enter(c, Mode.Code, currentJob));
        }

        /// <summary>Joins any public game. If there is none, you open one with a random code.</summary>
        public static void JoinAnyPublicGame()
        {
            if (FriendsManager.Hidden || !Allowed || BanList.Stop())
                return;
            Begin("You left the game");
            Run_(Quick(currentJob));
        }

        /// <summary>Opens a new public game.</summary>
        public static void OpenPublicGame()
        {
            if (FriendsManager.Hidden || !Allowed || BanList.Stop())
                return;
            Begin("You left the game");
            Run_(Open(CodeWords.Random(), Mode.Public, currentJob));
        }

        /// <summary>Opens a game with a random code, for example because you invited a friend. Players on your Wi-Fi can come in at once.</summary>
        public static void Quietly()
        {
            if (MultiplayerManager.role != MultiplayerManager.Role.Solo || BanList.Stop())
                return;
            currentJob++;
            LeaveOnlineGame();
            Run_(Open(CodeWords.Random(), Mode.Code, currentJob));
        }

        /// <summary>Visits somebody on the same Wi-Fi without knowing the code.</summary>
        public static void Visit(string ip)
        {
            if (BanList.Stop())
                return;
            Begin("You left the game");
            Run_(Visit_(ip, currentJob));
        }

        static IEnumerator Visit_(string ip, int j)
        {
            statusText = "Joining...";
            Ping();
            yield return Home(j);
            if (j != currentJob)
                yield break;
            MultiplayerManager.Join(ip);
            yield return Wait(j);
            if (j == currentJob && MultiplayerManager.role != MultiplayerManager.Role.Client)
                Fail(refused ?? "No answer. Is your friend still there?");
        }

        /// <summary>What headsets on the same Wi-Fi hear about our code. They can only recognise it, not read it.</summary>
        public static string WifiTag => mode == Mode.Alone || code == "" ? "" : LobbyKey(code);

        public static void Join(Game game)
        {
            if (FriendsManager.Hidden || BanList.Stop())
                return;
            Begin("You left the game");
            Run_(Enter(game.code, Mode.Public, currentJob));
        }

        static void Begin(string why)
        {
            currentJob++;
            LeaveOnlineGame();
            if (MultiplayerManager.Online)
            {
                MultiplayerManager.Stop();
                GameManager.LeftGame(why);
            }

            busy = true;
            refused = null;
            statusText = "";
            Ping();
        }

        static void Run_(IEnumerator e)
        {
            if (GameManager.Instance)
                GameManager.Instance.StartCoroutine(e);
        }

        /// <summary>We are not in a shared game any more. A game we opened gets crossed off the list.</summary>
        static void LeaveOnlineGame()
        {
            if (host && lobby != "")
                Run_(Cross(lobby));
            mode = Mode.Alone;
            code = "";
            host = internet = otherVersion = false;
            lobby = relay = told = "";
            FriendsManager.Soon();
            Ping();
        }

        static IEnumerator Cross(string id)
        {
            yield return Call("DELETE", LobbyUrl + id, null, new Reply());
        }

        public static void Reset()
        {
            currentJob++;
            mode = Mode.Alone;
            code = statusText = lobby = relay = told = "";
            busy = host = internet = asking = signing = looked = swept = false;
            talking = 0;
            games.Clear();
            dead.Clear();
            token = "";
            lookAt = retryAt = findAt = 0;
        }

        /// <summary>The game closes. The code should be free again right away, so this waits a moment for the answer.</summary>
        public static void CloseGame()
        {
            if (!host || lobby == "" || token == "")
                return;
            host = false;
            try
            {
                using (var request = SendRequest("DELETE", LobbyUrl + lobby, null, true, 2))
                {
                    request.SendWebRequest();
                    for (int i = 0; i < 70 && !request.isDone; i++)
                        System.Threading.Thread.Sleep(15);
                    if (GameManager.testing)
                        TestSettings.Log("WEB goodbye " + request.isDone + " " + request.responseCode);
                }
            }
            catch (Exception error)
            {
                Debug.Log("Could not say goodbye: " + error.Message);
            }
        }

        // ---------- finding and opening games
        static IEnumerator Home(int j)
        {
            while (DungeonRun.phase == RunPhase.Loading && j == currentJob)
                yield return null;
        }

        static bool IsGuest => MultiplayerManager.role == MultiplayerManager.Role.Client && !MultiplayerManager.joining;

        // ---------- talking to the services
        internal const string NoNet = "No internet connection";
        static float findAt;
    }
}
