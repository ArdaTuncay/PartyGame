using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using UnityEngine;

namespace Kaos.Minigames.NewWave
{
    /// <summary>
    /// Tepe Kralı (geliştirme paketi 2026-12-02): bölgede tek başına duran oyuncu her saniye için puan alır; iki kişi varsa kimse alamaz
    /// (bölge "çekişmeli"). Bölge belli aralıklarla başka bir noktaya geçer. Süre dolunca en çok saniye toplayan birinci.
    /// Unity'ye ve ağa bağlı değildir (Vector2 dışında); zamanı ve kimlerin bölgede olduğunu host verir.
    /// </summary>
    public sealed class KingHillRules
    {
        private readonly Dictionary<int, float> _score = new Dictionary<int, float>();
        private readonly Vector2[] _spots;
        private readonly float _moveEvery;
        private readonly System.Random _random;
        private float _nextMove;

        public KingHillRules(IEnumerable<int> players, Vector2[] spots, float radius, float moveEverySeconds, int seed)
        {
            foreach (int id in players ?? throw new ArgumentNullException(nameof(players)))
            {
                _score[id] = 0f;
            }

            _spots = spots != null && spots.Length > 0 ? spots : new[] { Vector2.zero };
            Radius = radius;
            _moveEvery = Mathf.Max(3f, moveEverySeconds);
            _random = new System.Random(seed);
            _nextMove = _moveEvery;
        }

        public IEnumerable<int> Players => _score.Keys;
        public float Radius { get; }
        public int ZoneIndex { get; private set; }
        public Vector2 Zone => _spots[ZoneIndex];

        /// <summary>Bölgeyi şu an tek başına tutan (yoksa 0).</summary>
        public int Holder { get; private set; }

        /// <summary>Bölgede birden fazla kişi var mı?</summary>
        public bool Contested { get; private set; }

        public float ScoreOf(int id) => _score.TryGetValue(id, out float s) ? s : 0f;

        public bool InZone(Vector2 position) => (position - Zone).sqrMagnitude <= Radius * Radius;

        /// <summary>Bir adım: bölgedeki (ayakta, tutulmayan) oyuncular verilir.</summary>
        public void Tick(float elapsed, float deltaTime, IReadOnlyCollection<int> inZone)
        {
            Contested = inZone.Count > 1;
            Holder = inZone.Count == 1 ? inZone.First() : 0;
            if (Holder != 0 && _score.ContainsKey(Holder))
            {
                _score[Holder] += deltaTime;
            }

            if (elapsed >= _nextMove && _spots.Length > 1)
            {
                _nextMove = elapsed + _moveEvery;
                int next = _random.Next(_spots.Length - 1);
                ZoneIndex = next >= ZoneIndex ? next + 1 : next; // Aynı yerde kalmaz.
            }
        }

        public IReadOnlyList<PlayerPlacement> BuildRanking() => ScoreRanking.From(_score.Keys, ScoreOf, 1);
    }

    /// <summary>
    /// Kaos Futbolu: topu (ya da fırlatılan bir rakibi) başkasının kalesine sokan, onu en son tutan oyuncu 1 gol alır. Kendi kalesine giren
    /// gol sayılmaz. Takım modunda iki kale vardır; değilse her oyuncunun kendi kalesi. Süre dolunca en çok gol atan birinci.
    /// </summary>
    public sealed class SoccerRules
    {
        private readonly Dictionary<int, int> _goals = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _goalOwner = new Dictionary<int, int>(); // kale → sahibi (oyuncu ya da takım üyesi)
        private readonly Func<int, int, bool> _sameSide;

        /// <param name="goalOwners">Kale sırasıyla sahibi olan oyuncu kimliği (takım modunda takımın ilk oyuncusu).</param>
        /// <param name="sameSide">İki oyuncu aynı tarafta mı (takım arkadaşı ya da kendisi)? Kendi kalesine gol sayılmaz.</param>
        public SoccerRules(IEnumerable<int> players, IReadOnlyList<int> goalOwners, Func<int, int, bool> sameSide)
        {
            foreach (int id in players ?? throw new ArgumentNullException(nameof(players)))
            {
                _goals[id] = 0;
            }

            for (int i = 0; i < goalOwners.Count; i++)
            {
                _goalOwner[i] = goalOwners[i];
            }

            _sameSide = sameSide ?? ((a, b) => a == b);
        }

        public IEnumerable<int> Players => _goals.Keys;
        public int GoalsOf(int id) => _goals.TryGetValue(id, out int g) ? g : 0;
        public int OwnerOfGoal(int goal) => _goalOwner.TryGetValue(goal, out int o) ? o : 0;

