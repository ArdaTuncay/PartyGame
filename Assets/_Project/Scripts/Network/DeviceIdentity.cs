using System;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Bu cihazın kalıcı kimliği (F19.2): ilk açılışta rastgele üretilir ve saklanır; Fusion bağlantı jetonu olarak host'a gider.
    /// Kişisel bilgi içermez. Ayrıca son katılınan oturum hatırlanır: bağlantı koparsa menüde "Maça geri dön" çıkar.
    /// </summary>
    public static class DeviceIdentity
    {
        private const string TokenKey = "kaos.device_token";
        private const string RejoinSessionKey = "kaos.rejoin.session";
        private const string RejoinRegionKey = "kaos.rejoin.region";
        private const string RejoinTimeKey = "kaos.rejoin.time";

        /// <summary>Geri dönme teklifi bu kadar dakika geçerli.</summary>
        public const int RejoinMinutes = 20;

        public static byte[] Token => Guid.Parse(TokenString).ToByteArray();

        public static string TokenString
        {
            get
            {
                string value = PlayerPrefs.GetString(TokenKey, string.Empty);
                if (!Guid.TryParse(value, out _))
                {
                    value = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(TokenKey, value);
                    PlayerPrefs.Save();
                }

                return value;
            }
        }

        /// <summary>Jeton baytlarını karşılaştırılabilir metne çevirir (host tarafı).</summary>
        public static string ToText(byte[] token) =>
            token != null && token.Length == 16 ? new Guid(token).ToString("N") : string.Empty;

        /// <summary>İstemci olarak bir oturuma girildi: koparsa geri dönmek için hatırlanır.</summary>
        public static void RememberSession(string sessionName, string region)
        {
            PlayerPrefs.SetString(RejoinSessionKey, sessionName ?? string.Empty);
            PlayerPrefs.SetString(RejoinRegionKey, region ?? string.Empty);
            PlayerPrefs.SetString(RejoinTimeKey, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }

        /// <summary>Kendi isteğimizle ayrıldık ya da oturum bitti: geri dönme teklifi kalkar.</summary>
        public static void ForgetSession()
        {
            PlayerPrefs.DeleteKey(RejoinSessionKey);
            PlayerPrefs.Save();
        }

        /// <summary>Son 20 dakikada kopulan bir oturum var mı?</summary>
        public static bool TryGetRejoin(out string sessionName, out string region)
        {
            sessionName = PlayerPrefs.GetString(RejoinSessionKey, string.Empty);
            region = PlayerPrefs.GetString(RejoinRegionKey, string.Empty);
            if (string.IsNullOrEmpty(sessionName) || !long.TryParse(PlayerPrefs.GetString(RejoinTimeKey, "0"), out long ticks))
            {
                return false;
            }

            return DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) < TimeSpan.FromMinutes(RejoinMinutes);
        }
    }
}
