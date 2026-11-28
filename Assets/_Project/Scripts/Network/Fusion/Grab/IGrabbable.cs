using Fusion;
using UnityEngine;

namespace Kaos.Network.Grab
{
    /// <summary>
    /// Tutulabilen her şey (oyuncu, kutu, ileride bomba) bu sözleşmeyi uygular (F03 planı Bölüm 2).
    /// OnGrabbed / OnDropped / OnThrown yalnızca host'ta (StateAuthority) çağrılır.
    /// </summary>
    public interface IGrabbable
    {
        /// <summary>Şu an tutulabilir mi?</summary>
        bool CanBeGrabbed { get; }

        /// <summary>Hedef seçiminde kullanılan nokta (dünya koordinatı).</summary>
        Vector3 GrabPoint { get; }

        /// <summary>Bu nesnenin ağ nesnesi (tutan, ortağını bununla saklar).</summary>
        NetworkObject GrabObject { get; }

        void OnGrabbed(PlayerGrab holder);

        /// <summary>Fırlatılmadan bırakıldı (kurtulma, süre doldu, tutan tutuldu).</summary>
        void OnDropped();

        /// <summary>Fırlatıldı; hız dünya koordinatında (m/sn).</summary>
        void OnThrown(Vector3 velocity);
    }
}
