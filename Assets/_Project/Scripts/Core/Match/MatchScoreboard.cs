using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>Genel skor tablosundaki bir satır: oyuncu, genel sıra, toplam puan.</summary>
    public readonly struct MatchStanding
    {
        public readonly int PlayerId;
        public readonly int Place;
        public readonly int TotalPoints;

        public MatchStanding(int playerId, int place, int totalPoints)
        {
            PlayerId = playerId;
            Place = place;
            TotalPoints = totalPoints;
        }

        public override string ToString() => $"P{PlayerId}: {Place}. ({TotalPoints} puan)";
    }

    /// <summary>
    /// Maç boyunca toplanan puanlar. Puanı yalnızca host hesaplar (F04 sık hatalar); istemciler sonucu ağdan alır.
    /// Oyuncu listesi maç başında sabitlenir: oyunu bırakanın yerini bot alır, puanı korunur (vizyon Bölüm 3).
    /// </summary>
    public sealed class MatchScoreboard : IMatchRanking
    {
        private readonly Dictionary<int, int> _points = new Dictionary<int, int>();
        private readonly List<int> _players;

        public MatchScoreboard(IEnumerable<int> players)
        {
            _players = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            foreach (int id in _players)
            {
                if (_points.ContainsKey(id))
                {
                    throw new ArgumentException($"Oyuncu {id} iki kez eklendi.");
                }

                _points[id] = 0;
            }
        }

        public IReadOnlyList<int> Players => _players;

        public int PointsOf(int playerId) => _points[playerId];

        /// <summary>Bir turun puanlarını toplamlara ekler.</summary>
        public void AddRound(IEnumerable<PlayerPlacement> placements)
        {
            PlayerPlacement[] list = (placements ?? throw new ArgumentNullException(nameof(placements))).ToArray();
            foreach (PlayerPlacement p in list)
            {
                if (!_points.ContainsKey(p.PlayerId))
                {
                    throw new ArgumentException($"Oyuncu {p.PlayerId} bu maçta yok.");
                }
            }

            foreach (PlayerPlacement p in list)
            {
                _points[p.PlayerId] += p.Points;
            }
        }

        /// <summary>Toplam puana göre genel sıralama; eşit puanlılar aynı sırayı paylaşır.</summary>
        public IReadOnlyList<MatchStanding> Standings()
        {
            IEnumerable<IEnumerable<int>> groups = GroupsBestFirst();
            return RankingCalculator.FromGroups(groups)
                .Select(p => new MatchStanding(p.PlayerId, p.Place, _points[p.PlayerId]))
                .ToList();
        }

        /// <summary>En yüksek puanlı oyuncular (birden fazlaysa final düellosu gerekir).</summary>
        public IReadOnlyList<int> Leaders()
        {
            return GroupsBestFirst().First().ToList();
        }

        int IMatchRanking.ScoreOf(int playerId) => PointsOf(playerId);

        public IEnumerable<IEnumerable<int>> GroupsBestFirst()
        {
            // Aynı puandakiler, maça katılma sırasıyla listelenir (ekranda sıra değişmesin diye).
            return _players
                .GroupBy(id => _points[id])
                .OrderByDescending(g => g.Key)
                .Select(g => (IEnumerable<int>)g.ToList());
        }
    }
}
