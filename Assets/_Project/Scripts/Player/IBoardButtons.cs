using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Masa ekranı (Kaos Turnuvası) için tuş okuma: karakter girdisinin mandallarına dokunmadan "bu karede basıldı mı" sorar.
    /// Zıpla = zar at / evet, Tut = hayır, sağ-sol = yol seçimi. Her yerel oyuncunun kendi cihazından okunur.
    /// </summary>
    public interface IBoardButtons
    {
        bool JumpPressedThisFrame { get; }
        bool GrabPressedThisFrame { get; }

        /// <summary>Ham hareket girdisi (kameraya çevrilmemiş).</summary>
        Vector2 RawMoveValue { get; }
    }
}
