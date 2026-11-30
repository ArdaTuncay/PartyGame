using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;

namespace Kaos.Minigames.Kalabalik
{
    /// <summary>
    /// Kalabalık kuralları (F15): gerçek bir oyuncuyu tutan puan alır, kalabalıktan (NPC) birini tutan puan kaybeder.
    /// Puan 0'ın altına inmez; süre dolunca en çok puanlı birinci, eşit puanlar sırayı paylaşır.
    /// Unity'ye ve ağa bağlı değildir; tutma olayını host bildirir.
    /// </summary>
    public sealed class KalabalikRules
    {
        private readonly KalabalikSettings _settings;
        private readonly List<int> _players;
        private readonly Dictionary<int, int> _score = new Dictionary<int, int>();

        public KalabalikRules(KalabalikSettings settings, IEnumerable<int> players)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _players = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            if (_players.Count < 2 || _players.Distinct().Count() != _players.Count)
            {
                throw new ArgumentException("Kalabalık en az 2 farklı oyuncuyla oynanır.", nameof(players));
            }

            foreach (int id in _players)
            {
                _score[id] = 0;
            }
        }

        public IReadOnlyList<int> Players => _players;

        public int ScoreOf(int playerId) => _score.TryGetValue(playerId, out int s) ? s : 0;

        /// <summary>
        /// Tutan, birini tuttu. Tutulan gerçek bir oyuncuysa tutan puan alır; kalabalıktan biriyse puan kaybeder.
        /// Puan değişimini döndürür (tutan oyuncu değilse ya da kendini tuttuysa 0).
        /// </summary>
        public int OnGrab(int holder, int victim, bool victimIsRealPlayer)
        {
            if (!_score.ContainsKey(holder) || holder == victim)
            {
                return 0;
            }

            int before = _score[holder];
            int after = victimIsRealPlayer
                ? before + _settings.RealGrabPoints
                : Math.Max(0, before - _settings.CrowdGrabPenalty);
            _score[holder] = after;
            return after - before;
        }

        /// <summary>Sıralama: puan (çok olan önde); eşit puanlılar sırayı paylaşır.</summary>
        public IReadOnlyList<PlayerPlacement> BuildRanking()
        {
            var groups = _players
                .GroupBy(id => _score[id])
                .OrderByDescending(g => g.Key)
                .Select(g => (IEnumerable<int>)g.ToList());
            return RankingCalculator.FromGroups(groups);
        }
    }
}
