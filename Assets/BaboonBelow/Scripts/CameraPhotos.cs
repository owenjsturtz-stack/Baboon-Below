using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace BB
{
    /// <summary>
    /// Takes photos with the film camera and saves them as pictures.
    /// PC: Pictures\Baboon Below. Headset: Pictures/Baboon Below, and when that does not work the folder of the game itself.
    /// Photos stay on this device. Nothing is sent anywhere.
    /// </summary>
    public static class CameraPhotos
    {
        const string Album = "Baboon Below";
        sealed class Finished { public string file, problem; public byte[] data; }
        static readonly ConcurrentQueue<Finished> finished = new ConcurrentQueue<Finished>();
        static float shootAt = -1;
        static int beeps;
        static bool busy;
        /// <summary>How many photos were saved since the game started, and the last one.</summary>
        public static int saved; public static string last = "";

        /// <summary>Seconds until the timer takes the photo, 0 when it is not running.</summary>
        public static int Countdown => shootAt < 0 ? 0 : Mathf.Max(1, Mathf.CeilToInt(shootAt - Time.unscaledTime));
        public static void Init() { shootAt = -1; busy = false; saved = 0; last = ""; while (finished.TryDequeue(out _)) { } }

        /// <summary>The photo button or the trigger of the hand that holds the camera. Pressing again stops the timer.</summary>
        public static void Press()
        {
            if (shootAt >= 0) { shootAt = -1; CameraTablet.Tell("Timer stopped"); return; } if (busy) return;
            int wait = Save.D.camera.TimerSeconds; if (wait == 0) Shoot(); else { shootAt = Time.unscaledTime + wait; beeps = wait + 1; }
        }
        public static void Tick()
        {
            if (shootAt >= 0) { if (!CameraTablet.Out) shootAt = -1; else if (Time.unscaledTime >= shootAt) { shootAt = -1; Shoot(); } else if (Countdown < beeps) { beeps = Countdown; Snd.Ui("tick", .7f, 1.2f); } }
            while (finished.TryDequeue(out var f)) Tell(f); if (!busy && !CameraTablet.Frozen) CameraController.ForgetPhoto();
        }
        static void Shoot() { if (!CameraController.On) return; busy = true; CameraController.TakePicture(Painted); Snd.Ui("shutter", .9f); if (CameraTablet.InMyHand) Inp.Buzz(CameraTablet.HeldBy, .8f, .06f); }

        static void Painted(RenderTexture photo)
        {
            CameraTablet.Freeze(photo, 1.4f); int w = photo.width, h = photo.height; string name = "Baboon Below " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss"); string folder = Folder();
            AsyncGPUReadback.Request(photo, 0, GraphicsFormat.R8G8B8A8_SRGB, r =>
            {
                if (r.hasError) { finished.Enqueue(new Finished { problem = "the picture could not be read" }); return; }
                var pixels = r.GetData<byte>().ToArray(); // making the file takes a moment, so another thread does it
                Task.Run(() =>
                {
                    var f = new Finished(); try { f.data = ImageConversion.EncodeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 93); Directory.CreateDirectory(folder); f.file = Free(folder, name); File.WriteAllBytes(f.file, f.data); if (new FileInfo(f.file).Length != f.data.Length) f.problem = "the file is not complete"; } catch (Exception e) { f.problem = e.Message; }
                    finished.Enqueue(f);
                });
            });
        }
        /// <summary>Two photos in the same second get different names.</summary>
        static string Free(string folder, string name) { string p = Path.Combine(folder, name + ".jpg"); for (int i = 2; File.Exists(p); i++) p = Path.Combine(folder, name + " (" + i + ").jpg"); return p; }
        static string Folder()
        {
            string pictures = CameraController.OnQuest || Main.testing ? "" : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures); return string.IsNullOrEmpty(pictures) ? Path.Combine(Save.Folder, "Photos") : Path.Combine(pictures, Album);
        }
        static void Tell(Finished f)
        {
            busy = false; if (f.problem != null) { CameraTablet.Tell("No photo: " + f.problem, 6); Snd.Ui("deny"); Debug.LogWarning("Photo: " + f.problem); return; }
            saved++; last = f.file; string where = CameraController.OnQuest ? InGallery(f) ? "Pictures/" + Album : "the folder of the game" : Main.testing ? "Photos" : "Pictures\\" + Album; CameraTablet.Tell("Photo saved in " + where, 4);
        }
        /// <summary>Shows the photo to the gallery of the headset. The copy in the folder of the game is only kept when that fails.</summary>
        static bool InGallery(Finished f)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var app = player.GetStatic<AndroidJavaObject>("currentActivity"); using var gallery = new AndroidJavaClass("com.baboonbelow.camera.Gallery");
                var bytes = new sbyte[f.data.Length]; Buffer.BlockCopy(f.data, 0, bytes, 0, bytes.Length);
                string problem = gallery.CallStatic<string>("addPhoto", app, bytes, Path.GetFileName(f.file), Album); if (problem == "") { File.Delete(f.file); return true; } Debug.LogWarning("Gallery: " + problem);
            }
            catch (Exception e) { Debug.LogWarning("Gallery: " + e.Message); }
#endif
            return false;
        }
    }
}
