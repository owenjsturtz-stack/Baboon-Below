using System;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>Settings for automatic test runs (only used in the editor and in test builds).</summary>
    public static partial class TestSettings
    {
        public static bool glide;
        public static bool away;
        public static bool doors;
        public static bool armPics;
        public static bool paws;
        public static bool hands;
        /// <summary>The robot is on a floor outside of the world, so nobody should bring it back.</summary>
        public static bool onTestFloor;
        public static bool robot;
        public static bool god;
        public static bool host;
        public static bool walk;
        public static bool tour;
        public static bool gallery;
        public static bool hideMe;
        public static bool rush;
        public static bool tourRooms;
        static Unity.Profiling.ProfilerRecorder rGc;
        static double sGc;
        static long mGc;
        static float retry;
        static Unity.Profiling.ProfilerRecorder rDraw, rPass, rTri, rMem;
        static long mDraw, mPass, mTri;
        static double sDraw, sTri;
        static readonly System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
        static double cpu, cpuMax;
        static int cpuN;
        public static void Begin_()
        {
            if (GameManager.testing)
                stopwatch.Restart();
        }

        public static void End_()
        {
            if (!GameManager.testing || !began)
                return;
            double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
            cpu += totalMilliseconds;
            cpuN++;
            if (DungeonRun.phase == RunPhase.Dungeon && totalMilliseconds > cpuMax)
                cpuMax = totalMilliseconds;
        }

        public static string join, shots, log, script;
        public static bool offline, playNow;
        /// <summary>Several test games share one PC, so each can pretend to be a different headset.</summary>
        public static string device;
        public static int curse;
        public static int daily;
        public static int friends;
        public static int armor = -1;
        public static int only = -1;
        public static int realm = -1;
        public static int seed;
        public static int floor = -1;
        public static int runs = 1;
        public static int boss = -1;
        public static int stop = -1;
        public static float quitAt;
        public static float shotEvery = 20;
        static float nextShot, startTime;
        static int shotN, errors;
        static readonly StringBuilder report = new StringBuilder();
        static int frames;
        static float worst, timeSum;
        static bool began;
        public static int stuck;
        /// <summary>For tests of the connection: pretends that our head flies in a circle at exactly 2 meters a second.</summary>
        public static Vector3 Glide(Vector3 h) => glide
            ? new Vector3(2 * Mathf.Cos(Time.unscaledTime), 1.5f, 2 * Mathf.Sin(Time.unscaledTime)) : h;
        /// <summary>Data on the way through the internet, with an estimate of the envelopes around every message.</summary>
        public static string Data(float secs) => "net in " + (MultiplayerManager.bytesIn / 1024f).ToString("0") + " kB in "
            + MultiplayerManager.packsIn + " parcels, out " + (MultiplayerManager.bytesOut / 1024f).ToString("0") + " kB in "
            + MultiplayerManager.packsOut
            + (secs > 1 ? ", in with envelopes "
            + ((MultiplayerManager.bytesIn + MultiplayerManager.packsIn * 111f) / 1024 / secs).ToString("0.00") + " kB/s" : "");
        /// <summary>Reads test options from the command line of a test build.</summary>
        public static void Read()
        {
            began = false;
            if (!Debug.isDebugBuild)
                return;
            var words = Environment.GetCommandLineArgs();
            for (int i = 0; i < words.Length; i++)
            {
                string value = i + 1 < words.Length ? words[i + 1] : "";
                switch (words[i])
                {
                    case "-bb-bot":
                        robot = true;
                        break;
                    case "-bb-god":
                        god = true;
                        break;
                    case "-bb-host":
                        host = true;
                        break;
                    case "-bb-walk":
                        walk = robot = true;
                        break;
                    case "-bb-tour":
                        tour = robot = true;
                        break;
                    case "-bb-gallery":
                        gallery = robot = hideMe = true;
                        break;
                    case "-bb-fps":
                        Time.captureDeltaTime = 1f / int.Parse(value);
                        QualitySettings.vSyncCount = 0;
                        Application.targetFrameRate = -1;
                        break;
                    case "-bb-join":
                        join = value;
                        break;
                    case "-bb-save":
                        SaveSystem.overrideDir = value;
                        break;
                    case "-bb-rooms":
                        tourRooms = gallery = robot = hideMe = true;
                        break;
                    case "-bb-rush":
                        rush = true;
                        break;
                    case "-bb-hands":
                        hands = robot = true;
                        break;
                    case "-bb-doors":
                        doors = hands = robot = true;
                        break;
                    case "-bb-arms":
                        armPics = hands = robot = true;
                        break;
                    case "-bb-paws":
                        paws = true;
                        break;
                    case "-bb-away":
                        away = hands = robot = true;
                        break;
                    case "-bb-curse":
                        curse = int.Parse(value);
                        break;
                    case "-bb-daily":
                        daily = 1;
                        break;
                    case "-bb-friends":
                        friends = int.Parse(value);
                        robot = FriendsManager.allowPc = true;
                        break;
                    case "-bb-boss":
                        boss = 1;
                        break;
                    case "-bb-seed":
                        seed = int.Parse(value);
                        break;
                    case "-bb-stop":
                        stop = int.Parse(value);
                        break;
                    case "-bb-floor":
                        floor = int.Parse(value);
                        break;
                    case "-bb-shots":
                        shots = value;
                        break;
                    case "-bb-every":
                        shotEvery = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                        break;
                    case "-bb-log":
                        log = value;
                        break;
                    case "-bb-quit":
                        quitAt = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                        break;
                    case "-bb-fast":
                        Time.captureDeltaTime = 1f / 60;
                        QualitySettings.vSyncCount = 0;
                        Application.targetFrameRate = -1;
                        break;
                    case "-bb-mute":
                        SoundPlayer.mute = true;
                        break;
                    case "-bb-realm":
                        realm = int.Parse(value);
                        break;
                    case "-bb-only":
                        only = int.Parse(value);
                        break;
                    case "-bb-armor":
                        armor = int.Parse(value);
                        break;
                    case "-bb-social":
                        FriendsManager.allowPc = true;
                        break;
                    case "-bb-runs":
                        runs = int.Parse(value);
                        break;
                    case "-bb-do":
                        script = value;
                        robot = FriendsManager.allowPc = true;
                        break;
                    case "-bb-online":
                        OnlineLobby.project = System.IO.File.ReadAllText(value).Trim();
                        break;
                    case "-bb-offline":
                        offline = true;
                        break;
                    case "-bb-dev":
                        device = value;
                        break;
                    case "-bb-owner":
                    {
                        var allLines = System.IO.File.ReadAllLines(value);
                        GameOwner.Open = SignatureCheck.UnHex(allLines[0].Trim());
                        GameOwner.Board = allLines[1].Trim();
                        break;
                    }

                    default:
                        if (words[i].StartsWith("-bb-"))
                            extra[words[i]] = value;
                        break;
                }
            }

            if (robot || !string.IsNullOrEmpty(log))
            {
                GameManager.testing = true;
                Application.logMessageReceived += (message, text, logType) =>
                {
                    if (logType == LogType.Log || logType == LogType.Warning)
                        return;
                    if (errors++ < 60)
                        Log("ERROR " + message + "\n" + text);
                };
            }
        }

        /// <summary>Reads a number with a point, whatever language the PC has.</summary>
        public static float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        public static void Log(string text)
        {
            string question = "[" + Helpers.Time(Time.time) + "] " + text;
            Debug.Log(question);
            if (!string.IsNullOrEmpty(log))
            {
                try
                {
                    System.IO.File.AppendAllText(log, question + "\n");
                }
                catch
                {
                }
            }
        }

        public static void Begin()
        {
            if (!GameManager.testing)
                return;
            if (armor >= 0)
            {
                for (int k = 0; k < 3; k++)
                    SaveSystem.Data.worn[k] = new ArmorPiece { id = armor * 3 + k, rarity = 3 }.Pack;
                SaveSystem.Data.worn[3] = new ArmorPiece { id = 18, rarity = 3 }.Pack;
                PlayerArmor.Refresh();
                Player.LocalPlayer.Dress();
            }

            began = true;
            startTime = Time.time;
            GameManager.cheatGod = god;
            var render = Unity.Profiling.ProfilerCategory.Render;
            rDraw = Unity.Profiling.ProfilerRecorder.StartNew(render, "Draw Calls Count");
            rPass = Unity.Profiling.ProfilerRecorder.StartNew(render, "SetPass Calls Count");
            rTri = Unity.Profiling.ProfilerRecorder.StartNew(render, "Triangles Count");
            rMem = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "Total Used Memory");
            rGc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            var testStaff = TestRobot.TestStaff() ?? TestRobot.TestHit() ?? TestRobot.TestFloor() ?? TestRobot.TestCamera();
            if (testStaff != null)
                GameManager.Instance.StartCoroutine(testStaff);
            else if (script != null)
                GameManager.Instance.StartCoroutine(TestRobot.Script(script));
            else if (friends > 0)
                GameManager.Instance.StartCoroutine(TestRobot.Friends(friends));
            else if (away)
                GameManager.Instance.StartCoroutine(TestRobot.Away());
            else if (doors)
                GameManager.Instance.StartCoroutine(TestRobot.Doors());
            else if (armPics)
                GameManager.Instance.StartCoroutine(TestRobot.ArmPics());
            else if (hands)
                GameManager.Instance.StartCoroutine(TestRobot.Hands());
            else if (tourRooms)
                GameManager.Instance.StartCoroutine(TestRobot.Rooms());
            else if (gallery)
                GameManager.Instance.StartCoroutine(TestRobot.Gallery());
            if (host)
                Log("host " + MultiplayerManager.Host());
            if (!string.IsNullOrEmpty(join))
            {
                Log("joining " + join);
                MultiplayerManager.Join(join);
            }
        }

        public static void Tick(float deltaTime)
        {
            if (!began)
                return;
            Drawn();
            if (join != null && MultiplayerManager.role == MultiplayerManager.Role.Solo && Time.unscaledTime > retry)
            {
                retry = Time.unscaledTime + 3;
                if (DungeonRun.phase == RunPhase.Camp)
                {
                    Log("joining again");
                    MultiplayerManager.Join(join);
                }
            }

            long lastValue = rDraw.LastValue;
            long tr = rTri.LastValue;
            if (DungeonRun.phase == RunPhase.Dungeon)
            {
                long gc = rGc.LastValue;
                sGc += (gc - sGc) * .002;
                mGc = Math.Max(mGc, gc);
                mDraw = Math.Max(mDraw, lastValue);
                mPass = Math.Max(mPass, rPass.LastValue);
                mTri = Math.Max(mTri, tr);
                sDraw += (lastValue - sDraw) * .002;
                sTri += (tr - sTri) * .002;
            }

            frames++;
            float forward = Time.unscaledDeltaTime;
            timeSum += forward;
            if (frames > 60)
                worst = Mathf.Max(worst, forward);
            if (!string.IsNullOrEmpty(shots) && Time.time > nextShot)
            {
                nextShot = Time.time + shotEvery;
                Shot("auto");
            }

            if (quitAt > 0 && Time.time - startTime > quitAt)
            {
                Report("time is up");
                Quit();
            }
        }

        /// <summary>Test switches that Tests.Read does not know itself, for the tests in the other Bot files.</summary>
        internal static readonly System.Collections.Generic.HashSet<float> balls = new System.Collections.Generic.HashSet<float>();
        internal static readonly System.Collections.Generic.HashSet<float> bites = new System.Collections.Generic.HashSet<float>();
        internal static void Bite(Enemy enemy, float at, bool real)
        {
            (real ? bites : balls).Add(at);
        }

        public static readonly System.Collections.Generic.Dictionary<string, string> extra =
            new System.Collections.Generic.Dictionary<string, string>();
        static RenderTexture film;
        static Texture2D paper;
        static string drawn;
        public static void Shot(string name)
        {
            if (string.IsNullOrEmpty(shots))
                return;
            string combine = System.IO.Path.Combine(shots, (shotN++).ToString("000") + "_" + name + ".png");
            if (!Application.isBatchMode)
            {
                ScreenCapture.CaptureScreenshot(combine);
                return;
            }

            if (!AssetLoader.Draws || PlayerMovement.Instance == null)
                return;
            // tests without a window paint their pictures themselves
            if (!film)
            {
                int w = 1280;
                int h = 720;
                var words = Environment.GetCommandLineArgs();
                for (int i = 0; i + 1 < words.Length; i++)
                {
                    if (words[i] == "-screen-width")
                        w = int.Parse(words[i + 1]);
                    if (words[i] == "-screen-height")
                        h = int.Parse(words[i + 1]);
                }

                film = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                paper = new Texture2D(w, h, TextureFormat.RGB24, false);
            }

            var c = PlayerMovement.Instance.camera;
            c.targetTexture = film;
            c.Render();
            c.targetTexture = null;
            var old = RenderTexture.active;
            RenderTexture.active = film;
            paper.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0);
            RenderTexture.active = old;
            System.IO.File.WriteAllBytes(combine, paper.EncodeToPNG());
            drawn = System.IO.Path.GetFileName(combine);
        }

        /// <summary>How much work the last painted picture was for the graphics chip.</summary>
        static void Drawn()
        {
            if (drawn == null)
                return;
            Log("PICTURE " + drawn + " draws " + rDraw.LastValue + " passes " + rPass.LastValue + " tris k " + rTri.LastValue / 1000);
            drawn = null;
        }

        public static void Report(string why)
        {
            var localPlayer = Player.LocalPlayer;
            Log(why + " | phase " + DungeonRun.phase + " floor " + (DungeonRun.floor + 1) + " hp "
                + (localPlayer != null ? Mathf.RoundToInt(localPlayer.health) : -1) + " taken " + Mathf.RoundToInt(DungeonRun.stat.taken)
                + " dealt " + Mathf.RoundToInt(DungeonRun.stat.dealt) + " kills " + RunInventory.kills + " rooms " + DungeonRun.stat.rooms
                + " bananas " + RunInventory.bananas + " golden " + SaveSystem.Data.golden + " stuck " + stuck + " errors " + errors
                + " fps " + (frames / Mathf.Max(.01f, timeSum)).ToString("0") + " worst ms " + (worst * 1000).ToString("0") + " | draws "
                + sDraw.ToString("0") + "/" + mDraw + " passes " + mPass + " tris k " + (sTri / 1000).ToString("0") + "/" + mTri / 1000
                + " code ms " + (cpu / Math.Max(1, cpuN)).ToString("0.00") + "/" + cpuMax.ToString("0.0") + " mem "
                + (rMem.Valid ? rMem.LastValue / 1048576 : 0) + " garbage kb/frame " + (sGc / 1024).ToString("0.0") + "/" + mGc / 1024
                + " players " + Player.All.Count + (MultiplayerManager.packsIn > 0 ? " | " + Data(Time.time - startTime) : ""));
        }

        /// <summary>Counts how often the game brings the player back to the last safe spot, and how far the visible arms get stretched.</summary>
        public static int backs;
        public static float backMax, armMax, armSum, armLen;
        public static int armN, armOver;
        public static void Back(Vector3 from, Vector3 target)
        {
            backs++;
            float distance = (from - target).Flat().magnitude;
            backMax = Mathf.Max(backMax, distance);
            Log("BROUGHT BACK " + distance.ToString("0.0") + " m, from " + from.ToString("0.0") + " to " + target.ToString("0.0"));
        }

        public static void CountArmLength(float dist, float len)
        {
            armLen = len;
            float progress = dist / len;
            armSum += Mathf.Max(1, progress);
            armN++;
            armMax = Mathf.Max(armMax, progress);
            if (progress > 1.02f)
                armOver++;
        }

        public static void Quit()
        {
            robot = false;
            SaveSystem.Write();
            Application.Quit();
        }
    }
}
