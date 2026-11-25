using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Minigames
{
    /// <summary>
    /// Bir mini oyunun tanımı (vizyon Bölüm 12: mini oyunlar veriden yönetilir). Yeni mini oyun eklemek için
    /// yeni bir sahne, bu varlıktan bir tane ve MinigameBase'den türeyen bir sınıf yeterlidir.
    /// Oyuncunun gördüğü ad/açıklama/kontrol metinleri burada değil, çeviri tablosundadır; burada yalnızca anahtarları durur.
    /// </summary>
    [CreateAssetMenu(fileName = "MinigameDefinition", menuName = "KAOS/Minigames/Minigame Definition")]
    public sealed class MinigameDefinition : ScriptableObject
    {
        /// <summary>Mini oyun metinlerinin bulunduğu çeviri tablosu.</summary>
        public const string TextTable = "UI";

        public const int MinSupportedPlayers = 2;
        public const int MaxSupportedPlayers = 4;

        [Tooltip("Kalıcı kimlik (ör. empty_arena). Kayıtlarda ve ağda bu kullanılır; sonradan değiştirilmez.")]
        [SerializeField] private string id;

        [Header("Çeviri anahtarları (UI tablosu)")]
        [SerializeField] private string nameKey;
        [SerializeField] private string descriptionKey;
        [SerializeField] private string controlsKey;

        [Header("Oyun")]
        [Tooltip("Mini oyun sahnesinin adı (Build listesinde olmalı).")]
        [SerializeField] private string sceneName;

        [Tooltip("Süre sınırı (sn). 0 = süre sınırı yok; oyun kendi bitiş koşuluyla biter.")]
        [Min(0f)] [SerializeField] private float timeLimitSeconds;

        [Range(MinSupportedPlayers, MaxSupportedPlayers)] [SerializeField] private int minPlayers = MinSupportedPlayers;
        [Range(MinSupportedPlayers, MaxSupportedPlayers)] [SerializeField] private int maxPlayers = MaxSupportedPlayers;

        [Tooltip("Tanıtım ekranı ve menüler için simge (boş olabilir; Faz 9'da doldurulur).")]
        [SerializeField] private Sprite icon;

        public string Id => id;
        public string NameKey => nameKey;
        public string DescriptionKey => descriptionKey;
        public string ControlsKey => controlsKey;
        public string SceneName => sceneName;
        public float TimeLimitSeconds => timeLimitSeconds;
        public bool HasTimeLimit => timeLimitSeconds > 0f;
        public int MinPlayers => minPlayers;
        public int MaxPlayers => maxPlayers;
        public Sprite Icon => icon;

        /// <summary>Bu oyuncu sayısıyla oynanabilir mi?</summary>
        public bool SupportsPlayerCount(int playerCount)
        {
            return playerCount >= minPlayers && playerCount <= maxPlayers;
        }

        /// <summary>Tanımdaki eksik ya da hatalı alanları listeler (boş liste = sorun yok). Testler kullanır.</summary>
        public IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();
            if (string.IsNullOrWhiteSpace(id)) problems.Add("id boş");
            if (string.IsNullOrWhiteSpace(nameKey)) problems.Add("nameKey boş");
            if (string.IsNullOrWhiteSpace(descriptionKey)) problems.Add("descriptionKey boş");
            if (string.IsNullOrWhiteSpace(controlsKey)) problems.Add("controlsKey boş");
            if (string.IsNullOrWhiteSpace(sceneName)) problems.Add("sceneName boş");
            if (minPlayers < MinSupportedPlayers || maxPlayers > MaxSupportedPlayers || minPlayers > maxPlayers)
            {
                problems.Add($"oyuncu sayısı hatalı ({minPlayers}-{maxPlayers})");
            }

            return problems;
        }

        private void OnValidate()
        {
            if (maxPlayers < minPlayers)
            {
                maxPlayers = minPlayers;
            }
        }
    }
}
