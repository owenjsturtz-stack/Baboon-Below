using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace BB
{
    /// <summary>
    /// Makes a video of what the film camera sees and what the game plays.
    /// The headset turns it into an mp4 file in Movies/Baboon Below, see VideoRecorder.java. Nothing leaves the headset.
    /// A PC has no recorder: there the game window shows the film and any screen recorder can record it.
    /// </summary>
    public static class CameraRecorder
    {
        public const int Fps = 30;
        const int BitsPerSecond = 6500000;
        const int LongestMinutes = 30;
        const int Papers = 4;
        const int SoundPiece = 4096;
        enum Step
        {
            Off,
            Filming,
            Saving
        }

        static Step step;
        static RenderTexture sheet;
        static Material convert;
        static readonly NativeArray<byte>[] papers = new NativeArray<byte>[Papers];
        static readonly bool[] reading = new bool[Papers];
        static readonly sbyte[] sound = new sbyte[SoundPiece * 2];
        static CameraEar ear;
        static double startAt;
        static long soundSamples;
        static double soundAt;
        static float askAt, savingSince;
        /// <summary>For tests: frames that were handed over, and frames that had to be left out.</summary>
        public static int frames, dropped;
        public static string result = "";
        public static bool Recording => step == Step.Filming;
        public static bool Saving => step == Step.Saving;
        static double Now => Time.realtimeSinceStartupAsDouble;
        public static float Seconds => Recording ? (float)(Now - startAt) : 0;

        public static void Init()
        {
            if (step != Step.Off)
                Cancel();
            step = Step.Off;
            ear = null;
            convert = null;
            frames = dropped = 0;
            result = "";
        }

        public static void Press()
        {
            if (step == Step.Filming)
                Stop();
            else if (step == Step.Off)
                Begin();
        }

        static void Begin()
        {
            bool tall = SaveSystem.Data.camera.tall;
            int width = tall ? 720 : 1280;
            int height = tall ? 1280 : 720;
            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                CameraTablet.Tell("This device cannot film", 6);
                return;
            }

            if (!convert)
                convert = new Material(AssetLoader.Shader("FilmToVideo"))
                {
                    name = "film to video"
                };
            if (!ear)
                ear = PlayerMovement.Instance.camT.gameObject.AddComponent<CameraEar>();
            sheet = new RenderTexture(width, height * 3 / 2, 0, GraphicsFormat.R8_UNorm)
            {
                name = "video sheet",
                filterMode = FilterMode.Point
            };
            sheet.Create();
            for (int i = 0; i < Papers; i++)
            {
                papers[i] = new NativeArray<byte>(width * height * 3 / 2, Allocator.Persistent);
                reading[i] = false;
            }

            frames = dropped = 0;
            result = "";
            soundSamples = 0;
            soundAt = -1;
            startAt = Now;
            try
            {
                Machine.Start(width, height, papers);
            }
            catch (Exception error)
            {
                Failed(error.Message);
                return;
            }

            ear.Listen(true);
            step = Step.Filming;
            SoundPlayer.PlayUi("rune", .5f, 1.5f);
        }

        public static void Stop()
        {
            if (step != Step.Filming)
                return;
            ear.Listen(false);
            step = Step.Saving;
            savingSince = Time.unscaledTime;
            try
            {
                Machine.Stop();
            }
            catch (Exception error)
            {
                Failed(error.Message);
            }

            SoundPlayer.PlayUi("click", .8f);
        }

        /// <summary>A new picture from the film camera. It is turned into the colours that videos use and then read back from the graphics chip.</summary>
        public static void Frame(RenderTexture film, float paintedAt)
        {
            if (step != Step.Filming || !film || film.width != sheet.width || film.height * 3 / 2 != sheet.height)
                return;
            int free = -1;
            for (int i = 0; i < Papers; i++)
            {
                if (!reading[i] && Machine.Free(i))
                {
                    free = i;
                    break;
                }
            }

            if (free < 0)
            {
                dropped++;
                return;
            }

            int k = free;
            long time = (long)((Now - startAt - (Time.unscaledTime - paintedAt)) * 1000000);
            if (time < 0)
                time = 0;
            Graphics.Blit(film, sheet, convert);
            reading[k] = true;
            AsyncGPUReadback.RequestIntoNativeArray(ref papers[k], sheet, 0, GraphicsFormat.R8_UNorm, asyncGPUReadbackRequest =>
            {
                reading[k] = false;
                if (step != Step.Filming)
                    return;
                if (asyncGPUReadbackRequest.hasError)
                {
                    dropped++;
                    return;
                }

                frames++;
                Machine.Picture(k, time);
            });
        }

        public static void Tick()
        {
            if (step == Step.Off)
                return;
            if (step == Step.Filming)
            {
                Listen();
                if (Seconds > LongestMinutes * 60)
                    Stop();
                if (Time.unscaledTime > askAt)
                {
                    askAt = Time.unscaledTime + .5f;
                    string text = Machine.State;
                    if (text.StartsWith("failed"))
                        Failed(text.Substring(Mathf.Min(8, text.Length)));
                }

                return;
            }

            // the file is only called saved when the recorder has opened and checked it again
            if (Time.unscaledTime < askAt)
                return;
            askAt = Time.unscaledTime + .2f;
            string question = Machine.State;
            if (question.StartsWith("done"))
            {
                result = question;
                Clean();
                string where = question.Substring(Mathf.Min(6, question.Length));
                CameraTablet.Tell("Video saved: " + where, 7);
                GameMenus.Toast("VIDEO SAVED", where, 4, new Color(.7f, 1, .7f));
            }
            else if (question.StartsWith("failed"))
            {
                Failed(question.Substring(Mathf.Min(8, question.Length)));
            }
            else if (Time.unscaledTime - savingSince > 20)
            {
                Failed("saving took too long");
            }
        }

        static void Listen()
        {
            int channels = ear.Channels;
            if (channels == 0)
                return;
            soundSamples += ear.CatchUp();
            while (ear.Waiting >= SoundPiece)
            {
                if (soundAt < 0)
                    soundAt = Math.Max(0, Now - startAt - ear.Waiting / (double)(channels * AudioSettings.outputSampleRate));
                ear.Take(sound, SoundPiece);
                Machine.Sound(sound, channels,
                    (long)((soundAt + soundSamples / (double)(channels * AudioSettings.outputSampleRate)) * 1000000));
                soundSamples += SoundPiece;
            }
        }

        static void Failed(string why)
        {
            result = "failed: " + why;
            Debug.LogWarning("Video: " + why);
            Cancel();
            CameraTablet.Tell("No video: " + why, 8);
            GameMenus.Toast("THE VIDEO DID NOT WORK", why, 5, new Color(1, .55f, .45f));
        }

        static void Cancel()
        {
            if (ear)
                ear.Listen(false);
            try
            {
                Machine.Stop();
            }
            catch (Exception)
            {
            }

            Clean();
        }

        static void Clean()
        {
            step = Step.Off;
            AsyncGPUReadback.WaitAllRequests();
            Machine.Done();
            if (sheet)
            {
                sheet.Release();
                Helpers.Kill(sheet);
                sheet = null;
            }

            for (int i = 0; i < Papers; i++)
            {
                if (papers[i].IsCreated)
                    papers[i].Dispose();
            }
        }

        /// <summary>The part that differs between the headset and the PC.</summary>
        static class Machine
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            static AndroidJavaObject java;
            public static void Start(int width, int height, NativeArray<byte>[] papers)
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var app = player.GetStatic<AndroidJavaObject>("currentActivity");
                java = new AndroidJavaObject("com.baboonbelow.camera.VideoRecorder", app, width, height, Fps, BitsPerSecond,
                    AudioSettings.outputSampleRate, "Baboon Below " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss"));
                // the recorder reads the pictures straight from our memory, so nothing has to be copied twice
                var method = AndroidJNIHelper.GetMethodID(java.GetRawClass(), "paper", "(ILjava/nio/ByteBuffer;)V");
                for (int i = 0; i < papers.Length; i++)
                {
                    var buffer = AndroidJNI.NewDirectByteBuffer(papers[i]);
                    AndroidJNI.CallVoidMethod(java.GetRawObject(), method, new[] { new jvalue { i = i }, new jvalue { l = buffer } });
                    AndroidJNI.DeleteLocalRef(buffer);
                }

                java.Call("start");
            }

            public static bool Free(int i) => java != null && java.Call<bool>("free", i);
            public static void Picture(int i, long time) => java?.Call("picture", i, time);
            public static void Sound(sbyte[] data, int channels, long time) => java?.Call("sound", data, channels, time);
            public static void Stop() => java?.Call("stop");
            public static string State => java == null ? "failed: not started" : java.Call<string>("state");

            public static void Done()
            {
                java?.Call("forget");
                java?.Dispose();
                java = null;
            }
#else
            // tests on a PC only look at the pictures and the sound
            static NativeArray<byte>[] seen;
            static int kept;
            static long bytes;
            static bool stopped;
            public static void Start(int width, int height, NativeArray<byte>[] papers)
            {
                if (!GameManager.testing)
                    throw new InvalidOperationException("only on the headset");
                seen = papers;
                kept = 0;
                bytes = 0;
                stopped = false;
            }

            public static bool Free(int i) => true;
            public static void Picture(int i, long time)
            {
                if (kept++ % 20 == 0)
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(SaveSystem.Folder, "video_" + kept.ToString("000") + ".nv12"),
                        seen[i].ToArray());
            }

            public static void Sound(sbyte[] data, int channels, long time) => bytes += data.Length;
            public static void Stop() => stopped = true;
            public static string State => stopped ? "done: test, " + kept + " pictures, " + bytes + " bytes of sound" : "";

            public static void Done() => seen = null;
#endif
        }
    }
}
