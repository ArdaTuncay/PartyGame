using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using UnityEngine;

namespace Kaos.Minigames.Yanki
{
    /// <summary>Bir hayaletin yolu: sabit aralıklarla örneklenmiş konumlar. Süre ilerledikçe yol <see cref="Loops"/> kez oynar.</summary>
    public sealed class GhostPath
    {
        public GhostPath(int ownerId, IReadOnlyList<Vector3> points, float sampleSeconds, int loops)
        {
            if (points == null || points.Count < 2)
            {
                throw new ArgumentException("Hayalet yolu en az 2 nokta ister.", nameof(points));
            }

            if (sampleSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleSeconds));
            }

            OwnerId = ownerId;
            Points = new List<Vector3>(points).ToArray();
            SampleSeconds = sampleSeconds;
            Loops = Math.Max(1, loops);
        }

        public int OwnerId { get; }

        public Vector3[] Points { get; }

        public float SampleSeconds { get; }

        public int Loops { get; }

        /// <summary>Yolun bir turunun süresi (sn).</summary>
        public float LoopSeconds => (Points.Length - 1) * SampleSeconds;

        /// <summary>Hayaletin toplam ömrü (sn).</summary>
        public float TotalSeconds => LoopSeconds * Loops;

        public bool IsFinished(float age) => age >= TotalSeconds;

        /// <summary>Verilen yaşta hayaletin konumu (turlar başa sarar).</summary>
        public Vector3 PositionAt(float age)
        {
            float t = LocalTime(age);
            float index = t / SampleSeconds;
            int i = Mathf.Min((int)index, Points.Length - 2);
            return Vector3.Lerp(Points[i], Points[i + 1], index - i);
        }

        /// <summary>Verilen yaşta hayaletin hızı (m/sn).</summary>
        public Vector3 VelocityAt(float age)
        {
            float t = LocalTime(age);
            int i = Mathf.Min((int)(t / SampleSeconds), Points.Length - 2);
            return (Points[i + 1] - Points[i]) / SampleSeconds;
        }

        private float LocalTime(float age)
        {
            float loop = LoopSeconds;
            if (age >= TotalSeconds)
            {
                return loop;
            }

            return Mathf.Max(0f, age) % loop;
        }
    }

    /// <summary>
    /// Yankı kuralları (F15): herkesin konumu kaydedilir, her döngüde son döngünün yürüyüşleri hayalet olarak oynar,
    /// hayalete değen savrulur. Unity bileşenlerine ve ağa bağlı değildir; host konumları bildirir, savurmayı kendisi uygular.
    /// Elenme ve sıralama MinigameBase'in EliminationTracker'ındadır (bu sınıf onu bilmez).
    /// </summary>
    public sealed class YankiRules
    {
        private readonly YankiSettings _settings;
        private readonly int _sampleTicks;
        private readonly int _windowSamples;
        private readonly int _cycleTicks;
        private readonly Dictionary<int, Recording> _recordings = new Dictionary<int, Recording>();
        private readonly Dictionary<long, int> _lastHitTick = new Dictionary<long, int>();
        private readonly int _hitCooldownTicks;
        private int _nextCycleTick;

        public YankiRules(YankiSettings settings, float tickSeconds, int startTick = 0)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            if (tickSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds));
            }

            _sampleTicks = Mathf.Max(1, Mathf.RoundToInt(settings.SampleSeconds / tickSeconds));
            SampleSeconds = _sampleTicks * tickSeconds;
            _cycleTicks = Mathf.Max(1, Mathf.RoundToInt(settings.CycleSeconds / tickSeconds));
            _windowSamples = Mathf.Max(2, Mathf.RoundToInt(settings.CycleSeconds / SampleSeconds) + 1);
            _hitCooldownTicks = Mathf.Max(1, Mathf.RoundToInt(settings.HitCooldown / tickSeconds));
            _nextCycleTick = startTick + _cycleTicks;
        }

        /// <summary>Kayıt örnekleri arasındaki gerçek süre (tick'e yuvarlanmış).</summary>
        public float SampleSeconds { get; }

        /// <summary>Bir oyuncunun konumunu bildirir (her tick çağrılabilir; yalnızca aralıkta bir kaydedilir).</summary>
        public void Record(int playerId, int tick, Vector3 position)
        {
            if (!_recordings.TryGetValue(playerId, out Recording recording))
            {
                recording = new Recording();
                _recordings[playerId] = recording;
            }

            if (recording.Points.Count == 0 || tick - recording.LastTick >= _sampleTicks)
            {
                recording.Points.Add(position);
                recording.LastTick = tick;
                if (recording.Points.Count > _windowSamples)
                {
                    recording.Points.RemoveAt(0);
                }
            }
        }

        /// <summary>Oyuncunun kaydı hayalet için yeterli mi (en az 2 örnek)?</summary>
        public bool HasRecording(int playerId) => _recordings.TryGetValue(playerId, out Recording r) && r.Points.Count >= 2;

        /// <summary>
        /// Döngü doldu mu? Dolduysa, verilen (ayakta kalan) oyuncuların kayıtlarından hayalet yollarını üretir ve sonraki döngüyü başlatır.
        /// Dolmadıysa boş liste.
        /// </summary>
        public IReadOnlyList<GhostPath> TakeGhosts(int tick, IEnumerable<int> alivePlayers)
        {
            var paths = new List<GhostPath>();
            if (tick < _nextCycleTick)
            {
                return paths;
            }

            _nextCycleTick = tick + _cycleTicks;
            foreach (int id in alivePlayers)
            {
                if (HasRecording(id))
                {
                    paths.Add(new GhostPath(id, _recordings[id].Points, SampleSeconds, _settings.GhostLoops));
                }
            }

            return paths;
        }

        /// <summary>
        /// Hayalet bir oyuncuya değiyor mu ve savurabilir mi? Değiyorsa ve bekleme süresi bittiyse true (ve bekleme başlar).
        /// <paramref name="ghostId"/> hayaleti ayırt eden sayıdır (aynı hayalet aynı oyuncuyu üst üste savurmasın).
        /// </summary>
        public bool TryHit(int ghostId, int playerId, Vector3 ghostPosition, Vector3 playerPosition, int tick)
        {
            Vector3 flat = playerPosition - ghostPosition;
            flat.y = 0f;
            if (flat.magnitude > _settings.HitRadius || Mathf.Abs(playerPosition.y - ghostPosition.y) > 1.6f)
            {
                return false;
            }

            long key = ((long)ghostId << 32) | (uint)playerId;
            if (_lastHitTick.TryGetValue(key, out int last) && tick - last < _hitCooldownTicks)
            {
                return false;
            }

            _lastHitTick[key] = tick;
            _hits[playerId] = HitsOf(playerId) + 1;
            return true;
        }

        private readonly Dictionary<int, int> _hits = new Dictionary<int, int>();

        /// <summary>Oyuncuya kaç kez hayalet çarptı (süre dolunca ayakta kalanlar arasında eşitlik bozucu: az çarpılan önde).</summary>
        public int HitsOf(int playerId) => _hits.TryGetValue(playerId, out int n) ? n : 0;

        /// <summary>
        /// Süre dolunca sıralama: önce elenmeyenler, aralarında hayalete en az çarpılan önde (duvar yıkılmadığı için herkesin ayakta kaldığı
        /// turlar berabere bitmesin); sonra elenenler eski sırasıyla.
        /// </summary>
        public static IReadOnlyList<PlayerPlacement> BreakSurvivorTies(IReadOnlyList<PlayerPlacement> ranking, Func<int, int> hitsOf)
        {
            var survivors = ranking.Where(p => p.Place == 1).Select(p => p.PlayerId).ToList();
            if (survivors.Count <= 1)
            {
                return ranking;
            }

            IEnumerable<IEnumerable<int>> survivorGroups = survivors
                .GroupBy(hitsOf)
                .OrderBy(g => g.Key)
                .Select(g => (IEnumerable<int>)g.ToList());
            IEnumerable<IEnumerable<int>> rest = ranking.Where(p => p.Place > 1)
                .GroupBy(p => p.Place)
                .OrderBy(g => g.Key)
                .Select(g => (IEnumerable<int>)g.Select(p => p.PlayerId).ToList());
            return RankingCalculator.FromGroups(survivorGroups.Concat(rest));
        }

        /// <summary>Savrulma hızı: hayaletin gittiği yön (yavaşsa hayaletten uzağa), yatay hız + hafif yukarı.</summary>
        public Vector3 HitVelocity(Vector3 ghostVelocity, Vector3 ghostPosition, Vector3 playerPosition)
        {
            Vector3 direction = new Vector3(ghostVelocity.x, 0f, ghostVelocity.z);
            if (direction.magnitude < _settings.MinDirectionSpeed)
            {
                direction = new Vector3(playerPosition.x - ghostPosition.x, 0f, playerPosition.z - ghostPosition.z);
            }

            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            return direction * _settings.HitSpeed + Vector3.up * _settings.HitLift;
        }

        private sealed class Recording
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public int LastTick = int.MinValue;
        }
    }
}
