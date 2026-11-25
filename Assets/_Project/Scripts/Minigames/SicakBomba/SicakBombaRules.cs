using System;
using System.Collections.Generic;
using Kaos.Match;
using UnityEngine;
using Random = System.Random;

namespace Kaos.Minigames.SicakBomba
{
    /// <summary>Bombanın durumu.</summary>
    public enum BombState : byte
    {
        /// <summary>Patlamadan sonra yeni bomba bekleniyor (ya da oyun başı).</summary>
        Waiting = 0,

        /// <summary>Bir oyuncunun elinde.</summary>
        Held = 1,

        /// <summary>Fırlatıldı: havada ya da yerde, kimsede değil.</summary>
        Loose = 2,
    }

    /// <summary>
    /// Sıcak Bomba kuralları (F07 Adım 2-5, vizyon 7.1): rastgele bir oyuncuda bomba belirir, gizli süre (10-20 sn)
    /// sonra patlar ve tutan elenir; taşıyan çarparak ya da fırlatarak başkasına verir; yeni bombayla devam; son kalan kazanır.
    /// Patlama anı yalnızca bu sınıfta (host'ta) durur, dışarıya yalnızca 0-3 "tehlike seviyesi" verilir (F07 tasarım:
    /// istemci hile ile göremez). Bomba elde değilken patlarsa son fırlatan elenir.
    /// Unity bileşenlerine ve ağa bağlı değildir; çarpışmayı ve konumları host bildirir.
    /// </summary>
    public sealed class SicakBombaRules
    {
        private readonly SicakBombaSettings _settings;
        private readonly EliminationTracker _tracker;
        private readonly Random _random;
        private readonly float _tickSeconds;

        private int _fuseStartTick;
        private int _explodeTick;          // Gizli: dışarı verilmez.
        private int _cooldownEndTick;
        private int _looseSinceTick;
        private int _waitingSinceTick;
        private int _lastTick;

