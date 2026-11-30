namespace Kaos.Settings
{
    /// <summary>
    /// Hızlı oyun için seçilebilen Photon bölgeleri (F19.1). Boş kod = otomatik (en düşük gecikmeli bölge). Oda koduyla kurulan odalar
    /// proje ayarındaki sabit bölgede kalır (arkadaşlar aynı bölgeye bağlansın diye); bu seçim yalnızca hızlı oyunu etkiler.
    /// </summary>
    public static class PhotonRegions
    {
        public const string Auto = "";

        public static readonly string[] Codes =
        {
            Auto, "eu", "tr", "us", "usw", "asia", "sa", "jp", "kr", "in", "au", "za", "cae",
        };

        /// <summary>Listedeki sıradaki bölge (sona gelince başa döner). Bilinmeyen kod otomatiğe düşer.</summary>
        public static string Next(string current)
        {
            int index = System.Array.IndexOf(Codes, current ?? string.Empty);
            return Codes[(index + 1 + Codes.Length) % Codes.Length];
        }

        /// <summary>Bölge kodu listede var mı (ayar dosyası elle bozulmuşsa otomatiğe dönülür)?</summary>
        public static string Sanitize(string code) => System.Array.IndexOf(Codes, code ?? string.Empty) >= 0 ? code ?? string.Empty : Auto;

        /// <summary>Çeviri anahtarı: "settings.region_auto", "settings.region_eu"...</summary>
        public static string NameKey(string code) => "settings.region_" + (string.IsNullOrEmpty(code) ? "auto" : code);
    }
}
