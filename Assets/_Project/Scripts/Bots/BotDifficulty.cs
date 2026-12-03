using System;
using UnityEngine;

namespace Kaos.Bots
{
    /// <summary>Bot zorluk seviyesi (vizyon Bölüm 9).</summary>
    public enum BotLevel
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
    }

    /// <summary>
    /// Bot zorluk ayarları (F08 Adım 2). Zorluk = aynı davranış, farklı sayılar (F08 tasarım). Her seviyede biraz tepki
    /// gecikmesi ve hata kalır: Zor bot bile "hile gibi" mükemmel oynamaz (F08 sık hatalar).
    /// Başlangıç değerleri plandan: tepki 0,6 / 0,3 / 0,12 sn, nişan sapması 30° / 12° / 4°. Oynayıp birlikte ayarlanır.
    /// </summary>
    [CreateAssetMenu(fileName = "BotDifficulty", menuName = "KAOS/Bots/Bot Difficulty")]
    public sealed class BotDifficulty : ScriptableObject
    {
        [SerializeField] private BotLevel level = BotLevel.Easy;

        [Header("Tepki")]
        [Tooltip("Ortalama karar aralığı (sn): bot dünyaya bu sıklıkla yeniden bakar. Küçük = hızlı tepki.")]
        [Min(0.02f)] [SerializeField] private float reactionSeconds = 0.6f;

        [Tooltip("Karar aralığının rastgele oynama oranı (0,5 → ±%50).")]
        [Range(0f, 0.9f)] [SerializeField] private float reactionJitter = 0.5f;

        [Header("Beceri")]
        [Tooltip("Fırlatırken en fazla nişan sapması (derece).")]
        [Range(0f, 60f)] [SerializeField] private float aimErrorDegrees = 30f;

        [Tooltip("Bir kararın 'yanlış' çıkma olasılığı (rastgele dolaşma, kötü hedef).")]
        [Range(0f, 0.5f)] [SerializeField] private float mistakeChance = 0.15f;

        [Tooltip("Fırsat olunca saldırma (tutma/fırlatma) olasılığı.")]
        [Range(0f, 1f)] [SerializeField] private float aggression = 0.35f;

        [Tooltip("Koşma girdisi (1 = tam hız).")]
        [Range(0.3f, 1f)] [SerializeField] private float moveInput = 0.75f;

        [Tooltip("Tutulunca kurtulmak için tuşa basma aralığı (sn). Küçük = hızlı basar.")]
        [Min(0.04f)] [SerializeField] private float escapePressInterval = 0.18f;

        [Tooltip("Fırlatma gücü aralığı (doldurma süresinin oranı).")]
        [Range(0f, 1f)] [SerializeField] private float minCharge = 0.3f;
        [Range(0f, 1f)] [SerializeField] private float maxCharge = 0.8f;

        public BotLevel Level => level;
        public float ReactionSeconds => reactionSeconds;
        public float ReactionJitter => reactionJitter;
        public float AimErrorDegrees => aimErrorDegrees;
        public float MistakeChance => mistakeChance;
        public float Aggression => aggression;
        public float MoveInput => moveInput;
        public float EscapePressInterval => escapePressInterval;
        public float MinCharge => minCharge;
        public float MaxCharge => Mathf.Max(minCharge, maxCharge);

        /// <summary>Orta ve Zor botlar daha akıllı taktikler de kullanır (konumlanma, kolay hedef seçimi vb.).</summary>
        public bool UsesTactics => level != BotLevel.Easy;

        // İnsan sınırları (BotHumanizer, 2026-12-04). Seviyeye bağlı sabitler: varlık dosyası gerektirmez.

        /// <summary>Çubuğun en hızlı dönüşü (derece/sn).</summary>
        public static float TurnSpeedFor(BotLevel level) => level == BotLevel.Easy ? 380f : level == BotLevel.Medium ? 480f : 580f;

        /// <summary>Rakip menzile girdikten sonra tutma tuşuna basma gecikmesi (sn). İnsanın görsel tepkisi ~0,25 sn.</summary>
        public static float GrabReactionFor(BotLevel level) => level == BotLevel.Easy ? 0.55f : level == BotLevel.Medium ? 0.38f : 0.27f;

        /// <summary>İki tutma denemesi arasında en az bekleme (sn).</summary>
        public static float GrabCooldownFor(BotLevel level) => level == BotLevel.Easy ? 1.6f : level == BotLevel.Medium ? 1.15f : 0.85f;

        /// <summary>Tuttuktan sonra fırlatma doldurmaya başlamadan önce en az taşıma süresi (sn).</summary>
        public static float MinHoldBeforeThrowFor(BotLevel level) => level == BotLevel.Easy ? 0.8f : level == BotLevel.Medium ? 0.6f : 0.45f;

        /// <summary>Bir sonraki karar aralığı (sn).</summary>
        public float NextThinkDelay(System.Random random)
        {
            float jitter = ((float)random.NextDouble() * 2f - 1f) * reactionJitter;
            return Mathf.Max(0.02f, reactionSeconds * (1f + jitter));
        }

        /// <summary>Seviyenin başlangıç değerlerini uygular (varlıklar ve testler bununla kurulur).</summary>
        public void ApplyPreset(BotLevel preset)
        {
            level = preset;
            switch (preset)
            {
                case BotLevel.Easy:
                    Set(0.7f, 34f, 0.15f, 0.35f, 0.75f, 0.22f, 0.3f, 0.8f); // Geliştirme paketi: yeni başlayana biraz daha yumuşak.
                    break;
                case BotLevel.Medium:
                    Set(0.3f, 12f, 0.06f, 0.6f, 0.9f, 0.14f, 0.5f, 0.9f); // 2026-12-04: yalnızca basış hızı insan sınırına (0,12 → 0,14).
                    break;
                case BotLevel.Hard:
                    // 2026-12-04: insanüstü değerler (0,12 sn tepki, saniyede 12 basış) insan sınırına çekildi.
                    Set(0.22f, 8f, 0.04f, 0.75f, 1f, 0.13f, 0.7f, 1f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(preset), preset, null);
            }
        }

        /// <summary>Kod içinden hazır seviye üretir (testler, önizlemeler).</summary>
        public static BotDifficulty Create(BotLevel preset)
        {
            var difficulty = CreateInstance<BotDifficulty>();
            difficulty.ApplyPreset(preset);
            return difficulty;
        }

        private void Set(float reaction, float aim, float mistake, float aggressive, float move, float escape, float chargeMin,
            float chargeMax)
        {
            reactionSeconds = reaction;
            aimErrorDegrees = aim;
            mistakeChance = mistake;
            aggression = aggressive;
            moveInput = move;
            escapePressInterval = escape;
            minCharge = chargeMin;
            maxCharge = chargeMax;
        }
    }
}
