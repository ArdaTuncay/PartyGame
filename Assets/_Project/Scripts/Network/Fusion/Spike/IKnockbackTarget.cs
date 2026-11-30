using UnityEngine;

namespace Kaos.Network.Spike
{
    /// <summary>
    /// F01 Adım 9 denemesi: itilebilen karakter. Yalnızca host (StateAuthority) çağırır.
    /// Deneme bitince karar kaydına göre kalıcı koda taşınır ya da silinir.
    /// </summary>
    public interface IKnockbackTarget
    {
        /// <summary>Karakteri verilen hızla savurur (m/sn, dünya koordinatı).</summary>
        void ApplyKnockback(Vector3 velocity);
    }
}
