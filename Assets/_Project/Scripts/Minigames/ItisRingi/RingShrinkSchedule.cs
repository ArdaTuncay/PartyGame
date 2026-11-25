using System;

namespace Kaos.Minigames.ItisRingi
{
    /// <summary>
    /// İtiş Ringi'nde hangi halkanın ne zaman titreyip düştüğünü hesaplar. Halka 0 en dıştakidir.
    /// Her şey oyunun başından geçen süreden hesaplanır; ağda bu süre tick'ten gelir, böylece herkes aynı halkayı
    /// aynı anda düşmüş görür (F05 sık hatalar: yerel zamanlayıcı kullanılmaz). Unity'ye bağlı değildir.
    /// </summary>
    public sealed class RingShrinkSchedule
    {
        private readonly ItisRingiSettings _settings;
        private readonly float _ringWidth;

        public RingShrinkSchedule(ItisRingiSettings settings)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _ringWidth = (settings.PlatformRadius - settings.MinRadius) / settings.FallingRingCount;
        }

        public int RingCount => _settings.FallingRingCount;

        /// <summary>Halkanın dış yarıçapı (m).</summary>
        public float OuterRadius(int ring) => _settings.PlatformRadius - CheckRing(ring) * _ringWidth;

        /// <summary>Halkanın iç yarıçapı (m); son halkanınki ortadaki dairenin yarıçapıdır.</summary>
        public float InnerRadius(int ring) => OuterRadius(ring) - _ringWidth;

        /// <summary>Halkanın düştüğü an (sn).</summary>
        public float FallTime(int ring) => _settings.FirstFallTime + CheckRing(ring) * _settings.FallInterval;

        /// <summary>Bu ana kadar düşmüş halka sayısı.</summary>
        public int FallenCount(float elapsed)
        {
            int count = 0;
            while (count < RingCount && elapsed >= FallTime(count))
            {
                count++;
            }

            return count;
        }

        public bool IsFallen(int ring, float elapsed) => elapsed >= FallTime(ring);

        /// <summary>Şu an titreyen (birazdan düşecek) halka; yoksa -1.</summary>
        public int WarningRing(float elapsed)
        {
            int next = FallenCount(elapsed);
            if (next >= RingCount)
            {
                return -1;
            }

            return elapsed >= FallTime(next) - _settings.WarningSeconds ? next : -1;
        }

        /// <summary>Şu an üzerinde durulabilen platformun yarıçapı (m).</summary>
        public float StandingRadius(float elapsed)
        {
            int fallen = FallenCount(elapsed);
            return fallen == 0 ? _settings.PlatformRadius : InnerRadius(fallen - 1);
        }

        /// <summary>Güvenli yarıçap: titreyen halka varsa onun içi, yoksa ayakta kalan platform. Botlar bunu kullanır.</summary>
        public float SafeRadius(float elapsed)
        {
            int warning = WarningRing(elapsed);
            return warning >= 0 ? InnerRadius(warning) : StandingRadius(elapsed);
        }

        private int CheckRing(int ring)
        {
            if (ring < 0 || ring >= RingCount)
            {
                throw new ArgumentOutOfRangeException(nameof(ring), ring, $"Halka 0-{RingCount - 1} arası olmalı.");
            }

            return ring;
        }
    }
}
