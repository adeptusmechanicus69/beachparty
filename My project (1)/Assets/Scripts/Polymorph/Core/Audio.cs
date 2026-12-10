using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Tiny audio system. Clips live in Assets/Resources/Audio/{name}.(wav|mp3|ogg).
    /// A missing clip is simply skipped, so the game runs with or without the sound files.
    /// Music: bgm_main, bgm_boss.  SFX: see the names used across the code (sfx_*).
    /// </summary>
    public static class Audio
    {

        static GameObject root;
        static AudioSource music;
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        static string currentMusic;
        static int next;

        static void Ensure()
        {
            if (root != null) return;
            Settings.Load();
            root = new GameObject("Audio");
            Object.DontDestroyOnLoad(root);
            music = root.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            for (int i = 0; i < 16; i++)
            {
                var s = root.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool.Add(s);
            }
        }

        static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            clips[name] = c;
            return c;
        }

        /// <summary>Load every clip once at startup so the first play does not hitch.</summary>
        public static void Preload()
        {
            Ensure();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
        }

        /// <summary>Play a one-shot. minGap stops rapid-fire sounds from stacking into noise.</summary>
        public static void Play(string name, float volume = 1f, float pitchJitter = 0.06f, float minGap = 0.04f, float pitch = 1f)
        {
            Ensure();
            if (!Settings.SfxOn || Settings.SfxVol <= 0f) return;
            var c = Clip(name);
            if (c == null) return;
            float now = Time.unscaledTime;
            string gapKey = pitch < 0.8f ? name + "_low" : name;     // low "resist" thud has its own gap
            if (lastPlayed.TryGetValue(gapKey, out var t) && now - t < minGap) return;
            lastPlayed[gapKey] = now;
            var s = pool[next];
            next = (next + 1) % pool.Count;
            s.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
            s.PlayOneShot(c, volume * Settings.SfxVol);
        }

        public static void Music(string name)
        {
            Ensure();
            if (currentMusic == name && music.isPlaying) return;
            // variants: name, name_2, name_3 ... -> a random one each time this music starts
            var options = new List<AudioClip>();
            var c0 = Clip(name);
            if (c0 != null) options.Add(c0);
            for (int i = 2; i <= 8; i++) { var v = Clip(name + "_" + i); if (v != null) options.Add(v); }
            AudioClip c = null;
            if (options.Count > 0)
            {
                c = options[Random.Range(0, options.Count)];
                if (options.Count > 1 && c == music.clip) c = options[(options.IndexOf(c) + 1) % options.Count];   // no instant repeat
            }
            currentMusic = name;
            if (c == null) { music.Stop(); return; }
            music.clip = c;
            ApplyVolume();
            music.Play();
        }

        /// <summary>Re-apply music on/off + volume after the player changes a setting.</summary>
        public static void ApplyVolume()
        {
            Ensure();
            music.volume = Settings.MusicOn ? Settings.MusicVol : 0f;
        }

        public static void StopMusic() { Ensure(); music.Stop(); currentMusic = null; }
    }
}
