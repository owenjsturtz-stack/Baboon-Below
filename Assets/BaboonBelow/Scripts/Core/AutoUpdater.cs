using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>The auto-update app: looks on GitHub for a newer version, loads it while you play and installs it when you say yes. The normal app does not contain the Android part, so there this does nothing.</summary>
    public static class AutoUpdater
    {
        // the number of the project on GitHub: it stays the same when the project or the account gets another name
        const string Latest = "https://api.github.com/repositories/1513376057/releases/latest";
        const string File_ = "BaboonBelow-AutoUpdate.apk";
        [Serializable]
        sealed class Asset
        {
            public string name, browser_download_url, digest;
            public long size;
        }

        [Serializable]
        sealed class Release
        {
            public string tag_name;
            public bool draft, prerelease;
            public Asset[] assets;
        }

        static readonly Color gold = new Color(1, .84f, .36f);
        static readonly Color bad = new Color(1, .5f, .4f);
        static string ApkName => Path.Combine(Application.temporaryCachePath, "update.apk");
        static string Note => Path.Combine(Application.temporaryCachePath, "update.txt");
        static bool Pretend => GameManager.testing && TestSettings.extra.ContainsKey("-bb-update");
        static string InstalledVersion => Pretend ? TestSettings.extra["-bb-update"] : GameConstants.Release;

        static string next, sum;
        static bool ready, busy, begun;
        static float askAt;
        /// <summary>True only in the auto-update app: the normal app has no installer in it.</summary>
        public static bool Edition
        {
            get
            {
                if (Pretend)
                    return true;
#if UNITY_ANDROID && !UNITY_EDITOR
                if (edition < 0)
                {
                    edition = 0;
                    try
                    {
                        using var updater = new AndroidJavaClass(UpdaterClass);
                        updater.CallStatic<string>("state");
                        edition = 1;
                    }
                    catch (Exception)
                    {
                        // the normal app has no such class, so it never updates itself
                    }
                }

                return edition == 1;
#else
                return false;
#endif
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const string UpdaterClass = "com.baboonbelow.update.Updater";
        static int edition = -1;
        static string State
        {
            get
            {
                using var updater = new AndroidJavaClass(UpdaterClass);
                return updater.CallStatic<string>("state");
            }
        }

        static bool Allowed => Java<bool>("allowed");
        static void Check() => Java<string>("check", ApkName, sum);
        static void Install() => Java<string>("install", ApkName);
        static void Settings() => Java<string>("openSettings");

        /// <summary>Calls a function of the Java helper in the auto-update app. The first thing it gets is always the running app.</summary>
        static T Java<T>(string function, params object[] more)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var app = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var updater = new AndroidJavaClass(UpdaterClass);
            var all = new object[more.Length + 1];
            all[0] = app;
            more.CopyTo(all, 1);
            if (typeof(T) == typeof(string))
            {
                updater.CallStatic(function, all);
                return default;
            }

            return updater.CallStatic<T>(function, all);
        }
#else
        // on the PC the tests only load and check the file
        static string State = "";
        static bool Allowed => true;

        static void Settings()
        {
        }

        static void Install()
        {
            State = "failed: this is a PC";
        }

        static void Check()
        {
            using var openRead = File.OpenRead(ApkName);
            using var create = System.Security.Cryptography.SHA256.Create();
            State = BitConverter.ToString(create.ComputeHash(openRead)).Replace("-", "").Equals(sum, StringComparison.OrdinalIgnoreCase)
                ? "good" : "bad: the file is damaged";
        }

#endif
        /// <summary>1.2.10 is newer than 1.2.9. Anything that is no plain version number is never newer.</summary>
        public static bool Newer(string first, string second)
        {
            int[] Parts(string text)
            {
                var parts = (text ?? "").TrimStart('v', 'V').Split('.');
                var n = new int[4];
                if (parts.Length > 4)
                    return null;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (!int.TryParse(parts[i], out n[i]) || n[i] < 0)
                        return null;
                }

                return n;
            }

            var x = Parts(first);
            var y = Parts(second);
            if (x == null || y == null)
                return false;
            for (int i = 0; i < 4; i++)
            {
                if (x[i] != y[i])
                    return x[i] > y[i];
            }

            return false;
        }

        static void Log(string text)
        {
            if (GameManager.testing)
                TestSettings.Log("UPDATE " + text);
        }

        /// <summary>Starts looking. Called once when the castle is open.</summary>
        public static void Begin()
        {
            if (begun || !Edition || !GameManager.Instance)
                return;
            begun = true;
            GameManager.Instance.StartCoroutine(Look());
        }

        static IEnumerator Look()
        {
            for (int t = 0; t < 4 && next == null; t++)
            {
                if (t > 0)
                    yield return new WaitForSecondsRealtime(300);
                using var request = UnityWebRequest.Get(Latest);
                request.timeout = 20;
                request.SetRequestHeader("Accept", "application/vnd.github+json");
                request.SetRequestHeader("User-Agent", "BaboonBelow");
                yield return request.SendWebRequest();
                Log("asked GitHub: " + request.responseCode);
                if (request.result != UnityWebRequest.Result.Success)
                    continue;
                Release release = null;
                try
                {
                    release = JsonUtility.FromJson<Release>(request.downloadHandler.text);
                }
                catch (Exception)
                {
                }

                if (release == null || release.draft || release.prerelease || release.assets == null)
                    yield break;
                string want = GameManager.testing && TestSettings.extra.TryGetValue("-bb-updatefile", out var o) ? o : File_;
                var find = Array.Find(release.assets, asset => asset.name == want);
                Log("newest " + release.tag_name + ", mine " + InstalledVersion + ", file "
                    + (find != null ? find.size + " bytes" : "missing"));
                if (find == null || !Newer(release.tag_name, InstalledVersion))
                {
                    Clean();
                    yield break;
                }

                if (find.digest == null || !find.digest.StartsWith("sha256:")
                    || !find.browser_download_url.StartsWith("https://github.com/"))
                    yield break;
                sum = find.digest.Substring(7);
                if (Refused)
                {
                    Log("this file was refused before");
                    yield break;
                }

                next = release.tag_name.TrimStart('v', 'V');
                if (!Loaded(find))
                    yield return Load(find);
                if (!Loaded(find))
                {
                    next = null;
                    continue;
                }

                Check();
                while (State == "checking")
                    yield return null;
                Log("checked: " + State);
                if (State != "good")
                {
                    bool damaged = State.Contains("damaged");
                    Clean();
                    if (!damaged)
                    {
                        try
                        {
                            File.WriteAllText(Note, "no " + sum);
                        }
                        catch (Exception)
                        {
                        }
                    }

                    yield break;
                }

                ready = true;
            }

            while (ready)
            {
                yield return new WaitForSecondsRealtime(1);
                if (!busy && Time.unscaledTime > askAt && DungeonRun.phase == RunPhase.Camp && !LoadingScreen.IsShowing
                    && !GameMenus.PanelOpen)
                    Ask();
            }
        }

        static bool Loaded(Asset asset)
        {
            try
            {
                return File.Exists(ApkName) && new FileInfo(ApkName).Length == asset.size && File.Exists(Note)
                    && File.ReadAllText(Note) == sum;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>A file that can never be installed is not loaded again at every start.</summary>
        static bool Refused
        {
            get
            {
                try
                {
                    return File.Exists(Note) && File.ReadAllText(Note) == "no " + sum;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        static void Clean()
        {
            try
            {
                if (File.Exists(ApkName))
                    File.Delete(ApkName);
                if (File.Exists(Note))
                    File.Delete(Note);
            }
            catch (Exception)
            {
            }
        }

        static IEnumerator Load(Asset asset)
        {
            while (MultiplayerManager.Online)
                yield return new WaitForSecondsRealtime(2); // a big download would make an online game stutter
            Clean();
            GameMenus.Toast("NEW VERSION " + next, "It loads while you play", 4, gold);
            using var request = new UnityWebRequest(asset.browser_download_url, UnityWebRequest.kHttpVerbGET)
            {
                downloadHandler = new DownloadHandlerFile(ApkName) { removeFileOnAbort = true }
            };
            request.SetRequestHeader("User-Agent", "BaboonBelow");
            var sendWebRequest = request.SendWebRequest();
            float said = -1;
            while (!sendWebRequest.isDone)
            {
                if (request.downloadProgress > said + .25f)
                {
                    said = request.downloadProgress;
                    Log("loaded " + (said * 100).ToString("0") + " %");
                }

                yield return null;
            }

            Log("load finished: " + request.responseCode + " " + request.error);
            if (request.result != UnityWebRequest.Result.Success)
            {
                Clean();
                yield break;
            }

            try
            {
                File.WriteAllText(Note, sum);
            }
            catch (Exception)
            {
            }
        }

        // ---------- the questions
        static Transform Panel(string title, string text, string yes, Action action)
        {
            var parent = GameMenus.Open(title, .84f, .50f, null, .64f);
            GameMenus.Label(parent, text, .30f, new Vector2(0, .075f), GameMenus.Cream, .76f);
            new PushButton(parent, new Vector3(0, -.055f, -.012f), .72f, .09f, yes, GameMenus.Green, action, .36f);
            new PushButton(parent, new Vector3(0, -.165f, -.012f), .72f, .08f, "LATER", GameMenus.Grey, GameMenus.Close, .32f);
            return parent;
        }

        static void Ask()
        {
            askAt = Time.unscaledTime + 1200;
            Log("asks the player");
            Panel("VERSION " + next + " IS READY",
                "The game closes and updates itself.\nWait a minute, then start it again.\nYour progress stays.", "UPDATE NOW", () =>
            {
                GameMenus.Close();
                GameManager.Instance.StartCoroutine(InstallUpdate());
            });
        }

        static IEnumerator InstallUpdate()
        {
            busy = true;
            GameMenus.Toast("UPDATING", "The game closes in a moment. Then start it again", 60, gold);
            yield return new WaitForSecondsRealtime(.5f);
            Install();
            float now = Time.unscaledTime;
            while (State is "installing" or "asking" && Time.unscaledTime - now < 150)
                yield return null;
            string text = State;
            Log("install: " + text);
            busy = false;
            askAt = Time.unscaledTime + 1200;
            GameMenus.Toast("NOT UPDATED YET", "You can go on playing", 3, bad);
            if (!Allowed)
                Panel("ONE THING IS MISSING",
                    "Your headset has to allow it once.\nSwitch on \"Allow from this source\"\nand come back to the game.", "OPEN SETTINGS",
                    () =>
                {
                    GameMenus.Close();
                    askAt = 0;
                    Settings();
                });
            else
                Panel("THAT DID NOT WORK", "You can also install it like the first time,\nwith the file from the game's GitHub page.",
                    "TRY AGAIN", () =>
                {
                    GameMenus.Close();
                    GameManager.Instance.StartCoroutine(InstallUpdate());
                });
        }
    }
}
