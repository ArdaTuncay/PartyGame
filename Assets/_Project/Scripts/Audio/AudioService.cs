using System.Collections.Generic;
using Kaos.Settings;
using UnityEngine;

namespace Kaos.Audio
{
    /// <summary>
    /// Ses çalıcı (F11.6): oyun başlarken kendiliğinden kurulur, sahneler arasında yaşar. Efektler küçük bir kaynak havuzundan çalar,
    /// müzik iki kaynak arasında yumuşak geçişle değişir. Ses düzeyleri ayarlardan okunur: genel ses AudioListener'da (GameSettings),
    /// müzik ve efekt düzeyi burada her karede uygulanır (kaydırıcı oynatılınca hemen duyulur).
    /// Konumlu efektler kameraya uzaklığa göre kısılır; uzaktaki karmaşa kulağı yormasın.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private const int PoolSize = 16;
        private const float CrossfadeSeconds = 1.2f;
        private const float FullDistance = 24f;
        private const float MaxDistance = 48f;

        private static AudioService _instance;

        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private SoundLibrary _library;
        private AudioSource _musicA;
        private AudioSource _musicB;
        private MusicId _currentMusic = MusicId.None;
        private float _currentMusicVolume;
        private float _fadeStart = -10f;
        private float _fadeOutFrom;
        private int _next;

        /// <summary>Şu an çalan (ya da geçişte hedeflenen) müzik.</summary>
        public static MusicId CurrentMusic => _instance != null ? _instance._currentMusic : MusicId.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject("AudioService");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AudioService>();
        }

        private void Awake()
        {
            _library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            for (int i = 0; i < PoolSize; i++)
            {
                _pool.Add(CreateSource("Sfx" + i, loop: false));
            }

            _musicA = CreateSource("MusicA", loop: true);
            _musicB = CreateSource("MusicB", loop: true);
        }

        private AudioSource CreateSource(string name, bool loop)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        /// <summary>Konumsuz efekt (arayüz, geri sayım, kendi karakterinin sesi).</summary>
        public static void Play(SoundId id, float volumeScale = 1f)
        {
            if (_instance != null)
            {
                _instance.PlayInternal(id, volumeScale);
            }
        }

        /// <summary>Konumlu efekt: kameradan uzaklaştıkça kısılır, çok uzaktaysa hiç çalmaz.</summary>
        public static void PlayAt(SoundId id, Vector3 position, float volumeScale = 1f)
        {
            if (_instance == null)
            {
                return;
            }

            Camera camera = Camera.main;
            float falloff = camera != null
                ? AudioRules.DistanceFalloff(Vector3.Distance(camera.transform.position, position), FullDistance, MaxDistance)
                : 1f;
            if (falloff > 0.01f)
            {
                _instance.PlayInternal(id, volumeScale * falloff);
            }
        }

        /// <summary>Hazır bir sesi (ör. sentezlenmiş karakter sesi) konumlu çalar; efekt düzeyine uyar.</summary>
        public static void PlayClipAt(AudioClip clip, Vector3 position, float volume, float pitch = 1f)
        {
            if (_instance == null || clip == null)
            {
                return;
            }

            Camera camera = Camera.main;
            float falloff = camera != null
                ? AudioRules.DistanceFalloff(Vector3.Distance(camera.transform.position, position), FullDistance, MaxDistance)
                : 1f;
            if (falloff <= 0.01f)
            {
                return;
            }

            AudioSource source = _instance._pool[_instance._next];
            _instance._next = (_instance._next + 1) % _instance._pool.Count;
            source.pitch = pitch;
            source.volume = AudioRules.Volume(volume * falloff, GameSettings.Current.sfxVolume);
            source.clip = clip;
            source.Play();
        }

        /// <summary>Müziği değiştirir (aynı parça çalıyorsa bir şey yapmaz). None = müzik susar.</summary>
        public static void PlayMusic(MusicId id)
        {
            if (_instance != null)
            {
                _instance.SwitchMusic(id);
            }
        }

        private void PlayInternal(SoundId id, float volumeScale)
        {
            SoundEntry entry = _library != null ? _library.Find(id) : null;
            if (entry == null || entry.clips == null || entry.clips.Length == 0)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && !AudioRules.CooldownOver(now, last, entry.cooldown))
            {
                return;
            }

            _lastPlayed[id] = now;
            AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null)
            {
                return;
            }

            AudioSource source = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            source.pitch = 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            source.volume = AudioRules.Volume(entry.volume * volumeScale, GameSettings.Current.sfxVolume);
            source.clip = clip;
            source.Play();
        }

        private void SwitchMusic(MusicId id)
        {
            if (id == _currentMusic)
            {
                return;
            }

            _currentMusic = id;
            MusicEntry entry = _library != null ? _library.Find(id) : null;

            // Eski kaynak söner, yeni kaynak açılır.
            (_musicA, _musicB) = (_musicB, _musicA);
            _fadeOutFrom = _musicB.volume;
            _fadeStart = Time.unscaledTime;
            _currentMusicVolume = entry != null ? entry.volume : 0f;
            if (entry != null && entry.clip != null)
            {
                _musicA.clip = entry.clip;
                _musicA.volume = 0f;
                _musicA.Play();
            }
            else
            {
                _musicA.Stop();
                _musicA.clip = null;
            }
        }

        private void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _fadeStart) / CrossfadeSeconds);
            float musicSetting = GameSettings.Current.musicVolume;
            if (_musicA.clip != null)
            {
                _musicA.volume = AudioRules.Volume(_currentMusicVolume * t, musicSetting);
            }

            if (_musicB.isPlaying)
            {
                _musicB.volume = _fadeOutFrom * (1f - t);
                if (t >= 1f)
                {
                    _musicB.Stop();
                    _musicB.clip = null;
                }
            }
        }
    }
}
