using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Player.Grab
{
    /// <summary>
    /// Tutma hedefi seçimi: menzil içindeki adaylardan karakterin önünde olan en yakını.
    /// Fusion gelince adaylar gecikme dengelemeli (lag compensated) aramadan gelecek; seçim kuralı burada kalır.
    /// </summary>
    public static class GrabTargeting
    {
        /// <summary>
        /// En uygun adayın sırasını döndürür; uygun aday yoksa -1.
        /// Açı yatay düzlemde ölçülür (yükseklik farkı yönü etkilemez, mesafeyi etkiler).
        /// </summary>
        public static int SelectTarget(Vector3 holderPosition, Vector3 facing, IReadOnlyList<Vector3> candidates,
            float radius, float maxAngleDegrees)
        {
            var flatFacing = new Vector3(facing.x, 0f, facing.z);
            flatFacing = flatFacing.sqrMagnitude > 1e-6f ? flatFacing.normalized : Vector3.forward;

            int best = -1;
            float bestDistanceSqr = radius * radius;
            for (int i = 0; i < candidates.Count; i++)
            {
                Vector3 offset = candidates[i] - holderPosition;
                float distanceSqr = offset.sqrMagnitude;
                if (distanceSqr > bestDistanceSqr)
                {
                    continue;
                }

                var flatOffset = new Vector3(offset.x, 0f, offset.z);
                bool isOnTop = flatOffset.sqrMagnitude < 1e-6f; // tam üstte/altta: yön yok, kabul edilir
                if (!isOnTop && Vector3.Angle(flatFacing, flatOffset) > maxAngleDegrees)
                {
                    continue;
                }

                best = i;
                bestDistanceSqr = distanceSqr;
            }

            return best;
        }
    }
}
