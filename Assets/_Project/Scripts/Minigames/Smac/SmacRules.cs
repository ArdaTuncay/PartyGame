using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using UnityEngine;

namespace Kaos.Minigames.Smac
{
    /// <summary>
    /// Smaç! kuralları (F15): fırlatılan bir oyuncu pota bölgesine girerse, onu en son tutan oyuncu puan alır; pota başka bir noktaya geçer.
    /// Süre dolunca en çok puanlı birinci, eşit puanlar sırayı paylaşır. Unity'ye ve ağa bağlı değildir; zamanı ve olayları host verir.
    /// </summary>
    public sealed class SmacRules
    {
        private readonly SmacSettings _settings;
        private readonly List<int> _players;
        private readonly Dictionary<int, int> _score = new Dictionary<int, int>();
        private readonly Dictionary<int, (int Holder, float Time)> _lastHolder = new Dictionary<int, (int, float)>();
        private readonly Dictionary<int, float> _lastSmash = new Dictionary<int, float>();
        private readonly System.Random _random;

        public SmacRules(SmacSettings settings, IEnumerable<int> players, int seed)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _players = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            if (_players.Count < 2 || _players.Distinct().Count() != _players.Count)
            {
                throw new ArgumentException("Smaç! en az 2 farklı oyuncuyla oynanır.", nameof(players));
            }

            if (settings.HoopSpots == null || settings.HoopSpots.Length == 0)
            {
                throw new ArgumentException("En az bir pota noktası gerekir.", nameof(settings));
            }

            foreach (int id in _players)
            {
                _score[id] = 0;
            }

            _random = new System.Random(seed);
            HoopIndex = 0;
        }

        public IReadOnlyList<int> Players => _players;

        /// <summary>Potanın şu anki noktası (ayar listesindeki sıra).</summary>
        public int HoopIndex { get; private set; }

        public Vector2 HoopPosition => _settings.HoopSpots[HoopIndex];

        public int ScoreOf(int playerId) => _score.TryGetValue(playerId, out int s) ? s : 0;

        /// <summary>Bir karakter (oyuncu, bot ya da NPC) başka birini tuttu. Tutanın kimliği, tutulan fırlatılınca puan için hatırlanır.</summary>
        public void OnGrab(int holder, int victim, float time)
        {
            if (holder != victim)
            {
                _lastHolder[victim] = (holder, time);
            }
        }

        /// <summary>
        /// Bu oyuncu şu anda fırlatılmış (havada) ve bu konumda. Pota bölgesindeyse ve atanı oyunculardan biriyse atan puan alır.
        /// Smaç olduysa puanı alan oyuncunun kimliğini, olmadıysa -1 döndürür. Smaçtan sonra pota yer değiştirir.
        /// </summary>
        public int OnThrownMoved(int victim, Vector3 position, float time)
        {
            if (!_lastHolder.TryGetValue(victim, out var credit) || time - credit.Time > _settings.CreditSeconds)
            {
                return -1;
            }

            if (!_score.ContainsKey(credit.Holder) || position.y < _settings.HoopMinHeight)
            {
                return -1;
            }

            if (_lastSmash.TryGetValue(victim, out float last) && time - last < _settings.VictimCooldownSeconds)
            {
                return -1;
            }

            Vector2 flat = new Vector2(position.x, position.z);
            if (Vector2.Distance(flat, HoopPosition) > _settings.HoopRadius)
            {
                return -1;
            }

            _score[credit.Holder] += _settings.SmashPoints;
            _lastSmash[victim] = time;
            _lastHolder.Remove(victim);
            MoveHoop();
            return credit.Holder;
        }

        private void MoveHoop()
        {
            int count = _settings.HoopSpots.Length;
            if (count > 1)
            {
                HoopIndex = (HoopIndex + 1 + _random.Next(count - 1)) % count; // Her zaman farklı bir nokta.
            }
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
