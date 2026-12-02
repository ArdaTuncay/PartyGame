using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Match
{
    /// <summary>Kayıtta bir karakterin bir andaki hâli (yalnızca görüntü için).</summary>
    public struct ReplayPose
    {
        public int PlayerId;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Speed;
        public int AnimState;
    }

    /// <summary>
    /// "Maçın anı" tekrarı (C1) için son birkaç saniyenin halka kaydı: her örnekte tüm karakterlerin yeri, yönü ve animasyon durumu.
    /// Ağdan bağımsızdır; her bilgisayar kendi gördüğünü kaydeder (ağ zamanına dokunmaz). Örnekler arası yumuşak geçişle okunur.
    /// </summary>
    public sealed class ReplayBuffer
    {
        private readonly float _keepSeconds;
        private readonly List<(float Time, ReplayPose[] Poses)> _frames = new List<(float, ReplayPose[])>();

        public ReplayBuffer(float keepSeconds)
        {
            if (keepSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(keepSeconds));
            }

            _keepSeconds = keepSeconds;
        }

        public int FrameCount => _frames.Count;
        public float StartTime => _frames.Count > 0 ? _frames[0].Time : 0f;
        public float EndTime => _frames.Count > 0 ? _frames[_frames.Count - 1].Time : 0f;

        public void Clear() => _frames.Clear();

        /// <summary>Yeni örnek ekler; süresi dolan eski örnekleri atar. Zaman artan sırada verilmelidir.</summary>
        public void Add(float time, ReplayPose[] poses)
        {
            if (_frames.Count > 0 && time <= EndTime)
            {
                return;
            }

            _frames.Add((time, poses ?? Array.Empty<ReplayPose>()));
            while (_frames.Count > 2 && _frames[0].Time < time - _keepSeconds)
            {
                _frames.RemoveAt(0);
            }
        }

        /// <summary>
        /// Verilen andaki oyuncu duruşu (iki örnek arası doğrusal geçiş). O anda kayıtta yoksa (ör. elenip kaldırılmış) false.
        /// </summary>
        public bool TrySample(float time, int playerId, out ReplayPose pose)
        {
            pose = default;
            if (_frames.Count == 0)
            {
                return false;
            }

            int after = _frames.FindIndex(f => f.Time >= time);
            if (after < 0)
            {
                return TryFind(_frames[_frames.Count - 1].Poses, playerId, out pose);
            }

            if (after == 0)
            {
                return TryFind(_frames[0].Poses, playerId, out pose);
            }

            (float t0, ReplayPose[] p0) = _frames[after - 1];
            (float t1, ReplayPose[] p1) = _frames[after];
            bool has0 = TryFind(p0, playerId, out ReplayPose a);
            bool has1 = TryFind(p1, playerId, out ReplayPose b);
            if (!has0 && !has1)
            {
                return false;
            }

            if (!has0 || !has1)
            {
                pose = has0 ? a : b;
                return true;
            }

            float k = t1 > t0 ? Mathf.Clamp01((time - t0) / (t1 - t0)) : 0f;
            pose = new ReplayPose
            {
                PlayerId = playerId,
                Position = Vector3.Lerp(a.Position, b.Position, k),
                Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, k),
                Speed = Mathf.Lerp(a.Speed, b.Speed, k),
                AnimState = k < 0.5f ? a.AnimState : b.AnimState,
            };
            return true;
        }

        /// <summary>Kayıtta en az bir kez görünen oyuncular.</summary>
        public HashSet<int> PlayerIds()
        {
            var ids = new HashSet<int>();
            foreach ((float _, ReplayPose[] poses) in _frames)
            {
                foreach (ReplayPose p in poses)
                {
                    ids.Add(p.PlayerId);
                }
            }

            return ids;
        }

        /// <summary>
        /// Tekrar penceresi: an verilmişse anın biraz öncesinden biraz sonrasına, yoksa kaydın son kısmı. Kayıt sınırları içinde kalır.
        /// </summary>
        public (float Start, float End) Window(float? moment, float before, float after)
        {
            float center = moment ?? EndTime - after;
            float start = Mathf.Max(StartTime, center - before);
            float end = Mathf.Min(EndTime, center + after);
            return (start, Mathf.Max(start, end));
        }

        private static bool TryFind(ReplayPose[] poses, int playerId, out ReplayPose pose)
        {
            foreach (ReplayPose p in poses)
            {
                if (p.PlayerId == playerId)
                {
                    pose = p;
                    return true;
                }
            }

            pose = default;
            return false;
        }
    }
}
