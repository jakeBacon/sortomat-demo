using System.Collections.Generic;
using UnityEngine;

namespace Sortomaten.Audio
{
    /// <summary>Lydbanken: alle klip, en pulje til korte lyde og faste kilder til løkker.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        static Sfx instance;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly List<AudioClip> babbles = new List<AudioClip>();
        AudioSource music, hum, noise;
        int next;

        public static Sfx Create(Transform parent)
        {
            var go = new GameObject("Sfx");
            go.transform.SetParent(parent, false);
            instance = go.AddComponent<Sfx>();
            instance.Build();
            return instance;
        }

        void Build()
        {
            Add(Synth.Beep());
            Add(Synth.Tick());
            Add(Synth.Bell("ding", 1320f));
            Add(Synth.Bell("lock", 1568f, 1.1f, 0.6f));
            Add(Synth.Bell("dingLow", 880f, 0.7f, 0.4f));
            Add(Synth.Thunk());
            Add(Synth.Honk());
            Add(Synth.Cough());
            Add(Synth.Whoosh());
            Add(Synth.Boom());
            Add(Synth.Alarm());
            Add(Synth.Stamp());
            Add(Synth.Horn());
            Add(Synth.Jingle());
            Add(Synth.Deal());
            Add(Synth.Glitch());
            Add(Synth.Squeak());
            Add(Synth.Crunch());
            Add(Synth.Blip("pickup", 420f, 760f, 0.07f));
            Add(Synth.Blip("drop", 700f, 380f, 0.07f));
            Add(Synth.Blip("click", 1000f, 1000f, 0.025f, 0.25f));
            Add(Synth.Blip("clunk", 160f, 90f, 0.06f, 0.4f));
            Add(Synth.ChaChing());
            Add(Synth.StopBuzz());
            Add(Synth.PowerDown());
            Add(Synth.WahWah());
            for (int i = 0; i < 6; i++)
                babbles.Add(Synth.Babble(100 + i, 5 + i % 4));

            for (int i = 0; i < 12; i++)
                pool.Add(NewSource("oneshot" + i, false));

            music = NewSource("music", true);
            music.clip = Synth.Music();
            hum = NewSource("hum", true);
            hum.clip = Synth.Hum();
            noise = NewSource("noise", true);
            noise.clip = Synth.NoiseLoop();
        }

        void Add(AudioClip clip) => clips[clip.name] = clip;

        AudioSource NewSource(string name, bool loop)
        {
            var src = new GameObject(name).AddComponent<AudioSource>();
            src.transform.SetParent(transform, false);
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        public static void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (instance == null || !instance.clips.TryGetValue(name, out var clip))
                return;
            instance.PlayClip(clip, volume, pitch);
        }

        public static void Babble(float volume = 0.7f)
        {
            if (instance == null)
                return;
            var clip = instance.babbles[Random.Range(0, instance.babbles.Count)];
            instance.PlayClip(clip, volume, Random.Range(0.9f, 1.15f));
        }

        void PlayClip(AudioClip clip, float volume, float pitch)
        {
            var src = pool[next];
            next = (next + 1) % pool.Count;
            src.pitch = pitch;
            src.volume = volume;
            src.clip = clip;
            src.Play();
        }

        public static void StartLoops()
        {
            if (instance == null)
                return;
            foreach (var src in new[] { instance.music, instance.hum, instance.noise })
            {
                if (!src.isPlaying)
                    src.Play();
            }

            instance.hum.volume = 0f;
            instance.noise.volume = 0f;
        }

        public static void Music(float volume, float pitch)
        {
            if (instance == null)
                return;
            instance.music.volume = volume;
            instance.music.pitch = pitch;
        }

        /// <summary>Lysscannerens brummen: renere tone og mindre støj, jo tættere på frekvensen.</summary>
        public static void Scanner(float volume, float clarity, float pitch)
        {
            if (instance == null)
                return;
            instance.hum.volume = volume * Mathf.Lerp(0.25f, 0.9f, clarity);
            instance.hum.pitch = pitch;
            instance.noise.volume = volume * (1f - clarity) * 0.8f;
        }
    }
}