        /// <summary>Bir şey (top ya da oyuncu) kaleye girdi; en son tutan atıcıdır. Gol sayıldıysa true.</summary>
        public bool OnEnteredGoal(int goal, int scorer)
        {
            int owner = OwnerOfGoal(goal);
            if (scorer == 0 || !_goals.ContainsKey(scorer) || owner == 0 || _sameSide(scorer, owner))
            {
                return false;
            }

            _goals[scorer]++;
            return true;
        }

        public IReadOnlyList<PlayerPlacement> BuildRanking() => ScoreRanking.From(_goals.Keys, id => GoalsOf(id));
    }

    /// <summary>
    /// Paket Teslimatı: ortada beliren paketleri kendi üssüne getiren oyuncu paket başına 1 puan alır (paket hangi üsse girerse o üssün
    /// sahibi puanı alır; başkasının üssüne atmak ona yarar). Süre dolunca en çok paketi olan birinci.
    /// </summary>
    public sealed class DeliveryRules
    {
        private readonly Dictionary<int, int> _delivered = new Dictionary<int, int>();

        public DeliveryRules(IEnumerable<int> players)
        {
            foreach (int id in players ?? throw new ArgumentNullException(nameof(players)))
            {
                _delivered[id] = 0;
            }
        }

        public IEnumerable<int> Players => _delivered.Keys;
        public int DeliveredBy(int id) => _delivered.TryGetValue(id, out int d) ? d : 0;

        /// <summary>Paket bir üsse girdi (tutulmuyorken). Üs sahibi oyundaysa puan alır.</summary>
        public bool OnDelivered(int baseOwner)
        {
            if (!_delivered.ContainsKey(baseOwner))
            {
                return false;
            }

            _delivered[baseOwner]++;
            return true;
        }

        public IReadOnlyList<PlayerPlacement> BuildRanking() => ScoreRanking.From(_delivered.Keys, id => DeliveredBy(id));
    }

    /// <summary>
    /// Kaos Koşusu: engelli koridorda bitiş çizgisine koşu. Varış sırası kaydedilir; herkes varınca ya da süre dolunca biter.
    /// Sıralama: varanlar varış sırasıyla (aynı adımda varanlar aynı sıra), sonra varamayanlar en ileri gidenden başlayarak.
    /// </summary>
    public sealed class RaceRules
    {
        private readonly Dictionary<int, float> _progress = new Dictionary<int, float>();
        private readonly List<List<int>> _finishGroups = new List<List<int>>();
        private readonly HashSet<int> _finished = new HashSet<int>();

        public RaceRules(IEnumerable<int> players, float startZ, float finishZ)
        {
            foreach (int id in players ?? throw new ArgumentNullException(nameof(players)))
            {
                _progress[id] = startZ;
            }

            StartZ = startZ;
            FinishZ = finishZ;
        }

        public float StartZ { get; }
        public float FinishZ { get; }
        public IEnumerable<int> Players => _progress.Keys;
        public bool HasFinished(int id) => _finished.Contains(id);
        public int FinishedCount => _finished.Count;
        public bool AllFinished => _finished.Count == _progress.Count;

        /// <summary>0-1 ilerleme (ekrandaki çubuk için).</summary>
        public float Progress01(int id) =>
            _progress.TryGetValue(id, out float z) ? Mathf.Clamp01((z - StartZ) / Mathf.Max(0.01f, FinishZ - StartZ)) : 0f;

        /// <summary>Bir adımın konumları (z). Bitişi aynı adımda geçenler aynı sırayı paylaşır.</summary>
        public void Tick(IReadOnlyDictionary<int, float> positionsZ)
        {
            List<int> crossed = null;
            foreach (KeyValuePair<int, float> pair in positionsZ)
            {
                if (!_progress.ContainsKey(pair.Key) || _finished.Contains(pair.Key))
                {
                    continue;
                }

                _progress[pair.Key] = Mathf.Max(_progress[pair.Key], pair.Value);
                if (pair.Value >= FinishZ)
                {
                    (crossed ??= new List<int>()).Add(pair.Key);
                }
            }

            if (crossed != null)
            {
                _finishGroups.Add(crossed);
                foreach (int id in crossed)
                {
                    _finished.Add(id);
                }
            }
        }

        public IReadOnlyList<PlayerPlacement> BuildRanking()
        {
            IEnumerable<IEnumerable<int>> rest = _progress.Keys.Where(id => !_finished.Contains(id))
                .GroupBy(id => Math.Round(_progress[id], 1))
                .OrderByDescending(g => g.Key)
                .Select(g => (IEnumerable<int>)g.ToList());
            return RankingCalculator.FromGroups(_finishGroups.Cast<IEnumerable<int>>().Concat(rest));
        }
    }
}
