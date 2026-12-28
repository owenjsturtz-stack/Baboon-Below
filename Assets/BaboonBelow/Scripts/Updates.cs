using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace BB
{
    /// <summary>The auto-update app: looks on GitHub for a newer version, loads it while you play and installs it when you say yes. The normal app does not contain the Android part, so there this does nothing.</summary>
    public static class Updates
    {
        // the number of the project on GitHub: it stays the same when the project or the account gets another name
        const string Latest = "https://api.github.com/repositories/1513376057/releases/latest", File_ = "BaboonBelow-AutoUpdate.apk";
        [Serializable] sealed class Asset { public string name, browser_download_url, digest; public long size; }
        [Serializable] sealed class Release { public string tag_name; public bool draft, prerelease; public Asset[] assets; }
        static readonly Color gold = new Color(1, .84f, .36f), bad = new Color(1, .5f, .4f); static string Apk => Path.Combine(Application.temporaryCachePath, "update.apk"); static string Note => Path.Combine(Application.temporaryCachePath, "update.txt");
        static bool Pretend => Main.testing && Tests.extra.ContainsKey("-bb-update"); static string Now => Pretend ? Tests.extra["-bb-update"] : K.Release;
        static string next, sum; static bool ready, busy, begun; static float askAt;

        /// <summary>True only in the auto-update app: the normal app has no installer in it.</summary>
        public static bool Edition
        {
            get
            {
                if (Pretend) return true;
#if UNITY_ANDROID && !UNITY_EDITOR
                if (edition < 0) { edition = 0; try { using var c = new AndroidJavaClass("com.baboonbelow.update.Updater"); c.CallStatic<string>("state"); edition = 1; } catch (Exception) { } }
                return edition == 1;
#else
                return false;
#endif
            }
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        static int edition = -1;
        static T Java<T>(string f, params object[] more) { using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = u.GetStatic<AndroidJavaObject>("currentActivity"); using var c = new AndroidJavaClass("com.baboonbelow.update.Updater"); var all = new object[more.Length + 1]; all[0] = a; more.CopyTo(all, 1); if (typeof(T) == typeof(string)) { c.CallStatic(f, all); return default; } return c.CallStatic<T>(f, all); }
        static string State { get { using var c = new AndroidJavaClass("com.baboonbelow.update.Updater"); return c.CallStatic<string>("state"); } }
        static bool Allowed => Java<bool>("allowed"); static void Check() => Java<string>("check", Apk, sum); static void Install() => Java<string>("install", Apk); static void Settings() => Java<string>("openSettings");
#else
        // on the PC the tests only load and check the file
        static string State = ""; static bool Allowed => true; static void Settings() { } static void Install() { State = "failed: this is a PC"; }
        static void Check() { using var f = File.OpenRead(Apk); using var h = System.Security.Cryptography.SHA256.Create(); State = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").Equals(sum, StringComparison.OrdinalIgnoreCase) ? "good" : "bad: the file is damaged"; }
#endif
        /// <summary>1.2.10 is newer than 1.2.9. Anything that is no plain version number is never newer.</summary>
        public static bool Newer(string a, string b)
        {
            int[] Parts(string s) { var p = (s ?? "").TrimStart('v', 'V').Split('.'); var n = new int[4]; if (p.Length > 4) return null; for (int i = 0; i < p.Length; i++) if (!int.TryParse(p[i], out n[i]) || n[i] < 0) return null; return n; }
            var x = Parts(a); var y = Parts(b); if (x == null || y == null) return false; for (int i = 0; i < 4; i++) if (x[i] != y[i]) return x[i] > y[i]; return false;
        }
        static void Log(string s) { if (Main.testing) Tests.Say("UPDATE " + s); }

        /// <summary>Starts looking. Called once when the castle is open.</summary>
        public static void Begin() { if (begun || !Edition || !Main.I) return; begun = true; Main.I.StartCoroutine(Look()); }
        static IEnumerator Look()
        {
            for (int t = 0; t < 4 && next == null; t++)
            {
                if (t > 0) yield return new WaitForSecondsRealtime(300); using var w = UnityWebRequest.Get(Latest); w.timeout = 20; w.SetRequestHeader("Accept", "application/vnd.github+json"); w.SetRequestHeader("User-Agent", "BaboonBelow"); yield return w.SendWebRequest(); Log("asked GitHub: " + w.responseCode);
                if (w.result != UnityWebRequest.Result.Success) continue; Release r = null; try { r = JsonUtility.FromJson<Release>(w.downloadHandler.text); } catch (Exception) { } if (r == null || r.draft || r.prerelease || r.assets == null) yield break;
                string want = Main.testing && Tests.extra.TryGetValue("-bb-updatefile", out var o) ? o : File_; var a = Array.Find(r.assets, x => x.name == want); Log("newest " + r.tag_name + ", mine " + Now + ", file " + (a != null ? a.size + " bytes" : "missing"));
                if (a == null || !Newer(r.tag_name, Now)) { Clean(); yield break; } if (a.digest == null || !a.digest.StartsWith("sha256:") || !a.browser_download_url.StartsWith("https://github.com/")) yield break;
                sum = a.digest.Substring(7); if (Refused) { Log("this file was refused before"); yield break; } next = r.tag_name.TrimStart('v', 'V'); if (!Loaded(a)) yield return Load(a); if (!Loaded(a)) { next = null; continue; }
                Check(); while (State == "checking") yield return null; Log("checked: " + State); if (State != "good") { bool damaged = State.Contains("damaged"); Clean(); if (!damaged) try { File.WriteAllText(Note, "no " + sum); } catch (Exception) { } yield break; } ready = true;
            }
            while (ready) { yield return new WaitForSecondsRealtime(1); if (!busy && Time.unscaledTime > askAt && Run.phase == Phase.Camp && !Loading.On && !UI.PanelOpen) Ask(); }
        }
        static bool Loaded(Asset a) { try { return File.Exists(Apk) && new FileInfo(Apk).Length == a.size && File.Exists(Note) && File.ReadAllText(Note) == sum; } catch (Exception) { return false; } }
        /// <summary>A file that can never be installed is not loaded again at every start.</summary>
        static bool Refused { get { try { return File.Exists(Note) && File.ReadAllText(Note) == "no " + sum; } catch (Exception) { return false; } } }
        static void Clean() { try { if (File.Exists(Apk)) File.Delete(Apk); if (File.Exists(Note)) File.Delete(Note); } catch (Exception) { } }
        static IEnumerator Load(Asset a)
        {
            while (Net.Online) yield return new WaitForSecondsRealtime(2); // a big download would make an online game stutter
            Clean(); UI.Toast("NEW VERSION " + next, "It loads while you play", 4, gold); using var w = new UnityWebRequest(a.browser_download_url, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerFile(Apk) { removeFileOnAbort = true } }; w.SetRequestHeader("User-Agent", "BaboonBelow"); var go = w.SendWebRequest(); float said = -1; while (!go.isDone) { if (w.downloadProgress > said + .25f) { said = w.downloadProgress; Log("loaded " + (said * 100).ToString("0") + " %"); } yield return null; }
            Log("load finished: " + w.responseCode + " " + w.error); if (w.result != UnityWebRequest.Result.Success) { Clean(); yield break; } try { File.WriteAllText(Note, sum); } catch (Exception) { }
        }

        // ---------- the questions
        static Transform Panel(string title, string text, string yes, Action go) { var p = UI.Open(title, .84f, .50f, null, .64f); UI.Label(p, text, .30f, new Vector2(0, .075f), UI.Cream, .76f); new Btn(p, new Vector3(0, -.055f, -.012f), .72f, .09f, yes, UI.Green, go, .36f); new Btn(p, new Vector3(0, -.165f, -.012f), .72f, .08f, "LATER", UI.Grey, UI.Close, .32f); return p; }
        static void Ask() { askAt = Time.unscaledTime + 1200; Log("asks the player"); Panel("VERSION " + next + " IS READY", "The game closes and updates itself.\nWait a minute, then start it again.\nYour progress stays.", "UPDATE NOW", () => { UI.Close(); Main.I.StartCoroutine(Go()); }); }
        static IEnumerator Go()
        {
            busy = true; UI.Toast("UPDATING", "The game closes in a moment. Then start it again", 60, gold); yield return new WaitForSecondsRealtime(.5f); Install(); float t = Time.unscaledTime; while (State is "installing" or "asking" && Time.unscaledTime - t < 150) yield return null; string s = State; Log("install: " + s); busy = false; askAt = Time.unscaledTime + 1200; UI.Toast("NOT UPDATED YET", "You can go on playing", 3, bad);
            if (!Allowed) Panel("ONE THING IS MISSING", "Your headset has to allow it once.\nSwitch on \"Allow from this source\"\nand come back to the game.", "OPEN SETTINGS", () => { UI.Close(); askAt = 0; Settings(); });
            else Panel("THAT DID NOT WORK", "You can also install it like the first time,\nwith the file from the game's GitHub page.", "TRY AGAIN", () => { UI.Close(); Main.I.StartCoroutine(Go()); });
        }
    }
}
