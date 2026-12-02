using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Audio
{
    /// <summary>Oyundaki ses olayları (F11.6). Kod olayı söyler; hangi dosyanın çalacağı SoundLibrary'dedir.</summary>
    public enum SoundId
    {
        UiMove = 0,
        UiClick = 1,
        UiBack = 2,
        UiError = 3,
        Jump = 10,
        Land = 11,
        Grab = 12,
        Throw = 13,
        Thrown = 14,
        Impact = 15,
        Stunned = 16,
        Eliminated = 17,
        Footstep = 18,
        CountdownTick = 20,
        CountdownGo = 21,
        RoundEnd = 22,
        RoundWin = 23,
        Victory = 24,
        Eliminate = 25,
        BombTick = 30,
        BombExplode = 31,
        TileCrack = 32,
        DiceRoll = 33,   // Kaos Turnuvası: zar atılınca.
        Goal = 34,       // Kaos Futbolu: kendi golün.
        Delivery = 35,   // Paket Teslimatı: kendi teslimatın.
        Purchase = 40,
        LevelUp = 41,
        Reward = 42,
        ItemUse = 43,    // Kaos Turnuvası: eşya kullanıldı.
        AnnounceOne = 50,
        AnnounceTwo = 51,
        AnnounceThree = 52,
        AnnounceGo = 53,
        AnnounceWinner = 54,
        AnnounceSuddenDeath = 55,
        AnnounceRound = 56,
    }

    /// <summary>Müzik parçaları.</summary>
    public enum MusicId
    {
        None = 0,
        Menu = 1,
        Lobby = 2,
        Game1 = 3,
        Game2 = 4,
        Game3 = 5,
        Board = 6,       // Kaos Turnuvası masası (lobi müziğinden ayrı).
    }

    [Serializable]
    public sealed class SoundEntry
    {
        public SoundId id;

        [Tooltip("Birden çok dosya varsa her seferinde biri seçilir (tekdüze olmasın).")]
        public AudioClip[] clips = Array.Empty<AudioClip>();

        [Range(0f, 1f)] public float volume = 0.8f;

        [Tooltip("Rastgele perde oynaması (0,05 = ±%5).")]
        [Range(0f, 0.3f)] public float pitchJitter = 0.05f;

        [Tooltip("Aynı ses bu kadar saniye içinde tekrar çalmaz (üst üste binip gürültü olmasın).")]
        [Range(0f, 1f)] public float cooldown = 0.05f;
    }

    [Serializable]
    public sealed class MusicEntry
    {
        public MusicId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
    }

    /// <summary>Ses ve müzik dosyalarının listesi (Resources/SoundLibrary). Dosyalar ücretsiz CC0 paketlerdendir (docs/lisanslar.md).</summary>
    [CreateAssetMenu(menuName = "KAOS/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrary : ScriptableObject
    {
        public const string ResourcePath = "SoundLibrary";

        [SerializeField] private List<SoundEntry> sounds = new List<SoundEntry>();
        [SerializeField] private List<MusicEntry> music = new List<MusicEntry>();

        public IReadOnlyList<SoundEntry> Sounds => sounds;
        public IReadOnlyList<MusicEntry> Music => music;

        public void SetContents(IEnumerable<SoundEntry> newSounds, IEnumerable<MusicEntry> newMusic)
        {
            sounds = new List<SoundEntry>(newSounds);
            music = new List<MusicEntry>(newMusic);
        }

        public SoundEntry Find(SoundId id)
        {
            foreach (SoundEntry entry in sounds)
            {
                if (entry != null && entry.id == id)
                {
                    return entry;
                }
            }

            return null;
        }

        public MusicEntry Find(MusicId id)
        {
            foreach (MusicEntry entry in music)
            {
                if (entry != null && entry.id == id)
                {
                    return entry;
                }
            }

            return null;
        }
    }
}
