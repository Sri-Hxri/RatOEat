using System.Collections.Generic;
using UnityEngine;

namespace RatOEat
{
    /// <summary>Music + sound effects. Most effects are synthesised at startup so the project has no extra audio dependencies.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        AudioSource music, heart;
        AudioLowPassFilter musicFilter;
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        float musicTarget = 1f, lowpassTarget = 22000f, musicPitch = 1f;
        const int SR = 44100;

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("Audio");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Sfx>();
            I.Init();
        }

        void Init()
        {
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false; music.clip = Res.Clip("music");
#if !UNITY_WEBGL
            musicFilter = gameObject.AddComponent<AudioLowPassFilter>();   // not supported on WebGL
            musicFilter.cutoffFrequency = 22000f;
#endif
            var hgo = new GameObject("Heartbeat"); hgo.transform.SetParent(transform);
            heart = hgo.AddComponent<AudioSource>(); heart.loop = true; heart.volume = 0; heart.playOnAwake = false;
            for (int i = 0; i < 14; i++)
            {
                var s = new GameObject("sfx" + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform); s.playOnAwake = false;
                pool.Add(s);
            }
            clips["eat"] = Res.Clip("eat");
            Build();
            heart.clip = clips["heartbeat"];
            if (music.clip != null) music.Play();
        }

        // ------------------------------------------------------------------ playback
        public static void Play(string name, float vol = 1f, float pitch = 1f, float pitchJitter = 0.06f)
        {
            if (I == null || !I.clips.TryGetValue(name, out var c) || c == null) return;
            AudioSource src = null;
            foreach (var s in I.pool) if (!s.isPlaying) { src = s; break; }
            if (src == null) src = I.pool[Random.Range(0, I.pool.Count)];
            src.clip = c; src.volume = vol * Save.Sfx;
            src.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            src.Play();
        }

        /// <summary>Muffles the music (pause menu, low light). 0 = clear, 1 = very muffled.</summary>
        public static void Muffle(float amount) { if (I) I.lowpassTarget = Mathf.Lerp(22000f, 700f, Mathf.Clamp01(amount)); }
        public static void MusicLevel(float v) { if (I) I.musicTarget = v; }
        public static void MusicPitch(float p) { if (I) I.musicPitch = p; }
        public static void Heartbeat(float v) { if (I == null) return; if (v > 0.01f && !I.heart.isPlaying) I.heart.Play(); I.heart.volume = v * Save.Sfx * 0.9f; I.heart.pitch = 1f + v * 0.35f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (music != null)
            {
                float duck = musicFilter == null ? Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(700f, 22000f, lowpassTarget)) : 1f; // web has no low-pass filter: duck instead
                music.volume = Mathf.MoveTowards(music.volume, musicTarget * Save.Music * 0.7f * duck, dt * 0.8f);
                music.pitch = Mathf.MoveTowards(music.pitch, musicPitch, dt * 0.3f);
            }
            if (musicFilter != null) musicFilter.cutoffFrequency = Mathf.Lerp(musicFilter.cutoffFrequency, lowpassTarget, dt * 4f);
        }

        // ------------------------------------------------------------------ synthesis
        static AudioClip Make(string name, float seconds, System.Func<float, float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)SR; d[i] = Mathf.Clamp(f(t, t / seconds), -1f, 1f); }
            // tiny fade in/out to avoid clicks
            int fade = Mathf.Min(220, n / 4);
            for (int i = 0; i < fade; i++) { d[i] *= i / (float)fade; d[n - 1 - i] *= i / (float)fade; }
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static float Env(float p, float attack, float decayPow) => (p < attack ? p / attack : Mathf.Pow(1f - (p - attack) / (1f - attack), decayPow));
        static readonly System.Random rng = new System.Random(5);
        static float Noise() => (float)(rng.NextDouble() * 2 - 1);
        static float Tri(float ph) { ph -= Mathf.Floor(ph); return 4f * Mathf.Abs(ph - 0.5f) - 1f; }
        static float Sin(float ph) => Mathf.Sin(ph * Mathf.PI * 2f);

        void Build()
        {
            // squeak: quick upward chirp with vibrato
            float ph = 0;
            clips["squeak"] = Make("squeak", 0.16f, (t, p) =>
            {
                float f = Mathf.Lerp(2300, 3400, Mathf.Sin(p * Mathf.PI)) + 120 * Mathf.Sin(t * 90);
                ph += f / SR; return 0.35f * Sin(ph) * Env(p, .1f, 1.5f);
            });
            // pickup: bright two-note arpeggio
            ph = 0;
            clips["pickup"] = Make("pickup", 0.28f, (t, p) =>
            {
                float f = p < .4f ? 880 : 1320; ph += f / SR; return 0.28f * (Sin(ph) + 0.3f * Sin(ph * 2)) * Env(p, .02f, 2f);
            });
            ph = 0;
            clips["combo"] = Make("combo", 0.32f, (t, p) =>
            {
                float f = p < .3f ? 1046 : (p < .6f ? 1318 : 1568); ph += f / SR; return 0.24f * (Tri(ph) * .6f + Sin(ph) * .4f) * Env(p, .02f, 1.6f);
            });
            // power-up: rising sparkle sweep
            ph = 0;
            clips["power"] = Make("power", 0.6f, (t, p) =>
            {
                float f = Mathf.Lerp(400, 1800, p * p); ph += f / SR; return 0.25f * (Sin(ph) + 0.4f * Sin(ph * 1.5f)) * Env(p, .05f, 1.2f) * (0.8f + 0.2f * Sin(t * 30));
            });
            // trap snap: noise crack + low thud
            ph = 0;
            clips["snap"] = Make("snap", 0.35f, (t, p) =>
            {
                float crack = Noise() * Mathf.Exp(-t * 60f);
                ph += Mathf.Lerp(160, 50, p) / SR;
                return 0.8f * crack + 0.6f * Sin(ph) * Mathf.Exp(-t * 14f);
            });
            // dash whoosh
            float lp = 0;
            clips["dash"] = Make("dash", 0.25f, (t, p) =>
            {
                float a = Mathf.Lerp(0.05f, 0.35f, Mathf.Sin(p * Mathf.PI)); lp += (Noise() - lp) * a; return 0.6f * lp * Env(p, .25f, 1.2f);
            });
            // meow: harmonic sweep with formant-ish shaping
            ph = 0;
            clips["meow"] = Make("meow", 0.75f, (t, p) =>
            {
                float f = 420 + 380 * Mathf.Sin(Mathf.Min(1f, p * 1.3f) * Mathf.PI) - 120 * p + 12 * Mathf.Sin(t * 38);
                ph += f / SR;
                float s = 0; for (int h = 1; h <= 6; h++) s += Sin(ph * h) / h * (h == 2 || h == 3 ? 1.6f : 1f) * (0.6f + 0.4f * Mathf.Sin(p * Mathf.PI));
                return 0.22f * s * Env(p, .08f, 1.3f);
            });
            // hiss
            lp = 0;
            clips["hiss"] = Make("hiss", 0.55f, (t, p) => { float n = Noise(); lp += (n - lp) * 0.7f; return 0.35f * (n - lp) * Env(p, .05f, .8f); });
            // heartbeat loop (lub-dub)
            ph = 0;
            clips["heartbeat"] = Make("heartbeat", 0.9f, (t, p) =>
            {
                float a = Mathf.Exp(-Mathf.Pow((t - 0.05f) * 40, 2)) + 0.7f * Mathf.Exp(-Mathf.Pow((t - 0.25f) * 40, 2));
                ph += 55f / SR; return 0.9f * a * Sin(ph);
            });
            // bell
            clips["bell"] = Make("bell", 1.2f, (t, p) =>
            {
                float s = 0.5f * Sin(t * 1320) * Mathf.Exp(-t * 3) + 0.3f * Sin(t * 1320 * 2.76f) * Mathf.Exp(-t * 5) + 0.2f * Sin(t * 1320 * 5.4f) * Mathf.Exp(-t * 9);
                return 0.4f * s;
            });
            // UI click / hover
            clips["click"] = Make("click", 0.06f, (t, p) => 0.4f * Sin(t * 1600) * Mathf.Exp(-t * 80));
            clips["hover"] = Make("hover", 0.04f, (t, p) => 0.15f * Sin(t * 2400) * Mathf.Exp(-t * 120));
            // hurt: descending squeal
            ph = 0;
            clips["hurt"] = Make("hurt", 0.35f, (t, p) => { float f = Mathf.Lerp(2600, 900, p); ph += f / SR; return 0.3f * (Sin(ph) + 0.3f * Tri(ph * 2)) * Env(p, .03f, 1.4f); });
            // game over: sad descending notes
            ph = 0;
            clips["gameover"] = Make("gameover", 1.6f, (t, p) =>
            {
                float[] notes = { 523, 466, 415, 349 };
                int i = Mathf.Min(3, (int)(p * 4)); float lp2 = (p * 4) - i;
                ph += notes[i] / SR; return 0.25f * (Tri(ph) * .5f + Sin(ph) * .5f) * Env(lp2, .05f, i == 3 ? .6f : 1.5f);
            });
            // spotted sting
            ph = 0;
            clips["alert"] = Make("alert", 0.3f, (t, p) => { ph += (p < .5f ? 740 : 988) / SR; return 0.22f * Tri(ph) * Env(p, .02f, 1f); });
            // light low warning tick
            clips["flicker"] = Make("flicker", 0.08f, (t, p) => 0.25f * Noise() * Mathf.Exp(-t * 50));
        }
    }
}
