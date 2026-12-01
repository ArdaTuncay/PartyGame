using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Audio
{
    /// <summary>Karakter sesi olayları (Aşama A3).</summary>
    public enum VoiceLine
    {
        Jump,
        Grabbed,
        Thrown,
        Escape,
        Cheer,
        Eliminated,
        Wave,
        Grab,
    }

    /// <summary>Bir seslendirmecinin kayıtları: kısa (hup!), orta (bağırış), uzun (uzayan çığlık).</summary>
    [Serializable]
    public sealed class VoiceSet
    {
        public string name = string.Empty;
        public AudioClip[] shortClips = Array.Empty<AudioClip>();
        public AudioClip[] midClips = Array.Empty<AudioClip>();
        public AudioClip[] longClips = Array.Empty<AudioClip>();
    }

    /// <summary>Hangi sesin hangi kayıt uzunluğundan çalınacağı.</summary>
    public enum VoiceLength
    {
        Short,
        Mid,
        Long,
    }

    /// <summary>
    /// Karakter sesleri (Aşama A3): CC0 kayıtlı bağırış ve homurtular (OpenGameArt "Male Grunt/Yelling", kırpılmış, eşitlenmiş).
    /// Her karakter tipinin kendi seslendirmecisi ve perdesi vardır (büyücü/hırsız ince, barbar kalın). Resources/VoiceBank.
    /// </summary>
    [CreateAssetMenu(menuName = "KAOS/Voice Bank", fileName = "VoiceBank")]
    public sealed class VoiceBank : ScriptableObject
    {
        public const string ResourcePath = "VoiceBank";

        [SerializeField] private List<VoiceSet> sets = new List<VoiceSet>();

        private static VoiceBank _loaded;

        // Karakter tipi (şövalye, büyücü, hırsız, barbar, korucu, kapüşonlu) → seslendirmeci sırası ve perde.
        private static readonly (int Set, float Pitch)[] Bodies =
        {
            (3, 1.0f), (1, 1.18f), (1, 1.32f), (0, 0.88f), (2, 1.08f), (3, 1.25f),
        };

        public IReadOnlyList<VoiceSet> Sets => sets;

        public static VoiceBank Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<VoiceBank>(ResourcePath);
            }

            return _loaded;
        }

        public void SetSets(IEnumerable<VoiceSet> newSets) => sets = new List<VoiceSet>(newSets);

        /// <summary>Olayın kayıt uzunluğu ve perde çarpanı (testli).</summary>
        public static (VoiceLength Length, float PitchBoost) Style(VoiceLine line)
        {
            switch (line)
            {
                case VoiceLine.Thrown:
                case VoiceLine.Eliminated:
                    return (VoiceLength.Long, 1f);
                case VoiceLine.Grabbed:
                    return (VoiceLength.Mid, 1.08f);
                case VoiceLine.Cheer:
                    return (VoiceLength.Mid, 1.15f);
                default:
                    return (VoiceLength.Short, 1.05f);
            }
        }

        /// <summary>Karakter tipinin bu olay için sesi ve perdesi. Uygun uzunlukta kayıt yoksa en yakın uzunluk kullanılır.</summary>
        public (AudioClip Clip, float Pitch) Pick(int body, VoiceLine line)
        {
            if (sets.Count == 0)
            {
                return (null, 1f);
            }

            (int setIndex, float pitch) = Bodies[((body % Bodies.Length) + Bodies.Length) % Bodies.Length];
            VoiceSet set = sets[Mathf.Clamp(setIndex, 0, sets.Count - 1)];
            (VoiceLength length, float boost) = Style(line);
            AudioClip[] pool = PoolFor(set, length);
            AudioClip clip = pool.Length > 0 ? pool[UnityEngine.Random.Range(0, pool.Length)] : null;
            return (clip, pitch * boost);
        }

        private static AudioClip[] PoolFor(VoiceSet set, VoiceLength length)
        {
            AudioClip[][] order = length == VoiceLength.Short
                ? new[] { set.shortClips, set.midClips, set.longClips }
                : length == VoiceLength.Long
                    ? new[] { set.longClips, set.midClips, set.shortClips }
                    : new[] { set.midClips, set.shortClips, set.longClips };
            foreach (AudioClip[] pool in order)
            {
                if (pool != null && pool.Length > 0)
                {
                    return pool;
                }
            }

            return Array.Empty<AudioClip>();
        }
    }
}
