using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Bir oyuncunun tek bir simülasyon adımındaki girdisi.
    /// İnsan (klavye/gamepad), bot ve ağ aynı yapıyı üretir (vizyon Bölüm 12: girdi soyutlaması).
    /// Fusion gelince bu yapı ağ girdisine (INetworkInput) birebir aktarılır.
    /// </summary>
    public struct InputFrame
    {
        /// <summary>
        /// Dünya düzleminde istenen yön: x = dünya X ekseni, y = dünya Z ekseni. Uzunluğu en fazla 1
        /// (yarım itilen analog çubuk yarım hız ister).
        /// </summary>
        public Vector2 Move;

        /// <summary>Zıpla tuşu bu adımda basılı mı. İki adım arasında basılıp bırakılan kısa basışlar da sayılır.</summary>
        public bool JumpHeld;

        /// <summary>Tut/Fırlat tuşu bu adımda basılı mı. Basılı tutma süresi fırlatma gücünü belirler (Faz 3).</summary>
        public bool GrabHeld;

        /// <summary>Emote tuşları basılı mı (selam / sevinç). Botlar kullanmaz.</summary>
        public bool EmoteWaveHeld;
        public bool EmoteCheerHeld;

        /// <summary>Bu adımda istenen emote (0 = yok, 1-6; emote çarkı ya da 1-6 tuşları).</summary>
        public int EmoteRequest;

        /// <summary>Zıpla bu adımda yeni mi basıldı (önceki adımda basılı değildi)?</summary>
        public bool JumpPressed(in InputFrame previous) => JumpHeld && !previous.JumpHeld;

        /// <summary>Tut/Fırlat bu adımda yeni mi basıldı?</summary>
        public bool GrabPressed(in InputFrame previous) => GrabHeld && !previous.GrabHeld;

        /// <summary>Tut/Fırlat bu adımda mı bırakıldı?</summary>
        public bool GrabReleased(in InputFrame previous) => !GrabHeld && previous.GrabHeld;
    }
}
