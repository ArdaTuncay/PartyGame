using System;

namespace Kaos.UI
{
    /// <summary>Mini oyunların oyun sırasında ekranın üstünde göstermek istediği kısa ipucunun çeviri anahtarları (UI tablosu).</summary>
    public static class MinigameTexts
    {
        public const string SecretHuntTarget = "minigame.gizli_av.hint";            // Hedefin: {0} · Puanın: {1}
        public const string SecretHuntNoTarget = "minigame.gizli_av.hint_no_target"; // Hedefin yok · Puanın: {0}
        public const string CrowdScore = "minigame.kalabalik.hint";                  // Puanın: {0}
        public const string KingSeconds = "minigame.tepe_krali.hint";               // Tepede: {0} sn
        public const string SoccerGoals = "minigame.kaos_futbolu.hint";             // Golün: {0}
        public const string DeliveryCount = "minigame.paket_teslimati.hint";        // Teslim ettiğin paket: {0}
        public const string RaceProgress = "minigame.kaos_kosusu.hint";             // Sıran: {0} · Yol: %{1}

        public const string FloorHint = "minigame.kaos_zemini.hint";                 // Bu zemin: {0}
        public const string FloorFast = "minigame.kaos_zemini.effect.fast";
        public const string FloorMud = "minigame.kaos_zemini.effect.mud";
        public const string FloorBounce = "minigame.kaos_zemini.effect.bounce";
        public const string FloorConveyor = "minigame.kaos_zemini.effect.conveyor";

        public const string PoleHint = "minigame.kutuplar.hint";                     // Kutbun: {0}
        public const string PolePlus = "minigame.kutuplar.plus";
        public const string PoleMinus = "minigame.kutuplar.minus";

        public static readonly string[] All =
        {
            SecretHuntTarget, SecretHuntNoTarget, CrowdScore, KingSeconds, SoccerGoals, DeliveryCount, RaceProgress, FloorHint, FloorFast, FloorMud, FloorBounce, FloorConveyor,
            PoleHint, PolePlus, PoleMinus,
        };
    }

    /// <summary>
    /// Mini oyunun, oyun sırasında ekrana yazdırmak istediği ipucu (ör. Gizli Av'da "Hedefin: Bot 2"). Mini oyun (ağ kodu) yazar,
    /// MatchFlowScreens okur; böylece arayüz mini oyun koduna bağımlı olmaz. Yalnızca yerel oyuncunun kendi bilgisi içindir.
    /// </summary>
    public static class MinigameHint
    {
        private static string _alertKey;
        private static string _key;
        private static object[] _args = Array.Empty<object>();

        /// <summary>İpucu değişti ya da kalktı.</summary>
        public static event Action Changed;

        public static bool IsActive => _key != null;

        /// <summary>Acil uyarı (ör. hareketsizlik, F17.5): ipucundan ayrı bir kanal; ipucunun üstünde ayrı satırda görünür. Yok ise null.</summary>
        public static string AlertText => _alertKey != null ? UiText.Get(_alertKey) : null;

        public static void SetAlert(string key)
        {
            if (key != _alertKey)
            {
                _alertKey = key;
                Changed?.Invoke();
            }
        }

        public static void ClearAlert()
        {
            if (_alertKey != null)
            {
                _alertKey = null;
                Changed?.Invoke();
            }
        }

        /// <summary>Gösterilecek yazı (çeviri tablosundan); ipucu yoksa null.</summary>
        public static string Text => _key != null ? UiText.Get(_key, _args) : null;

        public static void Set(string key, params object[] args)
        {
            bool same = key == _key && ArgsEqual(_args, args);
            _key = key;
            _args = args ?? Array.Empty<object>();
            if (!same)
            {
                Changed?.Invoke();
            }
        }

        public static void Clear()
        {
            if (_key != null)
            {
                _key = null;
                _args = Array.Empty<object>();
                Changed?.Invoke();
            }
        }

        private static bool ArgsEqual(object[] a, object[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (!Equals(a[i], b[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
