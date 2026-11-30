using UnityEngine;

namespace Kaos.Settings
{
    /// <summary>
    /// Oyuncu renkleri (F17.3). Varsayılan palet karakter malzemeleriyle (Placeholder_P1..P4) aynıdır; "renk körü dostu" paleti
    /// Okabe-Ito renk körlüğü paletinden alınmıştır (kırmızı-yeşil ayrımına dayanmaz, parlaklıkları da farklıdır).
    /// Renge ek olarak koltuk numarası (1-4) isim etiketinde yazılır (<see cref="Mark"/>), böylece renk tek ipucu olmaz.
    /// </summary>
    public static class PlayerPalette
    {
        public const int Slots = 4;

        public static readonly Color[] Default =
        {
            new Color32(0xE8, 0x57, 0x4A, 0xFF), new Color32(0x4A, 0x90, 0xE8, 0xFF),
            new Color32(0x5B, 0xC4, 0x6A, 0xFF), new Color32(0xF2, 0xC9, 0x4C, 0xFF),
        };

        /// <summary>Renk körü dostu palet: turuncu-kırmızı, mavi, mavimsi yeşil, sarı.</summary>
        public static readonly Color[] ColorblindSafe =
        {
            new Color32(0xD5, 0x5E, 0x00, 0xFF), new Color32(0x00, 0x72, 0xB2, 0xFF),
            new Color32(0x00, 0x9E, 0x73, 0xFF), new Color32(0xF0, 0xE4, 0x42, 0xFF),
        };

        /// <summary>Ayarlara göre geçerli palet.</summary>
        public static Color[] Current => GameSettings.Current.colorblindColors ? ColorblindSafe : Default;

        /// <summary>Koltuğun rengi (koltuk numarası 4'ten büyük/negatifse başa sarar).</summary>
        public static Color ColorOf(int slot)
        {
            Color[] palette = Current;
            return palette[((slot % Slots) + Slots) % Slots];
        }

        /// <summary>Koltuğun renk dışı işareti: "1".."4" (renk körü modunda isim etiketinin başına konur).</summary>
        public static string Mark(int slot) => (((slot % Slots) + Slots) % Slots + 1).ToString();
    }
}
