using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Minigames.GizliAv
{
    /// <summary>
    /// Gizli Av kuralları (F15): her oyuncunun gizli bir hedefi vardır; hedef platformdan düşerse (kim düşürürse düşürsün)
    /// avcı puan alır ve düşenin hedefini devralır. Tur sonunda ayakta kalanlar bonus alır; sıralama puana göre.
    /// Unity bileşenlerine ve ağa bağlı değildir; düşme bilgisini host bildirir.
    /// </summary>
    public sealed class GizliAvRules
    {
        private readonly GizliAvSettings _settings;
        private readonly List<int> _players;
        private readonly Dictionary<int, int> _target = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _score = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _eliminatedAt = new Dictionary<int, int>();
        private bool _bonusGiven;

        public GizliAvRules(GizliAvSettings settings, IEnumerable<int> players, int seed)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _players = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            if (_players.Count < 2 || _players.Distinct().Count() != _players.Count)
            {
                throw new ArgumentException("Gizli Av en az 2 farklı oyuncuyla oynanır.", nameof(players));
            }

            foreach (int id in _players)
            {
                _score[id] = 0;
            }

            // Halka: karıştırılmış sırada herkes bir sonrakini avlar; böylece herkesin tam bir avcısı olur.
            var shuffled = _players.OrderBy(_ => 0).ToList();
            var random = new Random(seed);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            for (int i = 0; i < shuffled.Count; i++)
            {
                _target[shuffled[i]] = shuffled[(i + 1) % shuffled.Count];
            }
        }

        public IReadOnlyList<int> Players => _players;

        public IReadOnlyList<int> Alive => _players.Where(IsAlive).ToList();

        public bool IsAlive(int playerId) => _players.Contains(playerId) && !_eliminatedAt.ContainsKey(playerId);

        /// <summary>Oyuncunun şu anki hedefi; hedefi yoksa (ya da elendiyse) -1.</summary>
        public int TargetOf(int hunter) => IsAlive(hunter) && _target.TryGetValue(hunter, out int t) ? t : -1;

        /// <summary>Bu oyuncuyu avlayan (ayakta) oyuncu; yoksa -1.</summary>
        public int HunterOf(int target)
        {
            foreach (int hunter in _players)
            {
                if (IsAlive(hunter) && _target.TryGetValue(hunter, out int t) && t == target)
                {
                    return hunter;
                }
            }

            return -1;
        }

        public int ScoreOf(int playerId) => _score.TryGetValue(playerId, out int s) ? s : 0;

        /// <summary>Tur bitti mi (≤1 ayakta)?</summary>
        public bool IsFinished => Alive.Count <= 1;

        /// <summary>
        /// Oyuncu platformdan düştü. Avcısı varsa puan alır ve düşenin hedefini devralır.
        /// Daha önce elenmişse hiçbir şey olmaz. Puan kazanan avcıyı döndürür (yoksa -1).
        /// </summary>
        public int Eliminate(int victim, int tick)
        {
            if (!IsAlive(victim))
            {
                return -1;
            }

            int hunter = HunterOf(victim);
            _eliminatedAt[victim] = tick;
            if (hunter < 0)
            {
                return -1;
            }

            _score[hunter] += _settings.HuntPoints;
            int inherited = _target.TryGetValue(victim, out int t) ? t : -1;
            // Geriye iki kişi kaldıysa devralınan hedef avcının kendisidir: hedefi kalmaz.
            _target[hunter] = inherited == hunter || !IsAlive(inherited) ? -1 : inherited;
            _target.Remove(victim);
            return hunter;
        }

        /// <summary>Tur bitince bir kez çağrılır: ayakta kalanlara bonus verir.</summary>
        public void AwardSurvivors()
        {
            if (_bonusGiven)
            {
                return;
            }

            _bonusGiven = true;
            foreach (int id in Alive)
            {
                _score[id] += _settings.SurvivalBonus;
            }
        }

        /// <summary>
        /// Sıralama: puan (çok olan önde), eşitse ayakta kalan, o da eşitse geç elenen önde. Tamamen eşit olanlar sırayı paylaşır.
        /// </summary>
        public IReadOnlyList<PlayerPlacement> BuildRanking()
        {
            Func<int, (int Score, int Elim)> key = id => (_score[id], _eliminatedAt.TryGetValue(id, out int tick) ? tick : int.MaxValue);
            var groups = _players
                .GroupBy(key)
                .OrderByDescending(g => g.Key.Score)
                .ThenByDescending(g => g.Key.Elim)
                .Select(g => (IEnumerable<int>)g.ToList());
            return RankingCalculator.FromGroups(groups);
        }
    }
}
