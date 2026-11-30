using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Kaos.Settings
{
    /// <summary>
    /// Oyunun ayarlarına tek erişim noktası (F10.2-F10.4): açılışta dosyadan okur ve uygular (dil, ses, grafik),
    /// değişiklik <see cref="Save"/> ile kaydedilir ve uygulanır. Tuş atamaları PlayerInputReader'da yüklenir
    /// (oyuncuya özel girdi kopyası olduğu için); burada yalnızca JSON'u saklanır.
    /// </summary>
    public static class GameSettings
    {
        private static SettingsData _current;

        /// <summary>Kayıt dosyasının yolu (testler değiştirir).</summary>
        public static string FilePath { get; set; } = SettingsStore.DefaultPath;

        /// <summary>Güncel ayarlar (ilk erişimde dosyadan okunur).</summary>
        public static SettingsData Current => _current ??= SettingsStore.Load(FilePath);

        /// <summary>Ayarlar kaydedilip uygulandığında.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            _current = null;
            ApplyAll();
        }

        /// <summary>Ayarlar nesnesini baştan okutur (testler için).</summary>
        public static void Reload() => _current = null;

        /// <summary>Değişiklikleri dosyaya yazar, uygular ve dinleyenlere haber verir.</summary>
        public static void Save()
        {
            SettingsStore.Save(FilePath, Current);
            ApplyAll();
            Changed?.Invoke();
        }

        /// <summary>Yalnızca sesi uygular (ses çubuğu sürüklenirken anında duyulsun diye).</summary>
        public static void ApplyAudioNow() => ApplyAudio(Current);

        /// <summary>Ses, grafik ve dili uygular.</summary>
        public static void ApplyAll()
        {
            ApplyAudio(Current);
            ApplyGraphics(Current);
            ApplyLanguage(Current);
        }

        /// <summary>Tablolardaki dil kodları (açılış tamamlanmadıysa boş).</summary>
        public static IReadOnlyList<string> AvailableLanguages()
        {
            if (!LocalizationSettings.InitializationOperation.IsDone)
            {
                return Array.Empty<string>();
            }

            return LocalizationSettings.AvailableLocales.Locales.Select(l => l.Identifier.Code).ToList();
        }

        /// <summary>Şu an seçili dilin kodu (seçili yoksa boş).</summary>
        public static string CurrentLanguage()
        {
            return LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale.Identifier.Code : string.Empty;
        }

        private static void ApplyAudio(SettingsData data)
        {
            // Müzik ve efekt ayrımı ses sistemiyle (Faz 11) gelir; şimdilik genel ses uygulanır.
            AudioListener.volume = data.masterVolume;
        }

        private static void ApplyGraphics(SettingsData data)
        {
            QualitySettings.vSyncCount = data.vSync ? 1 : 0;
            if (data.quality >= 0 && data.quality < QualitySettings.names.Length)
            {
                QualitySettings.SetQualityLevel(data.quality, applyExpensiveChanges: true);
            }

            FullScreenMode mode = data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (data.resolutionWidth > 0 && data.resolutionHeight > 0)
            {
                Screen.SetResolution(data.resolutionWidth, data.resolutionHeight, mode);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }
        }

        private static void ApplyLanguage(SettingsData data)
        {
            var init = LocalizationSettings.InitializationOperation;
            if (init.IsDone)
            {
                SelectLanguage(data);
            }
            else
            {
                init.Completed += _ => SelectLanguage(Current);
            }
        }

        private static void SelectLanguage(SettingsData data)
        {
            IReadOnlyList<string> available = AvailableLanguages();
            string code = LanguageSelector.Resolve(data.language, Application.systemLanguage, available);
            var locale = LocalizationSettings.AvailableLocales.Locales.FirstOrDefault(l => l.Identifier.Code == code);
            if (locale != null && LocalizationSettings.SelectedLocale != locale)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }
    }
}
