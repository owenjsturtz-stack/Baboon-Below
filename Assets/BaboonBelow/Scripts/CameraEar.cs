using System;
using System.Threading;
using UnityEngine;

namespace BB
{
    /// <summary>Listens to everything the game plays while a video is being made. It sits next to the ears of the player. No microphone is used.</summary>
    public sealed class CameraEar : MonoBehaviour
    {
        const int Room = 1 << 17; // more than a second of stereo sound
        readonly short[] ring = new short[Room];
        int written, read;
        volatile bool on; volatile int channels;
        /// <summary>How many channels the game plays, known after the first sound.</summary>
        public int Channels => channels;
        /// <summary>Samples that wait to be fetched, all channels together.</summary>
        public int Waiting => Volatile.Read(ref written) - read;

        public void Listen(bool yes) { if (yes) read = Volatile.Read(ref written); on = yes; }
        // called by the sound system on its own thread
        void OnAudioFilterRead(float[] data, int ch)
        {
            channels = ch; if (!on) return; int w = written; for (int i = 0; i < data.Length; i++) { float v = data[i]; ring[w + i & Room - 1] = (short)((v > 1 ? 1 : v < -1 ? -1 : v) * 32767); } Volatile.Write(ref written, w + data.Length);
        }
        /// <summary>After a long stop too much sound is waiting. It is thrown away, and the video goes on in time. Returns how much was lost.</summary>
        public int CatchUp() { int w = Waiting; if (w < Room - 16384) return 0; read += w; return w; }
        /// <summary>Takes the oldest samples out as bytes. The first count samples of the buffer are filled.</summary>
        public void Take(sbyte[] into, int count)
        {
            int start = read & Room - 1, first = Math.Min(count, Room - start); Buffer.BlockCopy(ring, start * 2, into, 0, first * 2); if (first < count) Buffer.BlockCopy(ring, 0, into, first * 2, (count - first) * 2); read += count;
        }
    }
}
