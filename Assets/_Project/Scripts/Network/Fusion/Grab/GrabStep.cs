using UnityEngine;

namespace Kaos.Network.Grab
{
    /// <summary>
    /// Tut-fırlat durumunun bu ağ adımında karakter hareketine söylediği: yürüyebilir mi, zıplayabilir mi,
    /// uçuyor mu (havada yavaşlamaz), birinin başının üstünde mi taşınıyor.
    /// </summary>
    public struct GrabStep
    {
        public bool CanMove;
        public bool CanJump;

        /// <summary>Koşma girdisinin çarpanı (birini taşırken yavaşlar).</summary>
        public float MoveScale;

        /// <summary>Fırlatılmış uçuyor: yatay hız korunur, girdi yok sayılır.</summary>
        public bool Ballistic;

        /// <summary>Tutuluyor: karakter bu noktaya konur.</summary>
        public bool FollowAnchor;
        public Vector3 AnchorPosition;

        public static GrabStep Free => new GrabStep { CanMove = true, CanJump = true, MoveScale = 1f };
    }
}
