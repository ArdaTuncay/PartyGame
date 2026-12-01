using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Audio
{
    /// <summary>Karakter sesi olayları (Aşama A3).</summary>
    public enum VoiceLine
    {
        Jump,       // "hup!"
        Grabbed,    // "iik!"
        Thrown,     // "vaaaa!" (uzun, düşen)
        Escape,     // "hah!"
        Cheer,      // "ye-yey!"
        Eliminated, // "nooo" (uzun, alçalan)
        Wave,       // "hey-o!"
        Grab,       // "hıh!"
    }

    /// <summary>
    /// Sentezlenmiş karakter sesi (Aşama A3, KAOS'a özgü): anlamsız ama sevimli "mırıldanma". Kaydedilmiş ses dosyası kullanmaz;
    /// ünlü sesleri, gırtlak titreşimi (testere dişi dalga) ve iki ses yolu süzgeciyle (formant) koddan üretilir. Her karakterin
    /// kendi ses perdesi vardır (şövalye kalın, hırsız ince). Üretilen sesler bellekte saklanır, yeniden üretilmez.
    /// </summary>
    public static class CartoonVoice
    {
        public const int SampleRate = 44100;

        private struct Syllable
        {
            public float Seconds;
            public float PitchStart; // Karakter perdesine göre çarpan.
            public float PitchEnd;
            public int Vowel;        // 0 a, 1 e, 2 i, 3 o, 4 u
            public float Gap;        // Hecenin ardından sessizlik (sn).
        }

        // Ünlüler: birinci ve ikinci formant (Hz), "çocuksu" olsun diye biraz yüksek.
        private static readonly Vector2[] Formants =
        {
            new Vector2(900f, 1400f), // a
            new Vector2(550f, 2200f), // e
            new Vector2(350f, 2700f), // i
            new Vector2(600f, 1000f), // o
            new Vector2(400f, 900f),  // u
        };

        private static readonly Dictionary<(int, VoiceLine, int), AudioClip> Cache = new Dictionary<(int, VoiceLine, int), AudioClip>();

        /// <summary>Karakter tipine (karakter yuvasındaki sıra) göre temel ses perdesi (Hz).</summary>
        public static float BasePitch(int body)
        {
            float[] pitches = { 190f, 300f, 360f, 170f, 280f, 400f }; // Şövalye, büyücü, hırsız, barbar, korucu, kapüşonlu
            return pitches[((body % pitches.Length) + pitches.Length) % pitches.Length];
        }

        /// <summary>Bu karakter tipinin bu sesini döndürür (her biri için üç çeşitten biri, rastgele).</summary>
        public static AudioClip Get(int body, VoiceLine line)
        {
            int variant = Random.Range(0, 3);
            var key = (body, line, variant);
            if (!Cache.TryGetValue(key, out AudioClip clip) || clip == null)
            {
                clip = Synthesize(BasePitch(body) * (1f + (variant - 1) * 0.06f), Script(line, variant), $"Voice_{body}_{line}_{variant}");
                Cache[key] = clip;
            }

            return clip;
        }

        private static Syllable[] Script(VoiceLine line, int variant)
        {
            int v = variant;
            switch (line)
            {
                case VoiceLine.Jump: return new[] { S(0.09f, 1.0f, 1.35f, v == 2 ? 4 : 0) };
                case VoiceLine.Grab: return new[] { S(0.08f, 0.95f, 0.85f, 4) };
                case VoiceLine.Grabbed: return new[] { S(0.14f, 1.5f, 1.9f, 2) };
                case VoiceLine.Thrown: return new[] { S(0.55f, 1.6f, 0.9f, 0) };
                case VoiceLine.Escape: return new[] { S(0.1f, 1.1f, 1.25f, 0, 0.04f), S(0.07f, 1.2f, 1.3f, 0) };
                case VoiceLine.Cheer: return new[] { S(0.11f, 1.2f, 1.3f, 1, 0.05f), S(0.24f, 1.4f, 1.7f, 1) };
                case VoiceLine.Wave: return new[] { S(0.12f, 1.1f, 1.25f, 1, 0.04f), S(0.16f, 1.2f, 1.0f, 3) };
                default: return new[] { S(0.18f, 1.2f, 1.1f, 3, 0.02f), S(0.5f, 1.1f, 0.6f, 3) }; // Elenme: "no-ooo"
            }
        }

        private static Syllable S(float seconds, float from, float to, int vowel, float gap = 0f) =>
            new Syllable { Seconds = seconds, PitchStart = from, PitchEnd = to, Vowel = vowel, Gap = gap };

        /// <summary>Heceleri sentezler (testli: sessiz değil, taşmıyor).</summary>
        public static float[] Render(float basePitch, IReadOnlyList<(float Seconds, float From, float To, int Vowel, float Gap)> syllables)
        {
            var samples = new List<float>();
            float phase = 0f;
            foreach ((float seconds, float from, float to, int vowel, float gap) in syllables)
            {
                int n = Mathf.Max(1, (int)(seconds * SampleRate));
                Vector2 formant = Formants[Mathf.Clamp(vowel, 0, Formants.Length - 1)];
                var f1 = new Resonator(formant.x, 90f);
                var f2 = new Resonator(formant.y, 130f);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)n;
                    float vibrato = 1f + 0.025f * Mathf.Sin(i / (float)SampleRate * 2f * Mathf.PI * 6f);
                    float pitch = basePitch * Mathf.Lerp(from, to, t) * vibrato;
                    phase += pitch / SampleRate;
                    phase -= Mathf.Floor(phase);
                    float glottal = 1f - 2f * phase; // Testere dişi: zengin harmonikler.
                    float voiced = f1.Process(glottal) * 0.9f + f2.Process(glottal) * 0.5f;
                    float attack = Mathf.Clamp01(i / (0.012f * SampleRate));
                    float release = Mathf.Clamp01((n - i) / (0.03f * SampleRate));
                    samples.Add(voiced * attack * release);
                }

                int silence = (int)(gap * SampleRate);
                for (int i = 0; i < silence; i++)
                {
                    samples.Add(0f);
                }
            }

            // Ses düzeyini eşitle (en yüksek nokta 0,85).
            float peak = 0.0001f;
            foreach (float s in samples)
            {
                peak = Mathf.Max(peak, Mathf.Abs(s));
            }

            float gain = 0.85f / peak;
            var result = new float[samples.Count];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = samples[i] * gain;
            }

            return result;
        }

        private static AudioClip Synthesize(float basePitch, Syllable[] syllables, string name)
        {
            var list = new List<(float, float, float, int, float)>();
            foreach (Syllable s in syllables)
            {
                list.Add((s.Seconds, s.PitchStart, s.PitchEnd, s.Vowel, s.Gap));
            }

            float[] data = Render(basePitch, list);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>İki kutuplu rezonans süzgeci (bant geçiren): bir formantı taklit eder.</summary>
        private struct Resonator
        {
            private readonly float _a1;
            private readonly float _a2;
            private readonly float _gain;
            private float _y1;
            private float _y2;

            public Resonator(float frequency, float bandwidth)
            {
                float r = Mathf.Exp(-Mathf.PI * bandwidth / SampleRate);
                float theta = 2f * Mathf.PI * frequency / SampleRate;
                _a1 = 2f * r * Mathf.Cos(theta);
                _a2 = -r * r;
                _gain = 1f - r;
                _y1 = 0f;
                _y2 = 0f;
            }

            public float Process(float x)
            {
                float y = _gain * x + _a1 * _y1 + _a2 * _y2;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }
    }
}
