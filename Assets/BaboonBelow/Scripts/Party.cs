using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Networking.Transport.Relay;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>
    /// Every shared game has a code, and everybody with the same code plays together. Games on your own Wi-Fi are found
    /// directly. For everybody else, Unity's Lobby service knows which game belongs to a code, and Unity's Relay passes
    /// the messages on. As long as you play alone, nothing goes to the internet.
    /// </summary>
    public static partial class Party
    {
        public enum Mode { Alone, Public, Code }
        /// <summary>A public game on the list.</summary>
        public sealed class Game { public string id, code, host; public int players, floor; public DateTime born; }
        public const int Min = 3, Max = 10; public static Mode mode; public static string code = "", say = ""; public static bool busy, internet; public static int changes; public static readonly List<Game> games = new List<Game>(); public static bool looked;
        public static string project = "";
        /// <summary>The player said yes to online play. Before that, nothing goes to the internet.</summary>
        public static bool Allowed => Save.D.net == 1; public static bool Asked => Save.D.net != 0;
        public static void Allow(bool yes) { Save.D.net = yes ? 1 : 2; Save.Dirty(); say = ""; Ping(); }

        static int job, talking, checks; static bool host, asking, signing, mix; static string lobby = "", relay = "", token = "", my = "", refused, told = ""; static float tokenTill, beatAt, tellAt, lookAt, retryAt, checkAt; static DateTime born; static readonly Dictionary<string, float> dead = new Dictionary<string, float>(); static bool swept;
        const string Auth = "https://player-auth.services.api.unity.com/v1/", Rly = "https://relay-allocations.services.api.unity.com/v1/", Lob = "https://lobby.services.api.unity.com/v1/";
        static float Now => Time.realtimeSinceStartup; static string Pub => "public " + K.Version; static string Key(string c) => Social.Hash("code " + K.Version + " " + c);
        static void Ping() => changes++;

        // ---------- what the player can do
        /// <summary>Letters and numbers only, so a code is easy to say and to type.</summary>
        public static string Norm(string s) { var o = new StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if ((c >= 'A' && c <= 'Z' || c >= '0' && c <= '9') && o.Length < Max) o.Append(c); return o.ToString(); }
        /// <summary>What the signs say.</summary>
        public static string Sign => mode == Mode.Alone || code == "" ? busy ? "ONE MOMENT..." : "SINGLE PLAYER" : code;
        public static string Count => mode == Mode.Alone || code == "" ? "" : Player.All.Count + "/" + K.MaxPlayers;
        /// <summary>Single player: nobody can join.</summary>
        public static void Alone(string why = "You are playing alone now") { bool was = Net.Online; job++; Out(); if (was) { Net.Stop(); Main.LeftGame(why); } busy = false; say = ""; Ping(); }
        /// <summary>Goes to the game with this code. If there is none yet, you open it.</summary>
        public static void Go(string c) { c = Norm(c); if (Net.Online && c == code || Bans.Stop()) return; if (c.Length < Min) { say = "A code needs at least " + Min + " letters or numbers"; Ping(); return; } if (Words.Bad(c)) { say = "Please choose a different code"; Ping(); return; } Save.D.myCode = c; Save.Dirty(); Begin("You left the game"); Run_(Enter(c, Mode.Code, job)); }
        /// <summary>Joins any public game. If there is none, you open one with a random code.</summary>
        public static void Any() { if (Social.Hidden || !Allowed || Bans.Stop()) return; Begin("You left the game"); Run_(Quick(job)); }
        /// <summary>Opens a new public game.</summary>
        public static void New() { if (Social.Hidden || !Allowed || Bans.Stop()) return; Begin("You left the game"); Run_(Open(Words.Random(), Mode.Public, job)); }
        /// <summary>Opens a game with a random code, for example because you invited a friend. Players on your Wi-Fi can come in at once.</summary>
        public static void Quietly() { if (Net.role != Net.Role.Solo || Bans.Stop()) return; job++; Out(); Run_(Open(Words.Random(), Mode.Code, job)); }
        /// <summary>Visits somebody on the same Wi-Fi without knowing the code.</summary>
        public static void Visit(string ip) { if (Bans.Stop()) return; Begin("You left the game"); Run_(Visit_(ip, job)); }
        static IEnumerator Visit_(string ip, int j) { say = "Joining..."; Ping(); yield return Home(j); if (j != job) yield break; Net.Join(ip); yield return Wait(j); if (j == job && Net.role != Net.Role.Client) Fail(refused ?? "No answer. Is your friend still there?"); }
        /// <summary>What headsets on the same Wi-Fi hear about our code. They can only recognise it, not read it.</summary>
        public static string Tag => mode == Mode.Alone || code == "" ? "" : Key(code);
        public static void Join(Game g) { if (Social.Hidden || Bans.Stop()) return; Begin("You left the game"); Run_(Enter(g.code, Mode.Public, job)); }
        static void Begin(string why) { job++; Out(); if (Net.Online) { Net.Stop(); Main.LeftGame(why); } busy = true; refused = null; say = ""; Ping(); }
        static void Run_(IEnumerator e) { if (Main.I) Main.I.StartCoroutine(e); }
        /// <summary>We are not in a shared game any more. A game we opened gets crossed off the list.</summary>
        static void Out() { if (host && lobby != "") Run_(Cross(lobby)); mode = Mode.Alone; code = ""; host = internet = mix = false; lobby = relay = told = ""; Social.Soon(); Ping(); }
        static IEnumerator Cross(string id) { yield return Call("DELETE", Lob + id, null, new Reply()); }
        public static void Reset() { job++; mode = Mode.Alone; code = say = lobby = relay = told = ""; busy = host = internet = asking = signing = looked = swept = false; talking = 0; games.Clear(); dead.Clear(); token = ""; lookAt = retryAt = findAt = 0; }
        /// <summary>The game closes. The code should be free again right away, so this waits a moment for the answer.</summary>
        public static void Bye()
        {
            if (!host || lobby == "" || token == "") return; host = false; try { using (var q = Ask("DELETE", Lob + lobby, null, true, 2)) { q.SendWebRequest(); for (int i = 0; i < 70 && !q.isDone; i++) System.Threading.Thread.Sleep(15); if (Main.testing) Tests.Say("WEB goodbye " + q.isDone + " " + q.responseCode); } } catch (Exception e) { Debug.Log("Could not say goodbye: " + e.Message); }
        }

        // ---------- finding and opening games
        static IEnumerator Home(int j) { while (Run.phase == Phase.Loading && j == job) yield return null; }
        static bool In => Net.role == Net.Role.Client && !Net.joining;
        static IEnumerator Enter(string c, Mode m, int j, bool again = false)
        {
            busy = true; refused = null; say = "Looking for " + c + "..."; Ping(); yield return Home(j); if (j != job) yield break; var near = Twin(c);
            if (near != null) { Net.Join(near.ep.Address.ToString(), c); yield return Wait(j); if (j != job || In) yield break; if (refused != null) { Fail(refused); yield break; } }
            var r = new Reply(); yield return SignIn(r); if (j != job) yield break; if (!r.Ok && m == Mode.Public) { Fail(r.Why); yield break; }
            // a second look, because somebody else may have opened the game while we knocked on a dead door
            for (int k = 0; k < 2 && r.Ok; k++)
            {
                var l = new List<Game>(); yield return Find("S1", Key(c), l, r); if (j != job) yield break; if (l.Count == 0) break; for (int i = 0; i < Mathf.Min(3, l.Count); i++) { yield return Into(l[i], c, j); if (j != job || In) yield break; if (refused != null && !again) { Fail(refused); yield break; } refused = null; }
            }
            if (m == Mode.Public && !again) { Fail(r.Ok ? "That game is gone. Pick another one" : r.Why); LookNow(); yield break; } yield return Open(c, m, j);
        }
        static IEnumerator Quick(int j)
        {
            busy = true; say = "Looking for a public game..."; Ping(); yield return Home(j); var r = new Reply(); yield return SignIn(r); if (j != job) yield break; if (!r.Ok) { Fail(r.Why); yield break; }
            var l = new List<Game>(); yield return Find("S2", Pub, l, r); if (j != job) yield break; if (!r.Ok) { Fail(r.Why); yield break; } l.RemoveAll(g => g.players >= K.MaxPlayers); l.Sort((a, b) => a.floor == 0 != (b.floor == 0) ? a.floor == 0 ? -1 : 1 : b.players != a.players ? b.players - a.players : a.born.CompareTo(b.born));
            for (int i = 0; i < Mathf.Min(4, l.Count); i++) { refused = null; yield return Into(l[i], l[i].code, j); if (j != job || In) yield break; }
            refused = null; yield return Open(Words.Random(), Mode.Public, j); if (j == job) mix = true;
        }
        /// <summary>A headset on this Wi-Fi that has the same code open.</summary>
        static Social.Seen Twin(string c) => Social.seen.Find(s => s.host && s.room == Key(c) && s.players < K.MaxPlayers);
        /// <summary>Asks the lobby for the way to a game and goes there.</summary>
        static IEnumerator Into(Game g, string c, int j)
        {
            if (g.players >= K.MaxPlayers) { refused = "That game is full"; yield break; } var r = new Reply(); yield return Call("POST", Lob + g.id + "/join", "{}", r); if (r.Ok) Run_(Forget(g.id)); if (j != job) yield break; if (!r.Ok) { if (r.code == 403) refused = "That game is full"; yield break; }
            into = From<Entry>(r.text).data.r.value; yield return Call("POST", Rly + "join", "{\"joinCode\":\"" + into + "\"}", r); if (j != job) yield break; if (!r.Ok) { dead[g.id] = Now + 45; yield break; }
            RelayServerData to; try { to = Way(From<Answer>(r.text).data.allocation, true); } catch (Exception e) { Debug.LogException(e); yield break; }
            Net.Join(to, c); yield return Wait(j); if (j == job && !In && refused == null) dead[g.id] = Now + 45;
        }
        /// <summary>We only looked something up in there. Being on the lobby's list is not needed for playing.</summary>
        static IEnumerator Forget(string id) { yield return Call("DELETE", Lob + id + "/players/" + my, null, new Reply()); }
        static IEnumerator Wait(int j) { while (Net.joining && j == job) yield return null; }
        static IEnumerator Open(string c, Mode m, int j)
        {
            yield return Home(j); if (j != job) yield break; bool lan = Net.Host(!Social.Hidden); mode = m; code = c; host = true; internet = false; say = "Opening the game..."; Social.Soon(); Ping(); var r = new Reply(); yield return Link(j, r); if (j != job) yield break; busy = false; checkAt = Now + 1.5f; checks = 0;
            if (!internet) { if (!lan || m == Mode.Public) { string why = r.Why; Alone(why); say = why; Ping(); yield break; } say = Allowed ? "No internet: only players on this Wi-Fi can join" : "Only players on this Wi-Fi can join"; retryAt = Allowed ? Now + 20 : 0; } else say = "";
            Snd.Ui("cheer", .5f); UI.Toast(m == Mode.Public ? "PUBLIC GAME OPEN" : "GAME OPEN", "The code is  " + c, 5, new Color(.6f, 1, .7f)); Ping();
        }
        /// <summary>
        /// Two people may have typed the same code at the same moment, or our headset slept while the others went on without us.
        /// So whoever waits alone in the castle looks around now and then, and goes to a game with the same code that is older or already has players.
        /// Somebody who wanted any public game goes to every older one.
        /// </summary>
        static IEnumerator Check(int j)
        {
            string c = code; var m = mode; var near = Twin(c); if (near != null && (near.players > 1 || string.CompareOrdinal(near.b.uid, Save.D.uid) < 0)) { Move(c, m); yield break; } if (!internet) yield break;
            var r = new Reply(); var l = new List<Game>(); if (mix && m == Mode.Public) { yield return Find("S2", Pub, l, r); if (j != job || !Lonely) yield break; var g = l.Find(q => q.players < K.MaxPlayers && Older(q)); if (g != null) Move(g.code, m); yield break; }
            yield return Find("S1", Key(c), l, r); if (Main.testing) Tests.Say("DO check: " + l.Count + " others, code " + r.code + ", mine born " + born.ToString("mm:ss.fff") + string.Join("", l.ConvertAll(q => ", other born " + q.born.ToString("mm:ss.fff") + " players " + q.players + " older " + Older(q)))); if (j != job || !Lonely) yield break; if (l.Exists(q => q.players < K.MaxPlayers && (q.players > 1 || Older(q)))) Move(c, m);
        }
        static bool Older(Game q) => q.born < born || q.born == born && string.CompareOrdinal(q.id, lobby) < 0;
        static bool Lonely => host && !busy && mode != Mode.Alone && Player.All.Count == 1 && Run.phase == Phase.Camp;
        static void Move(string c, Mode m) { int j = ++job; Out(); Net.Stop(); busy = true; Ping(); Run_(Enter(c, m, j, true)); }
        /// <summary>Opens the door to the internet and writes the game on the list.</summary>
        static IEnumerator Link(int j, Reply r)
        {
            talking++; try
            {
                yield return SignIn(r); if (j != job || !r.Ok) yield break;
                if (relay == "" || !Net.RelayUp)
                {
                    relay = ""; yield return Call("POST", Rly + "allocate", "{\"maxConnections\":" + (K.MaxPlayers - 1) + ",\"region\":\"" + Region() + "\"}", r); if (j == job && !r.Ok && r.code != 0) yield return Call("POST", Rly + "allocate", "{\"maxConnections\":" + (K.MaxPlayers - 1) + "}", r); if (j != job || !r.Ok) yield break;
                    var a = From<Answer>(r.text).data.allocation; RelayServerData to; try { to = Way(a, false); } catch (Exception e) { Debug.LogException(e); r.code = 0; yield break; } if (!Net.Relay(to)) { r.code = 0; yield break; }
                    yield return Call("POST", Rly + "joincode", "{\"allocationId\":\"" + a.allocationId + "\"}", r); if (j != job || !r.Ok) yield break; relay = From<Answer>(r.text).data.joinCode;
                }
                if (lobby != "") { yield return Call("POST", Lob + lobby, "{\"data\":{\"r\":" + V(relay, "member") + "}}", r); if (j != job) yield break; if (r.code == 404 || r.code == 403) lobby = ""; else if (!r.Ok) yield break; }
                if (lobby == "") { told = Told(); yield return Call("POST", Lob + "create", "{\"name\":\"Baboon Below\",\"maxPlayers\":30,\"isLocked\":" + (Full ? "true" : "false") + ",\"data\":{\"c\":" + V(Key(code), "public", "S1") + ",\"k\":" + V(mode == Mode.Public ? Pub : "code " + K.Version, "public", "S2") + (mode == Mode.Public ? ",\"code\":" + V(code, "public") : "") + ",\"r\":" + V(relay, "member") + "," + Live() + "}}", r); if (j != job) { if (r.Ok) Run_(Cross(From<Entry>(r.text).id)); yield break; } if (r.Ok) { var e = From<Entry>(r.text); lobby = e.id; born = Date(e.created); } }
                if (r.Ok) { internet = true; beatAt = Now + 10; tellAt = Now + 2; Ping(); }
            }
            finally { talking--; }
        }
        static void Fail(string why) { busy = false; mode = Mode.Alone; code = ""; host = internet = false; say = why; UI.Toast(why.ToUpper(), "", 3.5f, new Color(1, .7f, .5f)); Ping(); }

        // ---------- called by the connection
        /// <summary>The host let us in and told us the code.</summary>
        public static void Inside(string c, int m) { c = Norm(c); if (Words.Bad(c)) c = ""; busy = host = false; internet = false; lobby = ""; code = c; if (UI.PanelOpen) UI.Close(); Time.timeScale = Main.baseScale; mode = c == "" ? Mode.Code : (Mode)Mathf.Clamp(m, 1, 2); say = ""; Ping(); foreach (var p in Player.All) if (!p.local && Social.Blocked(p.uid)) { UI.Toast(p.name.ToUpper() + " IS IN THIS GAME", "You blocked them. You can leave at any time", 6, new Color(1, .7f, .5f)); break; } }
        /// <summary>The host said no. Returns true while we are still looking and can try something else.</summary>
        public static bool Refused(string why) { if (!busy) { job++; Out(); say = why; return false; } refused = why; return true; }
        /// <summary>
        /// The connection is gone. While looking for a game that only means: try the next one. If the host left in the middle,
        /// everybody who stays meets again in the same code: the first one opens it, the others follow.
        /// </summary>
        public static bool Gone(bool was, int id)
        {
            if (busy && !was) return true; if (!was || mode == Mode.Alone || code == "") { if (!busy) { job++; Out(); } return false; }
            string c = code; var m = mode; int j = ++job; foreach (var s in Social.seen) if (s.room == Key(c)) { s.host = false; s.room = ""; } Out(); busy = true; Main.LeftGame("The host left"); say = "The host left. Staying in " + c + "..."; Ping(); Run_(Meet(c, m, j, Mathf.Max(0, id - 1) * 2.2f + UnityEngine.Random.Range(0, .3f))); return true;
        }
        static IEnumerator Meet(string c, Mode m, int j, float after) { yield return new WaitForSecondsRealtime(after); if (j == job) yield return Enter(c, m, j, true); }

        // ---------- keeping an open game on the list
        static bool Full => Player.All.Count >= K.MaxPlayers; static string Told() => Player.All.Count + "/" + (Run.phase == Phase.Dungeon ? Run.floor + 1 : 0);
        static string Live() => "\"n\":" + V(Player.All.Count.ToString(), "public") + ",\"w\":" + V((Run.phase == Phase.Dungeon ? Run.floor + 1 : 0).ToString(), "public");
        public static void Tick()
        {
            if (mode != Mode.Alone && !busy && Net.role == Net.Role.Solo) { job++; Out(); }
            if (!host || busy || talking > 0 || Net.role != Net.Role.Host) return; float t = Now;
            if (t > checkAt) { checkAt = t + (++checks < 3 ? 3 : mix ? 12 : 25); if (Lonely) Run_(Check(job)); }
            if (!internet) { if (retryAt > 0 && t > retryAt) { retryAt = t + 25; Run_(Again()); } return; }
            if (Net.RelayLost) { internet = false; retryAt = t + 20; Run_(Again()); return; }
            if (t > beatAt) { beatAt = t + 10; Run_(Beat(job)); } else if (t > tellAt && told != Told()) { tellAt = t + 2.5f; Run_(Tell(job)); }
        }
        static IEnumerator Again() { int j = job; var r = new Reply(); yield return Link(j, r); if (j == job && internet) { say = ""; checkAt = Now + 1.5f; checks = 0; Ping(); } }
        static IEnumerator Beat(int j) { var r = new Reply(); yield return Call("POST", Lob + lobby + "/heartbeat", "{}", r); if (j == job && r.code == 404) { lobby = ""; internet = false; retryAt = Now + 25; Run_(Again()); } }
        static IEnumerator Tell(int j) { string k = Told(); var r = new Reply(); yield return Call("POST", Lob + lobby, "{\"isLocked\":" + (Full ? "true" : "false") + ",\"data\":{" + Live() + "}}", r); if (j == job && r.Ok) told = k; }

        // ---------- the list of public games
        /// <summary>Keeps the list fresh while somebody looks at it.</summary>
        public static void Look() { if (asking || Now < lookAt || Social.Hidden || !Allowed) return; lookAt = Now + 6; Run_(List()); }
        public static void LookNow() { lookAt = 0; }
        static IEnumerator List() { asking = true; var r = new Reply(); yield return SignIn(r); if (r.Ok) { var l = new List<Game>(); yield return Find("S2", Pub, l, r); if (r.Ok) { l.RemoveAll(g => g.players >= K.MaxPlayers || g.id == lobby); l.Sort((a, b) => b.players != a.players ? b.players - a.players : a.born.CompareTo(b.born)); games.Clear(); games.AddRange(l); } } looked = true; if (!r.Ok && !busy) say = r.Why; else if (say == NoNet) say = ""; asking = false; Ping(); }

        // ---------- talking to the services
        internal const string NoNet = "No internet connection";
        sealed class Reply { public long code; public string text = ""; public bool Ok => code >= 200 && code < 300; public string Why => code == 0 ? NoNet : code == -2 ? "You are banned from online games" : code < 0 ? "Online play is switched off. You can change that under PRIVACY" : code == 429 ? "Too many tries. Wait a moment" : "The online service does not answer right now"; }
        [Serializable] class Val { public string value = ""; }
        [Serializable] class Bag { public Val code = new Val(), n = new Val(), w = new Val(), r = new Val(); }
        [Serializable] class Entry { public string id = "", hostId = "", created = ""; public Bag data = new Bag(); }
        [Serializable] class Found { public Entry[] results = new Entry[0]; }
        [Serializable] class Session { public string idToken = "", sessionToken = "", userId = ""; public int expiresIn; }
        [Serializable] class End { public string connectionType = "", host = ""; public int port; }
        [Serializable] class Alloc { public string allocationId = "", allocationIdBytes = "", connectionData = "", hostConnectionData = "", key = ""; public End[] serverEndpoints = new End[0]; }
        [Serializable] class Data { public Alloc allocation = new Alloc(); public string joinCode = ""; }
        [Serializable] class Answer { public Data data = new Data(); }
        static T From<T>(string s) where T : new() { try { return JsonUtility.FromJson<T>(s) ?? new T(); } catch { return new T(); } }
        static string V(string v, string who, string index = null) => "{\"value\":\"" + v + "\",\"visibility\":\"" + who + "\"" + (index == null ? "" : ",\"index\":\"" + index + "\"") + "}";
        static DateTime Date(string s) => DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var d) ? d : DateTime.MaxValue;
        static int Int(string s, int a, int b) => int.TryParse(s, out int v) ? Mathf.Clamp(v, a, b) : a;
        /// <summary>The number of this game at Unity's services. The build writes it into a small file, because everything that names the owner is left out of the game.</summary>
        static string Project { get { if (project == "") { var t = Resources.Load<TextAsset>("online"); project = t ? t.text.Trim() : Application.cloudProjectId ?? ""; } return project; } }
        static UnityWebRequest Ask(string verb, string url, string body, bool known, int secs)
        {
            if (Tests.offline) url = "http://127.0.0.1:9/"; var q = new UnityWebRequest(url, verb) { downloadHandler = new DownloadHandlerBuffer(), timeout = secs }; if (body != null) { q.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)); q.SetRequestHeader("Content-Type", "application/json"); } if (known) q.SetRequestHeader("Authorization", "Bearer " + token); else q.SetRequestHeader("ProjectId", Project); return q;
        }
        static IEnumerator Call(string verb, string url, string body, Reply r, bool known = true)
        {
            if (known && Now > tokenTill) { var s = new Reply(); yield return SignIn(s); if (!s.Ok) { r.code = s.code; r.text = s.text; yield break; } }
            for (int i = 0; i < 2; i++)
            {
                using (var q = Ask(verb, url, body, known, 8)) { yield return q.SendWebRequest(); r.code = q.result == UnityWebRequest.Result.ConnectionError ? 0 : q.responseCode; r.text = q.downloadHandler.text ?? ""; if (r.Ok) Bans.Clock(q.GetResponseHeader("Date")); }
                if (Main.testing) Tests.Say("WEB " + verb + " " + url.Replace(Auth, "auth/").Replace(Rly, "relay/").Replace(Lob, "lobby/").Replace(Cloud + Project + "/players/" + Owner.Board, "shelf").Replace(Cloud + Project + "/players/", "room/") + " " + r.code + (r.Ok ? "" : " " + r.text)); if (r.code == 401 && known && !signing && i == 0) { token = ""; var s = new Reply(); yield return SignIn(s); if (!s.Ok) yield break; continue; } if (r.code != 429 && r.code < 500) yield break; yield return new WaitForSecondsRealtime(1.6f);
            }
        }
        /// <summary>Every headset gets a number from Unity, without any name or account. Without a number there is no online play.</summary>
        static IEnumerator SignIn(Reply r)
        {
            while (signing) yield return null; signing = true; try { yield return SignIn_(r); } finally { signing = false; }
        }
        static IEnumerator SignIn_(Reply r)
        {
            if (!Allowed) { r.code = -1; yield break; } if (token != "" && Now < tokenTill) { if (!Bans.Fresh) yield return Bans.Look(); r.code = Bans.Mine != null ? -2 : 200; yield break; } if (Project == "") { r.code = 404; yield break; }
            r.code = 401; if (!string.IsNullOrEmpty(Save.D.online)) yield return Call("POST", Auth + "authentication/session-token", "{\"sessionToken\":\"" + Save.D.online + "\"}", r, false); if (!r.Ok && (r.code == 401 || r.code == 403 || r.code == 404 || r.code == 400)) yield return Call("POST", Auth + "authentication/anonymous", "{}", r, false); if (!r.Ok) yield break;
            var s = From<Session>(r.text); token = s.idToken; my = s.userId; tokenTill = Now + Mathf.Max(60, s.expiresIn - 300); if (s.sessionToken != "" && s.sessionToken != Save.D.online) { Save.D.online = s.sessionToken; Save.Dirty(); } if (token == "") { r.code = 404; yield break; } if (!Bans.Fresh) yield return Bans.Look(); if (Bans.Mine != null) { r.code = -2; yield break; }
            // games of ours that are still on the list from last time, for example because the headset was switched off
            if (!swept) { swept = true; var h = new Reply(); yield return Call("GET", Lob + "hosted", null, h); if (h.Ok) foreach (var id in Ids(h.text)) if (id != lobby) yield return Call("DELETE", Lob + id, null, new Reply()); }
        }
        [Serializable] class Hosted { public string[] lobbyIds = new string[0]; }
        static string[] Ids(string s) { var h = From<Hosted>(s); if (h.lobbyIds != null && h.lobbyIds.Length > 0) return h.lobbyIds; return s.StartsWith("[") ? From<Hosted>("{\"lobbyIds\":" + s + "}").lobbyIds ?? new string[0] : new string[0]; }
        static float findAt;
        /// <summary>Searches the list. The service allows one search a second.</summary>
        static IEnumerator Find(string index, string value, List<Game> into, Reply r)
        {
            while (Now < findAt) yield return null; findAt = Now + 1.1f; yield return Call("POST", Lob + "query", "{\"count\":50,\"filter\":[{\"field\":\"" + index + "\",\"op\":\"EQ\",\"value\":\"" + value + "\"}]}", r); if (!r.Ok) yield break;
            foreach (var e in From<Found>(r.text).results) { if (e.hostId == my || dead.TryGetValue(e.id, out float until) && Now < until) continue; string c = Norm(e.data.code.value); into.Add(new Game { id = e.id, host = e.hostId, code = Words.Bad(c) ? "" : c, players = Int(e.data.n.value, 1, 9), floor = Int(e.data.w.value, 0, 999), born = Date(e.created) }); } if (index == "S2") into.RemoveAll(g => g.code == ""); into.Sort((a, b) => a.born != b.born ? a.born.CompareTo(b.born) : string.CompareOrdinal(a.id, b.id));
        }
        /// <summary>The address of the relay, with an encrypted connection.</summary>
        static RelayServerData Way(Alloc a, bool guest) { End e = null; foreach (var q in a.serverEndpoints) if (q.connectionType == "dtls") e = q; if (e == null) throw new Exception("The relay offers no encrypted connection"); var c = Convert.FromBase64String(a.connectionData); return new RelayServerData(e.host, (ushort)e.port, Convert.FromBase64String(a.allocationIdBytes), c, guest ? Convert.FromBase64String(a.hostConnectionData) : c, Convert.FromBase64String(a.key), true); }
        /// <summary>The relay should be close to the players. The clock tells roughly where on earth we are.</summary>
        static string Region() { double h = (DateTime.Now - DateTime.UtcNow).TotalHours; return h < -6.5 ? "us-west1" : h < -5.5 ? "us-central1" : h < -3.5 ? "us-east1" : h < -1.5 ? "southamerica-east1" : h < 3.4 ? "europe-west4" : h < 6.7 ? "asia-south1" : h < 8.5 ? "asia-southeast1" : h < 9.4 ? "asia-northeast1" : "australia-southeast1"; }

        /// <summary>Deletes the number that Unity's services know this headset by. The next online game gets a new one.</summary>
        public static void ForgetMe() { if (Net.Online || busy) return; busy = true; say = "One moment..."; Ping(); Run_(Forget_()); }
        static IEnumerator Forget_() { var r = new Reply(); if (string.IsNullOrEmpty(Save.D.online)) r.code = 200; else { yield return SignIn(r); if (r.Ok) { using (var q = Ask("DELETE", Auth + "users/" + my, null, true, 8)) { q.SetRequestHeader("ProjectId", Project); yield return q.SendWebRequest(); r.code = q.result == UnityWebRequest.Result.ConnectionError ? 0 : q.responseCode; } } } if (r.Ok) { Save.D.online = ""; token = ""; swept = false; Save.Write(); } busy = false; say = ""; UI.Toast(r.Ok ? "YOUR ONLINE NUMBER IS DELETED" : r.Why.ToUpper(), r.Ok ? "You get a new one when you play online again" : "", 4, r.Ok ? new Color(.6f, 1, .7f) : new Color(1, .7f, .5f)); Ping(); }
    }

    /// <summary>Random codes for public games, and a filter for words nobody wants to read.</summary>
    public static class Words
    {
        static readonly string[] nice = { "BANANA", "MANGO", "KIWI", "COCO", "PAPAYA", "JUNGLE", "BABOON", "MONKEY", "CASTLE", "HAMMER", "GOLDEN", "LAVA", "MOSS", "TIGER", "PARROT", "COCOA", "LEMON", "PEACH", "MELON", "BERRY", "CHERRY", "TURBO", "ROCKET", "PIRATE", "CROWN", "WIZARD", "GHOST", "SPIDER", "PORTAL", "CRYPT", "EMBER", "FROST", "TOTEM", "DRUM", "VINE", "CAVE", "KNIGHT", "SHIELD", "BOMB", "TREASURE" };
        public static string Random() { var w = nice[UnityEngine.Random.Range(0, nice.Length)]; int n; do n = UnityEngine.Random.Range(10, w.Length < 8 ? 1000 : 100); while (Array.IndexOf(silly, n) >= 0); return w + n; } static readonly int[] silly = { 13, 14, 18, 28, 69, 88, 187, 311, 420, 666, 911 };
        // moved by one letter, so nobody has to read them here either
        static readonly string[] any = "gvdl,tiju,cjudi,dvou,ojhhfs,ojhhb,gbhhpu,gbhpu,ojhhvi,qpso,qfojt,wbhjob,sbqjtu,ijumfs,xipsf,tmvu,ejmep,cbtubse,qvttz,sfubse,cpofs,ljlf,ezlf,usbooz,dijol,ljmmzpvstfmg,ljmmvstfmg,npmftu,nbtuvscbu,cppcjft,xbolfs,ipmpdbvtu,qfepqijmf,kfslpgg,cmpxkpc,iboekpc,bttipmf,evncbtt,kbdlbtt,gbubtt".Split(',');
        static readonly string[] whole = "btt,dpdl,ejdl,gbh,ob{j,ob{jt,lll,tfy,tfyz,dvn,bobm,bovt,ujut,cppct,dpdlt,ejdlt,bttft,sbqf,sbqfe,tqjd,lzt,qfep,xbol,bstf,ipf,ipft,gvl,gdl,tugv,xug,dppo,ipnp,mftcp,uxbu".Split(',');
        static string Plain(string s) { var o = new StringBuilder(); foreach (char c0 in (s ?? "").ToLowerInvariant()) { char c = c0 switch { '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '7' => 't', '8' => 'b', _ => c0 }; if (c >= 'a' && c <= 'z') o.Append(c); } return o.ToString(); }
        static string Back(string s) { var o = new StringBuilder(); foreach (char c in s) o.Append((char)(c - 1)); return o.ToString(); }
        static string[] a, w;
        public static bool Bad(string s) { if (a == null) { a = Array.ConvertAll(any, Back); w = Array.ConvertAll(whole, Back); } var p = Plain(s); if (p == "") return false; foreach (var x in a) if (p.Contains(x)) return true; return Array.IndexOf(w, p) >= 0; }
    }
}