        public SicakBombaRules(SicakBombaSettings settings, IEnumerable<int> players, int seed, float tickSeconds, int startTick = 0)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            if (tickSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds));
            }

            _tracker = new EliminationTracker(players);
            _random = new Random(seed);
            _tickSeconds = tickSeconds;
            _lastTick = startTick;
            SpawnBomb(startTick); // Tur başında rastgele bir oyuncunun elinde (vizyon 7.1).
        }

        /// <summary>Bomba patlayıp biri elendiğinde (oyuncu, tick).</summary>
        public event Action<int, int> Exploded;

        public BombState State { get; private set; }

        /// <summary>Bombayı tutan (Held) ya da son fırlatan (Loose); bomba yoksa -1.</summary>
        public int Holder { get; private set; } = -1;

        /// <summary>Kaç bomba patladı.</summary>
        public int ExplosionCount { get; private set; }

        public IReadOnlyList<int> Alive => _tracker.Alive;

        public bool IsAlive(int playerId) => _tracker.IsAlive(playerId);

        public bool IsFinished => _tracker.IsFinished(timeUp: false);

        /// <summary>Taşıyan şu an bombayı verebilir/fırlatabilir mi (aktarma bekleme süresi bitti mi)?</summary>
        public bool CanPass(int tick) => State == BombState.Held && tick >= _cooldownEndTick;

        /// <summary>
        /// Herkese gösterilen tehlike seviyesi (0-3): tik-tak hızı ve kırmızı yanıp sönme buna göre.
        /// Gerçek patlama anı gizlidir; seviye yalnızca geçen sürenin oranından çıkar.
        /// </summary>
        public int DangerLevel(int tick)
        {
            if (State == BombState.Waiting)
            {
                return 0;
            }

            float fraction = (tick - _fuseStartTick) / (float)Math.Max(1, _explodeTick - _fuseStartTick);
            return fraction < 0.5f ? 0 : fraction < 0.75f ? 1 : fraction < 0.9f ? 2 : 3;
        }

        /// <summary>
        /// Zamanı ilerletir: süresi dolan bomba patlar, bekleme bitince yeni bomba gelir, uzun süre yerde kalan bomba
        /// en yakın oyuncuya geçer. <paramref name="nearestAliveToBomb"/> yalnızca bu son durumda çağrılır.
        /// </summary>
        public void Advance(int tick, Func<int> nearestAliveToBomb = null)
        {
            if (tick < _lastTick)
            {
                throw new ArgumentException("Tick geriye gidemez.", nameof(tick));
            }

            _lastTick = tick;
            if (IsFinished)
            {
                return;
            }

            switch (State)
            {
                case BombState.Waiting:
                    if (tick - _waitingSinceTick >= Ticks(_settings.NewBombDelay))
                    {
                        SpawnBomb(tick);
                    }

                    return;
                case BombState.Loose when tick < _explodeTick && tick - _looseSinceTick >= Ticks(_settings.LooseTimeout):
                    int nearest = nearestAliveToBomb != null ? nearestAliveToBomb() : -1;
                    if (_tracker.IsAlive(nearest))
                    {
                        GiveTo(nearest, tick);
                    }

                    return;
            }

            if (State != BombState.Waiting && tick >= _explodeTick)
            {
                Explode(tick);
            }
        }

        /// <summary>
        /// İki oyuncu birbirine değdi (host çarpışmadan bildirir). Taşıyan değdiyse ve bekleme süresi bittiyse bomba geçer.
        /// Bomba geçtiyse true.
        /// </summary>
        public bool Touch(int a, int b, int tick)
        {
            if (IsFinished || a == b || !_tracker.IsAlive(a) || !_tracker.IsAlive(b) || !CanPass(tick))
            {
                return false;
            }

            if (Holder == a)
            {
                GiveTo(b, tick);
                return true;
            }

            if (Holder == b)
            {
                GiveTo(a, tick);
                return true;
            }

            return false;
        }

        /// <summary>Taşıyan bombayı fırlattı (bekleme süresi bittiyse). Bomba serbest kalır; fırlatan kısa süre geri alamaz.</summary>
        public bool Throw(int playerId, int tick)
        {
            if (IsFinished || Holder != playerId || !CanPass(tick))
            {
                return false;
            }

            State = BombState.Loose;
            _looseSinceTick = tick;
            _cooldownEndTick = tick + Ticks(_settings.PassCooldown); // Fırlatan hemen geri kapamasın.
            return true;
        }

        /// <summary>Serbest bomba (havada ya da yerde) bir oyuncuya değdi: o oyuncu alır. Aldıysa true.</summary>
        public bool LooseBombTouched(int playerId, int tick)
        {
            if (IsFinished || State != BombState.Loose || !_tracker.IsAlive(playerId))
            {
                return false;
            }

            if (playerId == Holder && tick < _cooldownEndTick)
            {
                return false; // Fırlatan kendi bombasını hemen geri kapamaz.
            }

            GiveTo(playerId, tick);
            return true;
        }

        /// <summary>Oyuncu koptu ve yerini bot almadıysa elenmiş sayılır; bombası varsa bomba kaybolur, yenisi gelir.</summary>
        public bool EliminateDisconnected(int playerId, int tick)
        {
            if (IsFinished || !_tracker.Eliminate(playerId, tick))
            {
                return false;
            }

            if (Holder == playerId)
            {
                StartWaiting(tick);
            }

            return true;
        }

        /// <summary>Tur sonucu: MatchFlow.ReportRoundResult'a verilir.</summary>
        public IReadOnlyList<PlayerPlacement> BuildRanking()
        {
            if (!IsFinished)
            {
                throw new InvalidOperationException("Tur bitmeden sıralama istenemez.");
            }

            return _tracker.BuildRanking();
        }

        /// <summary>Testler için: bu bombanın patlayacağı tick (oyunda dışarı verilmez).</summary>
        internal int ExplodeTickForTests => _explodeTick;

        private void SpawnBomb(int tick)
        {
            IReadOnlyList<int> alive = _tracker.Alive;
            int holder = alive[_random.Next(alive.Count)];
            float fuse = _settings.MinFuseSeconds + (float)_random.NextDouble() * (_settings.MaxFuseSeconds - _settings.MinFuseSeconds);
            _fuseStartTick = tick;
            _explodeTick = tick + Math.Max(1, Ticks(fuse));
            GiveTo(holder, tick);
        }

        private void GiveTo(int playerId, int tick)
        {
            Holder = playerId;
            State = BombState.Held;
            _cooldownEndTick = tick + Ticks(_settings.PassCooldown);
        }

        private void Explode(int tick)
        {
            int victim = Holder;
            ExplosionCount++;
            if (_tracker.Eliminate(victim, tick))
            {
                Exploded?.Invoke(victim, tick);
            }

            StartWaiting(tick);
        }

        private void StartWaiting(int tick)
        {
            State = BombState.Waiting;
            Holder = -1;
            _waitingSinceTick = tick;
        }

        private int Ticks(float seconds) => Mathf.RoundToInt(seconds / _tickSeconds);
    }
}
