using System;
using UnityEngine;

namespace Kaos.Progress
{
    /// <summary>
    /// Oyuncunun profiline erişim noktası (F16): ilk erişimde dosyadan okur, tur ve maç sonuçlarını kaydeder, dosyaya yazar.
    /// Ayarlardaki GameSettings gibi statiktir; ağdan bağımsızdır (profil yalnızca bu bilgisayarın sahibine aittir, host'tan gelmez).
    /// </summary>
    public static class ProfileService
    {
        private static ProfileData _current;

        /// <summary>Kayıt dosyasının yolu (testler değiştirir).</summary>
        public static string FilePath { get; set; } = ProfileStore.DefaultPath;

        public static ProfileData Current => _current ??= ProfileStore.Load(FilePath);

        /// <summary>Profil değişti (tur/maç kaydedildi).</summary>
        public static event Action Changed;

        /// <summary>Seviye atlandı (yeni seviye).</summary>
        public static event Action<int> LeveledUp;

        /// <summary>Bir tur ya da maç kaydedildi (kazanılan XP, altın, seviye değişimi; ödül bildirimi için).</summary>
        public static event Action<ProgressResult> Recorded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => _current = null;

        /// <summary>Profili baştan okutur (testler için).</summary>
        public static void Reload() => _current = null;

        public static ProgressResult RecordRound(string minigameId, int place, int playerCount, bool otherHumans)
        {
            ProgressResult result = Current.ApplyRound(minigameId, place, playerCount, otherHumans);
            Commit(result);
            return result;
        }

        public static ProgressResult RecordMatch(int place, int playerCount, bool otherHumans)
        {
            ProgressResult result = Current.ApplyMatch(place, playerCount, otherHumans);
            Commit(result);
            return result;
        }

        /// <summary>Profili dosyaya yazar ve dinleyenlere haber verir (ör. antrenman tamamlandı işareti).</summary>
        public static void Save()
        {
            ProfileStore.Save(FilePath, Current);
            Changed?.Invoke();
        }

        private static void Commit(ProgressResult result)
        {
            ProfileStore.Save(FilePath, Current);
            Changed?.Invoke();
            Recorded?.Invoke(result);
            if (result.LeveledUp)
            {
                LeveledUp?.Invoke(result.LevelAfter);
            }
        }
    }
}
