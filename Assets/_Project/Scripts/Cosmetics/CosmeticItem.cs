using System;
using UnityEngine;

namespace Kaos.Cosmetics
{
    /// <summary>Kostüm parçasının takıldığı yer (F12). Sıra ağda gönderilen paketin sırasıdır; değiştirilmez, yalnızca sona eklenir.</summary>
    public enum CosmeticSlot
    {
        /// <summary>Karakter modeli (şövalye, büyücü...). Her zaman biri seçilidir.</summary>
        Body = 0,

        /// <summary>Sağ elde tutulan süs (kılıç, asa, kupa...). "Yok" seçilebilir.</summary>
        RightHand = 1,

        /// <summary>Sol elde tutulan süs (kalkan, kitap...). "Yok" seçilebilir.</summary>
        LeftHand = 2,

        /// <summary>Başlık (kask, şapka, ayı postu...). 0 = karakterin kendi başlığı, 1 = yok, sonrakiler başka karakterlerden.</summary>
        Head = 3,

        /// <summary>Sırt (pelerin, ok kılıfı). 0 = karakterin kendi sırtlığı, 1 = yok, sonrakiler başka karakterlerden.</summary>
        Back = 4,
    }

    /// <summary>Parça nasıl açılır (karar 2026-12-01 #5).</summary>
    public enum CosmeticUnlock
    {
        /// <summary>Baştan açık.</summary>
        Free = 0,

        /// <summary>Belirli seviyeye gelince açılır (değer = seviye).</summary>
        Level = 1,

        /// <summary>Oyun içi altınla satın alınır (değer = fiyat).</summary>
        Gold = 2,

        /// <summary>Gerçek parayla satın alınır (Steam mağazası, F20.5). Şimdilik satın alınamaz, "yakında" görünür.</summary>
        Premium = 3,

        /// <summary>Sezon ödülü (B4): kendi sezonunda görevlerden sezon puanı toplayınca açılır (değer = gereken puan, <see cref="CosmeticItem.season"/> = sezon).</summary>
        Season = 4,
    }

    /// <summary>
    /// Bir kostüm parçası. Yalnızca görünüştür: çarpışma kutusu, hız ya da oynanışa etkisi yoktur (vizyon: kozmetik avantaj vermez).
    /// </summary>
    [Serializable]
    public sealed class CosmeticItem
    {
        [Tooltip("Kalıcı kimlik (profilde saklanır). Değiştirilmez.")]
        public string id = string.Empty;

        public CosmeticSlot slot;

        public CosmeticUnlock unlock;

        [Tooltip("Seviye ile açılıyorsa gereken seviye; altınla açılıyorsa fiyat.")]
        [Min(0)] public int value;

        /// <summary>Sezon ödülüyse hangi sezon: 0 Kış, 1 Bahar, 2 Yaz, 3 Sonbahar (diğer kilit türlerinde kullanılmaz).</summary>
        [Range(0, 3)] public int season;

        [Tooltip("Görünen model. Karakter yuvasında karakterin modeli; el yuvalarında tutulan nesne; baş/sırt yuvasında parçayı taşıyan karakter modeli. Boş = 'yok'.")]
        public GameObject prefab;

        [Tooltip("Baş/sırt yuvası: prefab içindeki iskeletli parçaların adları, virgülle (ör. Knight_Helmet,Knight_HelmetVisor).")]
        public string partNames = string.Empty;

        [Tooltip("Baş/sırt yuvası: 'karakterin kendi parçası' seçeneği (model değişmez).")]
        public bool keepOwn;

        /// <summary>Çeviri anahtarı: cosmetic.item_{id}.</summary>
        public string NameKey => CosmeticTexts.ItemPrefix + id;

        public bool IsEmpty => prefab == null && !keepOwn;

        public string[] PartNameList =>
            string.IsNullOrEmpty(partNames) ? Array.Empty<string>() : partNames.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
