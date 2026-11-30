using System;
using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Karakterin görsel hareket ayarları (esneme, eğilme, sıçrama). Yalnızca görünüşü etkiler, oynanışı değil.
    /// Başlangıç sayıları craft-game-floors skill'inin "Character Motion" önerileridir.
    /// </summary>
    [Serializable]
    public struct CharacterVisualTuning
    {
        [Tooltip("Havadayken en fazla dikey uzama (1,1 = %10 uzun).")]
        public float airStretch;

        [Tooltip("Uzamanın tam olduğu dikey hız (m/sn).")]
        public float stretchSpeed;

        [Tooltip("Sert inişte dikey basılma (0,85 = %15 basık).")]
        public float landSquash;

        [Tooltip("İniş basılmasının sürdüğü süre (sn).")]
        public float landSquashDuration;

        [Tooltip("Tam basılmanın olduğu iniş hızı (m/sn). Daha yavaş inişler daha az basılır.")]
        public float hardLandingSpeed;

        [Tooltip("Tam hızda koşarken öne eğilme (derece).")]
        public float maxLean;

        [Tooltip("Eğilmenin yumuşatma hızı (büyük = daha çabuk).")]
        public float leanDamping;

        [Tooltip("Koşarken adım sıçramasının yüksekliği (m).")]
        public float bobAmplitude;

        [Tooltip("Tam hızda saniyedeki adım sayısı.")]
        public float stepFrequency;

        [Tooltip("Dururken 'nefes alma' yüksekliği (m). Karakter hiç donmuş görünmesin.")]
        public float breatheAmplitude;

        [Tooltip("Bir nefesin süresi (sn).")]
        public float breathePeriod;

        public static CharacterVisualTuning Default => new CharacterVisualTuning
        {
            airStretch = 1.1f,
            stretchSpeed = 10f,
            landSquash = 0.85f,
            landSquashDuration = 0.12f,
            hardLandingSpeed = 12f,
            maxLean = 8f,
            leanDamping = 10f,
            bobAmplitude = 0.05f,
            stepFrequency = 2.5f,
            breatheAmplitude = 0.015f,
            breathePeriod = 2f,
        };
    }
}
