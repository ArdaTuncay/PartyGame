using System;
using UnityEngine;

namespace Kaos.Settings
{
    /// <summary>
    /// Oyuncunun kalıcı ayarları (F10.3). JSON olarak kaydedilir; yeni alan eklenirse eski dosyada varsayılanı gelir.
    /// Alan adları dosya biçimidir: değiştirilirse eski kayıtlar o alanı kaybeder.
    /// </summary>
    [Serializable]
    public sealed class SettingsData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>Dil kodu ("tr", "en"). Boş = ilk açılışta sistem diline göre seçilir.</summary>
        public string language = string.Empty;

        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 1f;
        [Range(0f, 1f)] public float sfxVolume = 1f;

        /// <summary>Ekran çözünürlüğü; 0 = ekranın varsayılanı (Unity seçer).</summary>
        public int resolutionWidth;
        public int resolutionHeight;

        public bool fullscreen = true;
        public bool vSync = true;

        /// <summary>Grafik kalitesi sırası (QualitySettings); -1 = proje varsayılanı.</summary>
        public int quality = -1;

        /// <summary>Tuş atamaları: InputActionAsset.SaveBindingOverridesAsJson çıktısı. Boş = varsayılan tuşlar.</summary>
        public string bindingOverrides = string.Empty;

        // ---- Erişilebilirlik (F17) ----

        /// <summary>Renk körü dostu oyuncu renkleri (PlayerPalette.ColorblindSafe) ve isim etiketinde koltuk numarası.</summary>
        public bool colorblindColors;

        /// <summary>Hareketi azalt: yanıp sönme, ekran sarsıntısı ve konfeti kapanır ya da yumuşar (ışığa duyarlılık).</summary>
        public bool reduceMotion;

        /// <summary>Arayüz boyutu çarpanı (0,8-1,5; UiScaleApplier).</summary>
        public float uiScale = 1f;

        /// <summary>Hareketsiz oyuncuya uyarı gösterilsin mi (F17.5)?</summary>
        public bool afkWarning = true;

        /// <summary>Tur sonunda "Maçın anı" ağır çekim tekrarı gösterilsin mi (C1)?</summary>
        public bool momentReplay = true;

        /// <summary>Twitch izleyici oylaması açık mı (C2)? Açıkken kanal sohbeti anonim okunur.</summary>
        public bool twitchVoting;

        /// <summary>Oylamanın okunacağı Twitch kanalı (yayıncının kullanıcı adı).</summary>
        public string twitchChannel = string.Empty;

        /// <summary>Hızlı oyunun Photon bölgesi (PhotonRegions); boş = otomatik.</summary>
        public string quickPlayRegion = string.Empty;
        /// <summary>Bozuk/aralık dışı değerleri düzeltir (elle düzenlenmiş dosyaya karşı).</summary>
        public void Sanitize()
        {
            language = language ?? string.Empty;
            bindingOverrides = bindingOverrides ?? string.Empty;
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            resolutionWidth = Mathf.Max(0, resolutionWidth);
            resolutionHeight = Mathf.Max(0, resolutionHeight);
            if (resolutionWidth == 0 || resolutionHeight == 0)
            {
                resolutionWidth = resolutionHeight = 0;
            }

            uiScale = UiScaleApplier.Clamp(uiScale);
            quickPlayRegion = PhotonRegions.Sanitize(quickPlayRegion);
            quality = Mathf.Max(-1, quality);
            version = CurrentVersion;
        }
    }
}
