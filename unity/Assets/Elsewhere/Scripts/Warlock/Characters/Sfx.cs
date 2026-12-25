using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Every short sound in the game, by name, played from a small pool of 3D sources. Files come first:
    /// Resources/Sfx/name, or name-1, name-2... for several takes picked at random (tools/sound makes them).
    /// Anything without a file is generated here and cached: the switching pop, spell casts, the koi splash,
    /// the gravity well and its boom, footsteps of enormous bare feet.
    /// </summary>
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AudioClip[]> files = new Dictionary<string, AudioClip[]>();
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static Transform holder;
        const int Rate = 44100;

        /// <summary>Plays a sound at a place. range: how many metres away it fades to nothing.</summary>
        public static void Play(string name, Vector3 at, float volume = 1f, float pitch = 1f, float range = 120f)
        {
            var clip = Get(name);
            if (!clip) return;
            var src = Free();
            src.transform.position = at;
            src.spatialBlend = 0.85f;
            src.maxDistance = range;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = pitch * Random.Range(0.94f, 1.06f);
            src.Play();
        }

        /// <summary>A tune or an interface sound: the same everywhere, and always in tune.</summary>
        public static void Cue(string name, float volume = 0.7f)
        {
            var clip = Get(name);
            if (!clip) return;
            var src = Free();
            src.spatialBlend = 0f;
            src.clip = clip; src.volume = volume; src.pitch = 1f;
            src.Play();
        }

        static AudioClip[] Files(string name)
        {
            if (files.TryGetValue(name, out var takes)) return takes;
            var found = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Sfx/" + name);
            if (one) found.Add(one);
            else for (int i = 1; i < 10; i++) { var c = Resources.Load<AudioClip>("Sfx/" + name + "-" + i); if (!c) break; found.Add(c); }
            return files[name] = found.ToArray();
        }

        static AudioSource Free()
        {
            if (!holder) { holder = new GameObject("Sfx pool").transform; pool.Clear(); }
            foreach (var s in pool) if (s && !s.isPlaying) return s;
            if (pool.Count >= 24) return pool[Random.Range(0, pool.Count)];
            var go = new GameObject("Sfx");
            go.transform.SetParent(holder, false);
            var src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0.85f;
            src.minDistance = 4f;
            src.maxDistance = 120f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.playOnAwake = false;
            pool.Add(src);
            return src;
        }

        static AudioClip Get(string name)
        {
            var takes = Files(name);
            if (takes.Length > 0) return takes[Random.Range(0, takes.Length)];
            if (clips.TryGetValue(name, out var c)) return c;
            float[] d = name switch
            {
                "pop" => Pop(),
                "whoosh" => Whoosh(0.45f, 900f, 2600f, 0.6f),
                "koi" => Koi(),
                "splash" => Splash(),
                "charge" => Charge(),
                "lance" => Whoosh(0.7f, 300f, 1800f, 0.8f),
                "implode" => Implode(),
                "boom" => Boom(),
                "step" => Step(),
                "cluck" => Cluck(),
                "moo" => Moo(),
                "land" => Step(0.22f, 70f),
                "flip" => Whoosh(0.3f, 1400f, 700f, 0.5f),
                _ => null
            };
            if (d == null) return null;
            c = AudioClip.Create("Elsewhere " + name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            clips[name] = c;
            return c;
        }

        static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];
        static float Env(float t, float attack, float length) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / Mathf.Max(0.001f, length));
        static float Noise(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s / (float)uint.MaxValue) * 2f - 1f; }

        // A cartoon cork pop with a rising slide whistle and a sparkle.
        static float[] Pop()
        {
            var d = Buf(0.6f); uint s = 7; float ph = 0, ph2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(380f, 1500f, Mathf.Clamp01(t / 0.28f));
                ph += f / Rate; ph2 += (2400f + Mathf.Sin(t * 60f) * 300f) / Rate;
                float pop = Noise(ref s) * Env(t, 0.002f, 0.02f) * 0.9f;
                float slide = Mathf.Sin(ph * Mathf.PI * 2f) * Env(t, 0.01f, 0.12f) * 0.35f * (t < 0.32f ? 1f : 0.4f);
                float sparkle = Mathf.Sin(ph2 * Mathf.PI * 2f) * Env(t - 0.12f < 0 ? 0 : t - 0.12f, 0.01f, 0.15f) * 0.12f * (t > 0.12f ? 1f : 0f);
                d[i] = pop + slide + sparkle;
            }
            return d;
        }

        static float[] Whoosh(float len, float f0, float f1, float vol)
        {
            var d = Buf(len); uint s = 99; float lp = 0, bp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / len;
                float cut = Mathf.Lerp(f0, f1, k) / Rate * 6.28f;
                float n = Noise(ref s);
                lp += (n - lp) * Mathf.Clamp01(cut);
                bp += (lp - bp) * Mathf.Clamp01(cut * 0.5f);
                d[i] = (lp - bp) * Mathf.Sin(k * Mathf.PI) * vol * 2.2f;
            }
            return d;
        }

        // A watery bloop-bloop while the koi swims out of the teacup.
        static float[] Koi()
        {
            var d = Buf(0.7f); float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float bubble = (t * 9f) % 1f;
                float f = 300f + bubble * 900f;
                ph += f / Rate;
                d[i] = Mathf.Sin(ph * 6.283f) * Env(bubble / 9f, 0.004f, 0.03f) * 0.45f * (1f - t / 0.7f);
            }
            var w = Whoosh(0.7f, 600f, 2200f, 0.35f);
            for (int i = 0; i < d.Length; i++) d[i] += w[i];
            return d;
        }

        static float[] Splash()
        {
            var d = Buf(1.6f); uint s = 3; float lp = 0, ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(ref s);
                lp += (n - lp) * 0.25f;
                float body = lp * Env(t, 0.004f, 0.35f) * 1.2f;
                float hiss = n * Env(t, 0.02f, 0.6f) * 0.18f;
                ph += (90f - t * 30f) / Rate;
                float thump = Mathf.Sin(ph * 6.283f) * Env(t, 0.003f, 0.15f) * 0.6f;
                float drips = (s % 9000 == 0) ? 0.6f : 0f;
                d[i] = body + hiss + thump + drips;
            }
            return d;
        }

        static float[] Charge()
        {
            var d = Buf(0.6f); float a = 0, b = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                a += (180f + t * 700f) / Rate; b += (182f + t * 705f) * 1.5f / Rate;
                d[i] = (Mathf.Sin(a * 6.283f) + Mathf.Sin(b * 6.283f) * 0.6f) * 0.22f * Mathf.Clamp01(t / 0.5f);
            }
            return d;
        }

        static float[] Implode()
        {
            var d = Buf(0.8f); float ph = 0; uint s = 41;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / 0.8f;
                ph += Mathf.Lerp(900f, 60f, k) / Rate;
                d[i] = (Mathf.Sin(ph * 6.283f) * 0.4f + Noise(ref s) * 0.08f * k) * Mathf.Sin(k * Mathf.PI * 0.95f);
            }
            return d;
        }

        static float[] Boom()
        {
            var d = Buf(2.2f); uint s = 5; float lp = 0, ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(ref s) - lp) * 0.06f;
                ph += (55f * Mathf.Exp(-t * 1.5f) + 28f) / Rate;
                d[i] = (lp * 2.4f * Env(t, 0.003f, 0.5f) + Mathf.Sin(ph * 6.283f) * Env(t, 0.004f, 0.6f) * 0.9f);
            }
            return d;
        }

        // A soft, fleshy slap: an enormous bare foot on the ground.
        static float[] Step(float len = 0.14f, float freq = 120f)
        {
            var d = Buf(len); uint s = 11; float lp = 0, ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(ref s) - lp) * 0.3f;
                ph += freq * (1f - t * 2f) / Rate;
                d[i] = (lp * 0.6f + Mathf.Sin(ph * 6.283f) * 0.5f) * Env(t, 0.002f, len * 0.25f);
            }
            return d;
        }

        static float[] Cluck()
        {
            var d = Buf(0.5f); float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float sy = (t * 7f) % 1f;
                ph += (500f + (1f - sy) * 600f) / Rate;
                float sq = Mathf.Sign(Mathf.Sin(ph * 6.283f)) * 0.3f + Mathf.Sin(ph * 12.56f) * 0.2f;
                d[i] = sq * Env(sy / 7f, 0.003f, 0.025f) * 0.5f;
            }
            return d;
        }

        static float[] Moo()
        {
            var d = Buf(1.1f); float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, k = t / 1.1f;
                ph += (120f + Mathf.Sin(k * Mathf.PI) * 70f) / Rate;
                float v = Mathf.Sin(ph * 6.283f) + Mathf.Sin(ph * 12.56f) * 0.5f + Mathf.Sin(ph * 18.85f) * 0.3f;
                d[i] = v * 0.2f * Mathf.Sin(k * Mathf.PI);
            }
            return d;
        }
    }
}
