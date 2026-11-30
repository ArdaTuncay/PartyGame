using System;

namespace Kaos.UI
{
    /// <summary>
    /// İzleyici kamerasının şu an neyi izlediğini arayüze bildirir (F09 Adım 8). Kamera tarafı (Kaos.Network)
    /// değeri yazar, ekranlar (Kaos.Runtime) okur; böylece arayüz ağ koduna bağımlı olmaz.
    /// </summary>
    public static class SpectatorView
    {
        /// <summary>Ortak görünüm (kimse seçili değil).</summary>
        public const int Overview = 0;

        /// <summary>Bu bilgisayarın oyuncusu izleyici modunda mı.</summary>
        public static bool Active { get; private set; }

        /// <summary>İzlenen oyuncunun kimliği; <see cref="Overview"/> ise ortak görünüm.</summary>
        public static int SelectedPlayerId { get; private set; }

        /// <summary>Durum ya da seçim değişince.</summary>
        public static event Action Changed;

        public static void Set(bool active, int selectedPlayerId)
        {
            if (Active == active && SelectedPlayerId == selectedPlayerId)
            {
                return;
            }

            Active = active;
            SelectedPlayerId = selectedPlayerId;
            Changed?.Invoke();
        }

        /// <summary>İzleyici modunu kapatır.</summary>
        public static void Clear() => Set(false, Overview);
    }
}
