using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Görsel efektlerin okuduğu hareket bilgisi. Karakter gövdesi (Fusion ile yazılacak) bunu sağlar;
    /// görsel kod gövdeye değil bu arayüze bağlıdır, böylece model değişince oynanış kodu değişmez (vizyon Bölüm 10).
    /// </summary>
    public interface ICharacterMotionSource
    {
        /// <summary>Dünya hızı (m/sn). Ağda ekranda görünen (yumuşatılmış) değer olabilir.</summary>
        Vector3 Velocity { get; }

        /// <summary>Karakter yerde mi?</summary>
        bool IsGrounded { get; }

        /// <summary>En yüksek koşma hızı; hız oranını (0-1) hesaplamak için.</summary>
        float MaxSpeed { get; }
    }
}
