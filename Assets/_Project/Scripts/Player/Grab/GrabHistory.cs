using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Player.Grab
{
    /// <summary>
    /// Gecikme telafili tutma (geliştirme paketi 2026-12-02, F03): host her ağ adımında tutulabilir her şeyin tutma noktasını kaydeder.
    /// Uzaktaki (yüksek ping'li) bir oyuncu tutmaya çalışınca hedefler onun ekranda gördüğü ana geri sarılarak seçilir; böylece
    /// "tuttum sandım ama tutmadı" yaşanmaz. Unity'nin yalnızca Vector3'ünü kullanır; ağdan bağımsızdır (testli).
    /// </summary>
    public sealed class GrabHistory
    {
        /// <summary>Saklanan en uzun geçmiş (adım). 64 Hz'te ~0,25 sn: daha eskisi haksız tutmaya yol açar.</summary>
        public const int MaxTicks = 16;

        private readonly Dictionary<ulong, (int Tick, Vector3 Point)[]> _rings = new Dictionary<ulong, (int, Vector3)[]>();

        public void Record(ulong id, int tick, Vector3 point)
        {
            if (!_rings.TryGetValue(id, out (int Tick, Vector3 Point)[] ring))
            {
                ring = new (int, Vector3)[MaxTicks];
                for (int i = 0; i < MaxTicks; i++)
                {
                    ring[i].Tick = int.MinValue;
                }

                _rings[id] = ring;
            }

            ring[Mod(tick)] = (tick, point);
        }

        /// <summary>Verilen adımdaki nokta; o adım kaydedilmediyse (çok eski ya da yok) false.</summary>
        public bool TrySample(ulong id, int tick, out Vector3 point)
        {
            point = default;
            if (!_rings.TryGetValue(id, out (int Tick, Vector3 Point)[] ring))
            {
                return false;
            }

            (int Tick, Vector3 Point) entry = ring[Mod(tick)];
            if (entry.Tick != tick)
            {
                return false;
            }

            point = entry.Point;
            return true;
        }

        public void Forget(ulong id) => _rings.Remove(id);

        public void Clear() => _rings.Clear();

        /// <summary>
        /// Uzaktaki oyuncunun gördüğü ana kaç adım geri sarılır: gidiş-dönüşün yarısı + ara değerleme gecikmesi, en fazla <see cref="MaxTicks"/>-1.
        /// </summary>
        public static int LagTicks(double rttSeconds, float tickSeconds, int interpolationTicks = 2)
        {
            if (tickSeconds <= 0f || rttSeconds <= 0)
            {
                return 0;
            }

            int ticks = Mathf.RoundToInt((float)(rttSeconds * 0.5) / tickSeconds) + interpolationTicks;
            return Mathf.Clamp(ticks, 0, MaxTicks - 1);
        }

        private static int Mod(int tick) => ((tick % MaxTicks) + MaxTicks) % MaxTicks;
    }
}
