using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Progress
{
    /// <summary>Bir rozet: profil istatistiğinden ilerleme ve hedef. Açılan rozetin adı unvan olarak seçilebilir.</summary>
    public sealed class BadgeDefinition
    {
        public BadgeDefinition(string id, Func<ProfileData, int> progress, int target)
        {
            Id = id;
            Progress = progress;
            Target = target;
        }

        public string Id { get; }
        public Func<ProfileData, int> Progress { get; }
        public int Target { get; }

        /// <summary>Rozet/unvan adı: "badge.&lt;kimlik&gt;"; açıklama: "badge.&lt;kimlik&gt;.desc" ({0} = hedef).</summary>
        public string NameKey => "badge." + Id;
        public string DescriptionKey => "badge." + Id + ".desc";
    }

    /// <summary>
    /// Rozetler ve unvanlar (geliştirme paketi 2026-12-02). Profil istatistiklerinden hesaplanır (kayıt dosyasına rozet yazılmaz).
    /// Açılan bir rozetin adı unvan olarak seçilir; diğer oyuncular isim etiketinin altında görür. Ağda unvan sıra numarası gider
    /// (0 = yok, 1.. = <see cref="All"/> sırası); liste yalnızca sona eklenerek büyür.
    /// </summary>
    public static class Badges
    {
        public static readonly BadgeDefinition[] All =
        {
            new BadgeDefinition("first_win", p => p.matchesWon, 1),
            new BadgeDefinition("veteran", p => p.matchesPlayed, 25),
            new BadgeDefinition("round_beast", p => p.roundsWon, 50),
            new BadgeDefinition("unstoppable", p => p.bestMatchWinStreak, 3),
            new BadgeDefinition("rising", p => p.Level, 10),
            new BadgeDefinition("legend", p => p.Level, 25),
            new BadgeDefinition("questor", p => p.questsCompleted, 20),
            new BadgeDefinition("star_hunter", p => p.starsBought, 10),
        };

        public static bool IsUnlocked(ProfileData profile, BadgeDefinition badge) => profile != null && badge.Progress(profile) >= badge.Target;

        public static IEnumerable<BadgeDefinition> Unlocked(ProfileData profile) => All.Where(b => IsUnlocked(profile, b));

        /// <summary>Unvanın ağdaki numarası (yoksa ya da açık değilse 0).</summary>
        public static int TitleIndex(ProfileData profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.title))
            {
                return 0;
            }

            int index = Array.FindIndex(All, b => b.Id == profile.title);
            return index >= 0 && IsUnlocked(profile, All[index]) ? index + 1 : 0;
        }

        /// <summary>Unvan numarasından rozet (0 ya da geçersizse null).</summary>
        public static BadgeDefinition ByTitleIndex(int index) => index >= 1 && index <= All.Length ? All[index - 1] : null;

        /// <summary>Unvanı sıradaki açık rozete geçirir (son seçenek "unvansız").</summary>
        public static void CycleTitle(ProfileData profile)
        {
            List<string> options = Unlocked(profile).Select(b => b.Id).ToList();
            options.Add(string.Empty);
            int current = options.IndexOf(profile.title ?? string.Empty);
            profile.title = options[(current + 1) % options.Count];
        }

        /// <summary>Zafer pozları: emote numarası (2 sevinç, 1 selam, 3 şınav, 6 mekik).</summary>
        public static readonly int[] VictoryPoseEmotes = { 2, 1, 3, 6, 7, 8, 9 };

        /// <summary>Ağda giden ek bilgi: zafer pozu (4 bit) | unvan (8 bit, 4. bitten itibaren).</summary>
        public static int PackExtras(int pose, int titleIndex) =>
            (Math.Max(0, pose) & 0xF) | ((Math.Max(0, titleIndex) & 0xFF) << 4);

        public static (int Pose, int TitleIndex) UnpackExtras(int packed) => (packed & 0xF, (packed >> 4) & 0xFF);
    }
}
