using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Sounds and layered music.</summary>
    public static class SoundPlayer
    {
        static readonly AudioSource[] sources = new AudioSource[22];
        static int next;
        static AudioSource uiSource, musicA, musicB, ambientSource, jing;
        static string currentMusic = "";
        static string ambCur = "";
        static AudioReverbZone echo;
        static readonly List<(AudioSource s, float v)> loops = new List<(AudioSource, float)>();
        static float mixTo;
        static float musicMix;
        static float duck;
        static float fade = 1;
        static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        static readonly Dictionary<string, int> vary = new Dictionary<string, int>
        {
            {
                "swing",
                3
            },
            {
                "hit",
                3
            },
            {
                "banana",
                3
            },
            {
                "hurt",
                2
            }
        };
        public static bool mute;
        public static int played;
        public static void Init(Transform parent)
        {
            var row = new GameObject("Sound").transform;
            row.SetParent(parent, false);
            last.Clear();
            loops.Clear();
            currentMusic = ambCur = "";
            echo = new GameObject("echo").AddComponent<AudioReverbZone>();
            echo.transform.SetParent(row, false);
            echo.minDistance = 900;
            echo.maxDistance = 1000;
            echo.reverbPreset = AudioReverbPreset.Off;
            for (int i = 0; i < sources.Length; i++)
            {
                var source = new GameObject("s" + i).AddComponent<AudioSource>();
                source.transform.SetParent(row, false);
                source.spatialBlend = 1;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1.2f;
                source.maxDistance = 26;
                source.dopplerLevel = 0;
                source.playOnAwake = false;
                source.reverbZoneMix = .55f;
                sources[i] = source;
            }

            AudioSource Flat(string name, bool loop)
            {
                var source = new GameObject(name).AddComponent<AudioSource>();
                source.transform.SetParent(row, false);
                source.spatialBlend = 0;
                source.loop = loop;
                source.playOnAwake = false;
                source.bypassReverbZones = true;
                return source;
            }

            uiSource = Flat("ui", false);
            musicA = Flat("music a", true);
            musicB = Flat("music b", true);
            ambientSource = Flat("ambience", true);
            jing = Flat("jingle", false);
        }

        public static void Play(string name, Vector3 point, float vol = 1, float pitch = 1, float rnd = .07f)
        {
            if (mute)
                return;
            float now = Time.unscaledTime;
            if (last.TryGetValue(name, out var length) && now - length < .035f)
                return;
            last[name] = now;
            played++;
            if (vary.TryGetValue(name, out var k))
                name += UnityEngine.Random.Range(1, k + 1);
            var c = AssetLoader.Clip(name);
            if (!c)
                return;
            var source = sources[next];
            for (int i = 0; i < sources.Length; i++)
            {
                int q = (next + i) % sources.Length;
                if (!sources[q].isPlaying)
                {
                    source = sources[q];
                    next = q;
                    break;
                }
            }

            next = (next + 1) % sources.Length;
            source.transform.position = point;
            source.clip = c;
            source.volume = vol * SaveSystem.Data.sfx;
            source.pitch = pitch * Helpers.RandomBetween(1 - rnd, 1 + rnd);
            source.Play();
        }

        public static void PlayUi(string name, float vol = .7f, float pitch = 1)
        {
            if (mute)
                return;
            if (vary.TryGetValue(name, out var k))
                name += UnityEngine.Random.Range(1, k + 1);
            var clip = AssetLoader.Clip(name);
            if (clip)
            {
                uiSource.pitch = 1;
                uiSource.PlayOneShot(clip, vol * SaveSystem.Data.sfx);
            }
        }

        /// <summary>Plays a song. Dungeon songs have a calm and a fighting layer that blend into each other.</summary>
        public static void Music(string name, bool layered)
        {
            if (name == currentMusic || mute)
                return;
            currentMusic = name;
            musicA.Stop();
            musicB.Stop();
            musicMix = mixTo = 0;
            fade = 0;
            if (string.IsNullOrEmpty(name))
                return;
            musicA.clip = AssetLoader.Clip(layered ? name + "_a" : name);
            musicB.clip = layered ? AssetLoader.Clip(name + "_b") : null;
            double t = AudioSettings.dspTime + .15;
            musicA.volume = musicB.volume = 0;
            musicA.PlayScheduled(t);
            if (musicB.clip)
                musicB.PlayScheduled(t);
        }

        /// <summary>How the place echoes.</summary>
        public static void Echo(Biome biome)
        {
            if (!echo)
                return;
            var want = biome == World.YardAir ? AudioReverbPreset.Forest : biome == Biome.All[0] ? AudioReverbPreset.Stoneroom
                : biome == Biome.All[1] ? AudioReverbPreset.Cave : biome == Biome.All[2] ? AudioReverbPreset.StoneCorridor
                : AudioReverbPreset.Auditorium;
            if (biome.IsCamp)
                want = AudioReverbPreset.Hallway;
            if (echo.reverbPreset != want)
                echo.reverbPreset = want;
        }

        /// <summary>A sound that belongs to a place, for example a fire. You hear it when you are close.</summary>
        public static void Loop(Transform parent, string clip, Vector3 point, float vol, float range)
        {
            if (mute)
                return;
            var c = AssetLoader.Clip(clip);
            if (!c)
                return;
            var source = new GameObject("loop " + clip).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.transform.position = point;
            source.clip = c;
            source.loop = true;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = .8f;
            source.maxDistance = range;
            source.dopplerLevel = 0;
            source.reverbZoneMix = .4f;
            source.volume = vol * SaveSystem.Data.sfx;
            source.time = Helpers.Rand * c.length * .9f;
            source.Play();
            loops.Add((source, vol));
        }

        public static void Fight(bool on)
        {
            mixTo = on ? 1 : 0;
        }

        public static void Ambience(string name)
        {
            if (name == ambCur || mute)
                return;
            ambCur = name;
            ambientSource.Stop();
            if (string.IsNullOrEmpty(name))
                return;
            ambientSource.clip = AssetLoader.Clip(name);
            ambientSource.Play();
        }

        public static void Jingle(string name)
        {
            if (mute)
                return;
            jing.clip = AssetLoader.Clip(name);
            jing.volume = SaveSystem.Data.music * .95f;
            jing.Play();
            duck = name == "j_clear" ? 1.6f : 5;
        }

        public static void Tick(float deltaTime)
        {
            musicMix = Mathf.MoveTowards(musicMix, mixTo, deltaTime * .8f);
            duck = Mathf.Max(0, duck - deltaTime);
            fade = Mathf.MoveTowards(fade, duck > 0 ? .15f : 1, deltaTime * 1.6f);
            float v = SaveSystem.Data.music * .55f * fade;
            musicA.volume = v * (musicB.clip ? Mathf.Cos(musicMix * Mathf.PI * .5f) * .9f + .1f : 1);
            musicB.volume = musicB.clip ? v * Mathf.Sin(musicMix * Mathf.PI * .5f) : 0;
            ambientSource.volume = SaveSystem.Data.sfx * .30f;
            for (int i = loops.Count - 1; i >= 0; i--)
            {
                if (!loops[i].s)
                {
                    loops.RemoveAt(i);
                    continue;
                }

                loops[i].s.volume = loops[i].v * SaveSystem.Data.sfx;
            }
        }
    }
}
