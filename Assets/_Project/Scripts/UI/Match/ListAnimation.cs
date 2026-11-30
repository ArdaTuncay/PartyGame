using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Tur sonucu ve skor tablosu animasyonlarının saf hesapları (sahne/zaman bilmez, testlenebilir).
    /// Tur sonucu: satırlar sondan başa tek tek gelir, puanlar sayarak yükselir.
    /// Skor tablosu: önce eski sıra ve eski puanlar görünür, puanlar yeni değere sayar, sonra satırlar yeni sıraya geçer.
    /// </summary>
    public static class ListAnimation
    {
        /// <summary>Tur sonucunda iki satırın görünmesi arasındaki süre.</summary>
        public const float RevealStagger = 0.35f;

        /// <summary>Bir satırın büyük gelip yerine oturma süresi.</summary>
        public const float PopSeconds = 0.35f;

        /// <summary>Yeni gelen satırın başlangıç büyüklüğü (1 = normal).</summary>
        public const float RevealScale = 1.5f;

        /// <summary>Sırası değişen skor satırının başlangıç büyüklüğü.</summary>
        public const float MoveScale = 1.25f;

        /// <summary>Skor tablosunda eski halin sabit durduğu süre.</summary>
        public const float HoldSeconds = 0.5f;

        /// <summary>Skor tablosunda puanların yeni değere saydığı süre.</summary>
        public const float CountSeconds = 0.8f;

        /// <summary>Puanlar sayıldıktan sonra yeni sıraya geçmeden önceki kısa bekleme.</summary>
        public const float SettleSeconds = 0.3f;

        /// <summary>Yavaşlayarak durma eğrisi: 0 → 0, 1 → 1.</summary>
        public static float Ease(float t)
        {
            float k = 1f - Mathf.Clamp01(t);
            return 1f - k * k * k;
        }

        /// <summary>Bir satırın ilerlemesi (0-1). <paramref name="revealOrder"/>: kaçıncı sırada geleceği (0 = ilk).</summary>
        public static float RevealProgress(float elapsed, int revealOrder)
        {
            return Mathf.Clamp01((elapsed - revealOrder * RevealStagger) / PopSeconds);
        }

        /// <summary>Sayarak yükselen puan: ilerleme 0 → 0 puan, 1 → hedef puan.</summary>
        public static int CountUp(int target, float t)
        {
            return Mathf.RoundToInt(target * Ease(t));
        }

        /// <summary>Tur sonucu animasyonunun toplam süresi (satır sayısına göre).</summary>
        public static float RoundResultDuration(int rowCount)
        {
            return Mathf.Max(0, rowCount - 1) * RevealStagger + PopSeconds;
        }

        /// <summary>Skor tablosunda satırların yeni sıraya geçtiği an.</summary>
        public const float ScoreboardReorderAt = HoldSeconds + CountSeconds + SettleSeconds;

        /// <summary>Skor tablosu animasyonunun toplam süresi.</summary>
        public const float ScoreboardDuration = ScoreboardReorderAt + PopSeconds;

        /// <summary>Skor tablosunda bir oyuncunun turdan önceki ve sonraki hali.</summary>
        public readonly struct ScoreboardEntry
        {
            public readonly int PlayerId;
            public readonly int OldPlace;
            public readonly int OldTotal;
            public readonly int NewPlace;
            public readonly int NewTotal;

            public ScoreboardEntry(int playerId, int oldPlace, int oldTotal, int newPlace, int newTotal)
            {
                PlayerId = playerId;
                OldPlace = oldPlace;
                OldTotal = oldTotal;
                NewPlace = newPlace;
                NewTotal = newTotal;
            }

            public bool PlaceChanged => OldPlace != NewPlace;
        }

        /// <summary>
        /// Güncel sıralamadan ve son turun puanlarından "tur öncesi" sıralamayı çıkarır.
        /// Eski puan = güncel puan − turda kazanılan puan; eşit puanlılar aynı sırayı paylaşır.
        /// Dönen liste yeni sıraya göre dizilidir.
        /// </summary>
        public static List<ScoreboardEntry> BuildScoreboard(IReadOnlyList<MatchStanding> standings,
            IReadOnlyList<PlayerPlacement> lastRound)
        {
            if (standings == null)
            {
                throw new ArgumentNullException(nameof(standings));
            }

            var gained = new Dictionary<int, int>();
            if (lastRound != null)
            {
                foreach (PlayerPlacement p in lastRound)
                {
                    gained[p.PlayerId] = p.Points;
                }
            }

            List<MatchStanding> now = standings.OrderBy(s => s.Place).ToList(); // OrderBy kararlıdır: eşitlerde sıra korunur.
            var oldTotals = now.ToDictionary(s => s.PlayerId, s => Mathf.Max(0, s.TotalPoints - GainedBy(gained, s.PlayerId)));

            return now.ConvertAll(s => new ScoreboardEntry(
                s.PlayerId,
                1 + oldTotals.Values.Count(total => total > oldTotals[s.PlayerId]),
                oldTotals[s.PlayerId],
                s.Place,
                s.TotalPoints));
        }

        private static int GainedBy(Dictionary<int, int> gained, int playerId)
        {
            return gained.TryGetValue(playerId, out int points) ? points : 0;
        }
    }
}
